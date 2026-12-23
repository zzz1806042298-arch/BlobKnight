using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Soul Knight style protagonist vitals + rich roguelike buff modifiers
    /// (multishot, ricochet bounces, piercing, explosive crits, dash nova, loot magnet).
    /// </summary>
    public class HeroStats : MonoBehaviour
    {
        [Header("Base Vitals")]
        [SerializeField] private int maxHp = 6;
        [SerializeField] private int maxShield = 5;
        [SerializeField] private int maxEnergy = 200;

        [Header("Shield Auto-Regen (Soul Knight Signature)")]
        [SerializeField] private float shieldRegenDelay = 3.1f;
        [SerializeField] private float shieldRegenInterval = 0.85f;
        [SerializeField] private float postHitInvulnSeconds = 0.55f;

        private BlobHeroController _controller;
        private Renderer[] _heroRenderers;
        private MaterialPropertyBlock _mpb;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private int _currentHp;
        private int _currentShield;
        private int _currentEnergy;
        private float _timeSinceDamaged = 10f;
        private float _shieldRegenTimer;
        private float _postHitInvulnTimer;
        private float _flashTimer;
        private float _passiveEnergyAcc;
        private int _vampireKillAcc;

        public int MaxHp => maxHp;
        public int CurrentHp => _currentHp;
        public int MaxShield => maxShield;
        public int CurrentShield => _currentShield;
        public int MaxEnergy => maxEnergy;
        public int CurrentEnergy => _currentEnergy;
        public bool IsDead => _currentHp <= 0;

        // Roguelike Buff Modifier Properties
        public float DamageMultiplier { get; set; } = 1f;
        public float FireRateMultiplier { get; set; } = 1f;
        public float CritChanceBonus { get; set; } = 0f;
        public float PickupMagnetRadius { get; set; } = 4.6f;
        public int BonusProjectiles { get; set; } = 0;
        public int BonusBounces { get; set; } = 0;
        public int BonusPierce { get; set; } = 0;
        public bool ExplosiveCrits { get; set; } = false;
        public bool DashShootsNova { get; set; } = false;
        public bool DoubleCoins { get; set; } = false;
        public int CoinMultiplier { get; set; } = 1;
        public int KillEnergyBonus { get; set; } = 0;
        public float ShieldRegenSpeedMult { get; set; } = 1f;
        public bool FrostbiteEnabled { get; set; } = false;
        public bool ChainLightningEnabled { get; set; } = false;
        public int VampireKillsPerHeal { get; set; } = 0;
        public bool BulletTimeDashEnabled { get; set; } = false;
        public int OrbitalBladeStacks { get; set; } = 0;
        public List<string> ActiveBuffNames { get; } = new List<string>();

        public event Action StatsChanged;
        public event Action<int, bool> Damaged;
        public event Action ShieldRecharged;
        public event Action Died;

        private void Awake()
        {
            _controller = GetComponent<BlobHeroController>();
            _heroRenderers = GetComponentsInChildren<Renderer>(true);
            _mpb = new MaterialPropertyBlock();

            _currentHp = maxHp;
            _currentShield = maxShield;
            _currentEnergy = maxEnergy;
        }

        private void Update()
        {
            if (IsDead) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_postHitInvulnTimer > 0f)
                _postHitInvulnTimer = Mathf.Max(0f, _postHitInvulnTimer - dt);

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f)
                    SetHeroEmission(Palette.EmissionZero);
            }

            float effectiveDelay = shieldRegenDelay / Mathf.Max(0.5f, ShieldRegenSpeedMult);
            float effectiveInterval = shieldRegenInterval / Mathf.Max(0.5f, ShieldRegenSpeedMult);

            _timeSinceDamaged += dt;
            if (_currentShield < maxShield && _timeSinceDamaged >= effectiveDelay)
            {
                _shieldRegenTimer += dt;
                if (_shieldRegenTimer >= effectiveInterval)
                {
                    _shieldRegenTimer -= effectiveInterval;
                    _currentShield = Mathf.Min(maxShield, _currentShield + 1);
                    ShieldRecharged?.Invoke();
                    StatsChanged?.Invoke();
                }
            }

            if (_currentEnergy < maxEnergy)
            {
                _passiveEnergyAcc += dt * 1.8f;
                if (_passiveEnergyAcc >= 1f)
                {
                    int gain = Mathf.FloorToInt(_passiveEnergyAcc);
                    _passiveEnergyAcc -= gain;
                    RestoreEnergy(gain);
                }
            }
        }

        public bool TakeDamage(int amount)
        {
            if (IsDead || amount <= 0) return false;
            if (_postHitInvulnTimer > 0f) return false;
            if (_controller != null && _controller.IsInvulnerable) return false;

            _timeSinceDamaged = 0f;
            _shieldRegenTimer = 0f;
            _postHitInvulnTimer = postHitInvulnSeconds;

            bool shieldAbsorbed;
            if (_currentShield > 0)
            {
                _currentShield = Mathf.Max(0, _currentShield - amount);
                shieldAbsorbed = true;
                FlashHero(Palette.ShieldGlow * 0.9f, 0.14f);
            }
            else
            {
                _currentHp = Mathf.Max(0, _currentHp - amount);
                shieldAbsorbed = false;
                FlashHero(Palette.TelegraphRed * 1.15f, 0.18f);
            }

            Damaged?.Invoke(amount, shieldAbsorbed);
            StatsChanged?.Invoke();

            if (_currentHp <= 0)
            {
                Died?.Invoke();
                GameLoop.Instance?.Lose();
            }

            return true;
        }

        public bool TrySpendEnergy(int cost)
        {
            if (cost <= 0) return true;
            if (_currentEnergy < cost) return false;
            _currentEnergy -= cost;
            StatsChanged?.Invoke();
            return true;
        }

        public void RestoreEnergy(int amount)
        {
            if (amount <= 0) return;
            int prev = _currentEnergy;
            _currentEnergy = Mathf.Min(maxEnergy, _currentEnergy + amount);
            if (_currentEnergy != prev)
                StatsChanged?.Invoke();
        }

        public void Heal(int amount)
        {
            if (amount <= 0 || IsDead) return;
            int prev = _currentHp;
            _currentHp = Mathf.Min(maxHp, _currentHp + amount);
            if (_currentHp != prev)
            {
                FlashHero(Palette.AccentHeal * 0.65f, 0.14f);
                StatsChanged?.Invoke();
            }
        }

        public void RefillShield()
        {
            _currentShield = maxShield;
            FlashHero(Palette.ShieldGlow * 0.7f, 0.16f);
            StatsChanged?.Invoke();
        }

        public void UpgradeMaxHp(int bonus)
        {
            maxHp += bonus;
            _currentHp = Mathf.Min(maxHp, _currentHp + bonus);
            StatsChanged?.Invoke();
        }

        public void UpgradeMaxShield(int bonus)
        {
            maxShield += bonus;
            _currentShield = maxShield;
            StatsChanged?.Invoke();
        }

        public bool TrySacrificeHp(int cost)
        {
            if (IsDead || cost <= 0 || _currentHp <= cost) return false;
            _currentHp -= cost;
            FlashHero(Palette.AltarGlow * 1.1f, 0.22f);
            StatsChanged?.Invoke();
            return true;
        }

        public void ModifyMaxHp(int delta)
        {
            maxHp = Mathf.Max(2, maxHp + delta);
            _currentHp = Mathf.Clamp(_currentHp, 1, maxHp);
            StatsChanged?.Invoke();
        }

        public void ModifyMaxShield(int delta)
        {
            maxShield = Mathf.Max(1, maxShield + delta);
            _currentShield = Mathf.Clamp(_currentShield, 0, maxShield);
            StatsChanged?.Invoke();
        }

        public void RecordKillForVampire()
        {
            if (VampireKillsPerHeal <= 0 || IsDead) return;
            _vampireKillAcc++;
            if (_vampireKillAcc >= VampireKillsPerHeal)
            {
                _vampireKillAcc = 0;
                Heal(1);
                CombatPoolManager.Instance?.ShowFloatingText(
                    transform.position + new Vector3(0f, 1.95f, 0f), "吸血 +1 HP!", Palette.AltarGlow, 5.2f, 0.85f);
            }
        }

        public void NotifyBuffAdded(string buffTitle)
        {
            ActiveBuffNames.Add(buffTitle);
            FlashHero(Palette.HeroBody * 0.85f, 0.22f);
            StatsChanged?.Invoke();
        }

        private void FlashHero(Color col, float duration)
        {
            _flashTimer = duration;
            SetHeroEmission(col);
        }

        private void SetHeroEmission(Color col)
        {
            if (_heroRenderers == null) return;
            for (int i = 0; i < _heroRenderers.Length; i++)
            {
                Renderer r = _heroRenderers[i];
                if (r == null || r is ParticleSystemRenderer) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionId, col);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
