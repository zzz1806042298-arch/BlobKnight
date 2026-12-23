using System;
using UnityEngine;

namespace BlobKnight
{
    public enum EnemyArchetype
    {
        SlimeHopper,
        ArcaneMage,
        BeetleCharger,
        KingSlime
    }

    /// <summary>
    /// Modular cel-shaded 3D dungeon enemy supporting 4 distinct Soul Knight style behaviors:
    /// SlimeHopper (bouncy melee), ArcaneMage (3-bolt fan shooter), BeetleCharger (telegraphed charge),
    /// and KingSlime (elite wave-3 mini-boss with radial bullet bursts).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class EnemyBase : MonoBehaviour
    {
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private EnemyArchetype _archetype;
        private Transform _hero;
        private HeroStats _heroStats;
        private CharacterController _cc;
        private Transform _visualRoot;
        private Transform _hpBarRoot;
        private Transform _hpBarFill;
        private GameObject _telegraphBeam;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;

        private int _maxHp;
        private int _currentHp;
        private float _moveSpeed;
        private int _contactDamage;
        private Vector3 _knockbackVel;
        private Vector3 _baseVisualScale = Vector3.one;
        private Color _deathColor;

        private float _aiTimer;
        private float _attackCooldown;
        private float _contactCooldown;
        private float _flashTimer;
        private float _popTimer;
        private float _hopPhase;

        // Charger state
        private int _chargePhase; // 0 = stalk, 1 = telegraph, 2 = charge, 3 = recover
        private Vector3 _chargeDir;

        public bool IsDead { get; private set; }
        public EnemyArchetype Archetype => _archetype;
        public int CurrentHp => _currentHp;
        public int MaxHp => _maxHp;
        public event Action<EnemyBase> Died;

        public void Initialize(
            EnemyArchetype type, Transform hero, HeroStats heroStats,
            Material matSlime, Material matMage, Material matCharger, Material matBoss,
            Material matEyeDark, Material matEyeGlow, Material matGold, Material matTelegraph,
            Material matHpBg, Material matHpFill)
        {
            _archetype = type;
            _hero = hero;
            _heroStats = heroStats;
            _cc = GetComponent<CharacterController>();
            _mpb = new MaterialPropertyBlock();

            ConfigureStats(type);
            BuildVisualModel(type, matSlime, matMage, matCharger, matBoss, matEyeDark, matEyeGlow, matGold, matTelegraph);
            BuildMiniHealthBar(matHpBg, matHpFill);

            _renderers = _visualRoot.GetComponentsInChildren<Renderer>(true);
            _attackCooldown = UnityEngine.Random.Range(0.9f, 1.8f);
            _hopPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        }

        private void ConfigureStats(EnemyArchetype type)
        {
            switch (type)
            {
                case EnemyArchetype.ArcaneMage:
                    _maxHp = 52;
                    _moveSpeed = 3.1f;
                    _contactDamage = 1;
                    _deathColor = Palette.EnemyRanger;
                    _cc.radius = 0.48f;
                    _cc.height = 1.45f;
                    _cc.center = new Vector3(0f, 0.72f, 0f);
                    break;

                case EnemyArchetype.BeetleCharger:
                    _maxHp = 68;
                    _moveSpeed = 3.6f;
                    _contactDamage = 2;
                    _deathColor = Palette.EnemyCharger;
                    _cc.radius = 0.56f;
                    _cc.height = 1.05f;
                    _cc.center = new Vector3(0f, 0.52f, 0f);
                    break;

                case EnemyArchetype.KingSlime:
                    _maxHp = 190;
                    _moveSpeed = 2.8f;
                    _contactDamage = 2;
                    _deathColor = Palette.EnemyBoss;
                    _cc.radius = 0.92f;
                    _cc.height = 1.65f;
                    _cc.center = new Vector3(0f, 0.82f, 0f);
                    break;

                default: // SlimeHopper
                    _maxHp = 42;
                    _moveSpeed = 3.9f;
                    _contactDamage = 1;
                    _deathColor = Palette.EnemySlime;
                    _cc.radius = 0.48f;
                    _cc.height = 0.95f;
                    _cc.center = new Vector3(0f, 0.48f, 0f);
                    break;
            }

            _currentHp = _maxHp;
        }

        private void BuildVisualModel(
            EnemyArchetype type,
            Material matSlime, Material matMage, Material matCharger, Material matBoss,
            Material matEyeDark, Material matEyeGlow, Material matGold, Material matTelegraph)
        {
            var root = new GameObject("Visual");
            root.transform.SetParent(transform, false);
            _visualRoot = root.transform;

            switch (type)
            {
                case EnemyArchetype.ArcaneMage:
                    // Floating hooded violet crystal wizard
                    Part(PrimitiveType.Cylinder, "Robe", _visualRoot, new Vector3(0f, 0.62f, 0f), Vector3.zero, new Vector3(0.72f, 0.52f, 0.72f), matMage);
                    Part(PrimitiveType.Sphere, "Head", _visualRoot, new Vector3(0f, 1.12f, 0f), Vector3.zero, new Vector3(0.54f, 0.52f, 0.54f), matEyeDark);
                    Part(PrimitiveType.Cylinder, "HatBrim", _visualRoot, new Vector3(0f, 1.32f, 0f), Vector3.zero, new Vector3(0.88f, 0.06f, 0.88f), matMage);
                    Part(PrimitiveType.Cube, "HatCone", _visualRoot, new Vector3(0f, 1.56f, -0.04f), new Vector3(-12f, 45f, 0f), new Vector3(0.42f, 0.52f, 0.42f), matMage);
                    Part(PrimitiveType.Sphere, "EyeL", _visualRoot, new Vector3(-0.12f, 1.12f, 0.24f), Vector3.zero, new Vector3(0.11f, 0.11f, 0.08f), matEyeGlow);
                    Part(PrimitiveType.Sphere, "EyeR", _visualRoot, new Vector3( 0.12f, 1.12f, 0.24f), Vector3.zero, new Vector3(0.11f, 0.11f, 0.08f), matEyeGlow);
                    Part(PrimitiveType.Sphere, "OrbStaff", _visualRoot, new Vector3(0.48f, 0.96f, 0.24f), Vector3.zero, new Vector3(0.24f, 0.24f, 0.24f), matEyeGlow);
                    break;

                case EnemyArchetype.BeetleCharger:
                    // Chunky horned orange armored beetle + red ground telegraph laser
                    Part(PrimitiveType.Sphere, "Shell", _visualRoot, new Vector3(0f, 0.48f, -0.04f), Vector3.zero, new Vector3(1.02f, 0.72f, 1.24f), matCharger);
                    Part(PrimitiveType.Cube, "ArmorStripe", _visualRoot, new Vector3(0f, 0.78f, -0.05f), Vector3.zero, new Vector3(0.24f, 0.22f, 0.98f), matEyeDark);
                    Part(PrimitiveType.Cube, "HornL", _visualRoot, new Vector3(-0.22f, 0.46f, 0.66f), new Vector3(-18f, -15f, 0f), new Vector3(0.14f, 0.14f, 0.42f), matGold);
                    Part(PrimitiveType.Cube, "HornR", _visualRoot, new Vector3( 0.22f, 0.46f, 0.66f), new Vector3(-18f,  15f, 0f), new Vector3(0.14f, 0.14f, 0.42f), matGold);
                    Part(PrimitiveType.Sphere, "EyeL", _visualRoot, new Vector3(-0.24f, 0.56f, 0.52f), Vector3.zero, new Vector3(0.15f, 0.15f, 0.12f), matEyeGlow);
                    Part(PrimitiveType.Sphere, "EyeR", _visualRoot, new Vector3( 0.24f, 0.56f, 0.52f), Vector3.zero, new Vector3(0.15f, 0.15f, 0.12f), matEyeGlow);

                    _telegraphBeam = Part(PrimitiveType.Cube, "ChargeTelegraph", transform, new Vector3(0f, 0.05f, 4.4f), Vector3.zero, new Vector3(0.52f, 0.04f, 8.2f), matTelegraph);
                    _telegraphBeam.SetActive(false);
                    break;

                case EnemyArchetype.KingSlime:
                    // Giant crowned crimson mini-boss slime
                    Part(PrimitiveType.Sphere, "Body", _visualRoot, new Vector3(0f, 0.76f, 0f), Vector3.zero, new Vector3(1.78f, 1.48f, 1.78f), matBoss);
                    Part(PrimitiveType.Sphere, "EyeL", _visualRoot, new Vector3(-0.34f, 0.92f, 0.76f), Vector3.zero, new Vector3(0.24f, 0.26f, 0.16f), matEyeGlow);
                    Part(PrimitiveType.Sphere, "EyeR", _visualRoot, new Vector3( 0.34f, 0.92f, 0.76f), Vector3.zero, new Vector3(0.24f, 0.26f, 0.16f), matEyeGlow);
                    Part(PrimitiveType.Sphere, "PupilL", _visualRoot, new Vector3(-0.34f, 0.92f, 0.82f), Vector3.zero, new Vector3(0.12f, 0.14f, 0.10f), matEyeDark);
                    Part(PrimitiveType.Sphere, "PupilR", _visualRoot, new Vector3( 0.34f, 0.92f, 0.82f), Vector3.zero, new Vector3(0.12f, 0.14f, 0.10f), matEyeDark);
                    // Golden royal crown
                    Part(PrimitiveType.Cylinder, "CrownBand", _visualRoot, new Vector3(0f, 1.56f, 0f), Vector3.zero, new Vector3(0.76f, 0.14f, 0.76f), matGold);
                    Part(PrimitiveType.Cube, "CrownSpike1", _visualRoot, new Vector3(-0.24f, 1.74f, 0.20f), Vector3.zero, new Vector3(0.14f, 0.22f, 0.14f), matGold);
                    Part(PrimitiveType.Cube, "CrownSpike2", _visualRoot, new Vector3( 0.24f, 1.74f, 0.20f), Vector3.zero, new Vector3(0.14f, 0.22f, 0.14f), matGold);
                    Part(PrimitiveType.Cube, "CrownSpike3", _visualRoot, new Vector3( 0.00f, 1.78f, -0.24f), Vector3.zero, new Vector3(0.16f, 0.26f, 0.16f), matGold);
                    break;

                default: // SlimeHopper
                    Part(PrimitiveType.Sphere, "Body", _visualRoot, new Vector3(0f, 0.42f, 0f), Vector3.zero, new Vector3(0.96f, 0.82f, 0.96f), matSlime);
                    Part(PrimitiveType.Sphere, "EyeL", _visualRoot, new Vector3(-0.20f, 0.52f, 0.40f), Vector3.zero, new Vector3(0.16f, 0.18f, 0.12f), matEyeDark);
                    Part(PrimitiveType.Sphere, "EyeR", _visualRoot, new Vector3( 0.20f, 0.52f, 0.40f), Vector3.zero, new Vector3(0.16f, 0.18f, 0.12f), matEyeDark);
                    Part(PrimitiveType.Sphere, "GlintL", _visualRoot, new Vector3(-0.23f, 0.56f, 0.45f), Vector3.zero, new Vector3(0.05f, 0.05f, 0.05f), matEyeGlow);
                    Part(PrimitiveType.Sphere, "GlintR", _visualRoot, new Vector3( 0.17f, 0.56f, 0.45f), Vector3.zero, new Vector3(0.05f, 0.05f, 0.05f), matEyeGlow);
                    break;
            }
        }

        private void BuildMiniHealthBar(Material matBg, Material matFill)
        {
            float height = _archetype == EnemyArchetype.KingSlime ? 2.25f : 1.72f;
            float width = _archetype == EnemyArchetype.KingSlime ? 1.85f : 1.05f;

            var barRoot = new GameObject("MiniHpBar");
            barRoot.transform.SetParent(transform, false);
            barRoot.transform.localPosition = new Vector3(0f, height, 0f);
            _hpBarRoot = barRoot.transform;

            Part(PrimitiveType.Cube, "Bg", _hpBarRoot, Vector3.zero, Vector3.zero, new Vector3(width + 0.08f, 0.16f, 0.06f), matBg);
            var fillGo = Part(PrimitiveType.Cube, "Fill", _hpBarRoot, new Vector3(0f, 0f, -0.02f), Vector3.zero, new Vector3(width, 0.10f, 0.07f), matFill);
            _hpBarFill = fillGo.transform;

            // Keep KingSlime bar visible immediately; regular mobs show bar once damaged
            _hpBarRoot.gameObject.SetActive(_archetype == EnemyArchetype.KingSlime);
        }

        private void Update()
        {
            if (IsDead) return;
            if (GameLoop.Instance != null && GameLoop.Instance.State != RunState.Running) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_contactCooldown > 0f) _contactCooldown -= dt;

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f) SetEmission(Palette.EmissionZero);
            }

            if (_popTimer > 0f)
            {
                _popTimer = Mathf.Max(0f, _popTimer - dt);
                float k = _popTimer / 0.13f;
                float s = 1f + 0.22f * Mathf.Sin(k * Mathf.PI);
                _visualRoot.localScale = new Vector3(_baseVisualScale.x * s, _baseVisualScale.y * (2f - s), _baseVisualScale.z * s);
            }
            else
            {
                _visualRoot.localScale = _baseVisualScale;
            }

            // Billboard overhead health bar toward camera
            if (_hpBarRoot != null && _hpBarRoot.gameObject.activeSelf && Camera.main != null)
                _hpBarRoot.rotation = Camera.main.transform.rotation;

            // Decay knockback smoothly
            _knockbackVel = Vector3.Lerp(_knockbackVel, Vector3.zero, 1f - Mathf.Exp(-10f * dt));

            if (_hero == null) return;
            Vector3 toHero = _hero.position - transform.position;
            toHero.y = 0f;
            float distToHero = toHero.magnitude;
            Vector3 dirToHero = distToHero > 0.01f ? toHero / distToHero : Vector3.forward;

            Vector3 moveVel = Vector3.zero;
            switch (_archetype)
            {
                case EnemyArchetype.ArcaneMage:
                    moveVel = UpdateMageAI(dt, dirToHero, distToHero);
                    break;
                case EnemyArchetype.BeetleCharger:
                    moveVel = UpdateChargerAI(dt, dirToHero, distToHero);
                    break;
                case EnemyArchetype.KingSlime:
                    moveVel = UpdateKingSlimeAI(dt, dirToHero, distToHero);
                    break;
                default:
                    moveVel = UpdateSlimeAI(dt, dirToHero, distToHero);
                    break;
            }

            Vector3 totalMove = (moveVel + _knockbackVel) * dt;
            totalMove.y = -9.81f * dt;
            CollisionFlags flags = _cc.Move(totalMove);

            // Cancel charger rush cleanly if beetle slams into a wall or pillar
            if (_archetype == EnemyArchetype.BeetleCharger && _chargePhase == 2 && (flags & CollisionFlags.Sides) != 0)
            {
                _chargePhase = 3;
                _aiTimer = 0.75f;
                CombatFeedback.Instance?.Shake(0.15f);
                CombatPoolManager.Instance?.PlayHitSparks(transform.position + new Vector3(0f, 0.5f, 0f), Palette.EnemyCharger, 8);
            }

            // Contact damage check against hero
            float hitDist = _cc.radius + 0.52f;
            if (distToHero < hitDist && _contactCooldown <= 0f && _heroStats != null)
            {
                bool hurt = _heroStats.TakeDamage(_contactDamage);
                if (hurt)
                {
                    _contactCooldown = 0.9f;
                    CombatAudio.Instance?.PlayPlayerHurt(_heroStats.CurrentShield > 0);
                    CombatFeedback.Instance?.Shake(0.32f);
                    CombatFeedback.Instance?.HitStop(0.05f);
                }
            }
        }

        private Vector3 UpdateSlimeAI(float dt, Vector3 dirToHero, float dist)
        {
            FaceDirection(dirToHero, dt, 10f);
            _hopPhase += dt * 4.4f;
            float hop = Mathf.Max(0f, Mathf.Sin(_hopPhase));
            _visualRoot.localPosition = new Vector3(0f, hop * 0.42f, 0f);
            // Burst speed while airborne, brief pause on land
            float speedScale = hop > 0.15f ? 1.25f : 0.35f;
            return dirToHero * (_moveSpeed * speedScale);
        }

        private Vector3 UpdateKingSlimeAI(float dt, Vector3 dirToHero, float dist)
        {
            FaceDirection(dirToHero, dt, 7f);
            float prevSin = Mathf.Sin(_hopPhase);
            _hopPhase += dt * 2.5f;
            float curSin = Mathf.Sin(_hopPhase);
            float hop = Mathf.Max(0f, curSin);
            _visualRoot.localPosition = new Vector3(0f, hop * 0.68f, 0f);

            // On every heavy landing, release a Soul Knight 8-way radial bullet burst!
            if (prevSin > 0f && curSin <= 0f)
            {
                CombatFeedback.Instance?.Shake(0.18f);
                FireRadialBurst(8, 9.2f, 1);
            }

            return dirToHero * (_moveSpeed * (hop > 0.1f ? 1.2f : 0.25f));
        }

        private Vector3 UpdateMageAI(float dt, Vector3 dirToHero, float dist)
        {
            FaceDirection(dirToHero, dt, 11f);
            // Gentle levitation bob
            _visualRoot.localPosition = new Vector3(0f, 0.18f + Mathf.Sin(Time.time * 3.4f + _hopPhase) * 0.12f, 0f);

            Vector3 move = Vector3.zero;
            if (dist < 4.8f) move = -dirToHero * _moveSpeed;
            else if (dist > 8.2f) move = dirToHero * _moveSpeed;
            else move = Vector3.Cross(Vector3.up, dirToHero) * (_moveSpeed * 0.55f * Mathf.Sin(Time.time * 1.1f + _hopPhase));

            _attackCooldown -= dt;
            if (_attackCooldown <= 0.42f && _attackCooldown > 0f)
            {
                // Brief glow telegraph before firing
                SetEmission(Palette.EnemyRanger * 0.55f);
            }
            if (_attackCooldown <= 0f)
            {
                SetEmission(Palette.EmissionZero);
                FireFanSpread(dirToHero, 3, 28f, 10.5f, 1);
                _attackCooldown = UnityEngine.Random.Range(2.1f, 2.8f);
            }
            return move;
        }

        private Vector3 UpdateChargerAI(float dt, Vector3 dirToHero, float dist)
        {
            switch (_chargePhase)
            {
                case 0: // Stalk until within charge range
                    FaceDirection(dirToHero, dt, 10f);
                    _visualRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.08f, 0f);
                    _attackCooldown -= dt;
                    if (_attackCooldown <= 0f && dist < 11.5f)
                    {
                        _chargePhase = 1;
                        _aiTimer = 0.62f;
                        _chargeDir = dirToHero;
                        transform.rotation = Quaternion.LookRotation(_chargeDir, Vector3.up);
                        if (_telegraphBeam != null) _telegraphBeam.SetActive(true);
                        SetEmission(Palette.TelegraphRed * 0.5f);
                    }
                    return dirToHero * _moveSpeed;

                case 1: // Telegraph lock-on
                    _aiTimer -= dt;
                    if (_aiTimer <= 0f)
                    {
                        _chargePhase = 2;
                        _aiTimer = 0.58f;
                        if (_telegraphBeam != null) _telegraphBeam.SetActive(false);
                        SetEmission(Palette.EmissionZero);
                    }
                    return Vector3.zero;

                case 2: // High-speed rush!
                    _aiTimer -= dt;
                    if (_aiTimer <= 0f)
                    {
                        _chargePhase = 3;
                        _aiTimer = 0.72f;
                    }
                    return _chargeDir * 15.5f;

                default: // Brief recovery stagger
                    _aiTimer -= dt;
                    if (_aiTimer <= 0f)
                    {
                        _chargePhase = 0;
                        _attackCooldown = UnityEngine.Random.Range(1.6f, 2.3f);
                    }
                    return Vector3.zero;
            }
        }

        private void FireFanSpread(Vector3 forward, int count, float totalArcDeg, float speed, int dmg)
        {
            Vector3 origin = transform.position + new Vector3(0f, 0.85f, 0f) + forward * 0.55f;
            for (int i = 0; i < count; i++)
            {
                float t = count > 1 ? (float)i / (count - 1) - 0.5f : 0f;
                Vector3 dir = Quaternion.Euler(0f, t * totalArcDeg, 0f) * forward;
                CombatPoolManager.Instance?.SpawnProjectile(origin, dir, speed, dmg, false, 0f, false, 0.30f, Palette.EnemyBullet, 3.2f);
            }
        }

        private void FireRadialBurst(int count, float speed, int dmg)
        {
            Vector3 origin = transform.position + new Vector3(0f, 0.75f, 0f);
            float baseYaw = UnityEngine.Random.Range(0f, 360f);
            for (int i = 0; i < count; i++)
            {
                float yaw = baseYaw + (360f / count) * i;
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                CombatPoolManager.Instance?.SpawnProjectile(origin + dir * 0.6f, dir, speed, dmg, false, 0f, false, 0.32f, Palette.EnemyBullet, 3.2f);
            }
        }

        public void TakeDamage(int damage, bool isCrit, Vector3 knockbackImpulse, Vector3 hitPoint)
        {
            if (IsDead) return;

            _currentHp = Mathf.Max(0, _currentHp - damage);
            _knockbackVel += knockbackImpulse * (_archetype == EnemyArchetype.KingSlime ? 0.35f : 1.0f);
            _flashTimer = 0.08f;
            _popTimer = 0.13f;
            SetEmission(Palette.HitFlashBright * 1.1f);

            UpdateHealthBarVisual();

            string numText = isCrit ? $"{damage}!" : damage.ToString();
            Color numCol = isCrit ? Palette.CritGold : Palette.UiTextLight;
            CombatPoolManager.Instance?.ShowFloatingText(
                transform.position + new Vector3(0f, 1.55f, 0f), numText, numCol, isCrit ? 6.2f : 4.8f, 0.60f);
            CombatAudio.Instance?.PlayHit(isCrit);

            if (isCrit)
                CombatFeedback.Instance?.Shake(0.11f);

            if (_currentHp <= 0)
                Die();
        }

        private void UpdateHealthBarVisual()
        {
            if (_hpBarRoot == null || _hpBarFill == null) return;
            _hpBarRoot.gameObject.SetActive(true);
            float ratio = Mathf.Clamp01((float)_currentHp / Mathf.Max(1, _maxHp));
            float fullWidth = _archetype == EnemyArchetype.KingSlime ? 1.85f : 1.05f;
            Vector3 s = _hpBarFill.localScale;
            s.x = Mathf.Max(0.001f, fullWidth * ratio);
            _hpBarFill.localScale = s;
            _hpBarFill.localPosition = new Vector3(-(fullWidth - s.x) * 0.5f, 0f, -0.02f);
        }

        private void Die()
        {
            if (IsDead) return;
            IsDead = true;
            if (_telegraphBeam != null) _telegraphBeam.SetActive(false);

            CombatPoolManager.Instance?.PlayHitSparks(transform.position + new Vector3(0f, 0.65f, 0f), _deathColor, _archetype == EnemyArchetype.KingSlime ? 26 : 14);
            CombatAudio.Instance?.PlayEnemyDeath();
            CombatFeedback.Instance?.Shake(_archetype == EnemyArchetype.KingSlime ? 0.35f : 0.14f);
            if (_archetype == EnemyArchetype.KingSlime)
                CombatFeedback.Instance?.HitStop(0.065f);

            // Drop Soul Knight energy orbs, coins, and occasional heal heart!
            SpawnDrops();

            GameLoop.Instance?.AddKill();
            Died?.Invoke(this);
            Destroy(gameObject);
        }

        private void SpawnDrops()
        {
            if (CombatPoolManager.Instance == null) return;

            int energyDrops = _archetype == EnemyArchetype.KingSlime ? 4 : 2;
            for (int i = 0; i < energyDrops; i++)
                CombatPoolManager.Instance.SpawnPickup(transform.position, PickupKind.EnergyOrb, 12, _hero, _heroStats);

            int coinDrops = _archetype == EnemyArchetype.KingSlime ? 5 : UnityEngine.Random.Range(1, 3);
            for (int i = 0; i < coinDrops; i++)
                CombatPoolManager.Instance.SpawnPickup(transform.position, PickupKind.GoldCoin, UnityEngine.Random.Range(1, 3), _hero, _heroStats);

            // Helpful heal heart drop chance (higher when player is hurt!)
            float healChance = (_heroStats != null && _heroStats.CurrentHp < _heroStats.MaxHp) ? 0.32f : 0.12f;
            if (_archetype == EnemyArchetype.KingSlime || UnityEngine.Random.value < healChance)
                CombatPoolManager.Instance.SpawnPickup(transform.position, PickupKind.HealHeart, 1, _hero, _heroStats);
        }

        private void FaceDirection(Vector3 dir, float dt, float speed)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            Quaternion target = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-speed * dt));
        }

        private void SetEmission(Color col)
        {
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                _renderers[i].GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionId, col);
                _renderers[i].SetPropertyBlock(_mpb);
            }
        }

        private static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            return go;
        }
    }
}
