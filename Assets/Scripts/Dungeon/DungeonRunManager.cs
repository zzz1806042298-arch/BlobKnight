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
        Boss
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
    /// Procedural multi-room 3D Soul Knight dungeon builder and encounter orchestrator:
    /// builds 5 physically connected chambers (Start, Treasure Chest, Combat Arena, Dungeon Shop, Boss Sanctum)
    /// linked by walkable stone corridors, drives room lock-on-entry combat, 3-choice buff pops, and endless floors!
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

        [Header("Architecture Materials")]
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

        private readonly Dictionary<Vector2Int, DungeonRoomNode> _rooms = new Dictionary<Vector2Int, DungeonRoomNode>();
        private GameObject _floorContainer;
        private DungeonRoomNode _activeRoom;
        private bool _spawningWave;

        public IReadOnlyDictionary<Vector2Int, DungeonRoomNode> Rooms => _rooms;
        public DungeonRoomNode ActiveRoom => _activeRoom;

        public event Action MinimapChanged;
        public event Action<string> BannerAnnounced;

        public void ConfigureMaterials(
            Transform hero, HeroStats stats,
            Material floor, Material outerVoid, Material wall, Material wallTop, Material wallTrim,
            Material propStone, Material propMoss, Material propWood, Material torchMetal,
            Material flameOuter, Material flameCore, Material runeGlow, Material doorOpen, Material doorLocked,
            Material slime, Material mage, Material charger, Material boss,
            Material eyeDark, Material eyeGlow, Material gold, Material telegraph,
            Material hpBg, Material hpFill, Material chestWood, Material healGlow, Material portalViolet)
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

            // Hide legacy static single-room prefab if present in scene so our multi-room layout takes over seamlessly
            var staticRoom = GameObject.Find("DungeonRoom_Start");
            if (staticRoom != null)
                staticRoom.SetActive(false);

            BuildFloorDungeon(1);
        }

        private void Update()
        {
            if (heroTransform == null || GameLoop.Instance == null || GameLoop.Instance.State != RunState.Running)
                return;

            DungeonRoomNode inside = FindRoomContaining(heroTransform.position);
            if (inside != null && inside != _activeRoom)
            {
                EnterRoom(inside);
            }
        }

        public void GoToNextFloor()
        {
            GameLoop.Instance?.AdvanceToNextFloor();
            int nextFloor = GameLoop.Instance != null ? GameLoop.Instance.CurrentFloor : 2;
            BuildFloorDungeon(nextFloor);
            BannerAnnounced?.Invoke($"第 {nextFloor} 层地牢开启 — 怪物更强了!");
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

            _floorContainer = new GameObject($"DungeonFloor_{floorNumber}");

            // Randomize left/right mirror of side rooms (Treasure & Shop) each run for roguelike variety!
            int treasureSide = UnityEngine.Random.value < 0.5f ? 1 : -1;
            int shopSide = -treasureSide;

            AddRoomNode(new Vector2Int(0, 0), DungeonRoomType.Start, "出生大厅", 0);
            AddRoomNode(new Vector2Int(treasureSide, 0), DungeonRoomType.Treasure, "黄金宝箱房", 0);
            AddRoomNode(new Vector2Int(0, 1), DungeonRoomType.Combat, "史莱姆巢穴", 2);
            AddRoomNode(new Vector2Int(shopSide, 1), DungeonRoomType.Shop, "地牢神秘商店", 0);
            AddRoomNode(new Vector2Int(0, 2), DungeonRoomType.Boss, "史莱姆大王殿堂", 1);

            // Large dark void plane underneath whole floor
            CreateBox("FloorOuterVoid", _floorContainer.transform, new Vector3(0f, -0.58f, SpacingZ), new Vector3(140f, 0.4f, 120f), matOuterVoid, false);

            // Build each physical 3D room & connecting corridors
            foreach (var kvp in _rooms)
                BuildRoomGeometry(kvp.Value);

            BuildCorridor(new Vector2Int(0, 0), new Vector2Int(treasureSide, 0));
            BuildCorridor(new Vector2Int(0, 0), new Vector2Int(0, 1));
            BuildCorridor(new Vector2Int(0, 1), new Vector2Int(shopSide, 1));
            BuildCorridor(new Vector2Int(0, 1), new Vector2Int(0, 2));

            // Place hero cleanly in center of Start Room (0, 0)
            if (heroTransform != null)
            {
                var cc = heroTransform.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                heroTransform.position = new Vector3(0f, 0f, -0.5f);
                heroTransform.rotation = Quaternion.Euler(0f, 162f, 0f);
                if (cc != null) cc.enabled = true;
            }

            EnterRoom(_rooms[new Vector2Int(0, 0)]);
            GameLoop.Instance?.SetGoalText($"第 {floorNumber} 层 · 探索宝箱房或北上清怪击败大王!");
            MinimapChanged?.Invoke();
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
                Cleared = type == DungeonRoomType.Start || type == DungeonRoomType.Treasure || type == DungeonRoomType.Shop,
                TotalWaves = waves
            };
            _rooms[grid] = node;
        }

        private DungeonRoomNode FindRoomContaining(Vector3 pos)
        {
            foreach (var kvp in _rooms)
            {
                Vector3 c = kvp.Value.WorldCenter;
                // Slightly inset detection box so room combat locks only once hero is genuinely inside the chamber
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

            int floor = GameLoop.Instance != null ? GameLoop.Instance.CurrentFloor : 1;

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
                        GameLoop.Instance?.SetGoalText($"第 {floor} 层 · {room.DisplayName} — 按 [E] 开启免费神器宝箱!");
                        break;
                    case DungeonRoomType.Shop:
                        GameLoop.Instance?.SetGoalText($"第 {floor} 层 · {room.DisplayName} — 按 [E] 用金币买补给或神器!");
                        break;
                    case DungeonRoomType.Start:
                        GameLoop.Instance?.SetGoalText($"第 {floor} 层 · 出生大厅 — 去侧室开宝箱，或北上迎战!");
                        break;
                    default:
                        GameLoop.Instance?.SetGoalText($"第 {floor} 层 · {room.DisplayName} (已清空) — 继续前进!");
                        break;
                }
            }
        }

        private IEnumerator SpawnRoomWave(DungeonRoomNode room, int waveNum)
        {
            _spawningWave = true;
            room.CurrentWave = waveNum;

            int floor = GameLoop.Instance != null ? GameLoop.Instance.CurrentFloor : 1;
            EnemyArchetype[] roster = GetRosterForRoom(room.Type, waveNum, floor);
            Vector3[] spawnPoints = PickRoomSpawnPoints(room.WorldCenter, roster.Length);

            if (room.Type == DungeonRoomType.Boss)
            {
                BannerAnnounced?.Invoke($"第 {floor} 层 Boss — 皇冠史莱姆大王降临!");
                GameLoop.Instance?.SetGoalText($"第 {floor} 层 Boss 战 · 击败史莱姆大王! (剩余 {roster.Length})");
            }
            else
            {
                BannerAnnounced?.Invoke($"{room.DisplayName} · 第 {waveNum}/{room.TotalWaves} 波!");
                GameLoop.Instance?.SetGoalText($"第 {floor} 层 · {room.DisplayName} ({waveNum}/{room.TotalWaves} 波) · 剩余 {roster.Length}");
            }

            CombatAudio.Instance?.PlayUiClick();

            var telegraphs = new List<GameObject>(roster.Length);
            for (int i = 0; i < roster.Length; i++)
            {
                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "SpawnTelegraph";
                ring.transform.position = new Vector3(spawnPoints[i].x, 0.04f, spawnPoints[i].z);
                float r = roster[i] == EnemyArchetype.KingSlime ? 1.85f : 1.05f;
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
                    float baseR = roster[i] == EnemyArchetype.KingSlime ? 1.85f : 1.05f;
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

            for (int i = 0; i < roster.Length; i++)
                SpawnEnemyInRoom(room, roster[i], spawnPoints[i]);

            _spawningWave = false;
            UpdateCombatGoalText(room);
        }

        private void SpawnEnemyInRoom(DungeonRoomNode room, EnemyArchetype type, Vector3 pos)
        {
            var go = new GameObject($"Enemy_{type}");
            go.transform.SetParent(_floorContainer.transform, true);
            go.transform.position = pos;
            go.AddComponent<CharacterController>();
            var enemy = go.AddComponent<EnemyBase>();
            enemy.Initialize(
                type, heroTransform, heroStats,
                matSlime, matMage, matCharger, matBoss,
                matEyeDark, matEyeGlow, matGold, matTelegraph,
                matHpBg, matHpFill);

            enemy.Died += dead => HandleRoomEnemyDied(room, dead);
            WaveArenaManager.ActiveEnemies.Add(enemy);
            CombatPoolManager.Instance?.PlayHitSparks(pos + new Vector3(0f, 0.6f, 0f), Palette.TelegraphRed, 8);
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
                // Room cleared!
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
                else
                {
                    // Pop exciting 3-choice Roguelike Buff Card screen!
                    StartCoroutine(OpenBuffAfterMoment());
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

        private IEnumerator OpenBuffAfterMoment()
        {
            BannerAnnounced?.Invoke("房间清空! 选择一项肉鸽强化天赋!");
            yield return new WaitForSeconds(0.75f);
            if (GameLoop.Instance != null && GameLoop.Instance.State == RunState.Running)
                GameLoop.Instance.TriggerBuffSelection();
        }

        private IEnumerator CelebrateBossVictory()
        {
            BannerAnnounced?.Invoke("皇冠史莱姆大王已被击败! 传送门已开启!");
            yield return new WaitForSeconds(1.1f);
            GameLoop.Instance?.Win();
        }

        private void UpdateCombatGoalText(DungeonRoomNode room)
        {
            int floor = GameLoop.Instance != null ? GameLoop.Instance.CurrentFloor : 1;
            int left = WaveArenaManager.ActiveEnemies.Count;
            if (room.Type == DungeonRoomType.Boss)
                GameLoop.Instance?.SetGoalText($"第 {floor} 层 Boss 战 · 剩余敌人: {left}");
            else
                GameLoop.Instance?.SetGoalText($"第 {floor} 层 · {room.DisplayName} ({room.CurrentWave}/{room.TotalWaves}) · 剩余: {left}");
        }

        private void BuildRoomGeometry(DungeonRoomNode room)
        {
            var rGo = new GameObject($"Room_{room.Type}_{room.GridPos.x}_{room.GridPos.y}");
            rGo.transform.SetParent(_floorContainer.transform, false);
            rGo.transform.position = room.WorldCenter;
            room.RootObj = rGo;

            // Floor slab
            CreateBox("Floor", rGo.transform, new Vector3(0f, -0.25f, 0f), new Vector3(RoomHalfW * 2f + 1.0f, 0.5f, RoomHalfD * 2f + 1.0f), matFloor, true);

            // Room-themed center floor inlay
            Material accentMat = room.Type == DungeonRoomType.Treasure ? matGold
                : room.Type == DungeonRoomType.Shop ? matRuneGlow
                : room.Type == DungeonRoomType.Boss ? matDoorLocked
                : matRuneGlow;
            BuildFloorInlay(rGo.transform, accentMat);

            // Check neighbor rooms to decide which walls have open archways vs solid walls
            bool hasN = _rooms.ContainsKey(room.GridPos + Vector2Int.up);
            bool hasS = _rooms.ContainsKey(room.GridPos + Vector2Int.down);
            bool hasE = _rooms.ContainsKey(room.GridPos + Vector2Int.right);
            bool hasW = _rooms.ContainsKey(room.GridPos + Vector2Int.left);

            BuildWallSide(room, "Wall_North", new Vector3(0f, 0f, RoomHalfD + WallThick * 0.5f), RoomHalfW * 2f + WallThick * 2f, 3.1f, true, hasN);
            BuildWallSide(room, "Wall_South", new Vector3(0f, 0f, -(RoomHalfD + WallThick * 0.5f)), RoomHalfW * 2f + WallThick * 2f, 1.15f, true, hasS);
            BuildWallSide(room, "Wall_West", new Vector3(-(RoomHalfW + WallThick * 0.5f), 0f, 0f), RoomHalfD * 2f, 2.55f, false, hasW);
            BuildWallSide(room, "Wall_East", new Vector3(RoomHalfW + WallThick * 0.5f, 0f, 0f), RoomHalfD * 2f, 2.55f, false, hasE);

            // Two warm flickering torches per room
            BuildTorch(rGo.transform, new Vector3(-3.6f, 2.0f, RoomHalfD - 0.1f), new Vector3(0f, 0f, -0.32f));
            BuildTorch(rGo.transform, new Vector3( 3.6f, 2.0f, RoomHalfD - 0.1f), new Vector3(0f, 0f, -0.32f));

            // Room-specific interior furniture / props / interactables
            switch (room.Type)
            {
                case DungeonRoomType.Start:
                    BuildPillar(rGo.transform, new Vector3(-5.8f, 0f, 3.8f));
                    BuildPillar(rGo.transform, new Vector3( 5.8f, 0f, 3.8f));
                    BuildCratePair(rGo.transform, new Vector3(-8.2f, 0f, -4.8f));
                    BuildCratePair(rGo.transform, new Vector3( 8.0f, 0f, -4.8f));
                    break;

                case DungeonRoomType.Combat:
                    BuildPillar(rGo.transform, new Vector3(-5.0f, 0f,  3.2f));
                    BuildPillar(rGo.transform, new Vector3( 5.0f, 0f,  3.2f));
                    BuildPillar(rGo.transform, new Vector3(-5.0f, 0f, -3.2f));
                    BuildPillar(rGo.transform, new Vector3( 5.0f, 0f, -3.2f));
                    BuildCratePair(rGo.transform, new Vector3(-8.2f, 0f, 5.0f));
                    BuildCratePair(rGo.transform, new Vector3( 8.0f, 0f, -5.0f));
                    break;

                case DungeonRoomType.Treasure:
                    BuildPillar(rGo.transform, new Vector3(-6.2f, 0f,  4.0f));
                    BuildPillar(rGo.transform, new Vector3( 6.2f, 0f,  4.0f));
                    BuildTreasureChest(rGo.transform);
                    break;

                case DungeonRoomType.Shop:
                    BuildShopPedestals(rGo.transform);
                    break;

                case DungeonRoomType.Boss:
                    BuildPillar(rGo.transform, new Vector3(-6.4f, 0f,  4.0f));
                    BuildPillar(rGo.transform, new Vector3( 6.4f, 0f,  4.0f));
                    BuildPillar(rGo.transform, new Vector3(-6.4f, 0f, -4.0f));
                    BuildPillar(rGo.transform, new Vector3( 6.4f, 0f, -4.0f));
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
                CreateBox("SolidWall", grp.transform, new Vector3(0f, height * 0.5f, 0f), sz, matWall, true);
                Vector3 trimSz = alongX ? new Vector3(totalLen, 0.34f, WallThick + 0.16f) : new Vector3(WallThick + 0.16f, 0.34f, totalLen);
                CreateBox("Trim", grp.transform, new Vector3(0f, 0.17f, 0f), trimSz, matWallTrim, false);
                return;
            }

            float segLen = (totalLen - DoorWidth) * 0.5f;
            float offset = DoorWidth * 0.5f + segLen * 0.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 pos = alongX ? new Vector3(side * offset, height * 0.5f, 0f) : new Vector3(0f, height * 0.5f, side * offset);
                Vector3 sz = alongX ? new Vector3(segLen, height, WallThick) : new Vector3(WallThick, height, segLen);
                CreateBox(side < 0 ? "SegA" : "SegB", grp.transform, pos, sz, matWall, true);

                Vector3 trimPos = alongX ? new Vector3(side * offset, 0.17f, 0f) : new Vector3(0f, 0.17f, side * offset);
                Vector3 trimSz = alongX ? new Vector3(segLen, 0.34f, WallThick + 0.16f) : new Vector3(WallThick + 0.16f, 0.34f, segLen);
                CreateBox(side < 0 ? "TrimA" : "TrimB", grp.transform, trimPos, trimSz, matWallTrim, false);
            }

            // Archway jambs & lintel
            float jambOff = DoorWidth * 0.5f + 0.25f;
            float jambH = height + 0.26f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 jp = alongX ? new Vector3(side * jambOff, jambH * 0.5f, 0f) : new Vector3(0f, jambH * 0.5f, side * jambOff);
                CreateBox(side < 0 ? "JambL" : "JambR", grp.transform, jp, new Vector3(0.58f, jambH, 1.28f), matWallTrim, true);
            }
            if (height > 1.8f)
            {
                Vector3 lintelSz = alongX ? new Vector3(DoorWidth + 1.2f, 0.48f, WallThick + 0.28f) : new Vector3(WallThick + 0.28f, 0.48f, DoorWidth + 1.2f);
                CreateBox("Lintel", grp.transform, new Vector3(0f, height + 0.20f, 0f), lintelSz, matWallTrim, false);
            }

            // Threshold glow strip (switches emerald <-> crimson)
            Vector3 threshSz = alongX ? new Vector3(DoorWidth, 0.05f, WallThick * 0.85f) : new Vector3(WallThick * 0.85f, 0.05f, DoorWidth);
            var thresh = CreateBox("DoorThreshold", grp.transform, new Vector3(0f, 0.025f, 0f), threshSz, matDoorOpen, false);
            room.DoorThresholds.Add(thresh.GetComponent<MeshRenderer>());

            // Combat lock physical + glowing barrier (active ONLY during room combat!)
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
                CreateBox("CorridorFloor", cor.transform, new Vector3(0f, -0.25f, 0f), new Vector3(span + 1.2f, 0.5f, DoorWidth + 1.2f), matFloor, true);
                CreateBox("CorridorWallN", cor.transform, new Vector3(0f, 1.3f, DoorWidth * 0.5f + 0.55f), new Vector3(span, 2.6f, 0.9f), matWall, true);
                CreateBox("CorridorWallS", cor.transform, new Vector3(0f, 0.55f, -(DoorWidth * 0.5f + 0.55f)), new Vector3(span, 1.1f, 0.9f), matWall, true);
            }
            else
            {
                float span = SpacingZ - RoomHalfD * 2f;
                CreateBox("CorridorFloor", cor.transform, new Vector3(0f, -0.25f, 0f), new Vector3(DoorWidth + 1.2f, 0.5f, span + 1.2f), matFloor, true);
                CreateBox("CorridorWallW", cor.transform, new Vector3(-(DoorWidth * 0.5f + 0.55f), 1.25f, 0f), new Vector3(0.9f, 2.5f, span), matWall, true);
                CreateBox("CorridorWallE", cor.transform, new Vector3(DoorWidth * 0.5f + 0.55f, 1.25f, 0f), new Vector3(0.9f, 2.5f, span), matWall, true);
            }
        }

        private void BuildTreasureChest(Transform roomRoot)
        {
            var chest = new GameObject("GoldenTreasureChest");
            chest.transform.SetParent(roomRoot, false);
            chest.transform.localPosition = new Vector3(0f, 0f, 0.4f);

            // Ornate base + golden straps
            CreateBox("ChestBase", chest.transform, new Vector3(0f, 0.42f, 0f), new Vector3(1.55f, 0.84f, 1.05f), matChestWood, true);
            CreateBox("GoldBandL", chest.transform, new Vector3(-0.48f, 0.44f, 0f), new Vector3(0.18f, 0.88f, 1.10f), matGold, false);
            CreateBox("GoldBandR", chest.transform, new Vector3( 0.48f, 0.44f, 0f), new Vector3(0.18f, 0.88f, 1.10f), matGold, false);
            CreateBox("GoldLock", chest.transform, new Vector3(0f, 0.58f, -0.54f), new Vector3(0.28f, 0.30f, 0.14f), matGold, false);

            // Hinged lid that pops open!
            var lidPivot = new GameObject("ChestLidPivot");
            lidPivot.transform.SetParent(chest.transform, false);
            lidPivot.transform.localPosition = new Vector3(0f, 0.84f, 0.50f);
            CreateBox("ChestLid", lidPivot.transform, new Vector3(0f, 0.16f, -0.50f), new Vector3(1.62f, 0.34f, 1.12f), matGold, false);

            // Warm golden spotlight glow
            var lightGo = new GameObject("ChestGlow");
            lightGo.transform.SetParent(chest.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = Palette.AccentGold;
            l.intensity = 4.8f;
            l.range = 8.5f;

            // Roll one of our 4 hilarious rare Soul Knight weapons!
            WeaponKind[] funWeapons =
            {
                WeaponKind.SaltedFishCannon,
                WeaponKind.BounceBubbleGun,
                WeaponKind.LaserBanana,
                WeaponKind.JadeStaff
            };
            WeaponKind rolled = funWeapons[UnityEngine.Random.Range(0, funWeapons.Length)];

            var inter = chest.AddComponent<DungeonInteractable>();
            inter.Initialize(InteractableKind.TreasureChest, heroTransform, lidPivot.transform, 0, rolled);
        }

        private void BuildShopPedestals(Transform roomRoot)
        {
            WeaponKind[] shopWeapons =
            {
                WeaponKind.SaltedFishCannon,
                WeaponKind.BounceBubbleGun,
                WeaponKind.LaserBanana,
                WeaponKind.JadeStaff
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
            CreateBox("TopTrim", stand.transform, new Vector3(0f, 0.74f, 0f), new Vector3(1.60f, 0.14f, 1.60f), matWallTrim, false);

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

        private static EnemyArchetype[] GetRosterForRoom(DungeonRoomType type, int wave, int floor)
        {
            if (type == DungeonRoomType.Boss)
            {
                if (floor == 1)
                    return new[] { EnemyArchetype.KingSlime, EnemyArchetype.SlimeHopper, EnemyArchetype.ArcaneMage };
                return new[] { EnemyArchetype.KingSlime, EnemyArchetype.ArcaneMage, EnemyArchetype.ArcaneMage, EnemyArchetype.BeetleCharger };
            }

            if (wave == 1)
            {
                return floor == 1
                    ? new[] { EnemyArchetype.SlimeHopper, EnemyArchetype.SlimeHopper, EnemyArchetype.SlimeHopper, EnemyArchetype.ArcaneMage }
                    : new[] { EnemyArchetype.SlimeHopper, EnemyArchetype.SlimeHopper, EnemyArchetype.ArcaneMage, EnemyArchetype.BeetleCharger, EnemyArchetype.BeetleCharger };
            }

            return new[]
            {
                EnemyArchetype.SlimeHopper,
                EnemyArchetype.ArcaneMage,
                EnemyArchetype.ArcaneMage,
                EnemyArchetype.BeetleCharger
            };
        }

        private Vector3[] PickRoomSpawnPoints(Vector3 roomCenter, int count)
        {
            Vector3[] offsets =
            {
                new Vector3(-7.4f, 0f,  4.4f),
                new Vector3( 7.4f, 0f,  4.4f),
                new Vector3( 0.0f, 0f,  5.0f),
                new Vector3(-7.6f, 0f,  0.0f),
                new Vector3( 7.6f, 0f,  0.0f),
                new Vector3(-7.0f, 0f, -4.4f),
                new Vector3( 7.0f, 0f, -4.4f)
            };

            var pool = new List<Vector3>(offsets);
            var chosen = new Vector3[count];
            Vector3 heroPos = heroTransform != null ? heroTransform.position : roomCenter;

            for (int i = 0; i < count; i++)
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
            CreateBox("InlayN", parent, new Vector3(0f, 0.012f, 2.25f), new Vector3(4.6f, 0.024f, 0.20f), matWallTrim, false);
            CreateBox("InlayS", parent, new Vector3(0f, 0.012f, -2.25f), new Vector3(4.6f, 0.024f, 0.20f), matWallTrim, false);
            CreateBox("InlayE", parent, new Vector3(2.25f, 0.012f, 0f), new Vector3(0.20f, 0.024f, 4.6f), matWallTrim, false);
            CreateBox("InlayW", parent, new Vector3(-2.25f, 0.012f, 0f), new Vector3(0.20f, 0.024f, 4.6f), matWallTrim, false);
            Vector3[] cs = { new Vector3(-2.25f, 0.02f, -2.25f), new Vector3(2.25f, 0.02f, -2.25f), new Vector3(-2.25f, 0.02f, 2.25f), new Vector3(2.25f, 0.02f, 2.25f) };
            for (int i = 0; i < cs.Length; i++)
                CreateBox($"Rune_{i}", parent, cs[i], new Vector3(0.32f, 0.04f, 0.32f), cornerMat, false);
        }

        private void BuildPillar(Transform parent, Vector3 localPos)
        {
            var p = new GameObject("CoverPillar");
            p.transform.SetParent(parent, false);
            p.transform.localPosition = localPos;
            var col = p.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.1f, 0f);
            col.size = new Vector3(1.50f, 2.2f, 1.50f);

            CreateBox("Plinth", p.transform, new Vector3(0f, 0.17f, 0f), new Vector3(1.52f, 0.34f, 1.52f), matWallTrim, false);
            CreateBox("Shaft", p.transform, new Vector3(0f, 1.08f, 0f), new Vector3(1.20f, 1.60f, 1.20f), matPropStone, false);
            CreateBox("Cap", p.transform, new Vector3(0f, 1.98f, 0f), new Vector3(1.48f, 0.26f, 1.48f), matWallTrim, false);
            CreateBox("Moss", p.transform, new Vector3(0.44f, 0.40f, -0.44f), new Vector3(0.38f, 0.22f, 0.38f), matPropMoss, false);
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
            outer.GetComponent<MeshRenderer>().sharedMaterial = matFlameOuter;
            Destroy(outer.GetComponent<Collider>());

            var lightGo = new GameObject("TorchLight");
            lightGo.transform.SetParent(t.transform, false);
            lightGo.transform.localPosition = cup + new Vector3(0f, 0.35f, 0f) + inward * 0.4f;
            var pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = Palette.AccentFire;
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
