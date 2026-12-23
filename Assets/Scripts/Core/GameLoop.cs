using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace BlobKnight
{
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
    /// Single owner of run state, dungeon floor progression, coins, kills, buff-choice pause, and restarts.
    /// </summary>
    public class GameLoop : MonoBehaviour
    {
        public static GameLoop Instance { get; private set; }

        [Header("Run Configuration")]
        [SerializeField] private bool autoStartOnPlay = true;

        public RunState State { get; private set; } = RunState.Ready;
        public int CurrentFloor { get; private set; } = 1;
        public string CurrentGoalText { get; private set; } = "探索地牢 · 击败史莱姆大王";
        public int Kills { get; private set; }
        public int Coins { get; private set; }
        public float RunElapsedSeconds { get; private set; }
        public List<RoguelikeBuffData> PendingBuffChoices { get; private set; }

        public event Action<RunState> StateChanged;
        public event Action<string> GoalTextChanged;
        public event Action StatsChanged;
        public event Action<List<RoguelikeBuffData>> BuffChoiceOpened;
        public event Action<RoguelikeBuffData> BuffChosen;

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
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

        public void StartRun()
        {
            if (State != RunState.Ready) return;
            Time.timeScale = 1f;
            RunElapsedSeconds = 0f;
            CurrentFloor = 1;
            Kills = 0;
            Coins = 0;
            SetState(RunState.Running);
        }

        public void TogglePause()
        {
            if (State == RunState.Running)
            {
                Time.timeScale = 0f;
                SetState(RunState.Paused);
            }
            else if (State == RunState.Paused)
            {
                Time.timeScale = 1f;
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
            SetGoalText($"第 {CurrentFloor} 层 · 第 {waveIndex}/{total} 波 · 剩余怪物: {Mathf.Max(0, remaining)}");
        }

        public void AddKill()
        {
            Kills++;
            var stats = FindAnyObjectByType<HeroStats>();
            if (stats != null && stats.KillEnergyBonus > 0)
                stats.RestoreEnergy(stats.KillEnergyBonus);
            StatsChanged?.Invoke();
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            var stats = FindAnyObjectByType<HeroStats>();
            int finalAmt = (stats != null && stats.DoubleCoins) ? amount * 2 : amount;
            Coins += finalAmt;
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

        public void TriggerBuffSelection()
        {
            if (State != RunState.Running) return;
            PendingBuffChoices = RoguelikeBuffData.RollThreeChoices();
            Time.timeScale = 0f;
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
            SetState(RunState.Running);
            StatsChanged?.Invoke();
        }

        public void Win()
        {
            if (State != RunState.Running && State != RunState.ChoosingBuff) return;
            Time.timeScale = 1f;
            SetState(RunState.Won);
        }

        public void Lose()
        {
            if (State != RunState.Running) return;
            Time.timeScale = 1f;
            SetState(RunState.Lost);
        }

        public void RestartRun()
        {
            Time.timeScale = 1f;
            Scene active = SceneManager.GetActiveScene();
            SceneManager.LoadScene(active.buildIndex >= 0 ? active.buildIndex : 0);
        }

        private void SetState(RunState next)
        {
            if (State == next) return;
            State = next;
            StateChanged?.Invoke(State);
        }
    }
}
