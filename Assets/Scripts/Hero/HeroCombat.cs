using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BlobKnight
{
    /// <summary>
    /// Soul Knight dual-weapon controller: auto-aim lock onto nearest visible enemy with reticle ring,
    /// Q/1/2/Scroll instant weapon swap, recoil kick, muzzle flash, and pooled projectile firing.
    /// </summary>
    public class HeroCombat : MonoBehaviour
    {
        [Header("Auto-Aim Settings")]
        [SerializeField] private float autoAimRange = 14.5f;

        [Header("Materials for 3D Weapon Visuals")]
        [SerializeField] private Material matMetal;
        [SerializeField] private Material matGrip;
        [SerializeField] private Material matGold;
        [SerializeField] private Material matEnergyGlow;
        [SerializeField] private Material matFireGlow;
        [SerializeField] private Material matHealGlow;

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
        private float _recoilOffset;
        private float _muzzleFlashTimer;
        private EnemyBase _lockedEnemy;

        public IReadOnlyList<WeaponData> Weapons => _weapons;
        public int ActiveWeaponIndex => _activeIndex;
        public WeaponData ActiveWeapon => _weapons.Count > 0 ? _weapons[_activeIndex] : null;
        public EnemyBase LockedEnemy => _lockedEnemy;

        public event Action<int, WeaponData> WeaponSwitched;
        public event Action OutOfEnergyTriggered;

        public void ConfigureMaterials(Material metal, Material grip, Material gold, Material energyGlow, Material fireGlow, Material healGlow)
        {
            matMetal = metal;
            matGrip = grip;
            matGold = gold;
            matEnergyGlow = energyGlow;
            matFireGlow = fireGlow;
            matHealGlow = healGlow;
        }

        private void Awake()
        {
            _controller = GetComponent<BlobHeroController>();
            _stats = GetComponent<HeroStats>();

            // Find weapon mount on hero's right hand
            _weaponSocket = transform.Find("BodyVisual/RightArm/WeaponSocket");
            if (_weaponSocket == null)
            {
                var fallback = new GameObject("WeaponSocketFallback");
                fallback.transform.SetParent(transform, false);
                fallback.transform.localPosition = new Vector3(0.45f, 0.72f, 0.35f);
                _weaponSocket = fallback.transform;
            }

            // Starter Soul Knight dual loadout: 0-energy Arcane Pistol + Starburst Shotgun
            _weapons.Add(WeaponData.CreatePreset(WeaponKind.ArcanePistol));
            _weapons.Add(WeaponData.CreatePreset(WeaponKind.StarburstShotgun));

            if (_controller != null)
                _controller.OnDashStarted += _ => CombatAudio.Instance?.PlayDash();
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

            // Smoothly return weapon from recoil kick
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

            Material accent = w.kind == WeaponKind.StarburstShotgun ? matFireGlow
                : w.kind == WeaponKind.JadeStaff ? matHealGlow
                : matEnergyGlow;

            _activeMuzzle = WeaponVisualBuilder.BuildWeaponModel(w.kind, _weaponSocket, matMetal, matGrip, matGold, accent);
            _activeWeaponModel = _activeMuzzle.parent.gameObject;

            // Reusable muzzle flash sphere child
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
                _weapons[1] = newWeapon;
            EquipWeapon(_weapons.Count - 1, playSound: true);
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

            float fireRateMult = _stats.FireRateMultiplier;
            _fireCooldown = 1f / Mathf.Max(0.2f, w.shotsPerSecond * fireRateMult);

            Vector3 aimDir = ComputeFireDirection();
            _controller?.SetOverrideAimDirection(aimDir);

            Vector3 spawnPos = _activeMuzzle != null
                ? _activeMuzzle.position
                : transform.position + new Vector3(0f, 0.85f, 0f) + aimDir * 0.7f;
            spawnPos.y = 0.78f;

            int pellets = Mathf.Max(1, w.pelletsPerShot);
            for (int i = 0; i < pellets; i++)
            {
                float spread;
                if (pellets == 1)
                {
                    spread = UnityEngine.Random.Range(-w.spreadAngleDeg * 0.5f, w.spreadAngleDeg * 0.5f);
                }
                else
                {
                    float frac = (float)i / (pellets - 1) - 0.5f;
                    spread = frac * w.spreadAngleDeg + UnityEngine.Random.Range(-1.8f, 1.8f);
                }

                Vector3 shotDir = Quaternion.Euler(0f, spread, 0f) * aimDir;
                bool isCrit = UnityEngine.Random.value < (w.critChance + _stats.CritChanceBonus);
                int dmg = Mathf.RoundToInt(w.damage * _stats.DamageMultiplier * (isCrit ? 1.8f : 1.0f));
                Color boltCol = isCrit ? Palette.CritGold : w.boltColor;

                CombatPoolManager.Instance?.SpawnProjectile(
                    spawnPos, shotDir, w.projectileSpeed, dmg, isCrit, w.knockback,
                    fromPlayer: true, w.projectileScale * (isCrit ? 1.2f : 1f), boltCol, 2.2f);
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
                    float size = _lockedEnemy.Archetype == EnemyArchetype.KingSlime ? 1.85f : 1.05f;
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
            // Soul Knight signature: lock seamlessly onto nearest enemy if in range; otherwise fire toward aim/mouse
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
            // 4 crisp corner brackets forming a stylized targeting diamond on the dungeon floor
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
