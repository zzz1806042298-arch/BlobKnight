using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Soul Knight room wave controller: locks doorway energy barriers during combat,
    /// telegraphs enemy spawn runes, escalates through 3 distinct waves (ending with King Slime),
    /// and unlocks doors with celebratory confetti on clear.
    /// </summary>
    public class WaveArenaManager : MonoBehaviour
    {
        public static readonly List<EnemyBase> ActiveEnemies = new List<EnemyBase>();

        [Header("References")]
        [SerializeField] private Transform heroTransform;
        [SerializeField] private HeroStats heroStats;

        [Header("Materials")]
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
        [SerializeField] private Material matDoorOpen;
        [SerializeField] private Material matDoorLocked;

        private readonly List<MeshRenderer> _doorThresholds = new List<MeshRenderer>();
        private readonly List<GameObject> _doorEnergyBars = new List<GameObject>();
        private int _currentWave;
        private const int TotalWaves = 3;
        private bool _spawningWave;

        public event Action<int, int> WaveAnnounced; // waveNumber, totalWaves

        public void Configure(
            Transform hero, HeroStats stats,
            Material slime, Material mage, Material charger, Material boss,
            Material eyeDark, Material eyeGlow, Material gold, Material telegraph,
            Material hpBg, Material hpFill, Material doorOpen, Material doorLocked)
        {
            heroTransform = hero;
            heroStats = stats;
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
            matDoorOpen = doorOpen;
            matDoorLocked = doorLocked;
        }

        private void Awake()
        {
            ActiveEnemies.Clear();
        }

        private void OnEnable()
        {
            if (GameLoop.Instance != null)
                GameLoop.Instance.StateChanged += HandleRunStateChanged;
        }

        private void OnDisable()
        {
            if (GameLoop.Instance != null)
                GameLoop.Instance.StateChanged -= HandleRunStateChanged;
            ActiveEnemies.Clear();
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

            BindRoomDoors();

            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged -= HandleRunStateChanged;
                GameLoop.Instance.StateChanged += HandleRunStateChanged;
                if (GameLoop.Instance.State == RunState.Running)
                    StartCoroutine(BeginWaveSequence());
            }
        }

        private void HandleRunStateChanged(RunState state)
        {
            if (state == RunState.Running && _currentWave == 0 && !_spawningWave)
                StartCoroutine(BeginWaveSequence());
            else if (state == RunState.Won)
                SetDoorsLocked(false);
        }

        private void BindRoomDoors()
        {
            _doorThresholds.Clear();
            _doorEnergyBars.Clear();

            var room = GameObject.Find("DungeonRoom_Start");
            if (room == null) return;

            foreach (Transform wall in room.transform)
            {
                if (!wall.name.StartsWith("Wall_")) continue;
                Transform thresh = wall.Find("DoorThreshold");
                if (thresh != null && thresh.TryGetComponent(out MeshRenderer mr))
                {
                    _doorThresholds.Add(mr);

                    // Create rising laser-rune barrier bars visible while room is locked in combat
                    var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bar.name = "CombatLockBar";
                    bar.transform.SetParent(wall, false);
                    bool alongX = wall.name.Contains("North") || wall.name.Contains("South");
                    bar.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                    bar.transform.localScale = alongX ? new Vector3(3.3f, 0.35f, 0.24f) : new Vector3(0.24f, 0.35f, 3.1f);
                    if (matDoorLocked != null)
                        bar.GetComponent<MeshRenderer>().sharedMaterial = matDoorLocked;
                    var col = bar.GetComponent<Collider>();
                    if (col != null) Destroy(col);
                    bar.SetActive(false);
                    _doorEnergyBars.Add(bar);
                }
            }
        }

        private void SetDoorsLocked(bool locked)
        {
            Material mat = locked ? matDoorLocked : matDoorOpen;
            for (int i = 0; i < _doorThresholds.Count; i++)
                if (_doorThresholds[i] != null && mat != null)
                    _doorThresholds[i].sharedMaterial = mat;

            for (int i = 0; i < _doorEnergyBars.Count; i++)
                if (_doorEnergyBars[i] != null)
                    _doorEnergyBars[i].SetActive(locked);
        }

        private IEnumerator BeginWaveSequence()
        {
            yield return new WaitForSeconds(0.45f);
            SetDoorsLocked(true);
            yield return StartCoroutine(SpawnWave(1));
        }

        private IEnumerator SpawnWave(int waveNum)
        {
            _spawningWave = true;
            _currentWave = waveNum;

            EnemyArchetype[] roster = GetWaveRoster(waveNum);
            Vector3[] spawnPoints = PickSpawnPoints(roster.Length);

            GameLoop.Instance?.ReportWaveProgress(_currentWave, TotalWaves, roster.Length);
            WaveAnnounced?.Invoke(_currentWave, TotalWaves);
            CombatAudio.Instance?.PlayUiClick();

            // Glowing summoning telegraph circles on the floor so enemies never appear unfairly
            var telegraphs = new List<GameObject>(roster.Length);
            for (int i = 0; i < roster.Length; i++)
            {
                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "SpawnTelegraph";
                ring.transform.position = new Vector3(spawnPoints[i].x, 0.04f, spawnPoints[i].z);
                float r = roster[i] == EnemyArchetype.KingSlime ? 1.8f : 1.05f;
                ring.transform.localScale = new Vector3(r, 0.03f, r);
                if (matTelegraph != null) ring.GetComponent<MeshRenderer>().sharedMaterial = matTelegraph;
                var col = ring.GetComponent<Collider>();
                if (col != null) Destroy(col);
                telegraphs.Add(ring);
            }

            float elapsed = 0f;
            const float telegraphDur = 0.72f;
            while (elapsed < telegraphDur)
            {
                elapsed += Time.deltaTime;
                float pulse = 0.85f + 0.25f * Mathf.Sin(elapsed * 22f);
                for (int i = 0; i < telegraphs.Count; i++)
                {
                    if (telegraphs[i] == null) continue;
                    float baseR = roster[i] == EnemyArchetype.KingSlime ? 1.8f : 1.05f;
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

            // Spawn the wave's enemies with burst particles
            for (int i = 0; i < roster.Length; i++)
                SpawnSingleEnemy(roster[i], spawnPoints[i]);

            _spawningWave = false;
            GameLoop.Instance?.ReportWaveProgress(_currentWave, TotalWaves, ActiveEnemies.Count);
        }

        private void SpawnSingleEnemy(EnemyArchetype type, Vector3 pos)
        {
            var go = new GameObject($"Enemy_{type}");
            go.transform.position = pos;
            go.AddComponent<CharacterController>();
            var enemy = go.AddComponent<EnemyBase>();
            enemy.Initialize(
                type, heroTransform, heroStats,
                matSlime, matMage, matCharger, matBoss,
                matEyeDark, matEyeGlow, matGold, matTelegraph,
                matHpBg, matHpFill);

            enemy.Died += HandleEnemyDied;
            ActiveEnemies.Add(enemy);
            CombatPoolManager.Instance?.PlayHitSparks(pos + new Vector3(0f, 0.6f, 0f), Palette.TelegraphRed, 8);
        }

        private void HandleEnemyDied(EnemyBase enemy)
        {
            ActiveEnemies.Remove(enemy);
            GameLoop.Instance?.ReportWaveProgress(_currentWave, TotalWaves, ActiveEnemies.Count);

            if (ActiveEnemies.Count == 0 && !_spawningWave && GameLoop.Instance != null && GameLoop.Instance.State == RunState.Running)
            {
                if (_currentWave < TotalWaves)
                {
                    StartCoroutine(NextWaveAfterPause());
                }
                else
                {
                    SetDoorsLocked(false);
                    if (heroTransform != null)
                        CombatPoolManager.Instance?.PlayMilestoneConfetti(heroTransform.position);
                    CombatAudio.Instance?.PlayMilestone();
                    GameLoop.Instance.Win();
                }
            }
        }

        private IEnumerator NextWaveAfterPause()
        {
            CombatAudio.Instance?.PlayMilestone();
            if (heroTransform != null)
                CombatPoolManager.Instance?.PlayMilestoneConfetti(heroTransform.position);
            yield return new WaitForSeconds(1.25f);
            if (GameLoop.Instance != null && GameLoop.Instance.State == RunState.Running)
                yield return StartCoroutine(SpawnWave(_currentWave + 1));
        }

        private static EnemyArchetype[] GetWaveRoster(int waveNum)
        {
            switch (waveNum)
            {
                case 1:
                    return new[]
                    {
                        EnemyArchetype.SlimeHopper,
                        EnemyArchetype.SlimeHopper,
                        EnemyArchetype.SlimeHopper,
                        EnemyArchetype.ArcaneMage
                    };
                case 2:
                    return new[]
                    {
                        EnemyArchetype.SlimeHopper,
                        EnemyArchetype.SlimeHopper,
                        EnemyArchetype.ArcaneMage,
                        EnemyArchetype.ArcaneMage,
                        EnemyArchetype.BeetleCharger
                    };
                default:
                    return new[]
                    {
                        EnemyArchetype.KingSlime,
                        EnemyArchetype.SlimeHopper,
                        EnemyArchetype.ArcaneMage,
                        EnemyArchetype.BeetleCharger
                    };
            }
        }

        private Vector3[] PickSpawnPoints(int count)
        {
            // Curated safe perimeter positions away from the 4 cover pillars and hero
            Vector3[] candidates =
            {
                new Vector3(-8.2f, 0f,  5.0f),
                new Vector3( 8.2f, 0f,  5.0f),
                new Vector3( 0.0f, 0f,  5.8f),
                new Vector3(-8.4f, 0f,  0.0f),
                new Vector3( 8.4f, 0f,  0.0f),
                new Vector3(-7.6f, 0f, -5.0f),
                new Vector3( 7.6f, 0f, -5.0f),
                new Vector3( 0.0f, 0f, -5.6f)
            };

            var pool = new List<Vector3>(candidates);
            var chosen = new Vector3[count];
            Vector3 heroPos = heroTransform != null ? heroTransform.position : Vector3.zero;

            for (int i = 0; i < count; i++)
            {
                int bestIdx = 0;
                float bestScore = -1f;
                for (int c = 0; c < pool.Count; c++)
                {
                    float d = Vector3.Distance(pool[c], heroPos) + UnityEngine.Random.Range(0f, 4.5f);
                    if (d > bestScore)
                    {
                        bestScore = d;
                        bestIdx = c;
                    }
                }
                chosen[i] = pool[bestIdx];
                pool.RemoveAt(bestIdx);
            }
            return chosen;
        }
    }
}
