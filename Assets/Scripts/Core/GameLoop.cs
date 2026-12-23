using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace BlobKnight
{
    public enum DifficultyMode
    {
        Normal = 0,
        Hard = 1,
        Inferno = 2
    }

    public struct DifficultyConfig
    {
        public DifficultyMode Mode;
        public string DisplayName;
        public float EnemyHpMult;
        public float BulletSpeedMult;
        public float AttackCooldownMult;
        public int ExtraEnemiesPerWave;
        public float EliteChance;
        public float CoinRewardMult;
        public int BonusBossBulletDamage;
    }

    public enum RunState
    {
        Ready,
        Running,
        ChoosingBuff,
        Paused,
        Won,
        Lost
    }

    /// <summary>
    /// Single owner of run state (Ready=Title, Running=Playing, ChoosingBuff, Paused, Won/Lost=Ended),
    /// multi-stage progression, coins, kills, restarts, and live-profile milestone hooks.
    /// </summary>
    public class GameLoop : MonoBehaviour
    {
        public static GameLoop Instance { get; private set; }

        private const string PrefDifficultyKey = "BlobKnight_Difficulty";

        [Header("Run Configuration")]
        [SerializeField] private bool autoStartOnPlay = false;

        public RunState State { get; private set; } = RunState.Ready;
        public DifficultyMode SelectedDifficulty { get; private set; } = DifficultyMode.Hard;
        public DifficultyConfig ActiveDifficulty => GetDifficultyConfig(SelectedDifficulty);
        public int SelectedStartFloor { get; private set; } = 1;
        public int CurrentFloor { get; private set; } = 1;
        public string CurrentGoalText { get; private set; } = "第 1 关 · 幽蓝古堡";
        public int Kills { get; private set; }
        public int Coins { get; private set; }
        public float RunElapsedSeconds { get; private set; }
        public List<RoguelikeBuffData> PendingBuffChoices { get; private set; }

        public event Action<RunState> StateChanged;
        public event Action<DifficultyMode> DifficultyChanged;
        public event Action<string> GoalTextChanged;
        public event Action StatsChanged;
        public event Action<int> SelectedStageChanged;
        public event Action<List<RoguelikeBuffData>> BuffChoiceOpened;
        public event Action<RoguelikeBuffData> BuffChosen;

        private bool _runCounted;

        public static DifficultyConfig GetDifficultyConfig(DifficultyMode mode)
        {
            switch (mode)
            {
                case DifficultyMode.Normal:
                    return new DifficultyConfig
                    {
                        Mode = DifficultyMode.Normal,
                        DisplayName = "普通冒险",
                        EnemyHpMult = 1.0f,
                        BulletSpeedMult = 1.0f,
                        AttackCooldownMult = 1.0f,
                        ExtraEnemiesPerWave = 0,
                        EliteChance = 0.15f,
                        CoinRewardMult = 1.0f,
                        BonusBossBulletDamage = 0
                    };
                case DifficultyMode.Inferno:
                    return new DifficultyConfig
                    {
                        Mode = DifficultyMode.Inferno,
                        DisplayName = "炼狱弹幕",
                        EnemyHpMult = 1.70f,
                        BulletSpeedMult = 1.40f,
                        AttackCooldownMult = 0.66f,
                        ExtraEnemiesPerWave = 2,
                        EliteChance = 0.58f,
                        CoinRewardMult = 1.60f,
                        BonusBossBulletDamage = 1
                    };
                default:
                    return new DifficultyConfig
                    {
                        Mode = DifficultyMode.Hard,
                        DisplayName = "困难挑战",
                        EnemyHpMult = 1.35f,
                        BulletSpeedMult = 1.22f,
                        AttackCooldownMult = 0.80f,
                        ExtraEnemiesPerWave = 1,
                        EliteChance = 0.38f,
                        CoinRewardMult = 1.25f,
                        BonusBossBulletDamage = 0
                    };
            }
        }

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            int savedDiff = PlayerPrefs.GetInt(PrefDifficultyKey, (int)DifficultyMode.Hard);
            SelectedDifficulty = (DifficultyMode)Mathf.Clamp(savedDiff, 0, 2);
        }

        private void Start()
        {
            if (autoStartOnPlay)
                StartRun();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Update()
        {
            if (State == RunState.Running)
                RunElapsedSeconds += Time.deltaTime;

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame && (State == RunState.Running || State == RunState.Paused))
                TogglePause();

            if (State == RunState.ChoosingBuff && PendingBuffChoices != null)
            {
                if (kb.digit1Key.wasPressedThisFrame && PendingBuffChoices.Count >= 1) SelectBuffChoice(0);
                else if (kb.digit2Key.wasPressedThisFrame && PendingBuffChoices.Count >= 2) SelectBuffChoice(1);
                else if (kb.digit3Key.wasPressedThisFrame && PendingBuffChoices.Count >= 3) SelectBuffChoice(2);
            }

            if (kb.rKey.wasPressedThisFrame && (State == RunState.Won || State == RunState.Lost))
                RestartRun();
        }

        public void SelectDifficulty(DifficultyMode mode)
        {
            if (SelectedDifficulty == mode) return;
            SelectedDifficulty = mode;
            PlayerPrefs.SetInt(PrefDifficultyKey, (int)mode);
            PlayerPrefs.Save();
            DifficultyChanged?.Invoke(SelectedDifficulty);
            StatsChanged?.Invoke();
        }

        public void SelectStartFloor(int floor)
        {
            int clamped = Mathf.Clamp(floor, 1, 4);
            if (SelectedStartFloor == clamped) return;
            SelectedStartFloor = clamped;
            CurrentFloor = clamped;
            SelectedStageChanged?.Invoke(SelectedStartFloor);
            if (State == RunState.Ready)
                DungeonRunManager.Instance?.PreviewBiomeOnTitle(clamped);
        }

        public void StartRun()
        {
            if (State != RunState.Ready) return;
            Time.timeScale = 1f;
            RunElapsedSeconds = 0f;
            CurrentFloor = SelectedStartFloor;
            Kills = 0;
            Coins = 0;
            _runCounted = false;

            if (LiveProfileService.Instance != null)
                _ = LiveProfileService.Instance.RefreshLiveOpsFlagAsync();

            CombatAudio.Instance?.SetPausedDucking(false);
            SetState(RunState.Running);
            StatsChanged?.Invoke();
        }

        public void TogglePause()
        {
            if (State == RunState.Running)
            {
                Time.timeScale = 0f;
                CombatAudio.Instance?.SetPausedDucking(true);
                SetState(RunState.Paused);
            }
            else if (State == RunState.Paused)
            {
                Time.timeScale = 1f;
                CombatAudio.Instance?.SetPausedDucking(false);
                SetState(RunState.Running);
            }
        }

        public void ResumeRun()
        {
            if (State == RunState.Paused)
                TogglePause();
        }

        public void SetGoalText(string text)
        {
            CurrentGoalText = text;
            GoalTextChanged?.Invoke(CurrentGoalText);
        }

        public void ReportWaveProgress(int waveIndex, int total, int remaining)
        {
            SetGoalText($"第 {CurrentFloor} 关 · 第 {waveIndex}/{total} 波 · 剩余怪物: {Mathf.Max(0, remaining)}");
        }

        public void AddKill()
        {
            Kills++;
            var stats = FindAnyObjectByType<HeroStats>();
            if (stats != null)
            {
                if (stats.KillEnergyBonus > 0)
                    stats.RestoreEnergy(stats.KillEnergyBonus);
                stats.RecordKillForVampire();
            }
            StatsChanged?.Invoke();
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            int scaled = Mathf.Max(1, Mathf.RoundToInt(amount * ActiveDifficulty.CoinRewardMult));
            var stats = FindAnyObjectByType<HeroStats>();
            int mult = 1;
            if (stats != null)
                mult = stats.DoubleCoins ? Mathf.Max(2, stats.CoinMultiplier) : Mathf.Max(1, stats.CoinMultiplier);
            Coins += scaled * mult;
            StatsChanged?.Invoke();
        }

        public bool TrySpendCoins(int cost)
        {
            if (cost <= 0) return true;
            if (Coins < cost) return false;
            Coins -= cost;
            StatsChanged?.Invoke();
            return true;
        }

        public void TriggerBuffSelection(bool epicOrHigher = false)
        {
            if (State != RunState.Running) return;
            PendingBuffChoices = RoguelikeBuffData.RollThreeChoices(epicOrHigher);
            Time.timeScale = 0f;
            CombatAudio.Instance?.SetPausedDucking(true);
            SetState(RunState.ChoosingBuff);
            BuffChoiceOpened?.Invoke(PendingBuffChoices);
        }

        public void TriggerShowcaseBuffSelection(List<RoguelikeBuffData> forcedChoices)
        {
            if (forcedChoices == null || forcedChoices.Count == 0) return;
            PendingBuffChoices = forcedChoices;
            Time.timeScale = 0f;
            CombatAudio.Instance?.SetPausedDucking(true);
            SetState(RunState.ChoosingBuff);
            BuffChoiceOpened?.Invoke(PendingBuffChoices);
        }

        public void SelectBuffChoice(int index)
        {
            if (State != RunState.ChoosingBuff || PendingBuffChoices == null) return;
            if (index < 0 || index >= PendingBuffChoices.Count) return;

            RoguelikeBuffData picked = PendingBuffChoices[index];
            var stats = FindAnyObjectByType<HeroStats>();
            var ctrl = FindAnyObjectByType<BlobHeroController>();
            picked.ApplyTo(stats, ctrl);

            PendingBuffChoices = null;
            Time.timeScale = 1f;
            CombatAudio.Instance?.SetPausedDucking(false);
            SetState(RunState.Running);
            BuffChosen?.Invoke(picked);
            CombatAudio.Instance?.PlayMilestone();

            if (ctrl != null)
            {
                CombatPoolManager.Instance?.PlayMilestoneConfetti(ctrl.transform.position);
                CombatPoolManager.Instance?.ShowFloatingText(
                    ctrl.transform.position + new Vector3(0f, 1.85f, 0f), $"获得天赋: {picked.title}!", picked.accentColor, 5.4f, 1.1f);
            }
        }

        public void AdvanceToNextFloor()
        {
            CurrentFloor++;
            Time.timeScale = 1f;
            CombatAudio.Instance?.SetPausedDucking(false);
            SetState(RunState.Running);
            StatsChanged?.Invoke();
        }

        public void Win()
        {
            if (State != RunState.Running && State != RunState.ChoosingBuff) return;
            Time.timeScale = 1f;
            CombatAudio.Instance?.SetPausedDucking(false);
            if (LiveProfileService.Instance != null)
            {
                _ = LiveProfileService.Instance.RecordRunMilestoneAsync(CurrentFloor, Kills, Coins, true, !_runCounted);
                _runCounted = true;
            }
            SetState(RunState.Won);
        }

        public void Lose()
        {
            if (State != RunState.Running) return;
            Time.timeScale = 1f;
            CombatAudio.Instance?.SetPausedDucking(false);
            if (LiveProfileService.Instance != null)
            {
                _ = LiveProfileService.Instance.RecordRunMilestoneAsync(CurrentFloor, Kills, Coins, false, !_runCounted);
                _runCounted = true;
            }
            SetState(RunState.Lost);
        }

        public void RestartRun()
        {
            Time.timeScale = 1f;
            CombatAudio.Instance?.SetPausedDucking(false);
            Scene active = SceneManager.GetActiveScene();
            SceneManager.LoadScene(active.buildIndex >= 0 ? active.buildIndex : 0);
        }

        public void ReturnToTitle()
        {
            RestartRun();
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
#if !UNITY_EDITOR
            Application.Quit();
#endif
        }

        private void SetState(RunState next)
        {
            if (State == next) return;
            State = next;
            StateChanged?.Invoke(State);
        }
    }
}
