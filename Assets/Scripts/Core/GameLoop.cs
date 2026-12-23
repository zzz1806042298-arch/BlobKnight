using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace BlobKnight
{
    public enum RunState
    {
        Ready,
        Running,
        Paused,
        Won,
        Lost
    }

    /// <summary>
    /// Single owner of run state, wave progress, coins, kills, and clean scene-reload restarts.
    /// </summary>
    public class GameLoop : MonoBehaviour
    {
        public static GameLoop Instance { get; private set; }

        [Header("Run Configuration")]
        [SerializeField] private bool autoStartOnPlay = true;
        [SerializeField] private int totalWaves = 3;

        public RunState State { get; private set; } = RunState.Ready;
        public int CurrentWave { get; private set; }
        public int TotalWaves => totalWaves;
        public int RemainingEnemies { get; private set; }
        public int Kills { get; private set; }
        public int Coins { get; private set; }
        public float RunElapsedSeconds { get; private set; }

        public event Action<RunState> StateChanged;
        public event Action<int, int, int> WaveProgressChanged; // wave, totalWaves, remainingEnemies
        public event Action StatsChanged;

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

            if (kb.rKey.wasPressedThisFrame && (State == RunState.Won || State == RunState.Lost))
                RestartRun();
        }

        public void StartRun()
        {
            if (State != RunState.Ready) return;
            Time.timeScale = 1f;
            RunElapsedSeconds = 0f;
            Kills = 0;
            Coins = 0;
            CurrentWave = 0;
            RemainingEnemies = 0;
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

        public void ReportWaveProgress(int waveIndex, int total, int remaining)
        {
            CurrentWave = waveIndex;
            totalWaves = total;
            RemainingEnemies = Mathf.Max(0, remaining);
            WaveProgressChanged?.Invoke(CurrentWave, totalWaves, RemainingEnemies);
        }

        public void AddKill()
        {
            Kills++;
            StatsChanged?.Invoke();
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            Coins += amount;
            StatsChanged?.Invoke();
        }

        public void Win()
        {
            if (State != RunState.Running) return;
            SetState(RunState.Won);
        }

        public void Lose()
        {
            if (State != RunState.Running) return;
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
