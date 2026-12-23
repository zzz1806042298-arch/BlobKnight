using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlobKnight
{
    public enum DungeonRoomType
    {
        Start,
        Combat,
        Treasure,
        Shop,
        Shrine,
        Trial,
        Boss
    }

    public struct StageInfo
    {
        public int FloorNumber;
        public int BiomeIndex; // 0 = Crypt, 1 = Magma Forge, 2 = Astral Sanctum, 3 = Frost Clockwork
        public string Code;
        public string Name;
        public string BossName;
        public EnemyArchetype BossType;
        public float EnemyHpMultiplier;
        public bool IsEndless;
    }

    public class DungeonRoomNode
    {
        public Vector2Int GridPos;
        public DungeonRoomType Type;
        public string DisplayName;
        public Vector3 WorldCenter;
        public bool Visited;
        public bool Cleared;
        public bool InCombat;
        public int CurrentWave;
        public int TotalWaves;
        public GameObject RootObj;
        public readonly List<MeshRenderer> DoorThresholds = new List<MeshRenderer>();
        public readonly List<GameObject> DoorBarriers = new List<GameObject>();
    }

    /// <summary>
    /// Procedural multi-stage 3D Soul Knight dungeon builder and encounter orchestrator:
    /// powers 3 handcrafted themed Chapters (1-1 Crypt of Slimes, 2-1 Magma Forge, 3-1 Astral Sanctum)
    /// scaling from 5 to 7 connected chambers with 3 unique sculpted Bosses + Endless Mode (Floor 4+).
    /// </summary>
    public class DungeonRunManager : MonoBehaviour
    {
        public static DungeonRunManager Instance { get; private set; }

        private const float RoomHalfW = 10.5f;
        private const float RoomHalfD = 7.5f;
        private const float SpacingX = 28f;
        private const float SpacingZ = 22f;
        private const float WallThick = 1.0f;
        private const float DoorWidth = 3.6f;

        [Header("Hero Reference")]
        [SerializeField] private Transform heroTransform;
        [SerializeField] private HeroStats heroStats;

        [Header("Stage 1 Crypt Materials")]
        [SerializeField] private Material matFloor;
        [SerializeField] private Material matOuterVoid;
        [SerializeField] private Material matWall;
        [SerializeField] private Material matWallTop;
        [SerializeField] private Material matWallTrim;
        [SerializeField] private Material matPropStone;
        [SerializeField] private Material matPropMoss;
        [SerializeField] private Material matPropWood;
        [SerializeField] private Material matTorchMetal;
        [SerializeField] private Material matFlameOuter;
        [SerializeField] private Material matFlameCore;
        [SerializeField] private Material matRuneGlow;
        [SerializeField] private Material matDoorOpen;
        [SerializeField] private Material matDoorLocked;

        [Header("Stage 2 Magma & Stage 3 Astral Biome Materials")]
        [SerializeField] private Material matMagmaFloor;
        [SerializeField] private Material matMagmaWall;
        [SerializeField] private Material matMagmaTrim;
        [SerializeField] private Material matMagmaGlow;
        [SerializeField] private Material matMagmaBoss;
        [SerializeField] private Material matAstralFloor;
        [SerializeField] private Material matAstralWall;
        [SerializeField] private Material matAstralTrim;
        [SerializeField] private Material matAstralGlow;
        [SerializeField] private Material matAstralBoss;

        [Header("Combat & Loot Materials")]
        [SerializeField] private Material matSlime;
        [SerializeField] private Material matMage;
        [SerializeField] private Material matCharger;
        [SerializeField] private Material matBoss;
        [SerializeField] private Material matEyeDark;
        [SerializeField] private Material matEyeGlow;
        [SerializeField] private Material matGold;
        [SerializeField] private Material matTelegraph;
        [SerializeField] private Material matHpBg;
        [SerializeField] private Material matHpFill;
        [SerializeField] private Material matChestWood;
        [SerializeField] private Material matHealGlow;
        [SerializeField] private Material matPortalViolet;

        [Header("v2.0 Art Overhaul Decor & Atmosphere")]
        [SerializeField] private Material matBannerCrypt;
        [SerializeField] private Material matBannerMagma;
        [SerializeField] private Material matBannerAstral;
        [SerializeField] private Material matCarpetCrypt;
        [SerializeField] private Material matCarpetMagma;
        [SerializeField] private Material matCarpetAstral;
        [SerializeField] private Material matMagicCircleCrypt;
        [SerializeField] private Material matMagicCircleMagma;
        [SerializeField] private Material matMagicCircleAstral;
        [SerializeField] private Material matContactShadow;
        [SerializeField] private BiomeAtmosphereController atmosphereController;

        [Header("v2.0 Step 2 Special Enemies & Elite Affixes")]
        [SerializeField] private Material matBombBody;
        [SerializeField] private Material matLaserBody;
        [SerializeField] private Material matHealerRobe;
        [SerializeField] private Material matHealerGlow;
        [SerializeField] private Material matEliteRing;
        [SerializeField] private TMPro.TMP_FontAsset labelFont;

        [Header("v2.0 Step 3 Stage 4 Frost Clockwork, Traps & Shrine")]
        [SerializeField] private Material matFrostFloor;
        [SerializeField] private Material matFrostWall;
        [SerializeField] private Material matFrostTrim;
        [SerializeField] private Material matFrostGlow;
        [SerializeField] private Material matFrostBoss;
        [SerializeField] private Material matBannerFrost;
        [SerializeField] private Material matCarpetFrost;
        [SerializeField] private Material matMagicCircleFrost;
        [SerializeField] private Material matTrapMetal;
        [SerializeField] private Material matTrapSpike;
        [SerializeField] private Material matAltarCrimson;
        [SerializeField] private Material matAltarGlow;
        [SerializeField] private Material matGachaGlass;

        private readonly Dictionary<Vector2Int, DungeonRoomNode> _rooms = new Dictionary<Vector2Int, DungeonRoomNode>();
        private GameObject _floorContainer;
        private DungeonRoomNode _activeRoom;
        private StageInfo _currentStage;
        private bool _spawningWave;

        // Active theme material cache for current stage
        private Material _curFloor;
        private Material _curWall;
        private Material _curTrim;
        private Material _curAccent;
        private Material _curFlame;
        private Material _curBossMat;
        private Material _curBannerMat;
        private Material _curCarpetMat;
        private Material _curMagicCircleMat;
        private Color _curTorchLightCol;

        public IReadOnlyDictionary<Vector2Int, DungeonRoomNode> Rooms => _rooms;
        public DungeonRoomNode ActiveRoom => _activeRoom;
        public StageInfo CurrentStage => _currentStage;

        public event Action MinimapChanged;
        public event Action<string> BannerAnnounced;

        public static StageInfo GetStageInfo(int floor)
        {
            int f = Mathf.Max(1, floor);
            int biome = (f - 1) % 4;
            int cycle = (f - 1) / 4;
            float hpMult = 1f + cycle * 0.38f + biome * 0.09f;
            bool endless = f > 4;

            switch (biome)
            {
                case 1:
                    return new StageInfo
                    {
                        FloorNumber = f,
                        BiomeIndex = 1,
                        Code = endless ? $"无尽 {f} 层" : "第 2 关",
                        Name = "熔岩锻炉",
                        BossName = "熔岩巨蟹王",
                        BossType = EnemyArchetype.MagmaTitan,
                        EnemyHpMultiplier = hpMult,
                        IsEndless = endless
                    };
                case 2:
                    return new StageInfo
                    {
                        FloorNumber = f,
                        BiomeIndex = 2,
                        Code = endless ? $"无尽 {f} 层" : "第 3 关",
                        Name = "星辰秘境",
                        BossName = "星穹大法师",
                        BossType = EnemyArchetype.AstralArchmage,
                        EnemyHpMultiplier = hpMult,
                        IsEndless = endless
                    };
                case 3:
                    return new StageInfo
                    {
                        FloorNumber = f,
                        BiomeIndex = 3,
                        Code = endless ? $"无尽 {f} 层" : "第 4 关",
                        Name = "极寒机甲城",
                        BossName = "冰霜机甲领主",
                        BossType = EnemyArchetype.CryoMechaLord,
                        EnemyHpMultiplier = hpMult,
                        IsEndless = endless
                    };
                default:
                    return new StageInfo
                    {
                        FloorNumber = f,
                        BiomeIndex = 0,
                        Code = endless ? $"无尽 {f} 层" : "第 1 关",
                        Name = "幽蓝古堡",
                        BossName = "皇冠史莱姆大王",
                        BossType = EnemyArchetype.KingSlime,
                        EnemyHpMultiplier = hpMult,
                        IsEndless = endless
                    };
            }
        }

        public void ConfigureMaterials(
            Transform hero, HeroStats stats,
            Material floor, Material outerVoid, Material wall, Material wallTop, Material wallTrim,
            Material propStone, Material propMoss, Material propWood, Material torchMetal,
            Material flameOuter, Material flameCore, Material runeGlow, Material doorOpen, Material doorLocked,
            Material slime, Material mage, Material charger, Material boss,
            Material eyeDark, Material eyeGlow, Material gold, Material telegraph,
            Material hpBg, Material hpFill, Material chestWood, Material healGlow, Material portalViolet,
            Material magmaFloor, Material magmaWall, Material magmaTrim, Material magmaGlow, Material magmaBoss,
            Material astralFloor, Material astralWall, Material astralTrim, Material astralGlow, Material astralBoss)
        {
            heroTransform = hero;
            heroStats = stats;
            matFloor = floor;
            matOuterVoid = outerVoid;
            matWall = wall;
            matWallTop = wallTop;
            matWallTrim = wallTrim;
            matPropStone = propStone;
            matPropMoss = propMoss;
            matPropWood = propWood;
            matTorchMetal = torchMetal;
            matFlameOuter = flameOuter;
            matFlameCore = flameCore;
            matRuneGlow = runeGlow;
            matDoorOpen = doorOpen;
            matDoorLocked = doorLocked;
            matSlime = slime;
            matMage = mage;
            matCharger = charger;
            matBoss = boss;
            matEyeDark = eyeDark;
            matEyeGlow = eyeGlow;
            matGold = gold;
            matTelegraph = telegraph;
            matHpBg = hpBg;
            matHpFill = hpFill;
            matChestWood = chestWood;
            matHealGlow = healGlow;
            matPortalViolet = portalViolet;

            matMagmaFloor = magmaFloor;
            matMagmaWall = magmaWall;
            matMagmaTrim = magmaTrim;
            matMagmaGlow = magmaGlow;
            matMagmaBoss = magmaBoss;

            matAstralFloor = astralFloor;
            matAstralWall = astralWall;
            matAstralTrim = astralTrim;
            matAstralGlow = astralGlow;
            matAstralBoss = astralBoss;
        }

        public void ConfigureV2Decor(
            Material bannerCrypt, Material bannerMagma, Material bannerAstral,
            Material carpetCrypt, Material carpetMagma, Material carpetAstral,
            Material circleCrypt, Material circleMagma, Material circleAstral,
            Material contactShadow, BiomeAtmosphereController atmosphere)
        {
            matBannerCrypt = bannerCrypt;
            matBannerMagma = bannerMagma;
            matBannerAstral = bannerAstral;
            matCarpetCrypt = carpetCrypt;
            matCarpetMagma = carpetMagma;
            matCarpetAstral = carpetAstral;
            matMagicCircleCrypt = circleCrypt;
            matMagicCircleMagma = circleMagma;
            matMagicCircleAstral = circleAstral;
            matContactShadow = contactShadow;
            atmosphereController = atmosphere;
        }

        public void ConfigureV2Step2Enemies(
            Material bombBody, Material laserBody, Material healerRobe, Material healerGlow,
            Material eliteRing, TMPro.TMP_FontAsset font)
        {
            matBombBody = bombBody;
            matLaserBody = laserBody;
            matHealerRobe = healerRobe;
            matHealerGlow = healerGlow;
            matEliteRing = eliteRing;
            labelFont = font;
        }

        public void ConfigureV2Step3(
            Material frostFloor, Material frostWall, Material frostTrim, Material frostGlow, Material frostBoss,
            Material bannerFrost, Material carpetFrost, Material circleFrost,
            Material trapMetal, Material trapSpike, Material altarCrimson, Material altarGlow, Material gachaGlass)
        {
            matFrostFloor = frostFloor;
            matFrostWall = frostWall;
            matFrostTrim = frostTrim;
            matFrostGlow = frostGlow;
            matFrostBoss = frostBoss;
            matBannerFrost = bannerFrost;
            matCarpetFrost = carpetFrost;
            matMagicCircleFrost = circleFrost;
            matTrapMetal = trapMetal;
            matTrapSpike = trapSpike;
            matAltarCrimson = altarCrimson;
            matAltarGlow = altarGlow;
            matGachaGlass = gachaGlass;
        }

        private static bool IsBossArchetype(EnemyArchetype type)
        {
            return type == EnemyArchetype.KingSlime
                || type == EnemyArchetype.MagmaTitan
                || type == EnemyArchetype.AstralArchmage
                || type == EnemyArchetype.CryoMechaLord;
        }

        private void Awake()
        {
            Instance = this;
            WaveArenaManager.ActiveEnemies.Clear();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            WaveArenaManager.ActiveEnemies.Clear();
        }

        private void Start()
        {
            if (heroTransform == null)
            {
                var ctrl = FindAnyObjectByType<BlobHeroController>();
                if (ctrl != null)
                {
                    heroTransform = ctrl.transform;
                    heroStats = ctrl.GetComponent<HeroStats>();
                }
            }

            var staticRoom = GameObject.Find("DungeonRoom_Start");
            if (staticRoom != null)
                staticRoom.SetActive(false);

            int startFloor = GameLoop.Instance != null ? GameLoop.Instance.SelectedStartFloor : 1;
            BuildFloorDungeon(startFloor);
        }

        private void Update()
        {
            if (heroTransform == null || GameLoop.Instance == null || GameLoop.Instance.State != RunState.Running)
                return;

            DungeonRoomNode inside = FindRoomContaining(heroTransform.position);
            if (inside != null && inside != _activeRoom)
                EnterRoom(inside);
        }

        public void PreviewBiomeOnTitle(int stageNumber)
        {
            BuildFloorDungeon(stageNumber);
        }

        public void GoToNextFloor()
        {
            GameLoop.Instance?.AdvanceToNextFloor();
            int nextFloor = GameLoop.Instance != null ? GameLoop.Instance.CurrentFloor : 2;
            BuildFloorDungeon(nextFloor);
            StageInfo st = GetStageInfo(nextFloor);
            BannerAnnounced?.Invoke($"{st.Code} · {st.Name} 开启 — 迎战 {st.BossName}!");
        }

        public void BuildFloorDungeon(int floorNumber)
        {
            StopAllCoroutines();
            ClearExistingEnemies();
            if (_floorContainer != null)
                Destroy(_floorContainer);

            _rooms.Clear();
            _activeRoom = null;
            _spawningWave = false;
            _currentStage = GetStageInfo(floorNumber);

            SelectThemeMaterials(_currentStage.BiomeIndex);
            atmosphereController?.ApplyBiome(_currentStage.BiomeIndex);

            _floorContainer = new GameObject($"DungeonFloor_{floorNumber}_{_currentStage.Name}");

            // Randomize left/right side rooms each run
            int sideA = UnityEngine.Random.value < 0.5f ? 1 : -1;
            int sideB = -sideA;

            var corridors = new List<(Vector2Int, Vector2Int)>();

            if (_currentStage.BiomeIndex == 0)
            {
                // Stage 1: Crypt of Slimes (6 rooms: + Shrine Blood Altar & Fortune Gacha!)
                AddRoomNode(new Vector2Int(0, 0), DungeonRoomType.Start, "古堡大厅", 0);
                AddRoomNode(new Vector2Int(sideA, 0), DungeonRoomType.Treasure, "黄金宝箱房", 0);
                AddRoomNode(new Vector2Int(0, 1), DungeonRoomType.Combat, "史莱姆巢穴", 2);
                AddRoomNode(new Vector2Int(sideB, 1), DungeonRoomType.Shop, "地牢神秘商店", 0);
                AddRoomNode(new Vector2Int(sideA, 1), DungeonRoomType.Shrine, "奇遇祭坛房", 0);
                AddRoomNode(new Vector2Int(0, 2), DungeonRoomType.Boss, "史莱姆大王殿堂", 1);

                corridors.Add((new Vector2Int(0, 0), new Vector2Int(sideA, 0)));
                corridors.Add((new Vector2Int(0, 0), new Vector2Int(0, 1)));
                corridors.Add((new Vector2Int(0, 1), new Vector2Int(sideB, 1)));
                corridors.Add((new Vector2Int(0, 1), new Vector2Int(sideA, 1)));
                corridors.Add((new Vector2Int(0, 1), new Vector2Int(0, 2)));
            }
            else if (_currentStage.BiomeIndex == 1)
            {
                // Stage 2: Magma Forge (7 rooms: + High-Risk Trial Arena!)
                AddRoomNode(new Vector2Int(0, 0), DungeonRoomType.Start, "锻炉入口", 0);
                AddRoomNode(new Vector2Int(sideA, 0), DungeonRoomType.Treasure, "熔火武器库", 0);
                AddRoomNode(new Vector2Int(0, 1), DungeonRoomType.Combat, "炙炎甲虫坑", 2);
                AddRoomNode(new Vector2Int(sideB, 1), DungeonRoomType.Trial, "高危试炼厅", 2);
                AddRoomNode(new Vector2Int(0, 2), DungeonRoomType.Combat, "黑曜炼狱厅", 2);
                AddRoomNode(new Vector2Int(sideB, 2), DungeonRoomType.Shop, "火炉补给站", 0);
                AddRoomNode(new Vector2Int(0, 3), DungeonRoomType.Boss, "熔岩巨蟹王熔池", 1);

                corridors.Add((new Vector2Int(0, 0), new Vector2Int(sideA, 0)));
                corridors.Add((new Vector2Int(0, 0), new Vector2Int(0, 1)));
                corridors.Add((new Vector2Int(0, 1), new Vector2Int(sideB, 1)));
                corridors.Add((new Vector2Int(0, 1), new Vector2Int(0, 2)));
                corridors.Add((new Vector2Int(0, 2), new Vector2Int(sideB, 2)));
                corridors.Add((new Vector2Int(0, 2), new Vector2Int(0, 3)));
            }
            else if (_currentStage.BiomeIndex == 2)
            {
                // Stage 3: Astral Sanctum (8 rooms: + Shrine & Trial!)
                AddRoomNode(new Vector2Int(0, 0), DungeonRoomType.Start, "星门前厅", 0);
                AddRoomNode(new Vector2Int(sideA, 0), DungeonRoomType.Treasure, "星辉神器阁", 0);
                AddRoomNode(new Vector2Int(0, 1), DungeonRoomType.Combat, "奥术回廊", 2);
                AddRoomNode(new Vector2Int(sideB, 1), DungeonRoomType.Shop, "星界商行", 0);
                AddRoomNode(new Vector2Int(sideA, 1), DungeonRoomType.Shrine, "星辉祭坛", 0);
                AddRoomNode(new Vector2Int(0, 2), DungeonRoomType.Combat, "紫晶禁卫殿", 2);
                AddRoomNode(new Vector2Int(sideB, 2), DungeonRoomType.Trial, "星穹试炼场", 2);
                AddRoomNode(new Vector2Int(0, 3), DungeonRoomType.Boss, "星穹大法师圣坛", 1);

                corridors.Add((new Vector2Int(0, 0), new Vector2Int(sideA, 0)));
                corridors.Add((new Vector2Int(0, 0), new Vector2Int(0, 1)));
                corridors.Add((new Vector2Int(0, 1), new Vector2Int(sideB, 1)));
                corridors.Add((new Vector2Int(0, 1), new Vector2Int(sideA, 1)));
                corridors.Add((new Vector2Int(0, 1), new Vector2Int(0, 2)));
                corridors.Add((new Vector2Int(0, 2), new Vector2Int(sideB, 2)));
                corridors.Add((new Vector2Int(0, 2), new Vector2Int(0, 3)));
            }
            else
            {
                // Stage 4: Frost Clockwork (8 rooms — glacial brass finale with CryoMechaLord!)
                AddRoomNode(new Vector2Int(0, 0), DungeonRoomType.Start, "冰霜前哨", 0);
                AddRoomNode(new Vector2Int(sideA, 0), DungeonRoomType.Treasure, "极寒武器库", 0);
                AddRoomNode(new Vector2Int(0, 1), DungeonRoomType.Combat, "冰晶齿轮廊", 2);
                AddRoomNode(new Vector2Int(sideB, 1), DungeonRoomType.Shrine, "寒冰祭坛", 0);
                AddRoomNode(new Vector2Int(0, 2), DungeonRoomType.Combat, "冻土机甲厅", 2);
                AddRoomNode(new Vector2Int(sideA, 2), DungeonRoomType.Trial, "超载试炼阵", 2);
                AddRoomNode(new Vector2Int(sideB, 2), DungeonRoomType.Shop, "蒸汽补给站", 0);
                AddRoomNode(new Vector2Int(0, 3), DungeonRoomType.Boss, "冰霜机甲主控室", 1);

                corridors.Add((new Vector2Int(0, 0), new Vector2Int(sideA, 0)));
                corridors.Add((new Vector2Int(0, 0), new Vector2Int(0, 1)));
                corridors.Add((new Vector2Int(0, 1), new Vector2Int(sideB, 1)));
                corridors.Add((new Vector2Int(0, 1), new Vector2Int(0, 2)));
                corridors.Add((new Vector2Int(0, 2), new Vector2Int(sideA, 2)));
                corridors.Add((new Vector2Int(0, 2), new Vector2Int(sideB, 2)));
                corridors.Add((new Vector2Int(0, 2), new Vector2Int(0, 3)));
            }

            CreateBox("FloorOuterVoid", _floorContainer.transform, new Vector3(0f, -0.58f, SpacingZ * 1.4f), new Vector3(160f, 0.4f, 160f), matOuterVoid, false);

            foreach (var kvp in _rooms)
                BuildRoomGeometry(kvp.Value);

            foreach (var link in corridors)
                BuildCorridor(link.Item1, link.Item2);

            if (heroTransform != null)
            {
                var cc = heroTransform.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                heroTransform.position = new Vector3(0f, 0f, -0.5f);
                heroTransform.rotation = Quaternion.Euler(0f, 162f, 0f);
                if (cc != null) cc.enabled = true;
            }

            EnterRoom(_rooms[new Vector2Int(0, 0)]);
            GameLoop.Instance?.SetGoalText($"{_currentStage.Code} · {_currentStage.Name} — 探索宝箱房或北上迎战 {_currentStage.BossName}!");
            MinimapChanged?.Invoke();
        }

        private void SelectThemeMaterials(int biome)
        {
            if (biome == 1 && matMagmaFloor != null)
            {
                _curFloor = matMagmaFloor;
                _curWall = matMagmaWall != null ? matMagmaWall : matWall;
                _curTrim = matMagmaTrim != null ? matMagmaTrim : matWallTrim;
                _curAccent = matMagmaGlow != null ? matMagmaGlow : matFlameOuter;
                _curFlame = matMagmaGlow != null ? matMagmaGlow : matFlameOuter;
                _curBossMat = matMagmaBoss != null ? matMagmaBoss : matBoss;
                _curBannerMat = matBannerMagma != null ? matBannerMagma : _curTrim;
                _curCarpetMat = matCarpetMagma != null ? matCarpetMagma : _curTrim;
                _curMagicCircleMat = matMagicCircleMagma;
                _curTorchLightCol = Palette.MagmaGlow;
            }
            else if (biome == 2 && matAstralFloor != null)
            {
                _curFloor = matAstralFloor;
                _curWall = matAstralWall != null ? matAstralWall : matWall;
                _curTrim = matAstralTrim != null ? matAstralTrim : matWallTrim;
                _curAccent = matAstralGlow != null ? matAstralGlow : matPortalViolet;
                _curFlame = matAstralGlow != null ? matAstralGlow : matPortalViolet;
                _curBossMat = matAstralBoss != null ? matAstralBoss : matMage;
                _curBannerMat = matBannerAstral != null ? matBannerAstral : _curTrim;
                _curCarpetMat = matCarpetAstral != null ? matCarpetAstral : _curTrim;
                _curMagicCircleMat = matMagicCircleAstral;
                _curTorchLightCol = Palette.AstralGlow;
            }
            else if (biome == 3 && matFrostFloor != null)
            {
                _curFloor = matFrostFloor;
                _curWall = matFrostWall != null ? matFrostWall : matWall;
                _curTrim = matFrostTrim != null ? matFrostTrim : matWallTrim;
                _curAccent = matFrostGlow != null ? matFrostGlow : matRuneGlow;
                _curFlame = matFrostGlow != null ? matFrostGlow : matRuneGlow;
                _curBossMat = matFrostBoss != null ? matFrostBoss : matBoss;
                _curBannerMat = matBannerFrost != null ? matBannerFrost : _curTrim;
                _curCarpetMat = matCarpetFrost != null ? matCarpetFrost : _curTrim;
                _curMagicCircleMat = matMagicCircleFrost;
                _curTorchLightCol = Palette.FrostGlow;
            }
            else
            {
                _curFloor = matFloor;
                _curWall = matWall;
                _curTrim = matWallTrim;
                _curAccent = matRuneGlow;
                _curFlame = matFlameOuter;
                _curBossMat = matBoss;
                _curBannerMat = matBannerCrypt != null ? matBannerCrypt : _curTrim;
                _curCarpetMat = matCarpetCrypt != null ? matCarpetCrypt : _curTrim;
                _curMagicCircleMat = matMagicCircleCrypt;
                _curTorchLightCol = Palette.AccentFire;
            }
        }

        private void AddRoomNode(Vector2Int grid, DungeonRoomType type, string name, int waves)
        {
            var node = new DungeonRoomNode
            {
                GridPos = grid,
                Type = type,
                DisplayName = name,
                WorldCenter = new Vector3(grid.x * SpacingX, 0f, grid.y * SpacingZ),
                Visited = type == DungeonRoomType.Start,
                Cleared = type == DungeonRoomType.Start || type == DungeonRoomType.Treasure || type == DungeonRoomType.Shop || type == DungeonRoomType.Shrine,
                TotalWaves = waves
            };
            _rooms[grid] = node;
        }

        private DungeonRoomNode FindRoomContaining(Vector3 pos)
        {
            foreach (var kvp in _rooms)
            {
                Vector3 c = kvp.Value.WorldCenter;
                if (Mathf.Abs(pos.x - c.x) <= RoomHalfW - 1.15f &&
                    Mathf.Abs(pos.z - c.z) <= RoomHalfD - 1.15f)
                {
                    return kvp.Value;
                }
            }
            return null;
        }

        private void EnterRoom(DungeonRoomNode room)
        {
            _activeRoom = room;
            room.Visited = true;
            MinimapChanged?.Invoke();

            if (!room.Cleared && !room.InCombat)
            {
                room.InCombat = true;
                SetRoomDoorsLocked(room, true);
                StartCoroutine(SpawnRoomWave(room, 1));
            }
            else
            {
                switch (room.Type)
                {
                    case DungeonRoomType.Treasure:
                        GameLoop.Instance?.SetGoalText($"{_currentStage.Code} · {room.DisplayName} — 按 [E] 开启免费神器宝箱!");
                        break;
                    case DungeonRoomType.Shop:
                        GameLoop.Instance?.SetGoalText($"{_currentStage.Code} · {room.DisplayName} — 按 [E] 用金币买补给或神器!");
                        break;
                    case DungeonRoomType.Shrine:
                        GameLoop.Instance?.SetGoalText($"{_currentStage.Code} · {room.DisplayName} — 血祭祭坛换神器 / 命运扭蛋赌欧气!");
                        break;
                    case DungeonRoomType.Start:
                        GameLoop.Instance?.SetGoalText($"{_currentStage.Code} · {_currentStage.Name} — 去侧室开宝箱，或北上迎战!");
                        break;
                    default:
                        GameLoop.Instance?.SetGoalText($"{_currentStage.Code} · {room.DisplayName} (已清空) — 继续前进!");
                        break;
                }
            }
        }

        private IEnumerator SpawnRoomWave(DungeonRoomNode room, int waveNum)
        {
            _spawningWave = true;
            room.CurrentWave = waveNum;

            DifficultyConfig diff = GameLoop.Instance != null
                ? GameLoop.Instance.ActiveDifficulty
                : GameLoop.GetDifficultyConfig(DifficultyMode.Hard);

            EnemyArchetype[] roster = GetRosterForRoom(room, waveNum, _currentStage, diff);
            Vector3[] spawnPoints = PickRoomSpawnPoints(room.WorldCenter, roster.Length, room.Type == DungeonRoomType.Boss);

            if (room.Type == DungeonRoomType.Boss)
            {
                BannerAnnounced?.Invoke($"{_currentStage.Code} Boss — {_currentStage.BossName} 降临!");
                GameLoop.Instance?.SetGoalText($"{_currentStage.Code} Boss 战 · 击败 {_currentStage.BossName}! (剩余 {roster.Length})");
            }
            else
            {
                BannerAnnounced?.Invoke($"{room.DisplayName} · 第 {waveNum}/{room.TotalWaves} 波!");
                GameLoop.Instance?.SetGoalText($"{_currentStage.Code} · {room.DisplayName} ({waveNum}/{room.TotalWaves} 波) · 剩余 {roster.Length}");
            }

            CombatAudio.Instance?.PlayUiClick();

            var telegraphs = new List<GameObject>(roster.Length);
            for (int i = 0; i < roster.Length; i++)
            {
                bool isBossUnit = IsBossArchetype(roster[i]);
                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "SpawnTelegraph";
                ring.transform.position = new Vector3(spawnPoints[i].x, 0.04f, spawnPoints[i].z);
                float r = isBossUnit ? 2.0f : 1.05f;
                ring.transform.localScale = new Vector3(r, 0.03f, r);
                if (matTelegraph != null) ring.GetComponent<MeshRenderer>().sharedMaterial = matTelegraph;
                var col = ring.GetComponent<Collider>();
                if (col != null) Destroy(col);
                telegraphs.Add(ring);
            }

            float elapsed = 0f;
            while (elapsed < 0.68f)
            {
                elapsed += Time.deltaTime;
                float pulse = 0.85f + 0.24f * Mathf.Sin(elapsed * 22f);
                for (int i = 0; i < telegraphs.Count; i++)
                {
                    if (telegraphs[i] == null) continue;
                    bool isBossUnit = IsBossArchetype(roster[i]);
                    float baseR = isBossUnit ? 2.0f : 1.05f;
                    telegraphs[i].transform.localScale = new Vector3(baseR * pulse, 0.03f, baseR * pulse);
                }
                yield return null;
            }

            for (int i = 0; i < telegraphs.Count; i++)
                if (telegraphs[i] != null) Destroy(telegraphs[i]);

            if (GameLoop.Instance != null && GameLoop.Instance.State != RunState.Running)
            {
                _spawningWave = false;
                yield break;
            }

            bool guaranteedElite = (room.Type == DungeonRoomType.Combat && waveNum >= 2 && diff.Mode != DifficultyMode.Normal)
                || room.Type == DungeonRoomType.Trial;
            int elitePlaced = 0;
            for (int i = 0; i < roster.Length; i++)
            {
                bool isBossUnit = IsBossArchetype(roster[i]);
                EliteAffix affix = EliteAffix.None;
                if (!isBossUnit)
                {
                    bool trialPair = room.Type == DungeonRoomType.Trial && elitePlaced < 2;
                    if (trialPair || (guaranteedElite && elitePlaced == 0 && i == roster.Length - 1) || UnityEngine.Random.value < diff.EliteChance)
                    {
                        affix = (EliteAffix)UnityEngine.Random.Range(1, 5);
                        elitePlaced++;
                    }
                }
                SpawnEnemyInRoom(room, roster[i], spawnPoints[i], affix, false);
            }

            _spawningWave = false;
            UpdateCombatGoalText(room);
        }

        public EnemyBase SpawnEnemyInRoom(DungeonRoomNode room, EnemyArchetype type, Vector3 pos, EliteAffix affix = EliteAffix.None, bool isMini = false)
        {
            var go = new GameObject($"Enemy_{type}" + (affix != EliteAffix.None ? $"_{affix}" : (isMini ? "_Mini" : "")));
            go.transform.SetParent(_floorContainer.transform, true);
            go.transform.position = pos;
            go.AddComponent<CharacterController>();
            var enemy = go.AddComponent<EnemyBase>();
            enemy.Initialize(
                type, heroTransform, heroStats,
                matSlime, matMage, matCharger, _curBossMat,
                matEyeDark, matEyeGlow, matGold, matTelegraph,
                matHpBg, matHpFill, _currentStage.EnemyHpMultiplier,
                affix, isMini, room.WorldCenter,
                matBombBody, matLaserBody, matHealerRobe, matHealerGlow, matEliteRing, labelFont);

            if (matContactShadow != null)
            {
                var shadow = go.AddComponent<GroundShadowDisc>();
                float shadowR = enemy.IsBoss ? 1.18f : (enemy.IsElite ? 0.80f : (isMini ? 0.42f : 0.62f));
                shadow.Initialize(matContactShadow, shadowR, go.transform.Find("Visual"));
            }

            enemy.SummonRequested += (summonType, summonPos, summonMini) =>
            {
                Vector3 clamped = ClampToRoom(room.WorldCenter, summonPos);
                SpawnEnemyInRoom(room, summonType, clamped, EliteAffix.None, summonMini);
                UpdateCombatGoalText(room);
            };
            enemy.Died += dead => HandleRoomEnemyDied(room, dead);
            WaveArenaManager.ActiveEnemies.Add(enemy);
            CombatPoolManager.Instance?.PlayHitSparks(pos + new Vector3(0f, 0.6f, 0f), Palette.TelegraphRed, 8);
            return enemy;
        }

        private static Vector3 ClampToRoom(Vector3 center, Vector3 worldPos)
        {
            float pad = 1.6f;
            float x = Mathf.Clamp(worldPos.x, center.x - RoomHalfW + pad, center.x + RoomHalfW - pad);
            float z = Mathf.Clamp(worldPos.z, center.z - RoomHalfD + pad, center.z + RoomHalfD - pad);
            return new Vector3(x, 0f, z);
        }

        private void HandleRoomEnemyDied(DungeonRoomNode room, EnemyBase enemy)
        {
            WaveArenaManager.ActiveEnemies.Remove(enemy);
            UpdateCombatGoalText(room);

            if (WaveArenaManager.ActiveEnemies.Count > 0 || _spawningWave) return;
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Running) return;

            if (room.CurrentWave < room.TotalWaves)
            {
                StartCoroutine(NextWaveRoutine(room));
            }
            else
            {
                room.InCombat = false;
                room.Cleared = true;
                SetRoomDoorsLocked(room, false);
                MinimapChanged?.Invoke();

                CombatAudio.Instance?.PlayMilestone();
                if (heroTransform != null)
                    CombatPoolManager.Instance?.PlayMilestoneConfetti(heroTransform.position);

                if (room.Type == DungeonRoomType.Boss)
                {
                    SpawnNextFloorPortal(room);
                    StartCoroutine(CelebrateBossVictory());
                }
                else if (room.Type == DungeonRoomType.Trial)
                {
                    BuildTreasureChest(room.RootObj.transform, true);
                    StartCoroutine(OpenBuffAfterMoment(true));
                }
                else
                {
                    StartCoroutine(OpenBuffAfterMoment(false));
                }
            }
        }

        private IEnumerator NextWaveRoutine(DungeonRoomNode room)
        {
            CombatAudio.Instance?.PlayMilestone();
            yield return new WaitForSeconds(0.95f);
            if (GameLoop.Instance != null && GameLoop.Instance.State == RunState.Running)
                yield return StartCoroutine(SpawnRoomWave(room, room.CurrentWave + 1));
        }

        private IEnumerator OpenBuffAfterMoment(bool epicOrHigher = false)
        {
            BannerAnnounced?.Invoke(epicOrHigher ? "试炼通关! 宝箱降临 + 必出史诗/传说天赋!" : "房间清空! 选择一项肉鸽强化天赋!");
            yield return new WaitForSeconds(0.75f);
            if (GameLoop.Instance != null && GameLoop.Instance.State == RunState.Running)
                GameLoop.Instance.TriggerBuffSelection(epicOrHigher);
        }

        private IEnumerator CelebrateBossVictory()
        {
            BannerAnnounced?.Invoke($"{_currentStage.BossName} 已被击败! 下一关传送门已开启!");
            yield return new WaitForSeconds(1.05f);
            GameLoop.Instance?.Win();
        }

        private void UpdateCombatGoalText(DungeonRoomNode room)
        {
            int left = WaveArenaManager.ActiveEnemies.Count;
            if (room.Type == DungeonRoomType.Boss)
                GameLoop.Instance?.SetGoalText($"{_currentStage.Code} Boss 战 · {_currentStage.BossName} · 剩余敌人: {left}");
            else
                GameLoop.Instance?.SetGoalText($"{_currentStage.Code} · {room.DisplayName} ({room.CurrentWave}/{room.TotalWaves}) · 剩余: {left}");
        }

        private void BuildRoomGeometry(DungeonRoomNode room)
        {
            var rGo = new GameObject($"Room_{room.Type}_{room.GridPos.x}_{room.GridPos.y}");
            rGo.transform.SetParent(_floorContainer.transform, false);
            rGo.transform.position = room.WorldCenter;
            room.RootObj = rGo;

            CreateBox("Floor", rGo.transform, new Vector3(0f, -0.25f, 0f), new Vector3(RoomHalfW * 2f + 1.0f, 0.5f, RoomHalfD * 2f + 1.0f), _curFloor, true);

            Material accentMat = room.Type == DungeonRoomType.Treasure ? matGold
                : room.Type == DungeonRoomType.Shop ? matRuneGlow
                : room.Type == DungeonRoomType.Shrine ? (matAltarGlow != null ? matAltarGlow : matDoorLocked)
                : room.Type == DungeonRoomType.Trial ? (matPortalViolet != null ? matPortalViolet : matDoorLocked)
                : room.Type == DungeonRoomType.Boss ? matDoorLocked
                : _curAccent;
            BuildFloorInlay(rGo.transform, accentMat);

            bool hasN = _rooms.ContainsKey(room.GridPos + Vector2Int.up);
            bool hasS = _rooms.ContainsKey(room.GridPos + Vector2Int.down);
            bool hasE = _rooms.ContainsKey(room.GridPos + Vector2Int.right);
            bool hasW = _rooms.ContainsKey(room.GridPos + Vector2Int.left);

            BuildWallSide(room, "Wall_North", new Vector3(0f, 0f, RoomHalfD + WallThick * 0.5f), RoomHalfW * 2f + WallThick * 2f, 3.1f, true, hasN);
            BuildWallSide(room, "Wall_South", new Vector3(0f, 0f, -(RoomHalfD + WallThick * 0.5f)), RoomHalfW * 2f + WallThick * 2f, 1.15f, true, hasS);
            BuildWallSide(room, "Wall_West", new Vector3(-(RoomHalfW + WallThick * 0.5f), 0f, 0f), RoomHalfD * 2f, 2.55f, false, hasW);
            BuildWallSide(room, "Wall_East", new Vector3(RoomHalfW + WallThick * 0.5f, 0f, 0f), RoomHalfD * 2f, 2.55f, false, hasE);

            BuildTorch(rGo.transform, new Vector3(-3.6f, 2.0f, RoomHalfD - 0.1f), new Vector3(0f, 0f, -0.32f));
            BuildTorch(rGo.transform, new Vector3( 3.6f, 2.0f, RoomHalfD - 0.1f), new Vector3(0f, 0f, -0.32f));
            BuildWallBannersAndButtresses(rGo.transform);

            switch (room.Type)
            {
                case DungeonRoomType.Start:
                    BuildPillar(rGo.transform, new Vector3(-5.8f, 0f, 3.8f));
                    BuildPillar(rGo.transform, new Vector3( 5.8f, 0f, 3.8f));
                    BuildCratePair(rGo.transform, new Vector3(-8.2f, 0f, -4.8f));
                    BuildCratePair(rGo.transform, new Vector3( 8.0f, 0f, -4.8f));
                    break;

                case DungeonRoomType.Combat:
                    if (_currentStage.BiomeIndex == 1 && room.GridPos.y >= 2)
                    {
                        BuildPillar(rGo.transform, new Vector3( 0.0f, 0f,  3.4f));
                        BuildPillar(rGo.transform, new Vector3( 0.0f, 0f, -3.4f));
                        BuildPillar(rGo.transform, new Vector3(-6.2f, 0f,  0.0f));
                        BuildPillar(rGo.transform, new Vector3( 6.2f, 0f,  0.0f));
                    }
                    else
                    {
                        BuildPillar(rGo.transform, new Vector3(-5.0f, 0f,  3.2f));
                        BuildPillar(rGo.transform, new Vector3( 5.0f, 0f,  3.2f));
                        BuildPillar(rGo.transform, new Vector3(-5.0f, 0f, -3.2f));
                        BuildPillar(rGo.transform, new Vector3( 5.0f, 0f, -3.2f));
                    }
                    BuildCratePair(rGo.transform, new Vector3(-8.2f, 0f, 5.0f));
                    BuildCratePair(rGo.transform, new Vector3( 8.0f, 0f, -5.0f));
                    SpawnSpikeTrap(rGo.transform, new Vector3(-2.6f, 0f, -0.4f), 0.0f);
                    SpawnSpikeTrap(rGo.transform, new Vector3( 2.6f, 0f,  0.4f), 1.9f);
                    break;

                case DungeonRoomType.Shrine:
                    BuildBrazier(rGo.transform, new Vector3(-8.4f, 0f, 5.4f));
                    BuildBrazier(rGo.transform, new Vector3( 8.4f, 0f, 5.4f));
                    BuildBloodAltar(rGo.transform, new Vector3(-3.6f, 0f, 0.8f));
                    BuildFortuneGacha(room, rGo.transform, new Vector3(3.6f, 0f, 0.8f));
                    break;

                case DungeonRoomType.Trial:
                    BuildPillar(rGo.transform, new Vector3(-6.2f, 0f,  0.0f));
                    BuildPillar(rGo.transform, new Vector3( 6.2f, 0f,  0.0f));
                    BuildBrazier(rGo.transform, new Vector3(-8.4f, 0f, 5.4f));
                    BuildBrazier(rGo.transform, new Vector3( 8.4f, 0f, 5.4f));
                    SpawnSpikeTrap(rGo.transform, new Vector3(-3.2f, 0f,  2.6f), 0.0f);
                    SpawnSpikeTrap(rGo.transform, new Vector3( 3.2f, 0f,  2.6f), 1.1f);
                    SpawnSpikeTrap(rGo.transform, new Vector3(-3.2f, 0f, -2.6f), 2.1f);
                    SpawnSpikeTrap(rGo.transform, new Vector3( 3.2f, 0f, -2.6f), 3.0f);
                    break;

                case DungeonRoomType.Treasure:
                    BuildPillar(rGo.transform, new Vector3(-6.2f, 0f,  4.0f));
                    BuildPillar(rGo.transform, new Vector3( 6.2f, 0f,  4.0f));
                    BuildBrazier(rGo.transform, new Vector3(-8.4f, 0f, 5.4f));
                    BuildBrazier(rGo.transform, new Vector3( 8.4f, 0f, 5.4f));
                    BuildTreasureChest(rGo.transform);
                    break;

                case DungeonRoomType.Shop:
                    BuildBrazier(rGo.transform, new Vector3(-8.4f, 0f, 5.4f));
                    BuildBrazier(rGo.transform, new Vector3( 8.4f, 0f, 5.4f));
                    BuildShopPedestals(rGo.transform);
                    break;

                case DungeonRoomType.Boss:
                    BuildPillar(rGo.transform, new Vector3(-6.4f, 0f,  4.0f));
                    BuildPillar(rGo.transform, new Vector3( 6.4f, 0f,  4.0f));
                    BuildPillar(rGo.transform, new Vector3(-6.4f, 0f, -4.0f));
                    BuildPillar(rGo.transform, new Vector3( 6.4f, 0f, -4.0f));
                    BuildBrazier(rGo.transform, new Vector3(-8.6f, 0f, 5.5f));
                    BuildBrazier(rGo.transform, new Vector3( 8.6f, 0f, 5.5f));
                    if (_currentStage.BiomeIndex == 3)
                    {
                        SpawnSpikeTrap(rGo.transform, new Vector3(-3.4f, 0f, -2.2f), 0.0f);
                        SpawnSpikeTrap(rGo.transform, new Vector3( 3.4f, 0f, -2.2f), 1.9f);
                    }
                    break;
            }
        }

        private void BuildWallSide(DungeonRoomNode room, string name, Vector3 localCenter, float totalLen, float height, bool alongX, bool hasDoorway)
        {
            var grp = new GameObject(name);
            grp.transform.SetParent(room.RootObj.transform, false);
            grp.transform.localPosition = localCenter;

            if (!hasDoorway)
            {
                Vector3 sz = alongX ? new Vector3(totalLen, height, WallThick) : new Vector3(WallThick, height, totalLen);
                CreateBox("SolidWall", grp.transform, new Vector3(0f, height * 0.5f, 0f), sz, _curWall, true);
                Vector3 trimSz = alongX ? new Vector3(totalLen, 0.34f, WallThick + 0.16f) : new Vector3(WallThick + 0.16f, 0.34f, totalLen);
                CreateBox("Trim", grp.transform, new Vector3(0f, 0.17f, 0f), trimSz, _curTrim, false);
                return;
            }

            float segLen = (totalLen - DoorWidth) * 0.5f;
            float offset = DoorWidth * 0.5f + segLen * 0.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 pos = alongX ? new Vector3(side * offset, height * 0.5f, 0f) : new Vector3(0f, height * 0.5f, side * offset);
                Vector3 sz = alongX ? new Vector3(segLen, height, WallThick) : new Vector3(WallThick, height, segLen);
                CreateBox(side < 0 ? "SegA" : "SegB", grp.transform, pos, sz, _curWall, true);

                Vector3 trimPos = alongX ? new Vector3(side * offset, 0.17f, 0f) : new Vector3(0f, 0.17f, side * offset);
                Vector3 trimSz = alongX ? new Vector3(segLen, 0.34f, WallThick + 0.16f) : new Vector3(WallThick + 0.16f, 0.34f, segLen);
                CreateBox(side < 0 ? "TrimA" : "TrimB", grp.transform, trimPos, trimSz, _curTrim, false);
            }

            float jambOff = DoorWidth * 0.5f + 0.25f;
            float jambH = height + 0.26f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 jp = alongX ? new Vector3(side * jambOff, jambH * 0.5f, 0f) : new Vector3(0f, jambH * 0.5f, side * jambOff);
                CreateBox(side < 0 ? "JambL" : "JambR", grp.transform, jp, new Vector3(0.58f, jambH, 1.28f), _curTrim, true);
            }
            if (height > 1.8f)
            {
                Vector3 lintelSz = alongX ? new Vector3(DoorWidth + 1.2f, 0.48f, WallThick + 0.28f) : new Vector3(WallThick + 0.28f, 0.48f, DoorWidth + 1.2f);
                CreateBox("Lintel", grp.transform, new Vector3(0f, height + 0.20f, 0f), lintelSz, _curTrim, false);
            }

            Vector3 threshSz = alongX ? new Vector3(DoorWidth, 0.05f, WallThick * 0.85f) : new Vector3(WallThick * 0.85f, 0.05f, DoorWidth);
            var thresh = CreateBox("DoorThreshold", grp.transform, new Vector3(0f, 0.025f, 0f), threshSz, matDoorOpen, false);
            room.DoorThresholds.Add(thresh.GetComponent<MeshRenderer>());

            Vector3 barSz = alongX ? new Vector3(DoorWidth, 2.2f, 0.45f) : new Vector3(0.45f, 2.2f, DoorWidth);
            var barrier = CreateBox("CombatLockBarrier", grp.transform, new Vector3(0f, 1.0f, 0f), barSz, matDoorLocked, true);
            barrier.SetActive(false);
            room.DoorBarriers.Add(barrier);
        }

        private void BuildCorridor(Vector2Int a, Vector2Int b)
        {
            Vector3 ca = _rooms[a].WorldCenter;
            Vector3 cb = _rooms[b].WorldCenter;
            Vector3 mid = (ca + cb) * 0.5f;
            bool horizontal = a.y == b.y;

            var cor = new GameObject($"Corridor_{a.x}_{a.y}_to_{b.x}_{b.y}");
            cor.transform.SetParent(_floorContainer.transform, false);
            cor.transform.position = mid;

            if (horizontal)
            {
                float span = SpacingX - RoomHalfW * 2f;
                CreateBox("CorridorFloor", cor.transform, new Vector3(0f, -0.25f, 0f), new Vector3(span + 1.2f, 0.5f, DoorWidth + 1.2f), _curFloor, true);
                CreateBox("CorridorCarpet", cor.transform, new Vector3(0f, 0.014f, 0f), new Vector3(span + 2.8f, 0.022f, DoorWidth * 0.56f), _curCarpetMat, false);
                CreateBox("CorridorWallN", cor.transform, new Vector3(0f, 1.3f, DoorWidth * 0.5f + 0.55f), new Vector3(span, 2.6f, 0.9f), _curWall, true);
                CreateBox("CorridorWallS", cor.transform, new Vector3(0f, 0.55f, -(DoorWidth * 0.5f + 0.55f)), new Vector3(span, 1.1f, 0.9f), _curWall, true);
            }
            else
            {
                float span = SpacingZ - RoomHalfD * 2f;
                CreateBox("CorridorFloor", cor.transform, new Vector3(0f, -0.25f, 0f), new Vector3(DoorWidth + 1.2f, 0.5f, span + 1.2f), _curFloor, true);
                CreateBox("CorridorCarpet", cor.transform, new Vector3(0f, 0.014f, 0f), new Vector3(DoorWidth * 0.56f, 0.022f, span + 2.8f), _curCarpetMat, false);
                CreateBox("CorridorWallW", cor.transform, new Vector3(-(DoorWidth * 0.5f + 0.55f), 1.25f, 0f), new Vector3(0.9f, 2.5f, span), _curWall, true);
                CreateBox("CorridorWallE", cor.transform, new Vector3(DoorWidth * 0.5f + 0.55f, 1.25f, 0f), new Vector3(0.9f, 2.5f, span), _curWall, true);
            }
        }

        private void BuildTreasureChest(Transform roomRoot, bool legendaryOnly = false)
        {
            var chest = new GameObject("GoldenTreasureChest");
            chest.transform.SetParent(roomRoot, false);
            chest.transform.localPosition = new Vector3(0f, 0f, 0.4f);

            CreateBox("ChestBase", chest.transform, new Vector3(0f, 0.42f, 0f), new Vector3(1.55f, 0.84f, 1.05f), matChestWood, true);
            CreateBox("GoldBandL", chest.transform, new Vector3(-0.48f, 0.44f, 0f), new Vector3(0.18f, 0.88f, 1.10f), matGold, false);
            CreateBox("GoldBandR", chest.transform, new Vector3( 0.48f, 0.44f, 0f), new Vector3(0.18f, 0.88f, 1.10f), matGold, false);
            CreateBox("GoldLock", chest.transform, new Vector3(0f, 0.58f, -0.54f), new Vector3(0.28f, 0.30f, 0.14f), matGold, false);

            var lidPivot = new GameObject("ChestLidPivot");
            lidPivot.transform.SetParent(chest.transform, false);
            lidPivot.transform.localPosition = new Vector3(0f, 0.84f, 0.50f);
            CreateBox("ChestLid", lidPivot.transform, new Vector3(0f, 0.16f, -0.50f), new Vector3(1.62f, 0.34f, 1.12f), matGold, false);

            var lightGo = new GameObject("ChestGlow");
            lightGo.transform.SetParent(chest.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = Palette.AccentGold;
            l.intensity = 4.8f;
            l.range = 8.5f;

            WeaponKind[] funWeapons = legendaryOnly
                ? new[]
                {
                    WeaponKind.ThunderFishKing,
                    WeaponKind.OrbitalStarCannon,
                    WeaponKind.FrostBoomerang,
                    WeaponKind.GatlingBubble
                }
                : new[]
                {
                    WeaponKind.SaltedFishCannon,
                    WeaponKind.BounceBubbleGun,
                    WeaponKind.LaserBanana,
                    WeaponKind.JadeStaff,
                    WeaponKind.ThunderFishKing,
                    WeaponKind.GatlingBubble,
                    WeaponKind.FrostBoomerang,
                    WeaponKind.OrbitalStarCannon
                };
            WeaponKind rolled = funWeapons[UnityEngine.Random.Range(0, funWeapons.Length)];

            var inter = chest.AddComponent<DungeonInteractable>();
            inter.Initialize(InteractableKind.TreasureChest, heroTransform, lidPivot.transform, 0, rolled);
        }

        private void BuildBloodAltar(Transform roomRoot, Vector3 localPos)
        {
            var altar = new GameObject("BloodAltar");
            altar.transform.SetParent(roomRoot, false);
            altar.transform.localPosition = localPos;

            Material baseMat = matAltarCrimson != null ? matAltarCrimson : _curTrim;
            Material glowMat = matAltarGlow != null ? matAltarGlow : matDoorLocked;

            CreateBox("BaseStep", altar.transform, new Vector3(0f, 0.16f, 0f), new Vector3(2.2f, 0.32f, 2.2f), _curTrim, true);
            CreateBox("Pedestal", altar.transform, new Vector3(0f, 0.68f, 0f), new Vector3(1.45f, 0.72f, 1.45f), baseMat, true);
            var crystal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crystal.name = "BloodCrystal";
            crystal.transform.SetParent(altar.transform, false);
            crystal.transform.localPosition = new Vector3(0f, 1.28f, 0f);
            crystal.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            crystal.transform.localScale = new Vector3(0.54f, 0.54f, 0.54f);
            crystal.GetComponent<MeshRenderer>().sharedMaterial = glowMat;
            Destroy(crystal.GetComponent<Collider>());

            var lightGo = new GameObject("AltarLight");
            lightGo.transform.SetParent(altar.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = Palette.AltarGlow;
            l.intensity = 5.0f;
            l.range = 8.5f;

            var inter = altar.AddComponent<DungeonInteractable>();
            inter.Initialize(InteractableKind.BloodAltar, heroTransform, crystal.transform, 0, WeaponKind.ThunderFishKing);
        }

        private void BuildFortuneGacha(DungeonRoomNode room, Transform roomRoot, Vector3 localPos)
        {
            var gacha = new GameObject("FortuneGacha");
            gacha.transform.SetParent(roomRoot, false);
            gacha.transform.localPosition = localPos;

            Material glassMat = matGachaGlass != null ? matGachaGlass : matRuneGlow;
            CreateBox("MachineBase", gacha.transform, new Vector3(0f, 0.52f, 0f), new Vector3(1.40f, 1.04f, 1.32f), matGold, true);
            CreateBox("CoinSlot", gacha.transform, new Vector3(0f, 0.62f, -0.68f), new Vector3(0.52f, 0.24f, 0.08f), _curWall, false);
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "GachaDome";
            dome.transform.SetParent(gacha.transform, false);
            dome.transform.localPosition = new Vector3(0f, 1.38f, 0f);
            dome.transform.localScale = new Vector3(1.12f, 1.02f, 1.12f);
            dome.GetComponent<MeshRenderer>().sharedMaterial = glassMat;
            Destroy(dome.GetComponent<Collider>());

            var lightGo = new GameObject("GachaLight");
            lightGo.transform.SetParent(gacha.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 2.0f, 0f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = Palette.GachaGold;
            l.intensity = 4.5f;
            l.range = 8.0f;

            var inter = gacha.AddComponent<DungeonInteractable>();
            inter.Initialize(InteractableKind.FortuneGacha, heroTransform, dome.transform, 8, WeaponKind.OrbitalStarCannon, () =>
            {
                SpawnEnemyInRoom(room, EnemyArchetype.BombSlime, room.WorldCenter + new Vector3(-2.4f, 0f, -1.6f));
                SpawnEnemyInRoom(room, EnemyArchetype.BombSlime, room.WorldCenter + new Vector3( 2.4f, 0f, -1.6f));
            });
        }

        private void SpawnSpikeTrap(Transform roomRoot, Vector3 localPos, float phaseOffset)
        {
            var trapGo = new GameObject("FloorSpikeTrap");
            trapGo.transform.SetParent(roomRoot, false);
            trapGo.transform.localPosition = localPos;
            var trap = trapGo.AddComponent<FloorSpikeTrap>();
            trap.Initialize(
                heroTransform, heroStats,
                matTrapMetal != null ? matTrapMetal : matTorchMetal,
                matTrapSpike != null ? matTrapSpike : matGold,
                matTelegraph != null ? matTelegraph : matDoorLocked,
                phaseOffset);
        }

        private void BuildShopPedestals(Transform roomRoot)
        {
            WeaponKind[] shopWeapons =
            {
                WeaponKind.SaltedFishCannon,
                WeaponKind.BounceBubbleGun,
                WeaponKind.LaserBanana,
                WeaponKind.JadeStaff,
                WeaponKind.ThunderFishKing,
                WeaponKind.GatlingBubble,
                WeaponKind.FrostBoomerang,
                WeaponKind.OrbitalStarCannon
            };
            WeaponKind rareWeapon = shopWeapons[UnityEngine.Random.Range(0, shopWeapons.Length)];

            CreateShopPedestal(roomRoot, "Shop_Heal", new Vector3(-4.2f, 0f, 0.6f), InteractableKind.ShopHealPotion, 6, matHealGlow, WeaponKind.ArcanePistol);
            CreateShopPedestal(roomRoot, "Shop_Power", new Vector3(0.0f, 0f, 1.2f), InteractableKind.ShopPowerCrystal, 10, matFlameOuter, WeaponKind.ArcanePistol);
            CreateShopPedestal(roomRoot, "Shop_Weapon", new Vector3(4.2f, 0f, 0.6f), InteractableKind.ShopWeaponStand, 10, matPortalViolet, rareWeapon);
        }

        private void CreateShopPedestal(Transform parent, string name, Vector3 pos, InteractableKind kind, int cost, Material orbMat, WeaponKind wep)
        {
            var stand = new GameObject(name);
            stand.transform.SetParent(parent, false);
            stand.transform.localPosition = pos;

            CreateBox("Plinth", stand.transform, new Vector3(0f, 0.36f, 0f), new Vector3(1.45f, 0.72f, 1.45f), matPropStone, true);
            CreateBox("TopTrim", stand.transform, new Vector3(0f, 0.74f, 0f), new Vector3(1.60f, 0.14f, 1.60f), _curTrim, false);

            var display = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            display.name = "ItemDisplay";
            display.transform.SetParent(stand.transform, false);
            display.transform.localPosition = new Vector3(0f, 1.20f, 0f);
            display.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
            display.GetComponent<MeshRenderer>().sharedMaterial = orbMat;
            var col = display.GetComponent<Collider>();
            if (col != null) Destroy(col);

            var inter = stand.AddComponent<DungeonInteractable>();
            inter.Initialize(kind, heroTransform, display.transform, cost, wep);
        }

        private void SpawnNextFloorPortal(DungeonRoomNode bossRoom)
        {
            var portal = new GameObject("NextFloorPortal");
            portal.transform.SetParent(bossRoom.RootObj.transform, false);
            portal.transform.localPosition = new Vector3(0f, 0f, 0f);

            var spinner = new GameObject("PortalVortex");
            spinner.transform.SetParent(portal.transform, false);
            spinner.transform.localPosition = new Vector3(0f, 0.16f, 0f);

            CreateBox("RingOuter", spinner.transform, Vector3.zero, new Vector3(2.4f, 0.14f, 2.4f), matPortalViolet, false);
            var ringInner = CreateBox("RingInner", spinner.transform, new Vector3(0f, 0.08f, 0f), new Vector3(1.6f, 0.18f, 1.6f), matRuneGlow, false);
            ringInner.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

            var lightGo = new GameObject("PortalLight");
            lightGo.transform.SetParent(portal.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            var pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = Palette.PortalViolet;
            pt.intensity = 6f;
            pt.range = 10f;

            var inter = portal.AddComponent<DungeonInteractable>();
            inter.Initialize(InteractableKind.NextFloorPortal, heroTransform, spinner.transform, 0, WeaponKind.ArcanePistol, GoToNextFloor);
        }

        private void SetRoomDoorsLocked(DungeonRoomNode room, bool locked)
        {
            Material mat = locked ? matDoorLocked : matDoorOpen;
            for (int i = 0; i < room.DoorThresholds.Count; i++)
                if (room.DoorThresholds[i] != null && mat != null)
                    room.DoorThresholds[i].sharedMaterial = mat;

            for (int i = 0; i < room.DoorBarriers.Count; i++)
                if (room.DoorBarriers[i] != null)
                    room.DoorBarriers[i].SetActive(locked);
        }

        private static EnemyArchetype[] GetRosterForRoom(DungeonRoomNode room, int wave, StageInfo stage, DifficultyConfig diff)
        {
            var list = new List<EnemyArchetype>();
            if (room.Type == DungeonRoomType.Boss)
            {
                if (stage.BiomeIndex == 1)
                {
                    list.Add(EnemyArchetype.MagmaTitan);
                    list.Add(EnemyArchetype.BombSlime);
                    list.Add(EnemyArchetype.LaserEye);
                    if (diff.ExtraEnemiesPerWave >= 1) list.Add(EnemyArchetype.HealerShaman);
                }
                else if (stage.BiomeIndex == 2)
                {
                    list.Add(EnemyArchetype.AstralArchmage);
                    list.Add(EnemyArchetype.LaserEye);
                    list.Add(EnemyArchetype.HealerShaman);
                    list.Add(EnemyArchetype.BombSlime);
                    if (diff.ExtraEnemiesPerWave >= 1) list.Add(EnemyArchetype.ArcaneMage);
                }
                else if (stage.BiomeIndex == 3)
                {
                    list.Add(EnemyArchetype.CryoMechaLord);
                    list.Add(EnemyArchetype.LaserEye);
                    list.Add(EnemyArchetype.BombSlime);
                    if (diff.ExtraEnemiesPerWave >= 1) list.Add(EnemyArchetype.HealerShaman);
                }
                else
                {
                    list.Add(EnemyArchetype.KingSlime);
                    list.Add(EnemyArchetype.BombSlime);
                    list.Add(EnemyArchetype.HealerShaman);
                    if (diff.ExtraEnemiesPerWave >= 1) list.Add(EnemyArchetype.ArcaneMage);
                }
                return list.ToArray();
            }

            if (room.Type == DungeonRoomType.Trial)
            {
                if (wave == 1)
                    list.AddRange(new[] { EnemyArchetype.BeetleCharger, EnemyArchetype.LaserEye, EnemyArchetype.BombSlime, EnemyArchetype.HealerShaman });
                else
                    list.AddRange(new[] { EnemyArchetype.LaserEye, EnemyArchetype.BeetleCharger, EnemyArchetype.BombSlime, EnemyArchetype.HealerShaman, EnemyArchetype.ArcaneMage });
                return list.ToArray();
            }

            if (stage.BiomeIndex == 1) // Magma Forge
            {
                if (wave == 1)
                    list.AddRange(new[] { EnemyArchetype.BeetleCharger, EnemyArchetype.BombSlime, EnemyArchetype.LaserEye, EnemyArchetype.ArcaneMage });
                else
                    list.AddRange(new[] { EnemyArchetype.BeetleCharger, EnemyArchetype.LaserEye, EnemyArchetype.HealerShaman, EnemyArchetype.BombSlime, EnemyArchetype.ArcaneMage });
            }
            else if (stage.BiomeIndex == 2) // Astral Sanctum
            {
                if (wave == 1)
                    list.AddRange(new[] { EnemyArchetype.ArcaneMage, EnemyArchetype.LaserEye, EnemyArchetype.HealerShaman, EnemyArchetype.BombSlime });
                else
                    list.AddRange(new[] { EnemyArchetype.LaserEye, EnemyArchetype.LaserEye, EnemyArchetype.HealerShaman, EnemyArchetype.BeetleCharger, EnemyArchetype.BombSlime });
            }
            else if (stage.BiomeIndex == 3) // Frost Clockwork
            {
                if (wave == 1)
                    list.AddRange(new[] { EnemyArchetype.LaserEye, EnemyArchetype.BeetleCharger, EnemyArchetype.BombSlime, EnemyArchetype.ArcaneMage });
                else
                    list.AddRange(new[] { EnemyArchetype.LaserEye, EnemyArchetype.HealerShaman, EnemyArchetype.BeetleCharger, EnemyArchetype.BombSlime, EnemyArchetype.LaserEye });
            }
            else // Crypt of Slimes
            {
                if (wave == 1)
                    list.AddRange(new[] { EnemyArchetype.SlimeHopper, EnemyArchetype.SlimeHopper, EnemyArchetype.BombSlime, EnemyArchetype.ArcaneMage });
                else
                    list.AddRange(new[] { EnemyArchetype.SlimeHopper, EnemyArchetype.BombSlime, EnemyArchetype.HealerShaman, EnemyArchetype.ArcaneMage, EnemyArchetype.BeetleCharger });
            }

            // Difficulty scaling adds extra special enemies per wave!
            EnemyArchetype[] extras = { EnemyArchetype.BombSlime, EnemyArchetype.LaserEye, EnemyArchetype.HealerShaman, EnemyArchetype.BeetleCharger };
            for (int e = 0; e < diff.ExtraEnemiesPerWave; e++)
                list.Add(extras[(e + stage.BiomeIndex + wave) % extras.Length]);

            return list.ToArray();
        }

        private Vector3[] PickRoomSpawnPoints(Vector3 roomCenter, int count, bool isBossRoom = false)
        {
            Vector3[] offsets =
            {
                new Vector3(-7.0f, 0f,  3.8f),
                new Vector3( 7.0f, 0f,  3.8f),
                new Vector3( 0.0f, 0f,  4.4f),
                new Vector3(-7.4f, 0f,  0.0f),
                new Vector3( 7.4f, 0f,  0.0f),
                new Vector3(-6.8f, 0f, -4.0f),
                new Vector3( 6.8f, 0f, -4.0f),
                new Vector3(-3.6f, 0f,  4.6f),
                new Vector3( 3.6f, 0f,  4.6f),
                new Vector3( 0.0f, 0f, -4.8f)
            };

            var pool = new List<Vector3>(offsets);
            var chosen = new Vector3[count];
            Vector3 heroPos = heroTransform != null ? heroTransform.position : roomCenter;

            int startIdx = 0;
            if (isBossRoom && count > 0)
            {
                // Always stage the chapter Boss grandly at center-north of the sanctum!
                chosen[0] = roomCenter + new Vector3(0f, 0f, 2.2f);
                startIdx = 1;
            }

            for (int i = startIdx; i < count; i++)
            {
                int bestIdx = 0;
                float bestScore = -1f;
                for (int c = 0; c < pool.Count; c++)
                {
                    Vector3 worldPt = roomCenter + pool[c];
                    float score = Vector3.Distance(worldPt, heroPos) + UnityEngine.Random.Range(0f, 3.5f);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestIdx = c;
                    }
                }
                chosen[i] = roomCenter + pool[bestIdx];
                pool.RemoveAt(bestIdx);
            }
            return chosen;
        }

        private void BuildFloorInlay(Transform parent, Material cornerMat)
        {
            CreateBox("InlayN", parent, new Vector3(0f, 0.012f, 2.45f), new Vector3(5.1f, 0.024f, 0.16f), _curTrim, false);
            CreateBox("InlayS", parent, new Vector3(0f, 0.012f, -2.45f), new Vector3(5.1f, 0.024f, 0.16f), _curTrim, false);
            CreateBox("InlayE", parent, new Vector3(2.45f, 0.012f, 0f), new Vector3(0.16f, 0.024f, 5.1f), _curTrim, false);
            CreateBox("InlayW", parent, new Vector3(-2.45f, 0.012f, 0f), new Vector3(0.16f, 0.024f, 5.1f), _curTrim, false);
            Vector3[] cs = { new Vector3(-2.45f, 0.02f, -2.45f), new Vector3(2.45f, 0.02f, -2.45f), new Vector3(-2.45f, 0.02f, 2.45f), new Vector3(2.45f, 0.02f, 2.45f) };
            for (int i = 0; i < cs.Length; i++)
                CreateBox($"Rune_{i}", parent, cs[i], new Vector3(0.38f, 0.045f, 0.38f), cornerMat, false);

            // Rotating glowing arcane magic-circle decal in the heart of every room!
            if (_curMagicCircleMat != null)
            {
                var decal = GameObject.CreatePrimitive(PrimitiveType.Quad);
                decal.name = "MagicCircleDecal";
                decal.transform.SetParent(parent, false);
                decal.transform.localPosition = new Vector3(0f, 0.018f, 0f);
                decal.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                decal.transform.localScale = new Vector3(4.8f, 4.8f, 1f);
                var mr = decal.GetComponent<MeshRenderer>();
                mr.sharedMaterial = _curMagicCircleMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                var col = decal.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }
        }

        private void BuildWallBannersAndButtresses(Transform parent)
        {
            float zWall = RoomHalfD - 0.05f;
            float[] buttressXs = { -7.6f, 7.6f };
            for (int i = 0; i < buttressXs.Length; i++)
                CreateBox($"WallButtress_{i}", parent, new Vector3(buttressXs[i], 1.55f, zWall), new Vector3(0.85f, 3.1f, 0.56f), _curTrim, false);

            float[] bannerXs = { -5.5f, 5.5f };
            for (int i = 0; i < bannerXs.Length; i++)
            {
                var b = new GameObject($"HangingBanner_{i}");
                b.transform.SetParent(parent, false);
                b.transform.localPosition = new Vector3(bannerXs[i], 2.55f, RoomHalfD - 0.14f);
                CreateBox("CrossBar", b.transform, new Vector3(0f, 0.05f, 0f), new Vector3(1.12f, 0.10f, 0.14f), matGold, false);
                CreateBox("Cloth", b.transform, new Vector3(0f, -0.68f, -0.02f), new Vector3(0.86f, 1.38f, 0.06f), _curBannerMat, false);
                CreateBox("TrimBottom", b.transform, new Vector3(0f, -1.36f, -0.03f), new Vector3(0.92f, 0.12f, 0.08f), matGold, false);
            }
        }

        private void BuildBrazier(Transform parent, Vector3 localPos)
        {
            var br = new GameObject("StandingBrazier");
            br.transform.SetParent(parent, false);
            br.transform.localPosition = localPos;
            CreateBox("Base", br.transform, new Vector3(0f, 0.12f, 0f), new Vector3(1.05f, 0.24f, 1.05f), _curTrim, true);
            CreateBox("Stem", br.transform, new Vector3(0f, 0.58f, 0f), new Vector3(0.46f, 0.72f, 0.46f), matTorchMetal, false);
            CreateBox("Bowl", br.transform, new Vector3(0f, 1.02f, 0f), new Vector3(0.96f, 0.26f, 0.96f), matTorchMetal, false);

            var ember = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ember.name = "EmberCore";
            ember.transform.SetParent(br.transform, false);
            ember.transform.localPosition = new Vector3(0f, 1.24f, 0f);
            ember.transform.localScale = new Vector3(0.56f, 0.44f, 0.56f);
            ember.GetComponent<MeshRenderer>().sharedMaterial = _curFlame;
            Destroy(ember.GetComponent<Collider>());

            var lightGo = new GameObject("BrazierLight");
            lightGo.transform.SetParent(br.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.75f, 0f);
            var pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = _curTorchLightCol;
            pt.intensity = 4.2f;
            pt.range = 9.5f;

            br.AddComponent<TorchFlicker>().Bind(pt, ember.transform, 4.2f);
        }

        private void BuildPillar(Transform parent, Vector3 localPos)
        {
            var p = new GameObject("CoverPillar");
            p.transform.SetParent(parent, false);
            p.transform.localPosition = localPos;
            var col = p.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.1f, 0f);
            col.size = new Vector3(1.56f, 2.2f, 1.56f);

            // Multi-tiered carved dungeon pillar silhouette
            CreateBox("PlinthBottom", p.transform, new Vector3(0f, 0.11f, 0f), new Vector3(1.62f, 0.22f, 1.62f), _curTrim, false);
            CreateBox("PlinthTop", p.transform, new Vector3(0f, 0.29f, 0f), new Vector3(1.38f, 0.16f, 1.38f), _curTrim, false);
            CreateBox("Shaft", p.transform, new Vector3(0f, 1.10f, 0f), new Vector3(1.12f, 1.52f, 1.12f), _currentStage.BiomeIndex == 0 ? matPropStone : _curWall, false);
            CreateBox("RuneBelt", p.transform, new Vector3(0f, 1.12f, 0f), new Vector3(1.22f, 0.16f, 1.22f), _curAccent, false);
            CreateBox("CapBottom", p.transform, new Vector3(0f, 1.93f, 0f), new Vector3(1.36f, 0.16f, 1.36f), _curTrim, false);
            CreateBox("CapTop", p.transform, new Vector3(0f, 2.11f, 0f), new Vector3(1.56f, 0.22f, 1.56f), _curTrim, false);

            // Biome accent detail on pillars (moss in Crypt, ember in Magma, shard in Astral, brass gear crystal in Frost)
            Material detailMat = _currentStage.BiomeIndex == 0 ? matPropMoss : _curAccent;
            if (_currentStage.BiomeIndex == 2 || _currentStage.BiomeIndex == 3)
            {
                var shard = CreateBox(_currentStage.BiomeIndex == 3 ? "FrostCrystal" : "AstralShard", p.transform, new Vector3(0f, 2.52f, 0f), new Vector3(0.32f, 0.42f, 0.32f), detailMat, false);
                shard.transform.localRotation = Quaternion.Euler(25f, 45f, 0f);
            }
            else
            {
                CreateBox("BiomeAccent", p.transform, new Vector3(0.46f, 0.44f, -0.46f), new Vector3(0.40f, 0.26f, 0.40f), detailMat, false);
            }
        }

        private void BuildCratePair(Transform parent, Vector3 localPos)
        {
            var g = new GameObject("Crates");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            var c1 = CreateBox("CrateA", g.transform, new Vector3(0f, 0.44f, 0f), new Vector3(0.88f, 0.88f, 0.88f), matPropWood, true);
            c1.transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
            var c2 = CreateBox("CrateB", g.transform, new Vector3(0.92f, 0.36f, 0.14f), new Vector3(0.72f, 0.72f, 0.72f), matPropWood, true);
            c2.transform.localRotation = Quaternion.Euler(0f, -18f, 0f);
        }

        private void BuildTorch(Transform parent, Vector3 localPos, Vector3 inward)
        {
            var t = new GameObject("WallTorch");
            t.transform.SetParent(parent, false);
            t.transform.localPosition = localPos;
            CreateBox("Bracket", t.transform, inward * 0.45f, new Vector3(0.16f, 0.16f, 0.38f), matTorchMetal, false);
            var cup = inward + new Vector3(0f, 0.08f, 0f);
            CreateBox("Cup", t.transform, cup, new Vector3(0.24f, 0.28f, 0.24f), matTorchMetal, false);

            var flame = new GameObject("Flame");
            flame.transform.SetParent(t.transform, false);
            flame.transform.localPosition = cup + new Vector3(0f, 0.24f, 0f);
            var outer = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            outer.transform.SetParent(flame.transform, false);
            outer.transform.localScale = new Vector3(0.26f, 0.38f, 0.26f);
            outer.GetComponent<MeshRenderer>().sharedMaterial = _curFlame;
            Destroy(outer.GetComponent<Collider>());

            var lightGo = new GameObject("TorchLight");
            lightGo.transform.SetParent(t.transform, false);
            lightGo.transform.localPosition = cup + new Vector3(0f, 0.35f, 0f) + inward * 0.4f;
            var pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = _curTorchLightCol;
            pt.intensity = 5.4f;
            pt.range = 12f;

            t.AddComponent<TorchFlicker>().Bind(pt, flame.transform, 5.4f);
        }

        private void ClearExistingEnemies()
        {
            for (int i = WaveArenaManager.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                if (WaveArenaManager.ActiveEnemies[i] != null)
                    Destroy(WaveArenaManager.ActiveEnemies[i].gameObject);
            }
            WaveArenaManager.ActiveEnemies.Clear();
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }
            return go;
        }
    }
}
