using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BlobKnight
{
    /// <summary>
    /// Soul Knight dual-weapon & active-skill controller: auto-aim lock onto nearest enemy,
    /// Q/1/2/Scroll weapon swap, [F] Belly Bounce Nova active skill (clears enemy bullets + 12-way burst!),
    /// and roguelike buff hooks (multishot, ricochet, pierce, explosive crits, dash nova).
    /// </summary>
    public class HeroCombat : MonoBehaviour
    {
        [Header("Auto-Aim & Active Skill")]
        [SerializeField] private float autoAimRange = 14.5f;
        [SerializeField] private float skillCooldownDuration = 6.0f;

        [Header("Materials for 3D Weapon Visuals")]
        [SerializeField] private Material matMetal;
        [SerializeField] private Material matGrip;
        [SerializeField] private Material matGold;
        [SerializeField] private Material matEnergyGlow;
        [SerializeField] private Material matFireGlow;
        [SerializeField] private Material matHealGlow;
        [SerializeField] private Material matFishBlue;
        [SerializeField] private Material matFishBelly;
        [SerializeField] private Material matPortalViolet;

        private BlobHeroController _controller;
        private HeroStats _stats;
        private Transform _weaponSocket;
        private Transform _activeMuzzle;
        private GameObject _activeWeaponModel;
        private GameObject _muzzleFlashObj;
        private GameObject _reticleRing;

        private readonly List<WeaponData> _weapons = new List<WeaponData>();
        private int _activeIndex;
        private float _fireCooldown;
        private float _skillCooldownTimer;
        private float _recoilOffset;
        private float _muzzleFlashTimer;
        private EnemyBase _lockedEnemy;

        public IReadOnlyList<WeaponData> Weapons => _weapons;
        public int ActiveWeaponIndex => _activeIndex;
        public WeaponData ActiveWeapon => _weapons.Count > 0 ? _weapons[_activeIndex] : null;
        public EnemyBase LockedEnemy => _lockedEnemy;
        public float SkillReadyNormalized => skillCooldownDuration > 0.01f ? Mathf.Clamp01(1f - _skillCooldownTimer / skillCooldownDuration) : 1f;
        public float SkillCooldownRemaining => _skillCooldownTimer;

        public event Action<int, WeaponData> WeaponSwitched;
        public event Action OutOfEnergyTriggered;
        public event Action ActiveSkillTriggered;

        public void ConfigureMaterials(
            Material metal, Material grip, Material gold,
            Material energyGlow, Material fireGlow, Material healGlow,
            Material fishBlue = null, Material fishBelly = null, Material portalViolet = null)
        {
            matMetal = metal;
            matGrip = grip;
            matGold = gold;
            matEnergyGlow = energyGlow;
            matFireGlow = fireGlow;
            matHealGlow = healGlow;
            matFishBlue = fishBlue;
            matFishBelly = fishBelly;
            matPortalViolet = portalViolet;
        }

        private void Awake()
        {
            _controller = GetComponent<BlobHeroController>();
            _stats = GetComponent<HeroStats>();

            _weaponSocket = transform.Find("BodyVisual/RightArm/WeaponSocket");
            if (_weaponSocket == null)
            {
                var fallback = new GameObject("WeaponSocketFallback");
                fallback.transform.SetParent(transform, false);
                fallback.transform.localPosition = new Vector3(0.45f, 0.72f, 0.35f);
                _weaponSocket = fallback.transform;
            }

            _weapons.Add(WeaponData.CreatePreset(WeaponKind.ArcanePistol));
            _weapons.Add(WeaponData.CreatePreset(WeaponKind.StarburstShotgun));

            if (_controller != null)
            {
                _controller.OnDashStarted += _ =>
                {
                    CombatAudio.Instance?.PlayDash();
                    if (_stats != null && _stats.BulletTimeDashEnabled)
                    {
                        _stats.RestoreEnergy(22);
                        CombatFeedback.Instance?.TriggerBulletTime(0.45f, 0.55f);
                        CombatPoolManager.Instance?.ShowFloatingText(
                            transform.position + new Vector3(0f, 1.9f, 0f), "子弹时间!", Palette.FrostGlow, 5.2f, 0.75f);
                    }
                };
                _controller.OnDashEnded += HandleDashEndedNova;
            }
        }

        private void Start()
        {
            BuildReticleRing();
            EquipWeapon(0, playSound: false);
        }

        private void Update()
        {
            if (GameLoop.Instance != null && GameLoop.Instance.State != RunState.Running)
            {
                if (_reticleRing != null) _reticleRing.SetActive(false);
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_fireCooldown > 0f) _fireCooldown -= dt;
            if (_skillCooldownTimer > 0f) _skillCooldownTimer = Mathf.Max(0f, _skillCooldownTimer - dt);

            if (_activeWeaponModel != null)
            {
                _recoilOffset = Mathf.Lerp(_recoilOffset, 0f, 1f - Mathf.Exp(-22f * dt));
                _activeWeaponModel.transform.localPosition = new Vector3(0f, 0f, -_recoilOffset);
            }

            if (_muzzleFlashTimer > 0f)
            {
                _muzzleFlashTimer -= dt;
                if (_muzzleFlashTimer <= 0f && _muzzleFlashObj != null)
                    _muzzleFlashObj.SetActive(false);
            }

            HandleWeaponSwitchInput();
            UpdateAutoAimTarget();

            if (ReadSkillPressed())
                TriggerBellyBounceSkill();

            if (ReadFireHeld() && _fireCooldown <= 0f)
                TryFireActiveWeapon();
        }

        public void EquipWeapon(int index, bool playSound = true)
        {
            if (_weapons.Count == 0) return;
            _activeIndex = ((index % _weapons.Count) + _weapons.Count) % _weapons.Count;
            WeaponData w = _weapons[_activeIndex];

            if (_activeWeaponModel != null)
                Destroy(_activeWeaponModel);

            Material accent = ResolveAccentMat(w.kind);
            _activeMuzzle = WeaponVisualBuilder.BuildWeaponModel(
                w.kind, _weaponSocket, matMetal, matGrip, matGold, accent, matFishBlue, matFishBelly);
            _activeWeaponModel = _activeMuzzle.parent.gameObject;

            _muzzleFlashObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _muzzleFlashObj.name = "MuzzleFlash";
            _muzzleFlashObj.transform.SetParent(_activeMuzzle, false);
            _muzzleFlashObj.transform.localScale = Vector3.one * 0.28f;
            _muzzleFlashObj.GetComponent<MeshRenderer>().sharedMaterial = accent;
            var col = _muzzleFlashObj.GetComponent<Collider>();
            if (col != null) Destroy(col);
            _muzzleFlashObj.SetActive(false);

            if (playSound)
                CombatAudio.Instance?.PlayUiClick();

            WeaponSwitched?.Invoke(_activeIndex, w);
        }

        public void AddOrReplaceSecondaryWeapon(WeaponData newWeapon)
        {
            if (_weapons.Count < 2)
                _weapons.Add(newWeapon);
            else
                _weapons[_activeIndex == 0 ? 1 : _activeIndex] = newWeapon;

            int equipIdx = _weapons.Count - 1;
            for (int i = 0; i < _weapons.Count; i++)
                if (_weapons[i] == newWeapon) equipIdx = i;

            EquipWeapon(equipIdx, playSound: true);
        }

        /// <summary>
        /// Signature Yellow Hero Active Skill [F]: Belly Bounce Nova!
        /// Vaporizes nearby enemy bullets, knocks back monsters, and blasts a 12-way golden star ring!
        /// </summary>
        public bool TriggerBellyBounceSkill()
        {
            if (_skillCooldownTimer > 0f || _stats == null || _stats.IsDead) return false;
            _skillCooldownTimer = skillCooldownDuration;

            Vector3 origin = transform.position + new Vector3(0f, 0.75f, 0f);

            // 1. Vaporize nearby enemy bullets (Soul Knight lifesaver!)
            int cleared = CombatPoolManager.Instance != null
                ? CombatPoolManager.Instance.ClearEnemyProjectilesInRadius(transform.position, 5.2f)
                : 0;

            // 2. AoE belly shockwave knockback & damage
            int novaDmg = Mathf.RoundToInt(22 * _stats.DamageMultiplier);
            var enemies = WaveArenaManager.ActiveEnemies;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                if (i >= enemies.Count) continue;
                EnemyBase e = enemies[i];
                if (e == null || e.IsDead) continue;
                Vector3 delta = e.transform.position - transform.position;
                delta.y = 0f;
                if (delta.magnitude <= 5.2f)
                {
                    Vector3 dir = delta.sqrMagnitude > 0.01f ? delta.normalized : Vector3.forward;
                    e.TakeDamage(novaDmg, true, dir * 13f, e.transform.position);
                }
            }

            // 3. Fire 12-way golden star bolts outward!
            int boltCount = 12;
            int boltDmg = Mathf.RoundToInt(14 * _stats.DamageMultiplier);
            for (int i = 0; i < boltCount; i++)
            {
                float yaw = (360f / boltCount) * i;
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                CombatPoolManager.Instance?.SpawnProjectile(
                    origin + dir * 0.55f, dir, 20f, boltDmg, false, 4.5f, true, 0.30f, Palette.HeroBody, 1.5f,
                    bounces: 1 + _stats.BonusBounces, pierce: _stats.BonusPierce);
            }

            Transform bodyVisual = transform.Find("BodyVisual");
            CombatPoolManager.Instance?.TriggerCollectorPop(bodyVisual);
            CombatPoolManager.Instance?.PlayHitSparks(origin, Palette.HeroBody, 24);
            string tagText = cleared > 0 ? $"胖团震荡波! 消弹x{cleared}" : "胖团震荡波!";
            CombatPoolManager.Instance?.ShowFloatingText(transform.position + new Vector3(0f, 1.85f, 0f), tagText, Palette.HeroBody, 5.4f, 0.9f);

            CombatAudio.Instance?.PlayMilestone();
            CombatFeedback.Instance?.Shake(0.32f);
            CombatFeedback.Instance?.HitStop(0.05f);
            ActiveSkillTriggered?.Invoke();
            return true;
        }

        private void HandleDashEndedNova()
        {
            if (_stats == null || !_stats.DashShootsNova) return;
            Vector3 origin = transform.position + new Vector3(0f, 0.72f, 0f);
            int dmg = Mathf.RoundToInt(12 * _stats.DamageMultiplier);
            for (int i = 0; i < 6; i++)
            {
                float yaw = i * 60f + transform.eulerAngles.y;
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                CombatPoolManager.Instance?.SpawnProjectile(
                    origin + dir * 0.4f, dir, 21f, dmg, false, 3.5f, true, 0.24f, Palette.AccentEnergy, 1.5f,
                    bounces: _stats.BonusBounces, pierce: _stats.BonusPierce);
            }
        }

        public bool TryFireActiveWeapon()
        {
            WeaponData w = ActiveWeapon;
            if (w == null || _stats == null || _stats.IsDead) return false;

            if (!_stats.TrySpendEnergy(w.energyCost))
            {
                _fireCooldown = 0.28f;
                CombatAudio.Instance?.PlayUiClick();
                OutOfEnergyTriggered?.Invoke();
                return false;
            }

            _fireCooldown = 1f / Mathf.Max(0.2f, w.shotsPerSecond * _stats.FireRateMultiplier);

            Vector3 aimDir = ComputeFireDirection();
            _controller?.SetOverrideAimDirection(aimDir);

            Vector3 spawnPos = _activeMuzzle != null
                ? _activeMuzzle.position
                : transform.position + new Vector3(0f, 0.85f, 0f) + aimDir * 0.7f;
            spawnPos.y = 0.78f;

            int pellets = Mathf.Max(1, w.pelletsPerShot + _stats.BonusProjectiles);
            float effectiveSpread = pellets > w.pelletsPerShot ? Mathf.Max(w.spreadAngleDeg, 12f + (pellets - 1) * 4.5f) : w.spreadAngleDeg;
            int totalBounces = w.baseBounces + _stats.BonusBounces;
            int totalPierce = w.basePierce + _stats.BonusPierce;

            for (int i = 0; i < pellets; i++)
            {
                float spread;
                if (pellets == 1)
                {
                    spread = UnityEngine.Random.Range(-effectiveSpread * 0.5f, effectiveSpread * 0.5f);
                }
                else
                {
                    float frac = (float)i / (pellets - 1) - 0.5f;
                    spread = frac * effectiveSpread + UnityEngine.Random.Range(-1.5f, 1.5f);
                }

                Vector3 shotDir = Quaternion.Euler(0f, spread, 0f) * aimDir;
                bool isCrit = UnityEngine.Random.value < (w.critChance + _stats.CritChanceBonus);
                int dmg = Mathf.RoundToInt(w.damage * _stats.DamageMultiplier * (isCrit ? 1.85f : 1.0f));
                float splash = w.baseSplashRadius > 0f ? w.baseSplashRadius : (isCrit && _stats.ExplosiveCrits ? 2.4f : 0f);
                Color boltCol = isCrit ? Palette.CritGold : w.boltColor;

                CombatPoolManager.Instance?.SpawnProjectile(
                    spawnPos, shotDir, w.projectileSpeed, dmg, isCrit, w.knockback,
                    fromPlayer: true, w.projectileScale * (isCrit ? 1.18f : 1f), boltCol, 2.6f,
                    bounces: totalBounces, pierce: totalPierce, splashRadius: splash,
                    applyFreeze: w.grantsFreeze || (isCrit && _stats.FrostbiteEnabled),
                    applyChainLightning: w.grantsChainLightning || _stats.ChainLightningEnabled);
            }

            _recoilOffset = w.recoilKick;
            if (_muzzleFlashObj != null)
            {
                _muzzleFlashObj.SetActive(true);
                _muzzleFlashTimer = 0.055f;
            }

            CombatAudio.Instance?.PlayWeaponShot(w.kind);
            CombatFeedback.Instance?.Shake(w.shakeImpulse);
            return true;
        }

        private Material ResolveAccentMat(WeaponKind kind)
        {
            switch (kind)
            {
                case WeaponKind.StarburstShotgun: return matFireGlow;
                case WeaponKind.JadeStaff:        return matHealGlow;
                case WeaponKind.SaltedFishCannon: return matFishBlue != null ? matFishBlue : matEnergyGlow;
                case WeaponKind.BounceBubbleGun:   return matPortalViolet != null ? matPortalViolet : matEnergyGlow;
                case WeaponKind.LaserBanana:       return matGold;
                case WeaponKind.ThunderFishKing:   return matEnergyGlow;
                case WeaponKind.GatlingBubble:     return matPortalViolet != null ? matPortalViolet : matEnergyGlow;
                case WeaponKind.FrostBoomerang:    return matEnergyGlow;
                case WeaponKind.OrbitalStarCannon: return matGold;
                default:                           return matEnergyGlow;
            }
        }

        private void HandleWeaponSwitchInput()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (kb != null)
            {
                if (kb.qKey.wasPressedThisFrame) EquipWeapon(_activeIndex + 1);
                else if (kb.digit1Key.wasPressedThisFrame && _activeIndex != 0) EquipWeapon(0);
                else if (kb.digit2Key.wasPressedThisFrame && _weapons.Count > 1 && _activeIndex != 1) EquipWeapon(1);
            }

            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.1f)
                    EquipWeapon(_activeIndex + (scroll > 0 ? 1 : -1));
            }
        }

        private bool ReadFireHeld()
        {
            Mouse mouse = Mouse.current;
            Keyboard kb = Keyboard.current;
            bool mouseFire = mouse != null && mouse.leftButton.isPressed;
            bool keyFire = kb != null && (kb.jKey.isPressed || kb.enterKey.isPressed);
            return mouseFire || keyFire;
        }

        private bool ReadSkillPressed()
        {
            Keyboard kb = Keyboard.current;
            return kb != null && (kb.fKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame);
        }

        private void UpdateAutoAimTarget()
        {
            EnemyBase best = null;
            float bestDistSq = autoAimRange * autoAimRange;

            var enemies = WaveArenaManager.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyBase e = enemies[i];
                if (e == null || e.IsDead) continue;
                Vector3 delta = e.transform.position - transform.position;
                delta.y = 0f;
                float dSq = delta.sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = e;
                }
            }

            _lockedEnemy = best;

            if (_reticleRing != null)
            {
                if (_lockedEnemy != null)
                {
                    _reticleRing.SetActive(true);
                    _reticleRing.transform.position = new Vector3(_lockedEnemy.transform.position.x, 0.06f, _lockedEnemy.transform.position.z);
                    _reticleRing.transform.Rotate(0f, 110f * Time.deltaTime, 0f, Space.World);
                    float pulse = 1f + 0.08f * Mathf.Sin(Time.time * 7f);
                    float size = _lockedEnemy.IsBoss ? 1.95f : 1.05f;
                    _reticleRing.transform.localScale = new Vector3(size * pulse, 0.05f, size * pulse);
                }
                else
                {
                    _reticleRing.SetActive(false);
                }
            }
        }

        private Vector3 ComputeFireDirection()
        {
            if (_lockedEnemy != null && !_lockedEnemy.IsDead)
            {
                Vector3 toEnemy = _lockedEnemy.transform.position - transform.position;
                toEnemy.y = 0f;
                if (toEnemy.sqrMagnitude > 0.01f)
                    return toEnemy.normalized;
            }
            return _controller != null ? _controller.AimDirection : transform.forward;
        }

        private void BuildReticleRing()
        {
            _reticleRing = new GameObject("AutoAimReticle");
            Vector3[] offsets =
            {
                new Vector3( 0.55f, 0f, 0f),
                new Vector3(-0.55f, 0f, 0f),
                new Vector3(0f, 0f,  0.55f),
                new Vector3(0f, 0f, -0.55f)
            };
            for (int i = 0; i < 4; i++)
            {
                var tick = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tick.name = $"ReticleTick_{i}";
                tick.transform.SetParent(_reticleRing.transform, false);
                tick.transform.localPosition = offsets[i];
                tick.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                tick.transform.localScale = new Vector3(0.24f, 0.6f, 0.24f);
                if (matEnergyGlow != null)
                    tick.GetComponent<MeshRenderer>().sharedMaterial = matEnergyGlow;
                var col = tick.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }
            _reticleRing.SetActive(false);
        }
    }
}
