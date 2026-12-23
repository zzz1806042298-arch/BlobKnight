using System;
using TMPro;
using UnityEngine;

namespace BlobKnight
{
    public enum EnemyArchetype
    {
        SlimeHopper,
        ArcaneMage,
        BeetleCharger,
        BombSlime,
        LaserEye,
        HealerShaman,
        KingSlime,
        MagmaTitan,
        AstralArchmage,
        CryoMechaLord
    }

    public enum EliteAffix
    {
        None = 0,
        Swift = 1,
        Armored = 2,
        Splitter = 3,
        DeathNova = 4
    }

    /// <summary>
    /// Modular cel-shaded 3D dungeon enemy supporting 6 regular/special archetypes
    /// (SlimeHopper, ArcaneMage, BeetleCharger, BombSlime, LaserEye, HealerShaman),
    /// 4 Elite Affixes (Swift, Armored, Splitter, DeathNova), and 3 Phase-2 Enraged Bosses
    /// (KingSlime, MagmaTitan, AstralArchmage).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class EnemyBase : MonoBehaviour
    {
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private EnemyArchetype _archetype;
        private EliteAffix _affix;
        private Transform _hero;
        private HeroStats _heroStats;
        private CharacterController _cc;
        private Transform _visualRoot;
        private Transform _orbitGroup;
        private Transform _eliteRing;
        private Transform _eliteBadgeTransform;
        private Transform _hpBarRoot;
        private Transform _hpBarFill;
        private GameObject _telegraphBeam;
        private GameObject _laserBeamObj;
        private GameObject _laserBeamObj2;
        private MeshRenderer _laserRenderer;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;

        private Material _matTelegraph;
        private Material _matGold;

        private int _maxHp;
        private int _currentHp;
        private float _moveSpeed;
        private int _contactDamage;
        private float _bulletSpeedMult = 1f;
        private float _cooldownScale = 1f;
        private int _bonusBossDmg;
        private Vector3 _roomCenter;
        private Vector3 _knockbackVel;
        private Vector3 _baseVisualScale = Vector3.one;
        private Color _deathColor;

        private float _aiTimer;
        private float _attackCooldown;
        private float _secondaryCooldown;
        private float _tertiaryCooldown;
        private float _contactCooldown;
        private float _flashTimer;
        private float _freezeTimer;
        private float _popTimer;
        private float _hopPhase;
        private float _spiralYaw;
        private float _crossLaserTimer;
        private float _crossLaserYaw;
        private int _crossLaserPhase; // 0=idle, 1=telegraph, 2=firing

        // Charger / MagmaTitan charge state
        private int _chargePhase; // 0 = stalk, 1 = telegraph, 2 = charge, 3 = recover
        private int _pendingChainCharges;
        private Vector3 _chargeDir;

        // LaserEye state
        private int _laserPhase; // 0 = strafe, 1 = aiming, 2 = locked, 3 = firing
        private Vector3 _laserAimDir = Vector3.forward;
        private float _laserBeamLen = 14f;
        private bool _laserDealtDamage;

        // BombSlime state
        private bool _bombTriggered;

        public bool IsDead { get; private set; }
        public bool IsFrozen => _freezeTimer > 0f;
        public EnemyArchetype Archetype => _archetype;
        public EliteAffix Affix => _affix;
        public bool IsElite => _affix != EliteAffix.None;
        public bool IsEnraged { get; private set; }
        public bool IsBoss => _archetype == EnemyArchetype.KingSlime
            || _archetype == EnemyArchetype.MagmaTitan
            || _archetype == EnemyArchetype.AstralArchmage
            || _archetype == EnemyArchetype.CryoMechaLord;

        public string BossDisplayTitle
        {
            get
            {
                string prefix = IsEnraged ? "[狂暴] " : "";
                switch (_archetype)
                {
                    case EnemyArchetype.KingSlime: return prefix + "皇冠史莱姆大王 · 幽蓝古堡霸主";
                    case EnemyArchetype.MagmaTitan: return prefix + "熔岩巨蟹王 · 炙炎地心领主";
                    case EnemyArchetype.AstralArchmage: return prefix + "星穹大法师 · 紫晶圣殿主宰";
                    case EnemyArchetype.CryoMechaLord: return prefix + "冰霜机甲领主 · 极寒齿轮主宰";
                    default: return prefix + _archetype.ToString();
                }
            }
        }

        public int CurrentHp => _currentHp;
        public int MaxHp => _maxHp;
        public event Action<EnemyBase> Died;
        public event Action<EnemyArchetype, Vector3, bool> SummonRequested;

        public void Initialize(
            EnemyArchetype type, Transform hero, HeroStats heroStats,
            Material matSlime, Material matMage, Material matCharger, Material matBoss,
            Material matEyeDark, Material matEyeGlow, Material matGold, Material matTelegraph,
            Material matHpBg, Material matHpFill, float hpMultiplier = 1f,
            EliteAffix affix = EliteAffix.None, bool isMini = false, Vector3 roomCenter = default,
            Material matBombBody = null, Material matLaserBody = null,
            Material matHealerRobe = null, Material matHealerGlow = null,
            Material matEliteRing = null, TMP_FontAsset labelFont = null)
        {
            _archetype = type;
            _affix = IsBoss ? EliteAffix.None : affix;
            _hero = hero;
            _heroStats = heroStats;
            _roomCenter = roomCenter;
            _matTelegraph = matTelegraph;
            _matGold = matGold;
            _cc = GetComponent<CharacterController>();
            _mpb = new MaterialPropertyBlock();

            DifficultyConfig diff = GameLoop.Instance != null
                ? GameLoop.Instance.ActiveDifficulty
                : GameLoop.GetDifficultyConfig(DifficultyMode.Hard);

            _bulletSpeedMult = diff.BulletSpeedMult;
            _cooldownScale = diff.AttackCooldownMult;
            _bonusBossDmg = diff.BonusBossBulletDamage;

            ConfigureStats(type, hpMultiplier * diff.EnemyHpMult, isMini);
            BuildVisualModel(
                type, matSlime, matMage, matCharger, matBoss, matEyeDark, matEyeGlow, matGold, matTelegraph,
                matBombBody != null ? matBombBody : matEyeDark,
                matLaserBody != null ? matLaserBody : matMage,
                matHealerRobe != null ? matHealerRobe : matSlime,
                matHealerGlow != null ? matHealerGlow : matEyeGlow);
            BuildMiniHealthBar(matHpBg, matHpFill);

            if (IsElite)
                BuildEliteDecor(matEliteRing != null ? matEliteRing : matGold, labelFont);

            _renderers = _visualRoot.GetComponentsInChildren<Renderer>(true);
            _attackCooldown = UnityEngine.Random.Range(0.75f, 1.45f) * _cooldownScale;
            _secondaryCooldown = 2.4f * _cooldownScale;
            _tertiaryCooldown = 3.8f * _cooldownScale;
            _hopPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        }

        private void ConfigureStats(EnemyArchetype type, float hpMultiplier, bool isMini)
        {
            float scale = Mathf.Max(0.5f, hpMultiplier);
            switch (type)
            {
                case EnemyArchetype.ArcaneMage:
                    _maxHp = Mathf.RoundToInt(54 * scale);
                    _moveSpeed = 3.1f;
                    _contactDamage = 1;
                    _deathColor = Palette.EnemyRanger;
                    _cc.radius = 0.48f;
                    _cc.height = 1.45f;
                    _cc.center = new Vector3(0f, 0.72f, 0f);
                    break;

                case EnemyArchetype.BeetleCharger:
                    _maxHp = Mathf.RoundToInt(70 * scale);
                    _moveSpeed = 3.7f;
                    _contactDamage = 2;
                    _deathColor = Palette.EnemyCharger;
                    _cc.radius = 0.56f;
                    _cc.height = 1.05f;
                    _cc.center = new Vector3(0f, 0.52f, 0f);
                    break;

                case EnemyArchetype.BombSlime:
                    _maxHp = Mathf.RoundToInt(38 * scale);
                    _moveSpeed = 5.0f;
                    _contactDamage = 1;
                    _deathColor = Palette.BombSlimeStripe;
                    _cc.radius = 0.48f;
                    _cc.height = 0.96f;
                    _cc.center = new Vector3(0f, 0.48f, 0f);
                    break;

                case EnemyArchetype.LaserEye:
                    _maxHp = Mathf.RoundToInt(58 * scale);
                    _moveSpeed = 2.7f;
                    _contactDamage = 1;
                    _deathColor = Palette.LaserBeamHot;
                    _cc.radius = 0.48f;
                    _cc.height = 1.4f;
                    _cc.center = new Vector3(0f, 0.7f, 0f);
                    break;

                case EnemyArchetype.HealerShaman:
                    _maxHp = Mathf.RoundToInt(62 * scale);
                    _moveSpeed = 3.0f;
                    _contactDamage = 1;
                    _deathColor = Palette.HealerGlow;
                    _cc.radius = 0.50f;
                    _cc.height = 1.55f;
                    _cc.center = new Vector3(0f, 0.78f, 0f);
                    break;

                case EnemyArchetype.KingSlime:
                    _maxHp = Mathf.RoundToInt(225 * scale);
                    _moveSpeed = 2.95f;
                    _contactDamage = 2;
                    _deathColor = Palette.EnemyBoss;
                    _cc.radius = 0.92f;
                    _cc.height = 1.65f;
                    _cc.center = new Vector3(0f, 0.82f, 0f);
                    break;

                case EnemyArchetype.MagmaTitan:
                    _maxHp = Mathf.RoundToInt(295 * scale);
                    _moveSpeed = 3.25f;
                    _contactDamage = 2;
                    _deathColor = Palette.MagmaGlow;
                    _cc.radius = 1.02f;
                    _cc.height = 1.75f;
                    _cc.center = new Vector3(0f, 0.88f, 0f);
                    break;

                case EnemyArchetype.AstralArchmage:
                    _maxHp = Mathf.RoundToInt(345 * scale);
                    _moveSpeed = 3.35f;
                    _contactDamage = 2;
                    _deathColor = Palette.AstralGlow;
                    _cc.radius = 0.88f;
                    _cc.height = 2.0f;
                    _cc.center = new Vector3(0f, 1.0f, 0f);
                    break;

                case EnemyArchetype.CryoMechaLord:
                    _maxHp = Mathf.RoundToInt(420 * scale);
                    _moveSpeed = 2.85f;
                    _contactDamage = 2;
                    _deathColor = Palette.FrostGlow;
                    _cc.radius = 1.08f;
                    _cc.height = 2.15f;
                    _cc.center = new Vector3(0f, 1.08f, 0f);
                    break;

                default: // SlimeHopper
                    _maxHp = Mathf.RoundToInt(44 * scale);
                    _moveSpeed = 4.0f;
                    _contactDamage = 1;
                    _deathColor = Palette.EnemySlime;
                    _cc.radius = 0.48f;
                    _cc.height = 0.95f;
                    _cc.center = new Vector3(0f, 0.48f, 0f);
                    break;
            }

            if (isMini)
            {
                _baseVisualScale = Vector3.one * 0.62f;
                _maxHp = Mathf.Max(16, Mathf.RoundToInt(_maxHp * 0.45f));
                _moveSpeed *= 1.28f;
                _cc.radius *= 0.72f;
            }
            else if (IsElite)
            {
                _baseVisualScale = Vector3.one * 1.24f;
                _cc.radius *= 1.18f;
                switch (_affix)
                {
                    case EliteAffix.Swift:
                        _moveSpeed *= 1.45f;
                        _cooldownScale *= 0.68f;
                        break;
                    case EliteAffix.Armored:
                        _maxHp = Mathf.RoundToInt(_maxHp * 1.80f);
                        break;
                    case EliteAffix.Splitter:
                        _maxHp = Mathf.RoundToInt(_maxHp * 1.35f);
                        break;
                    case EliteAffix.DeathNova:
                        _maxHp = Mathf.RoundToInt(_maxHp * 1.40f);
                        break;
                }
            }

            _currentHp = _maxHp;
        }

        private void BuildVisualModel(
            EnemyArchetype type,
            Material matSlime, Material matMage, Material matCharger, Material matBoss,
            Material matEyeDark, Material matEyeGlow, Material matGold, Material matTelegraph,
            Material matBombBody, Material matLaserBody, Material matHealerRobe, Material matHealerGlow)
        {
            var root = new GameObject("Visual");
            root.transform.SetParent(transform, false);
            _visualRoot = root.transform;
            _visualRoot.localScale = _baseVisualScale;

            switch (type)
            {
                case EnemyArchetype.ArcaneMage:
                    Part(PrimitiveType.Cylinder, "Robe", _visualRoot, new Vector3(0f, 0.62f, 0f), Vector3.zero, new Vector3(0.72f, 0.52f, 0.72f), matMage);
                    Part(PrimitiveType.Sphere, "Head", _visualRoot, new Vector3(0f, 1.12f, 0f), Vector3.zero, new Vector3(0.54f, 0.52f, 0.54f), matEyeDark);
                    Part(PrimitiveType.Cylinder, "HatBrim", _visualRoot, new Vector3(0f, 1.32f, 0f), Vector3.zero, new Vector3(0.88f, 0.06f, 0.88f), matMage);
                    Part(PrimitiveType.Cube, "HatCone", _visualRoot, new Vector3(0f, 1.56f, -0.04f), new Vector3(-12f, 45f, 0f), new Vector3(0.42f, 0.52f, 0.42f), matMage);
                    Part(PrimitiveType.Sphere, "EyeL", _visualRoot, new Vector3(-0.12f, 1.12f, 0.24f), Vector3.zero, new Vector3(0.11f, 0.11f, 0.08f), matEyeGlow);
                    Part(PrimitiveType.Sphere, "EyeR", _visualRoot, new Vector3( 0.12f, 1.12f, 0.24f), Vector3.zero, new Vector3(0.11f, 0.11f, 0.08f), matEyeGlow);
                    Part(PrimitiveType.Sphere, "OrbStaff", _visualRoot, new Vector3(0.48f, 0.96f, 0.24f), Vector3.zero, new Vector3(0.24f, 0.24f, 0.24f), matEyeGlow);
                    break;

                case EnemyArchetype.BeetleCharger:
                    Part(PrimitiveType.Sphere, "Shell", _visualRoot, new Vector3(0f, 0.48f, -0.04f), Vector3.zero, new Vector3(1.02f, 0.72f, 1.24f), matCharger);
                    Part(PrimitiveType.Cube, "ArmorStripe", _visualRoot, new Vector3(0f, 0.78f, -0.05f), Vector3.zero, new Vector3(0.24f, 0.22f, 0.98f), matEyeDark);
                    Part(PrimitiveType.Cube, "HornL", _visualRoot, new Vector3(-0.22f, 0.46f, 0.66f), new Vector3(-18f, -15f, 0f), new Vector3(0.14f, 0.14f, 0.42f), matGold);
                    Part(PrimitiveType.Cube, "HornR", _visualRoot, new Vector3( 0.22f, 0.46f, 0.66f), new Vector3(-18f,  15f, 0f), new Vector3(0.14f, 0.14f, 0.42f), matGold);
                    Part(PrimitiveType.Sphere, "EyeL", _visualRoot, new Vector3(-0.24f, 0.56f, 0.52f), Vector3.zero, new Vector3(0.15f, 0.15f, 0.12f), matEyeGlow);
                    Part(PrimitiveType.Sphere, "EyeR", _visualRoot, new Vector3( 0.24f, 0.56f, 0.52f), Vector3.zero, new Vector3(0.15f, 0.15f, 0.12f), matEyeGlow);
                    _telegraphBeam = Part(PrimitiveType.Cube, "ChargeTelegraph", transform, new Vector3(0f, 0.05f, 4.4f), Vector3.zero, new Vector3(0.52f, 0.04f, 8.2f), matTelegraph);
                    _telegraphBeam.SetActive(false);
                    break;

                case EnemyArchetype.BombSlime:
                    // Obsidian bomb-slime with crimson danger stripe and sparking top fuse!
                    Part(PrimitiveType.Sphere, "Body", _visualRoot, new Vector3(0f, 0.48f, 0f), Vector3.zero, new Vector3(1.06f, 0.92f, 1.06f), matBombBody);
                    Part(PrimitiveType.Cylinder, "DangerBelt", _visualRoot, new Vector3(0f, 0.48f, 0f), Vector3.zero, new Vector3(1.08f, 0.09f, 1.08f), matTelegraph);
                    Part(PrimitiveType.Cylinder, "FuseCap", _visualRoot, new Vector3(0f, 0.95f, 0f), Vector3.zero, new Vector3(0.30f, 0.10f, 0.30f), matEyeDark);
                    Part(PrimitiveType.Sphere, "FuseSpark", _visualRoot, new Vector3(0f, 1.14f, 0f), Vector3.zero, new Vector3(0.24f, 0.24f, 0.24f), matGold);
                    Part(PrimitiveType.Sphere, "EyeL", _visualRoot, new Vector3(-0.22f, 0.58f, 0.44f), Vector3.zero, new Vector3(0.18f, 0.14f, 0.12f), matTelegraph);
                    Part(PrimitiveType.Sphere, "EyeR", _visualRoot, new Vector3( 0.22f, 0.58f, 0.44f), Vector3.zero, new Vector3(0.18f, 0.14f, 0.12f), matTelegraph);
                    break;

                case EnemyArchetype.LaserEye:
                    // Levitating cyber-arcane crimson eyeball with twin golden stabilizer wings
                    Part(PrimitiveType.Sphere, "EyeShell", _visualRoot, new Vector3(0f, 0.98f, 0f), Vector3.zero, new Vector3(0.86f, 0.86f, 0.86f), matLaserBody);
                    Part(PrimitiveType.Sphere, "Iris", _visualRoot, new Vector3(0f, 0.98f, 0.36f), Vector3.zero, new Vector3(0.46f, 0.46f, 0.20f), matTelegraph);
                    Part(PrimitiveType.Sphere, "SlitPupil", _visualRoot, new Vector3(0f, 0.98f, 0.44f), Vector3.zero, new Vector3(0.14f, 0.30f, 0.10f), matEyeDark);
                    Part(PrimitiveType.Cube, "WingL", _visualRoot, new Vector3(-0.62f, 1.04f, -0.05f), new Vector3(0f, 0f, 22f), new Vector3(0.44f, 0.16f, 0.18f), matGold);
                    Part(PrimitiveType.Cube, "WingR", _visualRoot, new Vector3( 0.62f, 1.04f, -0.05f), new Vector3(0f, 0f, -22f), new Vector3(0.44f, 0.16f, 0.18f), matGold);
                    _laserBeamObj = Part(PrimitiveType.Cube, "LaserBeam", transform, new Vector3(0f, 0.95f, 6f), Vector3.zero, new Vector3(0.08f, 0.08f, 12f), matTelegraph);
                    _laserRenderer = _laserBeamObj.GetComponent<MeshRenderer>();
                    _laserBeamObj.SetActive(false);
                    break;

                case EnemyArchetype.HealerShaman:
                    // Emerald-robed goblin/shaman healer with floating green totem crystal
                    Part(PrimitiveType.Cylinder, "Robe", _visualRoot, new Vector3(0f, 0.66f, 0f), Vector3.zero, new Vector3(0.76f, 0.56f, 0.76f), matHealerRobe);
                    Part(PrimitiveType.Sphere, "HoodHead", _visualRoot, new Vector3(0f, 1.18f, 0f), Vector3.zero, new Vector3(0.56f, 0.52f, 0.56f), matEyeDark);
                    Part(PrimitiveType.Cylinder, "HoodRim", _visualRoot, new Vector3(0f, 1.38f, 0f), Vector3.zero, new Vector3(0.84f, 0.10f, 0.84f), matHealerRobe);
                    Part(PrimitiveType.Sphere, "EyeL", _visualRoot, new Vector3(-0.12f, 1.18f, 0.24f), Vector3.zero, new Vector3(0.11f, 0.11f, 0.08f), matHealerGlow);
                    Part(PrimitiveType.Sphere, "EyeR", _visualRoot, new Vector3( 0.12f, 1.18f, 0.24f), Vector3.zero, new Vector3(0.11f, 0.11f, 0.08f), matHealerGlow);
                    Part(PrimitiveType.Cylinder, "Staff", _visualRoot, new Vector3(0.50f, 0.82f, 0.22f), Vector3.zero, new Vector3(0.09f, 0.72f, 0.09f), matGold);
                    Part(PrimitiveType.Cube, "TotemGem", _visualRoot, new Vector3(0.50f, 1.62f, 0.22f), new Vector3(45f, 45f, 0f), new Vector3(0.26f, 0.26f, 0.26f), matHealerGlow);
                    break;

                case EnemyArchetype.KingSlime:
                    Part(PrimitiveType.Sphere, "Body", _visualRoot, new Vector3(0f, 0.76f, 0f), Vector3.zero, new Vector3(1.78f, 1.48f, 1.78f), matBoss);
                    Part(PrimitiveType.Sphere, "EyeL", _visualRoot, new Vector3(-0.34f, 0.92f, 0.76f), Vector3.zero, new Vector3(0.24f, 0.26f, 0.16f), matEyeGlow);
                    Part(PrimitiveType.Sphere, "EyeR", _visualRoot, new Vector3( 0.34f, 0.92f, 0.76f), Vector3.zero, new Vector3(0.24f, 0.26f, 0.16f), matEyeGlow);
                    Part(PrimitiveType.Sphere, "PupilL", _visualRoot, new Vector3(-0.34f, 0.92f, 0.82f), Vector3.zero, new Vector3(0.12f, 0.14f, 0.10f), matEyeDark);
                    Part(PrimitiveType.Sphere, "PupilR", _visualRoot, new Vector3( 0.34f, 0.92f, 0.82f), Vector3.zero, new Vector3(0.12f, 0.14f, 0.10f), matEyeDark);
                    Part(PrimitiveType.Cylinder, "CrownBand", _visualRoot, new Vector3(0f, 1.56f, 0f), Vector3.zero, new Vector3(0.76f, 0.14f, 0.76f), matGold);
                    Part(PrimitiveType.Cube, "CrownSpike1", _visualRoot, new Vector3(-0.24f, 1.74f, 0.20f), Vector3.zero, new Vector3(0.14f, 0.22f, 0.14f), matGold);
                    Part(PrimitiveType.Cube, "CrownSpike2", _visualRoot, new Vector3( 0.24f, 1.74f, 0.20f), Vector3.zero, new Vector3(0.14f, 0.22f, 0.14f), matGold);
                    Part(PrimitiveType.Cube, "CrownSpike3", _visualRoot, new Vector3( 0.00f, 1.78f, -0.24f), Vector3.zero, new Vector3(0.16f, 0.26f, 0.16f), matGold);
                    Part(PrimitiveType.Sphere, "CrownGem", _visualRoot, new Vector3(0f, 1.62f, 0.36f), Vector3.zero, new Vector3(0.20f, 0.22f, 0.18f), matEyeGlow);
                    break;

                case EnemyArchetype.MagmaTitan:
                    Part(PrimitiveType.Sphere, "Carapace", _visualRoot, new Vector3(0f, 0.82f, -0.05f), Vector3.zero, new Vector3(2.15f, 1.38f, 1.85f), matBoss);
                    Part(PrimitiveType.Cube, "ArmorPlateTop", _visualRoot, new Vector3(0f, 1.48f, -0.10f), new Vector3(8f, 0f, 0f), new Vector3(1.35f, 0.34f, 1.15f), matEyeDark);
                    Part(PrimitiveType.Cube, "ShoulderSpikeL", _visualRoot, new Vector3(-0.78f, 1.56f, -0.18f), new Vector3(-16f, 0f, 26f), new Vector3(0.26f, 0.56f, 0.26f), matGold);
                    Part(PrimitiveType.Cube, "ShoulderSpikeR", _visualRoot, new Vector3( 0.78f, 1.56f, -0.18f), new Vector3(-16f, 0f, -26f), new Vector3(0.26f, 0.56f, 0.26f), matGold);
                    Part(PrimitiveType.Sphere, "MagmaCore", _visualRoot, new Vector3(0f, 1.66f, -0.08f), Vector3.zero, new Vector3(0.58f, 0.42f, 0.58f), matGold);
                    Part(PrimitiveType.Cube, "ArmL", _visualRoot, new Vector3(-1.26f, 0.68f, 0.48f), new Vector3(0f, -24f, 0f), new Vector3(0.46f, 0.46f, 1.15f), matBoss);
                    Part(PrimitiveType.Cube, "ArmR", _visualRoot, new Vector3( 1.26f, 0.68f, 0.48f), new Vector3(0f,  24f, 0f), new Vector3(0.46f, 0.46f, 1.15f), matBoss);
                    Part(PrimitiveType.Sphere, "ClawL", _visualRoot, new Vector3(-1.12f, 0.66f, 1.18f), Vector3.zero, new Vector3(0.76f, 0.58f, 0.84f), matCharger);
                    Part(PrimitiveType.Sphere, "ClawR", _visualRoot, new Vector3( 1.12f, 0.66f, 1.18f), Vector3.zero, new Vector3(0.76f, 0.58f, 0.84f), matCharger);
                    Part(PrimitiveType.Sphere, "EyeL", _visualRoot, new Vector3(-0.38f, 0.96f, 0.82f), Vector3.zero, new Vector3(0.24f, 0.22f, 0.16f), matEyeGlow);
                    Part(PrimitiveType.Sphere, "EyeR", _visualRoot, new Vector3( 0.38f, 0.96f, 0.82f), Vector3.zero, new Vector3(0.24f, 0.22f, 0.16f), matEyeGlow);
                    _telegraphBeam = Part(PrimitiveType.Cube, "BossChargeTelegraph", transform, new Vector3(0f, 0.05f, 5.2f), Vector3.zero, new Vector3(1.15f, 0.05f, 9.8f), matTelegraph);
                    _telegraphBeam.SetActive(false);
                    break;

                case EnemyArchetype.AstralArchmage:
                    Part(PrimitiveType.Cylinder, "GrandRobe", _visualRoot, new Vector3(0f, 0.92f, 0f), Vector3.zero, new Vector3(1.22f, 0.86f, 1.22f), matBoss);
                    Part(PrimitiveType.Sphere, "HoodedHead", _visualRoot, new Vector3(0f, 1.72f, 0f), Vector3.zero, new Vector3(0.84f, 0.82f, 0.84f), matEyeDark);
                    Part(PrimitiveType.Cylinder, "ArchBrim", _visualRoot, new Vector3(0f, 2.02f, 0f), Vector3.zero, new Vector3(1.65f, 0.10f, 1.65f), matBoss);
                    Part(PrimitiveType.Cube, "ArchCrown", _visualRoot, new Vector3(0f, 2.48f, -0.06f), new Vector3(-14f, 45f, 0f), new Vector3(0.72f, 0.92f, 0.72f), matBoss);
                    Part(PrimitiveType.Sphere, "CrownGem", _visualRoot, new Vector3(0f, 2.24f, 0.36f), Vector3.zero, new Vector3(0.26f, 0.26f, 0.22f), matGold);
                    Part(PrimitiveType.Sphere, "EyeL", _visualRoot, new Vector3(-0.20f, 1.74f, 0.38f), Vector3.zero, new Vector3(0.18f, 0.16f, 0.12f), matEyeGlow);
                    Part(PrimitiveType.Sphere, "EyeR", _visualRoot, new Vector3( 0.20f, 1.74f, 0.38f), Vector3.zero, new Vector3(0.18f, 0.16f, 0.12f), matEyeGlow);
                    var orbit = new GameObject("OrbitCrystals");
                    orbit.transform.SetParent(_visualRoot, false);
                    orbit.transform.localPosition = new Vector3(0f, 1.22f, 0f);
                    _orbitGroup = orbit.transform;
                    Part(PrimitiveType.Cube, "StarCrystalA", _orbitGroup, new Vector3(1.38f, 0f, 0f), new Vector3(45f, 45f, 0f), new Vector3(0.38f, 0.38f, 0.38f), matGold);
                    Part(PrimitiveType.Cube, "StarCrystalB", _orbitGroup, new Vector3(-1.38f, 0f, 0f), new Vector3(45f, 45f, 0f), new Vector3(0.38f, 0.38f, 0.38f), matEyeGlow);
                    Part(PrimitiveType.Cube, "StarCrystalC", _orbitGroup, new Vector3(0f, 0f, 1.38f), new Vector3(45f, 45f, 0f), new Vector3(0.34f, 0.34f, 0.34f), matGold);
                    Part(PrimitiveType.Cube, "HaloRingA", _orbitGroup, new Vector3(0f, -0.98f, 0f), Vector3.zero, new Vector3(1.65f, 0.05f, 0.14f), matGold);
                    Part(PrimitiveType.Cube, "HaloRingB", _orbitGroup, new Vector3(0f, -0.98f, 0f), new Vector3(0f, 90f, 0f), new Vector3(1.65f, 0.05f, 0.14f), matEyeGlow);
                    break;

                case EnemyArchetype.CryoMechaLord:
                    // Armored frost-clockwork mech boss with twin cryo cannons, cyan visor & spinning brass back-gear!
                    Part(PrimitiveType.Cube, "Torso", _visualRoot, new Vector3(0f, 1.18f, 0f), Vector3.zero, new Vector3(1.68f, 1.24f, 1.18f), matBoss);
                    Part(PrimitiveType.Cube, "ChestCore", _visualRoot, new Vector3(0f, 1.22f, 0.56f), new Vector3(0f, 0f, 45f), new Vector3(0.42f, 0.42f, 0.18f), matGold);
                    Part(PrimitiveType.Sphere, "ReactorGlow", _visualRoot, new Vector3(0f, 1.22f, 0.65f), Vector3.zero, new Vector3(0.26f, 0.26f, 0.16f), matEyeGlow);
                    Part(PrimitiveType.Cube, "HeadBox", _visualRoot, new Vector3(0f, 1.98f, 0.06f), Vector3.zero, new Vector3(0.86f, 0.56f, 0.78f), matBoss);
                    Part(PrimitiveType.Cube, "Visor", _visualRoot, new Vector3(0f, 2.00f, 0.44f), Vector3.zero, new Vector3(0.72f, 0.18f, 0.12f), matEyeGlow);
                    Part(PrimitiveType.Cube, "ShoulderL", _visualRoot, new Vector3(-1.08f, 1.62f, 0f), new Vector3(0f, 0f, 14f), new Vector3(0.64f, 0.56f, 0.92f), matGold);
                    Part(PrimitiveType.Cube, "ShoulderR", _visualRoot, new Vector3( 1.08f, 1.62f, 0f), new Vector3(0f, 0f, -14f), new Vector3(0.64f, 0.56f, 0.92f), matGold);
                    Part(PrimitiveType.Cylinder, "CannonL", _visualRoot, new Vector3(-1.14f, 1.16f, 0.56f), new Vector3(90f, 0f, 0f), new Vector3(0.32f, 0.58f, 0.32f), matEyeDark);
                    Part(PrimitiveType.Cylinder, "CannonR", _visualRoot, new Vector3( 1.14f, 1.16f, 0.56f), new Vector3(90f, 0f, 0f), new Vector3(0.32f, 0.58f, 0.32f), matEyeDark);
                    Part(PrimitiveType.Sphere, "CannonTipL", _visualRoot, new Vector3(-1.14f, 1.16f, 1.10f), Vector3.zero, new Vector3(0.28f, 0.28f, 0.20f), matEyeGlow);
                    Part(PrimitiveType.Sphere, "CannonTipR", _visualRoot, new Vector3( 1.14f, 1.16f, 1.10f), Vector3.zero, new Vector3(0.28f, 0.28f, 0.20f), matEyeGlow);
                    Part(PrimitiveType.Cube, "LegL", _visualRoot, new Vector3(-0.48f, 0.34f, 0f), Vector3.zero, new Vector3(0.46f, 0.68f, 0.66f), matEyeDark);
                    Part(PrimitiveType.Cube, "LegR", _visualRoot, new Vector3( 0.48f, 0.34f, 0f), Vector3.zero, new Vector3(0.46f, 0.68f, 0.66f), matEyeDark);
                    var gear = new GameObject("BackClockworkGear");
                    gear.transform.SetParent(_visualRoot, false);
                    gear.transform.localPosition = new Vector3(0f, 1.56f, -0.78f);
                    _orbitGroup = gear.transform;
                    Part(PrimitiveType.Cube, "GearSpokeA", _orbitGroup, Vector3.zero, Vector3.zero, new Vector3(1.95f, 0.22f, 0.14f), matGold);
                    Part(PrimitiveType.Cube, "GearSpokeB", _orbitGroup, Vector3.zero, new Vector3(0f, 90f, 0f), new Vector3(1.95f, 0.22f, 0.14f), matGold);
                    Part(PrimitiveType.Cylinder, "GearHub", _orbitGroup, Vector3.zero, Vector3.zero, new Vector3(0.76f, 0.16f, 0.76f), matEyeGlow);
                    _laserBeamObj = Part(PrimitiveType.Cube, "CrossLaserA", transform, new Vector3(0f, 0.85f, 0f), Vector3.zero, new Vector3(0.14f, 0.14f, 22f), matTelegraph);
                    _laserBeamObj2 = Part(PrimitiveType.Cube, "CrossLaserB", transform, new Vector3(0f, 0.85f, 0f), new Vector3(0f, 90f, 0f), new Vector3(0.14f, 0.14f, 22f), matTelegraph);
                    _laserBeamObj.SetActive(false);
                    _laserBeamObj2.SetActive(false);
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

        private void BuildEliteDecor(Material matRing, TMP_FontAsset font)
        {
            Color auraCol = GetEliteColor(_affix);
            string label = GetEliteLabel(_affix);

            // Rotating glowing square-diamond aura frame under the elite monster's feet
            var ringGo = new GameObject("EliteAuraRing");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0.055f, 0f);
            _eliteRing = ringGo.transform;

            float half = 0.88f;
            float thick = 0.13f;
            Vector3[] bars = { new Vector3(0f, 0f, half), new Vector3(0f, 0f, -half), new Vector3(half, 0f, 0f), new Vector3(-half, 0f, 0f) };
            Vector3[] sizes = { new Vector3(half * 2f + thick, 0.04f, thick), new Vector3(half * 2f + thick, 0.04f, thick), new Vector3(thick, 0.04f, half * 2f), new Vector3(thick, 0.04f, half * 2f) };
            var ringMpb = new MaterialPropertyBlock();
            ringMpb.SetColor(BaseColorId, auraCol);
            ringMpb.SetColor(EmissionId, auraCol * 2.0f);
            for (int i = 0; i < 4; i++)
            {
                var bar = Part(PrimitiveType.Cube, $"Edge_{i}", _eliteRing, bars[i], Vector3.zero, sizes[i], matRing);
                bar.GetComponent<MeshRenderer>().SetPropertyBlock(ringMpb);
            }

            // Overhead billboarded elite badge text (uses dynamic CJK SDF font so 0 stock fonts!)
            var badgeGo = new GameObject("EliteBadge");
            badgeGo.transform.SetParent(transform, false);
            var tmp = badgeGo.AddComponent<TextMeshPro>();
            _eliteBadgeTransform = tmp.rectTransform;
            _eliteBadgeTransform.localPosition = new Vector3(0f, 2.65f, 0f);
            if (font != null) tmp.font = font;
            tmp.text = label;
            tmp.fontSize = 3.8f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = auraCol;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.outlineWidth = 0.08f;
            tmp.outlineColor = Palette.ShadowTint;
            tmp.rectTransform.sizeDelta = new Vector2(4.6f, 0.9f);
            if (Camera.main != null)
                _eliteBadgeTransform.rotation = Camera.main.transform.rotation;
        }

        private static Color GetEliteColor(EliteAffix affix)
        {
            switch (affix)
            {
                case EliteAffix.Swift: return Palette.EliteSwift;
                case EliteAffix.Armored: return Palette.EliteArmored;
                case EliteAffix.Splitter: return Palette.EliteSplitter;
                case EliteAffix.DeathNova: return Palette.EliteNova;
                default: return Palette.AccentGold;
            }
        }

        private static string GetEliteLabel(EliteAffix affix)
        {
            switch (affix)
            {
                case EliteAffix.Swift: return "疾速精英";
                case EliteAffix.Armored: return "铁甲精英";
                case EliteAffix.Splitter: return "分裂精英";
                case EliteAffix.DeathNova: return "弹幕精英";
                default: return "";
            }
        }

        private void BuildMiniHealthBar(Material matBg, Material matFill)
        {
            float height = (_archetype == EnemyArchetype.AstralArchmage || _archetype == EnemyArchetype.CryoMechaLord) ? 3.10f : (IsBoss ? 2.35f : (IsElite ? 2.02f : 1.72f));
            float width = IsBoss ? 2.15f : (IsElite ? 1.32f : 1.05f);

            var barRoot = new GameObject("MiniHpBar");
            barRoot.transform.SetParent(transform, false);
            barRoot.transform.localPosition = new Vector3(0f, height, 0f);
            _hpBarRoot = barRoot.transform;

            Part(PrimitiveType.Cube, "Bg", _hpBarRoot, Vector3.zero, Vector3.zero, new Vector3(width + 0.08f, 0.16f, 0.06f), matBg);
            var fillGo = Part(PrimitiveType.Cube, "Fill", _hpBarRoot, new Vector3(0f, 0f, -0.02f), Vector3.zero, new Vector3(width, 0.10f, 0.07f), matFill);
            _hpBarFill = fillGo.transform;

            _hpBarRoot.gameObject.SetActive(IsBoss || IsElite);
        }

        private void Update()
        {
            if (IsDead) return;
            if (GameLoop.Instance != null && GameLoop.Instance.State != RunState.Running) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_contactCooldown > 0f) _contactCooldown -= dt;
            if (_freezeTimer > 0f)
            {
                _freezeTimer = Mathf.Max(0f, _freezeTimer - dt);
                if (_freezeTimer <= 0f && _flashTimer <= 0f)
                    SetEmission(IsEnraged ? Palette.BossBarEnrage * 0.25f : Palette.EmissionZero);
            }
            float freezeFactor = IsFrozen ? (IsBoss ? 0.55f : 0.25f) : 1f;
            float aiDt = dt * freezeFactor;

            if (_orbitGroup != null) _orbitGroup.Rotate(0f, (IsEnraged ? 210f : 130f) * aiDt, 0f, Space.Self);
            if (_eliteRing != null) _eliteRing.Rotate(0f, 95f * aiDt, 0f, Space.World);

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f)
                {
                    if (IsFrozen) SetEmission(Palette.FrostIce * 0.65f);
                    else SetEmission(IsEnraged ? Palette.BossBarEnrage * 0.25f : Palette.EmissionZero);
                }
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

            if (Camera.main != null)
            {
                if (_hpBarRoot != null && _hpBarRoot.gameObject.activeSelf)
                    _hpBarRoot.rotation = Camera.main.transform.rotation;
                if (_eliteBadgeTransform != null)
                    _eliteBadgeTransform.rotation = Camera.main.transform.rotation;
            }

            _knockbackVel = Vector3.Lerp(_knockbackVel, Vector3.zero, 1f - Mathf.Exp(-10f * dt));

            if (_hero == null) return;
            Vector3 toHero = _hero.position - transform.position;
            toHero.y = 0f;
            float distToHero = toHero.magnitude;
            Vector3 dirToHero = distToHero > 0.01f ? toHero / distToHero : Vector3.forward;

            Vector3 moveVel;
            switch (_archetype)
            {
                case EnemyArchetype.ArcaneMage:      moveVel = UpdateMageAI(aiDt, dirToHero, distToHero); break;
                case EnemyArchetype.BeetleCharger:   moveVel = UpdateChargerAI(aiDt, dirToHero, distToHero, false); break;
                case EnemyArchetype.BombSlime:       moveVel = UpdateBombSlimeAI(aiDt, dirToHero, distToHero); break;
                case EnemyArchetype.LaserEye:        moveVel = UpdateLaserEyeAI(aiDt, dirToHero, distToHero); break;
                case EnemyArchetype.HealerShaman:    moveVel = UpdateHealerShamanAI(aiDt, dirToHero, distToHero); break;
                case EnemyArchetype.KingSlime:       moveVel = UpdateKingSlimeAI(aiDt, dirToHero, distToHero); break;
                case EnemyArchetype.MagmaTitan:      moveVel = UpdateMagmaTitanAI(aiDt, dirToHero, distToHero); break;
                case EnemyArchetype.AstralArchmage:  moveVel = UpdateAstralArchmageAI(aiDt, dirToHero, distToHero); break;
                case EnemyArchetype.CryoMechaLord:   moveVel = UpdateCryoMechaLordAI(aiDt, dirToHero, distToHero); break;
                default:                             moveVel = UpdateSlimeAI(aiDt, dirToHero, distToHero); break;
            }

            Vector3 totalMove = (moveVel * freezeFactor + _knockbackVel) * dt;
            totalMove.y = -9.81f * dt;
            CollisionFlags flags = _cc.Move(totalMove);

            if ((_archetype == EnemyArchetype.BeetleCharger || _archetype == EnemyArchetype.MagmaTitan)
                && _chargePhase == 2 && (flags & CollisionFlags.Sides) != 0)
            {
                if (_archetype == EnemyArchetype.MagmaTitan)
                    FireRadialBurst(IsEnraged ? 12 : 10, 9.8f, 1 + _bonusBossDmg, Palette.MagmaGlow);
                FinishChargeStep(true);
            }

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
            return dirToHero * (_moveSpeed * (hop > 0.15f ? 1.25f : 0.35f));
        }

        private Vector3 UpdateBombSlimeAI(float dt, Vector3 dirToHero, float dist)
        {
            FaceDirection(dirToHero, dt, 12f);
            _hopPhase += dt * 7.2f;
            float hop = Mathf.Max(0f, Mathf.Sin(_hopPhase));
            _visualRoot.localPosition = new Vector3(0f, hop * 0.48f, 0f);

            // Pulse red warning glow as it sprints close!
            if (dist < 5.0f)
                SetEmission(Palette.BombSlimeStripe * (0.35f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * 16f))));

            if (dist <= 2.55f && !_bombTriggered)
            {
                _bombTriggered = true;
                Die();
                return Vector3.zero;
            }
            return dirToHero * (_moveSpeed * (hop > 0.1f ? 1.22f : 0.72f));
        }

        private Vector3 UpdateLaserEyeAI(float dt, Vector3 dirToHero, float dist)
        {
            _visualRoot.localPosition = new Vector3(0f, 0.16f + Mathf.Sin(Time.time * 3.8f + _hopPhase) * 0.12f, 0f);
            Vector3 move = Vector3.zero;

            switch (_laserPhase)
            {
                case 0: // Strafe at comfortable range
                    FaceDirection(dirToHero, dt, 10f);
                    if (dist < 6.2f) move = -dirToHero * _moveSpeed;
                    else if (dist > 11.5f) move = dirToHero * _moveSpeed;
                    else move = Vector3.Cross(Vector3.up, dirToHero) * (_moveSpeed * 0.65f * Mathf.Sin(Time.time * 1.3f + _hopPhase));

                    _attackCooldown -= dt;
                    if (_attackCooldown <= 0f)
                    {
                        _laserPhase = 1;
                        _aiTimer = 0.64f * _cooldownScale;
                        _laserAimDir = dirToHero;
                        _laserDealtDamage = false;
                        if (_laserBeamObj != null) _laserBeamObj.SetActive(true);
                    }
                    break;

                case 1: // Aiming sightline tracks hero
                    _laserAimDir = Vector3.Slerp(_laserAimDir, dirToHero, 1f - Mathf.Exp(-7f * dt)).normalized;
                    transform.rotation = Quaternion.LookRotation(_laserAimDir, Vector3.up);
                    UpdateLaserBeamGeometry(0.07f);
                    _aiTimer -= dt;
                    if (_aiTimer <= 0f)
                    {
                        _laserPhase = 2;
                        _aiTimer = 0.34f;
                        SetEmission(Palette.LaserBeamHot * 0.85f);
                    }
                    break;

                case 2: // Locked telegraph (dodge now!)
                    UpdateLaserBeamGeometry(0.15f + 0.04f * Mathf.Sin(Time.time * 40f));
                    _aiTimer -= dt;
                    if (_aiTimer <= 0f)
                    {
                        _laserPhase = 3;
                        _aiTimer = 0.24f;
                        CombatFeedback.Instance?.Shake(0.20f);
                        CombatAudio.Instance?.PlayWeaponShot(WeaponKind.LaserBanana);
                    }
                    break;

                default: // Blazing crimson laser burst!
                    UpdateLaserBeamGeometry(0.42f);
                    if (!_laserDealtDamage && _heroStats != null)
                    {
                        Vector3 start = new Vector3(transform.position.x, 0f, transform.position.z);
                        Vector3 hPos = new Vector3(_hero.position.x, 0f, _hero.position.z);
                        float proj = Vector3.Dot(hPos - start, _laserAimDir);
                        if (proj >= 0f && proj <= _laserBeamLen)
                        {
                            Vector3 closest = start + _laserAimDir * proj;
                            if (Vector3.Distance(hPos, closest) <= 0.65f)
                            {
                                _laserDealtDamage = true;
                                if (_heroStats.TakeDamage(2))
                                {
                                    CombatAudio.Instance?.PlayPlayerHurt(_heroStats.CurrentShield > 0);
                                    CombatFeedback.Instance?.Shake(0.35f);
                                    CombatFeedback.Instance?.HitStop(0.05f);
                                }
                            }
                        }
                    }
                    _aiTimer -= dt;
                    if (_aiTimer <= 0f)
                    {
                        _laserPhase = 0;
                        _attackCooldown = UnityEngine.Random.Range(2.1f, 2.9f) * _cooldownScale;
                        if (_laserBeamObj != null) _laserBeamObj.SetActive(false);
                        SetEmission(Palette.EmissionZero);
                    }
                    break;
            }
            return move;
        }

        private void UpdateLaserBeamGeometry(float width)
        {
            if (_laserBeamObj == null) return;
            Vector3 origin = transform.position + new Vector3(0f, 0.95f, 0f);
            float maxLen = 18f;
            _laserBeamLen = maxLen;

            var hits = Physics.RaycastAll(origin, _laserAimDir, maxLen);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i].collider;
                if (c == null || c.isTrigger) continue;
                if (c.GetComponentInParent<EnemyBase>() != null || c.GetComponentInParent<BlobHeroController>() != null)
                    continue;
                if (hits[i].distance < _laserBeamLen)
                    _laserBeamLen = hits[i].distance;
            }

            _laserBeamLen = Mathf.Max(0.8f, _laserBeamLen);
            _laserBeamObj.transform.position = origin + _laserAimDir * (_laserBeamLen * 0.5f);
            _laserBeamObj.transform.rotation = Quaternion.LookRotation(_laserAimDir, Vector3.up);
            _laserBeamObj.transform.localScale = new Vector3(width, width, _laserBeamLen);
        }

        private Vector3 UpdateHealerShamanAI(float dt, Vector3 dirToHero, float dist)
        {
            FaceDirection(dirToHero, dt, 9f);
            _visualRoot.localPosition = new Vector3(0f, 0.12f + Mathf.Sin(Time.time * 3.0f + _hopPhase) * 0.08f, 0f);

            Vector3 move = Vector3.zero;
            if (dist < 5.8f) move = -dirToHero * _moveSpeed;
            else if (dist > 9.6f) move = dirToHero * _moveSpeed;
            else move = Vector3.Cross(Vector3.up, dirToHero) * (_moveSpeed * 0.5f * Mathf.Sin(Time.time * 1.2f + _hopPhase));

            _secondaryCooldown -= dt;
            if (_secondaryCooldown <= 0.45f && _secondaryCooldown > 0f)
                SetEmission(Palette.HealerGlow * 0.5f);
            if (_secondaryCooldown <= 0f)
            {
                SetEmission(Palette.EmissionZero);
                CastHealingPulse();
                _secondaryCooldown = 3.2f * _cooldownScale;
            }

            _attackCooldown -= dt;
            if (dist < 5.0f && _attackCooldown <= 0f)
            {
                FireFanSpread(dirToHero, 2, 22f, 10f, 1, Palette.HealerGlow);
                _attackCooldown = 2.0f * _cooldownScale;
            }
            return move;
        }

        private void CastHealingPulse()
        {
            var list = WaveArenaManager.ActiveEnemies;
            bool healedAny = false;
            for (int i = 0; i < list.Count; i++)
            {
                EnemyBase ally = list[i];
                if (ally == null || ally.IsDead) continue;
                float d = Vector3.Distance(ally.transform.position, transform.position);
                if (d <= 6.4f && ally.CurrentHp < ally.MaxHp)
                {
                    int raw = Mathf.Max(14, Mathf.RoundToInt(ally.MaxHp * 0.22f));
                    int amt = ally == this ? raw / 2 : raw;
                    ally.HealFromShaman(amt);
                    healedAny = true;
                }
            }
            if (healedAny)
                CombatPoolManager.Instance?.PlayHitSparks(transform.position + new Vector3(0f, 1.3f, 0f), Palette.HealerGlow, 14);
        }

        public void HealFromShaman(int amount)
        {
            if (IsDead || amount <= 0) return;
            _currentHp = Mathf.Min(_maxHp, _currentHp + amount);
            UpdateHealthBarVisual();
            CombatPoolManager.Instance?.ShowFloatingText(transform.position + new Vector3(0f, 1.55f, 0f), $"+{amount}", Palette.HealerGlow, 4.6f, 0.7f);
            CombatPoolManager.Instance?.PlayHitSparks(transform.position + new Vector3(0f, 0.8f, 0f), Palette.HealerGlow, 6);
        }

        private Vector3 UpdateKingSlimeAI(float dt, Vector3 dirToHero, float dist)
        {
            FaceDirection(dirToHero, dt, 7f);
            float prevSin = Mathf.Sin(_hopPhase);
            _hopPhase += dt * (IsEnraged ? 3.35f : 2.55f);
            float curSin = Mathf.Sin(_hopPhase);
            float hop = Mathf.Max(0f, curSin);
            _visualRoot.localPosition = new Vector3(0f, hop * 0.68f, 0f);

            if (prevSin > 0f && curSin <= 0f)
            {
                CombatFeedback.Instance?.Shake(IsEnraged ? 0.26f : 0.18f);
                FireRadialBurst(IsEnraged ? 12 : 8, 9.4f, 1 + _bonusBossDmg, IsEnraged ? Palette.BossBarEnrage : Palette.EnemyBullet);
                if (IsEnraged)
                    FireRadialBurst(6, 7.2f, 1 + _bonusBossDmg, Palette.AccentGold, Time.time * 40f);
            }

            return dirToHero * (_moveSpeed * (hop > 0.1f ? 1.24f : 0.28f));
        }

        private Vector3 UpdateMagmaTitanAI(float dt, Vector3 dirToHero, float dist)
        {
            _secondaryCooldown -= dt;
            if (_secondaryCooldown <= 0f && _chargePhase == 0)
            {
                _spiralYaw += 26f;
                FireRadialBurst(IsEnraged ? 10 : 6, 10.2f, 1 + _bonusBossDmg, Palette.MagmaGlow, _spiralYaw);
                _secondaryCooldown = (IsEnraged ? 1.35f : 1.75f) * _cooldownScale;
            }

            // Enraged Phase-2 signature: 3 delayed molten magma meteors!
            if (IsEnraged)
            {
                _tertiaryCooldown -= dt;
                if (_tertiaryCooldown <= 0f)
                {
                    SpawnMagmaMeteors(3);
                    _tertiaryCooldown = 3.4f * _cooldownScale;
                }
            }

            return UpdateChargerAI(dt, dirToHero, dist, true);
        }

        private void SpawnMagmaMeteors(int count)
        {
            if (_hero == null) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 target = i == 0
                    ? _hero.position
                    : _hero.position + new Vector3(UnityEngine.Random.Range(-4.2f, 4.2f), 0f, UnityEngine.Random.Range(-3.2f, 3.2f));
                SpawnHazardRing(target, 2.45f, 0.90f, 2, 0, Palette.MagmaGlow);
            }
            CombatPoolManager.Instance?.ShowFloatingText(transform.position + new Vector3(0f, 2.2f, 0f), "熔岩陨石雨!", Palette.BossBarEnrage, 5.2f, 0.9f);
        }

        private Vector3 UpdateAstralArchmageAI(float dt, Vector3 dirToHero, float dist)
        {
            FaceDirection(dirToHero, dt, 9f);
            _visualRoot.localPosition = new Vector3(0f, 0.28f + Mathf.Sin(Time.time * 3.0f + _hopPhase) * 0.16f, 0f);

            Vector3 move;
            if (dist < 5.5f) move = -dirToHero * _moveSpeed;
            else if (dist > 9.5f) move = dirToHero * _moveSpeed;
            else move = Vector3.Cross(Vector3.up, dirToHero) * (_moveSpeed * 0.80f * Mathf.Sin(Time.time * 0.9f));

            _attackCooldown -= dt;
            if (_attackCooldown <= 0.35f && _attackCooldown > 0f)
                SetEmission(Palette.AstralGlow * 0.65f);
            if (_attackCooldown <= 0f)
            {
                SetEmission(IsEnraged ? Palette.BossBarEnrage * 0.25f : Palette.EmissionZero);
                FireFanSpread(dirToHero, IsEnraged ? 5 : 4, IsEnraged ? 50f : 36f, 11.4f, 1 + _bonusBossDmg, Palette.AstralGlow);
                _attackCooldown = (IsEnraged ? 1.45f : 2.0f) * _cooldownScale;
            }

            _secondaryCooldown -= dt;
            if (_secondaryCooldown <= 0f)
            {
                _spiralYaw += IsEnraged ? -22f : 18f;
                FireRadialBurst(IsEnraged ? 14 : 10, 8.9f, 1 + _bonusBossDmg, Palette.PortalViolet, _spiralYaw);
                CombatFeedback.Instance?.Shake(0.14f);
                _secondaryCooldown = (IsEnraged ? 2.0f : 2.8f) * _cooldownScale;
            }

            // Enraged Phase-2 signature: Cosmic Quadrant Teleport!
            if (IsEnraged)
            {
                _tertiaryCooldown -= dt;
                if (_tertiaryCooldown <= 0f)
                {
                    PerformAstralTeleport();
                    _tertiaryCooldown = 4.6f * _cooldownScale;
                }
            }

            return move;
        }

        private void PerformAstralTeleport()
        {
            CombatPoolManager.Instance?.PlayHitSparks(transform.position + new Vector3(0f, 1.0f, 0f), Palette.AstralGlow, 18);
            Vector3[] quads =
            {
                new Vector3(-5.8f, 0f,  3.2f),
                new Vector3( 5.8f, 0f,  3.2f),
                new Vector3(-5.8f, 0f, -3.2f),
                new Vector3( 5.8f, 0f, -3.2f)
            };
            Vector3 dest = _roomCenter + quads[UnityEngine.Random.Range(0, quads.Length)];
            _cc.enabled = false;
            transform.position = dest;
            _cc.enabled = true;
            CombatPoolManager.Instance?.PlayHitSparks(dest + new Vector3(0f, 1.0f, 0f), Palette.AstralStarGold, 18);
            CombatPoolManager.Instance?.ShowFloatingText(dest + new Vector3(0f, 2.3f, 0f), "星界闪烁!", Palette.AstralGlow, 4.8f, 0.7f);
        }

        private Vector3 UpdateCryoMechaLordAI(float dt, Vector3 dirToHero, float dist)
        {
            FaceDirection(dirToHero, dt, _crossLaserPhase == 2 ? 2.5f : 7f);

            Vector3 move;
            if (_crossLaserPhase > 0)
                move = Vector3.zero;
            else if (dist < 4.5f)
                move = -dirToHero * (_moveSpeed * 0.7f);
            else if (dist > 8.6f)
                move = dirToHero * _moveSpeed;
            else
                move = Vector3.Cross(Vector3.up, dirToHero) * (_moveSpeed * 0.65f * Mathf.Sin(Time.time * 0.9f));

            // Primary: 4-way freezing cryo fan
            _attackCooldown -= dt;
            if (_attackCooldown <= 0f && _crossLaserPhase == 0)
            {
                FireFanSpread(dirToHero, IsEnraged ? 5 : 4, IsEnraged ? 44f : 34f, 11.2f, 1 + _bonusBossDmg, Palette.FrostGlow);
                _attackCooldown = (IsEnraged ? 1.55f : 2.1f) * _cooldownScale;
            }

            // Secondary: Snowflake burst (8-way normal, 16-way enraged blizzard!) + frost rings
            _secondaryCooldown -= dt;
            if (_secondaryCooldown <= 0f)
            {
                _spiralYaw += 19f;
                FireRadialBurst(IsEnraged ? 16 : 8, IsEnraged ? 9.6f : 8.8f, 1 + _bonusBossDmg, Palette.FrostIce, _spiralYaw);
                SpawnFrostHazardRings(IsEnraged ? 3 : 2);
                _secondaryCooldown = (IsEnraged ? 2.5f : 3.2f) * _cooldownScale;
            }

            // Phase-2 Signature: Sweeping rotating Cross-Laser!
            if (IsEnraged)
            {
                if (_crossLaserPhase == 0)
                {
                    _tertiaryCooldown -= dt;
                    if (_tertiaryCooldown <= 0f)
                    {
                        _crossLaserPhase = 1;
                        _crossLaserTimer = 0.65f;
                        _crossLaserYaw = transform.eulerAngles.y;
                        SetCrossLaserVisual(true, 0.14f);
                        CombatPoolManager.Instance?.ShowFloatingText(transform.position + new Vector3(0f, 2.9f, 0f), "极寒十字激光!", Palette.FrostGlow, 5.6f, 0.9f);
                    }
                }
                else if (_crossLaserPhase == 1)
                {
                    _crossLaserTimer -= dt;
                    SetCrossLaserVisual(true, 0.14f + 0.05f * Mathf.Sin(Time.time * 36f));
                    if (_crossLaserTimer <= 0f)
                    {
                        _crossLaserPhase = 2;
                        _crossLaserTimer = 1.25f;
                        CombatFeedback.Instance?.Shake(0.28f);
                        CombatAudio.Instance?.PlayLightningZap();
                    }
                }
                else
                {
                    _crossLaserTimer -= dt;
                    _crossLaserYaw += 52f * dt;
                    SetCrossLaserVisual(true, 0.40f);
                    CheckCrossLaserHit();
                    if (_crossLaserTimer <= 0f)
                    {
                        _crossLaserPhase = 0;
                        _tertiaryCooldown = 4.2f * _cooldownScale;
                        SetCrossLaserVisual(false, 0.14f);
                    }
                }
            }

            return move;
        }

        private void SetCrossLaserVisual(bool active, float width)
        {
            var laserMpb = new MaterialPropertyBlock();
            laserMpb.SetColor(BaseColorId, Palette.FrostGlow);
            laserMpb.SetColor(EmissionId, _crossLaserPhase == 2 ? Palette.FrostGlow * 1.75f : Palette.FrostIce * 0.85f);

            if (_laserBeamObj != null)
            {
                _laserBeamObj.SetActive(active);
                if (active)
                {
                    _laserBeamObj.transform.rotation = Quaternion.Euler(0f, _crossLaserYaw, 0f);
                    _laserBeamObj.transform.localScale = new Vector3(width, width, 22f);
                    var mr = _laserBeamObj.GetComponent<MeshRenderer>();
                    if (mr != null) mr.SetPropertyBlock(laserMpb);
                }
            }
            if (_laserBeamObj2 != null)
            {
                _laserBeamObj2.SetActive(active);
                if (active)
                {
                    _laserBeamObj2.transform.rotation = Quaternion.Euler(0f, _crossLaserYaw + 90f, 0f);
                    _laserBeamObj2.transform.localScale = new Vector3(width, width, 22f);
                    var mr2 = _laserBeamObj2.GetComponent<MeshRenderer>();
                    if (mr2 != null) mr2.SetPropertyBlock(laserMpb);
                }
            }
        }

        private void CheckCrossLaserHit()
        {
            if (_hero == null || _heroStats == null) return;
            Vector3 rel = _hero.position - transform.position;
            rel.y = 0f;
            if (rel.magnitude > 11.2f) return;

            Vector3 dirA = Quaternion.Euler(0f, _crossLaserYaw, 0f) * Vector3.forward;
            Vector3 dirB = Quaternion.Euler(0f, _crossLaserYaw + 90f, 0f) * Vector3.forward;
            float distA = Mathf.Abs(Vector3.Cross(dirA, rel).y);
            float distB = Mathf.Abs(Vector3.Cross(dirB, rel).y);
            if (distA <= 0.62f || distB <= 0.62f)
            {
                if (_heroStats.TakeDamage(1 + _bonusBossDmg))
                {
                    CombatAudio.Instance?.PlayPlayerHurt(_heroStats.CurrentShield > 0);
                    CombatFeedback.Instance?.Shake(0.28f);
                }
            }
        }

        private void SpawnFrostHazardRings(int count)
        {
            if (_hero == null) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 target = i == 0
                    ? _hero.position
                    : _hero.position + new Vector3(UnityEngine.Random.Range(-4.4f, 4.4f), 0f, UnityEngine.Random.Range(-3.2f, 3.2f));
                SpawnHazardRing(target, 2.3f, 0.85f, 1 + _bonusBossDmg, 0, Palette.FrostIce);
            }
        }

        private Vector3 UpdateMageAI(float dt, Vector3 dirToHero, float dist)
        {
            FaceDirection(dirToHero, dt, 11f);
            _visualRoot.localPosition = new Vector3(0f, 0.18f + Mathf.Sin(Time.time * 3.4f + _hopPhase) * 0.12f, 0f);

            Vector3 move;
            if (dist < 4.8f) move = -dirToHero * _moveSpeed;
            else if (dist > 8.2f) move = dirToHero * _moveSpeed;
            else move = Vector3.Cross(Vector3.up, dirToHero) * (_moveSpeed * 0.55f * Mathf.Sin(Time.time * 1.1f + _hopPhase));

            _attackCooldown -= dt;
            if (_attackCooldown <= 0.42f && _attackCooldown > 0f)
                SetEmission(Palette.EnemyRanger * 0.55f);
            if (_attackCooldown <= 0f)
            {
                SetEmission(Palette.EmissionZero);
                FireFanSpread(dirToHero, 3, 28f, 10.5f, 1, Palette.EnemyBullet);
                _attackCooldown = UnityEngine.Random.Range(2.0f, 2.7f) * _cooldownScale;
            }
            return move;
        }

        private Vector3 UpdateChargerAI(float dt, Vector3 dirToHero, float dist, bool isBoss)
        {
            switch (_chargePhase)
            {
                case 0:
                    FaceDirection(dirToHero, dt, 10f);
                    _visualRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.08f, 0f);
                    _attackCooldown -= dt;
                    if (_attackCooldown <= 0f && dist < (isBoss ? 14f : 11.5f))
                    {
                        _pendingChainCharges = (isBoss && IsEnraged) ? 1 : 0;
                        BeginChargeTelegraph(dirToHero, isBoss);
                    }
                    return dirToHero * _moveSpeed;

                case 1:
                    _aiTimer -= dt;
                    if (_aiTimer <= 0f)
                    {
                        _chargePhase = 2;
                        _aiTimer = isBoss ? 0.62f : 0.58f;
                        if (_telegraphBeam != null) _telegraphBeam.SetActive(false);
                        SetEmission(IsEnraged ? Palette.BossBarEnrage * 0.25f : Palette.EmissionZero);
                    }
                    return Vector3.zero;

                case 2:
                    _aiTimer -= dt;
                    if (_aiTimer <= 0f)
                    {
                        if (isBoss) FireRadialBurst(IsEnraged ? 10 : 8, 9.8f, 1 + _bonusBossDmg, Palette.MagmaGlow, _spiralYaw);
                        FinishChargeStep(isBoss);
                    }
                    return _chargeDir * (isBoss ? (IsEnraged ? 18.2f : 16.5f) : 15.5f);

                default:
                    _aiTimer -= dt;
                    if (_aiTimer <= 0f)
                    {
                        _chargePhase = 0;
                        _attackCooldown = UnityEngine.Random.Range(isBoss ? 1.8f : 1.5f, isBoss ? 2.5f : 2.2f) * _cooldownScale;
                    }
                    return Vector3.zero;
            }
        }

        private void BeginChargeTelegraph(Vector3 dir, bool isBoss)
        {
            _chargePhase = 1;
            _aiTimer = (isBoss ? 0.68f : 0.60f) * _cooldownScale;
            _chargeDir = dir.sqrMagnitude > 0.01f ? dir.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(_chargeDir, Vector3.up);
            if (_telegraphBeam != null) _telegraphBeam.SetActive(true);
            SetEmission((isBoss ? Palette.MagmaGlow : Palette.TelegraphRed) * 0.6f);
        }

        private void FinishChargeStep(bool isBoss)
        {
            if (_pendingChainCharges > 0 && _hero != null)
            {
                _pendingChainCharges--;
                Vector3 toH = _hero.position - transform.position;
                toH.y = 0f;
                BeginChargeTelegraph(toH, isBoss);
                return;
            }
            _chargePhase = 3;
            _aiTimer = (isBoss ? 0.72f : 0.68f) * _cooldownScale;
            CombatFeedback.Instance?.Shake(isBoss ? 0.30f : 0.15f);
            CombatPoolManager.Instance?.PlayHitSparks(transform.position + new Vector3(0f, 0.6f, 0f), isBoss ? Palette.MagmaGlow : Palette.EnemyCharger, 12);
        }

        private void FireFanSpread(Vector3 forward, int count, float totalArcDeg, float speed, int dmg, Color boltCol)
        {
            Vector3 origin = transform.position + new Vector3(0f, 0.90f, 0f) + forward * 0.65f;
            float scaledSpd = speed * _bulletSpeedMult;
            for (int i = 0; i < count; i++)
            {
                float t = count > 1 ? (float)i / (count - 1) - 0.5f : 0f;
                Vector3 dir = Quaternion.Euler(0f, t * totalArcDeg, 0f) * forward;
                CombatPoolManager.Instance?.SpawnProjectile(origin, dir, scaledSpd, dmg, false, 0f, false, 0.31f, boltCol, 3.3f);
            }
        }

        private void FireRadialBurst(int count, float speed, int dmg, Color boltCol, float? forcedYaw = null)
        {
            Vector3 origin = transform.position + new Vector3(0f, 0.80f, 0f);
            float baseYaw = forcedYaw ?? UnityEngine.Random.Range(0f, 360f);
            float scaledSpd = speed * _bulletSpeedMult;
            for (int i = 0; i < count; i++)
            {
                float yaw = baseYaw + (360f / count) * i;
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                CombatPoolManager.Instance?.SpawnProjectile(origin + dir * 0.65f, dir, scaledSpd, dmg, false, 0f, false, 0.33f, boltCol, 3.4f);
            }
        }

        private void SpawnHazardRing(Vector3 pos, float radius, float delay, int heroDmg, int friendlyFire, Color sparkCol)
        {
            var go = new GameObject("GroundHazardRing");
            go.transform.position = pos;
            var ring = go.AddComponent<GroundHazardRing>();
            ring.Initialize(radius, delay, heroDmg, friendlyFire, _hero, _heroStats, _matTelegraph, _matGold, sparkCol);
        }

        public void ApplyFreeze(float duration)
        {
            if (IsDead || duration <= 0f) return;
            bool wasFrozen = IsFrozen;
            float applied = IsBoss ? duration * 0.55f : duration;
            _freezeTimer = Mathf.Max(_freezeTimer, applied);
            if (_flashTimer <= 0f)
                SetEmission(Palette.FrostIce * 0.65f);
            if (!wasFrozen)
            {
                CombatAudio.Instance?.PlayFreezeChime();
                CombatPoolManager.Instance?.ShowFloatingText(
                    transform.position + new Vector3(0f, 1.9f, 0f), "冰冻!", Palette.FrostIce, 4.8f, 0.65f);
            }
        }

        public void TakeDamage(int damage, bool isCrit, Vector3 knockbackImpulse, Vector3 hitPoint)
        {
            if (IsDead) return;

            int finalDmg = (_affix == EliteAffix.Armored && !isCrit) ? Mathf.Max(1, Mathf.RoundToInt(damage * 0.75f)) : damage;
            bool shattered = isCrit && IsFrozen;
            if (shattered)
                finalDmg = Mathf.RoundToInt(finalDmg * 1.25f);
            _currentHp = Mathf.Max(0, _currentHp - finalDmg);
            _knockbackVel += knockbackImpulse * (IsBoss ? 0.30f : (IsElite ? 0.65f : 1.0f));
            _flashTimer = 0.08f;
            _popTimer = 0.13f;
            SetEmission(Palette.HitFlashBright * 1.1f);

            UpdateHealthBarVisual();

            string numText = shattered ? $"碎冰 {finalDmg}!" : (isCrit ? $"{finalDmg}!" : finalDmg.ToString());
            Color numCol = shattered ? Palette.FrostIce : (isCrit ? Palette.CritGold : Palette.UiTextLight);
            CombatPoolManager.Instance?.ShowFloatingText(
                transform.position + new Vector3(0f, 1.65f, 0f), numText, numCol, isCrit ? 6.2f : 4.8f, 0.60f);
            CombatAudio.Instance?.PlayHit(isCrit);

            if (isCrit)
                CombatFeedback.Instance?.Shake(0.11f);

            // Trigger Boss Phase-2 Enrage cleanly at <= 50% HP!
            if (IsBoss && !IsEnraged && _currentHp > 0 && _currentHp <= _maxHp / 2)
                TriggerBossPhase2Enrage();

            if (_currentHp <= 0)
                Die();
        }

        private void TriggerBossPhase2Enrage()
        {
            IsEnraged = true;
            _moveSpeed *= 1.24f;
            _cooldownScale *= 0.74f;
            _tertiaryCooldown = 1.1f;

            CombatFeedback.Instance?.Shake(0.45f);
            CombatFeedback.Instance?.HitStop(0.06f);
            CombatAudio.Instance?.PlayMilestone();
            CombatPoolManager.Instance?.PlayHitSparks(transform.position + new Vector3(0f, 1.2f, 0f), Palette.BossBarEnrage, 28);
            CombatPoolManager.Instance?.ShowFloatingText(transform.position + new Vector3(0f, 2.75f, 0f), "[二阶段狂暴!]", Palette.BossBarEnrage, 6.2f, 1.3f);

            if (_archetype == EnemyArchetype.KingSlime)
            {
                SummonRequested?.Invoke(EnemyArchetype.BombSlime, transform.position + new Vector3(-2.6f, 0f, -0.5f), false);
                SummonRequested?.Invoke(EnemyArchetype.BombSlime, transform.position + new Vector3( 2.6f, 0f, -0.5f), false);
            }
            else if (_archetype == EnemyArchetype.MagmaTitan)
            {
                SpawnMagmaMeteors(3);
            }
            else if (_archetype == EnemyArchetype.CryoMechaLord)
            {
                SummonRequested?.Invoke(EnemyArchetype.LaserEye, transform.position + new Vector3(-3.2f, 0f, 0.5f), false);
                SummonRequested?.Invoke(EnemyArchetype.LaserEye, transform.position + new Vector3( 3.2f, 0f, 0.5f), false);
                FireRadialBurst(16, 9.6f, 1 + _bonusBossDmg, Palette.FrostIce);
            }
        }

        private void UpdateHealthBarVisual()
        {
            if (_hpBarRoot == null || _hpBarFill == null) return;
            _hpBarRoot.gameObject.SetActive(true);
            float ratio = Mathf.Clamp01((float)_currentHp / Mathf.Max(1, _maxHp));
            float fullWidth = IsBoss ? 2.15f : (IsElite ? 1.32f : 1.05f);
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
            if (_laserBeamObj != null) _laserBeamObj.SetActive(false);
            if (_laserBeamObj2 != null) _laserBeamObj2.SetActive(false);

            // Special enemy death: BombSlime always leaves a delayed explosive ring (chain-kills nearby monsters too!)
            if (_archetype == EnemyArchetype.BombSlime)
                SpawnHazardRing(transform.position, 3.1f, 0.72f, 2, 36, Palette.BombSlimeStripe);

            // Elite affix death hooks!
            if (_affix == EliteAffix.DeathNova)
            {
                bool normal = GameLoop.Instance != null && GameLoop.Instance.SelectedDifficulty == DifficultyMode.Normal;
                FireRadialBurst(normal ? 8 : 12, 9.5f, 1, Palette.EliteNova);
                CombatPoolManager.Instance?.ShowFloatingText(transform.position + new Vector3(0f, 1.8f, 0f), "遗言弹幕!", Palette.EliteNova, 5.0f, 0.8f);
            }
            else if (_affix == EliteAffix.Splitter)
            {
                SummonRequested?.Invoke(EnemyArchetype.SlimeHopper, transform.position + new Vector3(-1.1f, 0f, 0f), true);
                SummonRequested?.Invoke(EnemyArchetype.SlimeHopper, transform.position + new Vector3( 1.1f, 0f, 0f), true);
                CombatPoolManager.Instance?.ShowFloatingText(transform.position + new Vector3(0f, 1.8f, 0f), "分裂!", Palette.EliteSplitter, 5.0f, 0.8f);
            }

            CombatPoolManager.Instance?.PlayHitSparks(transform.position + new Vector3(0f, 0.7f, 0f), _deathColor, IsBoss ? 32 : 14);
            CombatAudio.Instance?.PlayEnemyDeath();
            CombatFeedback.Instance?.Shake(IsBoss ? 0.42f : 0.14f);
            if (IsBoss)
                CombatFeedback.Instance?.HitStop(0.07f);

            SpawnDrops();

            GameLoop.Instance?.AddKill();
            Died?.Invoke(this);
            Destroy(gameObject);
        }

        private void SpawnDrops()
        {
            if (CombatPoolManager.Instance == null) return;

            int energyDrops = IsBoss ? 5 : (IsElite ? 3 : 2);
            for (int i = 0; i < energyDrops; i++)
                CombatPoolManager.Instance.SpawnPickup(transform.position, PickupKind.EnergyOrb, 14, _hero, _heroStats);

            int coinDrops = IsBoss ? 7 : (IsElite ? 4 : UnityEngine.Random.Range(1, 3));
            for (int i = 0; i < coinDrops; i++)
                CombatPoolManager.Instance.SpawnPickup(transform.position, PickupKind.GoldCoin, UnityEngine.Random.Range(1, 3), _hero, _heroStats);

            float healChance = (_heroStats != null && _heroStats.CurrentHp < _heroStats.MaxHp) ? 0.30f : 0.10f;
            if (IsBoss || UnityEngine.Random.value < healChance)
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
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            return go;
        }
    }
}
