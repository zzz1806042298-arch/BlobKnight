using System.Collections;
using TMPro;
using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Soul Knight styled uGUI HUD and end/pause overlay controller:
    /// smoothly animates HP, Shield, Energy bars, displays wave goal & dual weapons,
    /// and drives Pause / Victory / Defeat panels with one-click Restart.
    /// </summary>
    public class CombatHudController : MonoBehaviour
    {
        [Header("Vitals Bars")]
        [SerializeField] private UnityEngine.UI.Image hpFill;
        [SerializeField] private UnityEngine.UI.Image shieldFill;
        [SerializeField] private UnityEngine.UI.Image energyFill;
        [SerializeField] private TextMeshProUGUI hpText;
        [SerializeField] private TextMeshProUGUI shieldText;
        [SerializeField] private TextMeshProUGUI energyText;

        [Header("Goal & Counters")]
        [SerializeField] private TextMeshProUGUI waveGoalText;
        [SerializeField] private TextMeshProUGUI statsCounterText;
        [SerializeField] private TextMeshProUGUI dashStatusText;

        [Header("Dual Weapon Dock")]
        [SerializeField] private UnityEngine.UI.Image slot0Bg;
        [SerializeField] private UnityEngine.UI.Image slot1Bg;
        [SerializeField] private TextMeshProUGUI slot0Text;
        [SerializeField] private TextMeshProUGUI slot1Text;

        [Header("Banners & Overlays")]
        [SerializeField] private GameObject waveBannerRoot;
        [SerializeField] private TextMeshProUGUI waveBannerText;
        [SerializeField] private GameObject pauseOverlay;
        [SerializeField] private UnityEngine.UI.Button resumeButton;
        [SerializeField] private UnityEngine.UI.Button pauseRestartButton;
        [SerializeField] private GameObject endOverlay;
        [SerializeField] private TextMeshProUGUI endTitleText;
        [SerializeField] private TextMeshProUGUI endSummaryText;
        [SerializeField] private UnityEngine.UI.Button endRestartButton;
        [SerializeField] private UnityEngine.UI.Image screenFlashOverlay;

        private HeroStats _heroStats;
        private HeroCombat _heroCombat;
        private BlobHeroController _heroController;
        private WaveArenaManager _arena;

        private float _targetHpFill = 1f;
        private float _targetShieldFill = 1f;
        private float _targetEnergyFill = 1f;
        private Coroutine _bannerRoutine;
        private Coroutine _flashRoutine;

        public void BindWidgets(
            UnityEngine.UI.Image hpImg, UnityEngine.UI.Image shImg, UnityEngine.UI.Image enImg,
            TextMeshProUGUI hpTxt, TextMeshProUGUI shTxt, TextMeshProUGUI enTxt,
            TextMeshProUGUI goalTxt, TextMeshProUGUI counterTxt, TextMeshProUGUI dashTxt,
            UnityEngine.UI.Image s0Bg, UnityEngine.UI.Image s1Bg, TextMeshProUGUI s0Txt, TextMeshProUGUI s1Txt,
            GameObject bannerObj, TextMeshProUGUI bannerTxt,
            GameObject pauseObj, UnityEngine.UI.Button resBtn, UnityEngine.UI.Button pRestartBtn,
            GameObject endObj, TextMeshProUGUI endTitle, TextMeshProUGUI endSummary, UnityEngine.UI.Button eRestartBtn,
            UnityEngine.UI.Image flashImg)
        {
            hpFill = hpImg;
            shieldFill = shImg;
            energyFill = enImg;
            hpText = hpTxt;
            shieldText = shTxt;
            energyText = enTxt;
            waveGoalText = goalTxt;
            statsCounterText = counterTxt;
            dashStatusText = dashTxt;
            slot0Bg = s0Bg;
            slot1Bg = s1Bg;
            slot0Text = s0Txt;
            slot1Text = s1Txt;
            waveBannerRoot = bannerObj;
            waveBannerText = bannerTxt;
            pauseOverlay = pauseObj;
            resumeButton = resBtn;
            pauseRestartButton = pRestartBtn;
            endOverlay = endObj;
            endTitleText = endTitle;
            endSummaryText = endSummary;
            endRestartButton = eRestartBtn;
            screenFlashOverlay = flashImg;
        }

        private void Start()
        {
            _heroStats = FindAnyObjectByType<HeroStats>();
            _heroCombat = FindAnyObjectByType<HeroCombat>();
            _heroController = FindAnyObjectByType<BlobHeroController>();
            _arena = FindAnyObjectByType<WaveArenaManager>();

            if (_heroStats != null)
            {
                _heroStats.StatsChanged += RefreshVitals;
                _heroStats.Damaged += HandleHeroDamaged;
                _heroStats.ShieldRecharged += () => CombatAudio.Instance?.PlayShieldRecharge();
            }

            if (_heroCombat != null)
            {
                _heroCombat.WeaponSwitched += (_, __) => RefreshWeaponDock();
                _heroCombat.OutOfEnergyTriggered += () => TriggerScreenFlash(Palette.AccentEnergy, 0.22f, 0.14f);
            }

            if (_arena != null)
                _arena.WaveAnnounced += ShowWaveBanner;

            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged += HandleStateChanged;
                GameLoop.Instance.WaveProgressChanged += HandleWaveProgress;
                GameLoop.Instance.StatsChanged += RefreshCounters;
            }

            if (resumeButton != null)
                resumeButton.onClick.AddListener(() => { CombatAudio.Instance?.PlayUiClick(); GameLoop.Instance?.ResumeRun(); });
            if (pauseRestartButton != null)
                pauseRestartButton.onClick.AddListener(() => { CombatAudio.Instance?.PlayUiClick(); GameLoop.Instance?.RestartRun(); });
            if (endRestartButton != null)
                endRestartButton.onClick.AddListener(() => { CombatAudio.Instance?.PlayUiClick(); GameLoop.Instance?.RestartRun(); });

            if (pauseOverlay != null) pauseOverlay.SetActive(false);
            if (endOverlay != null) endOverlay.SetActive(false);
            if (waveBannerRoot != null) waveBannerRoot.SetActive(false);
            if (screenFlashOverlay != null) screenFlashOverlay.color = Palette.TransparentClear;

            RefreshVitals();
            RefreshCounters();
            RefreshWeaponDock();
            HandleWaveProgress(1, GameLoop.Instance != null ? GameLoop.Instance.TotalWaves : 3, 0);
        }

        private void OnDestroy()
        {
            if (_heroStats != null)
            {
                _heroStats.StatsChanged -= RefreshVitals;
                _heroStats.Damaged -= HandleHeroDamaged;
            }
            if (_arena != null)
                _arena.WaveAnnounced -= ShowWaveBanner;
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged -= HandleStateChanged;
                GameLoop.Instance.WaveProgressChanged -= HandleWaveProgress;
                GameLoop.Instance.StatsChanged -= RefreshCounters;
            }
        }

        private void Update()
        {
            // Smoothly animate HUD bars instead of snapping (game-feel floor rule!)
            float k = 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime);
            if (hpFill != null) hpFill.fillAmount = Mathf.Lerp(hpFill.fillAmount, _targetHpFill, k);
            if (shieldFill != null) shieldFill.fillAmount = Mathf.Lerp(shieldFill.fillAmount, _targetShieldFill, k);
            if (energyFill != null) energyFill.fillAmount = Mathf.Lerp(energyFill.fillAmount, _targetEnergyFill, k);

            if (dashStatusText != null && _heroController != null)
            {
                bool ready = _heroController.DashCooldownNormalized >= 0.99f;
                dashStatusText.text = ready ? "冲刺 [SPACE] 就绪" : "冲刺冷却中...";
                dashStatusText.color = ready ? Palette.AccentHeal : Palette.UiTextMuted;
            }
        }

        private void RefreshVitals()
        {
            if (_heroStats == null) return;
            _targetHpFill = Mathf.Clamp01((float)_heroStats.CurrentHp / Mathf.Max(1, _heroStats.MaxHp));
            _targetShieldFill = Mathf.Clamp01((float)_heroStats.CurrentShield / Mathf.Max(1, _heroStats.MaxShield));
            _targetEnergyFill = Mathf.Clamp01((float)_heroStats.CurrentEnergy / Mathf.Max(1, _heroStats.MaxEnergy));

            if (hpText != null) hpText.text = $"血量 {_heroStats.CurrentHp}/{_heroStats.MaxHp}";
            if (shieldText != null) shieldText.text = $"护盾 {_heroStats.CurrentShield}/{_heroStats.MaxShield}";
            if (energyText != null) energyText.text = $"能量 {_heroStats.CurrentEnergy}/{_heroStats.MaxEnergy}";
        }

        private void RefreshCounters()
        {
            if (statsCounterText == null || GameLoop.Instance == null) return;
            statsCounterText.text = $"金币 {GameLoop.Instance.Coins}   ·   击杀 {GameLoop.Instance.Kills}";
        }

        private void HandleWaveProgress(int wave, int total, int remaining)
        {
            if (waveGoalText == null) return;
            string waveLabel = wave > 0 ? $"第 {wave}/{total} 波" : "准备迎战";
            waveGoalText.text = $"{waveLabel}  ·  清空剩余怪物: {remaining}";
        }

        private void RefreshWeaponDock()
        {
            if (_heroCombat == null) return;
            var list = _heroCombat.Weapons;
            int active = _heroCombat.ActiveWeaponIndex;

            if (list.Count > 0 && slot0Text != null)
            {
                WeaponData w0 = list[0];
                slot0Text.text = $"[1] {w0.displayName}\n<size=75%>耗蓝 {w0.energyCost} · {w0.subtitle}</size>";
                if (slot0Bg != null) slot0Bg.color = active == 0 ? Palette.UiPanelBorder : Palette.WithAlpha(Palette.UiPanelBg, 0.85f);
            }
            if (list.Count > 1 && slot1Text != null)
            {
                WeaponData w1 = list[1];
                slot1Text.text = $"[2] {w1.displayName}\n<size=75%>耗蓝 {w1.energyCost} · {w1.subtitle}</size>";
                if (slot1Bg != null) slot1Bg.color = active == 1 ? Palette.UiPanelBorder : Palette.WithAlpha(Palette.UiPanelBg, 0.85f);
            }
        }

        private void HandleHeroDamaged(int amount, bool shieldOnly)
        {
            TriggerScreenFlash(shieldOnly ? Palette.ShieldGlow : Palette.TelegraphRed, shieldOnly ? 0.25f : 0.42f, 0.18f);
        }

        private void HandleStateChanged(RunState state)
        {
            if (pauseOverlay != null) pauseOverlay.SetActive(state == RunState.Paused);

            if (endOverlay != null)
            {
                bool ended = state == RunState.Won || state == RunState.Lost;
                endOverlay.SetActive(ended);
                if (ended)
                {
                    bool won = state == RunState.Won;
                    if (endTitleText != null)
                    {
                        endTitleText.text = won ? "地牢清剿胜利!" : "勇者倒下了...";
                        endTitleText.color = won ? Palette.HeroBody : Palette.UiHealth;
                    }
                    if (endSummaryText != null && GameLoop.Instance != null)
                    {
                        endSummaryText.text = $"击杀怪物: {GameLoop.Instance.Kills}   ·   获得金币: {GameLoop.Instance.Coins}   ·   用时: {GameLoop.Instance.RunElapsedSeconds:F1}s";
                    }
                    TriggerScreenFlash(won ? Palette.HeroBody : Palette.TelegraphRed, 0.45f, 0.28f);
                    if (!won) CombatAudio.Instance?.PlayDefeat();
                    StartCoroutine(PopPanelIn(endOverlay.transform));
                }
            }
        }

        private void ShowWaveBanner(int wave, int total)
        {
            if (waveBannerRoot == null || waveBannerText == null) return;
            waveBannerText.text = wave == total ? $"最终波次 {wave}/{total} — 史莱姆王降临!" : $"第 {wave}/{total} 波怪物来袭!";
            if (_bannerRoutine != null) StopCoroutine(_bannerRoutine);
            _bannerRoutine = StartCoroutine(WaveBannerSequence());
        }

        private IEnumerator WaveBannerSequence()
        {
            waveBannerRoot.SetActive(true);
            Transform t = waveBannerRoot.transform;
            yield return Ease.Tween(0.32f, k => t.localScale = Vector3.one * k, Ease.OutBack, unscaled: true);
            yield return new WaitForSecondsRealtime(1.35f);
            yield return Ease.Tween(0.22f, k => t.localScale = Vector3.one * (1f - k), Ease.OutCubic, unscaled: true);
            waveBannerRoot.SetActive(false);
            _bannerRoutine = null;
        }

        private IEnumerator PopPanelIn(Transform panel)
        {
            yield return Ease.Tween(0.35f, k => panel.localScale = Vector3.one * k, Ease.OutBack, unscaled: true);
        }

        private void TriggerScreenFlash(Color col, float peakAlpha, float duration)
        {
            if (screenFlashOverlay == null) return;
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashRoutine(col, peakAlpha, duration));
        }

        private IEnumerator FlashRoutine(Color col, float peakAlpha, float duration)
        {
            yield return Ease.Tween(duration, k =>
            {
                float a = Mathf.Lerp(peakAlpha, 0f, k);
                screenFlashOverlay.color = Palette.WithAlpha(col, a);
            }, Ease.OutCubic, unscaled: true);
            screenFlashOverlay.color = Palette.TransparentClear;
            _flashRoutine = null;
        }
    }
}
