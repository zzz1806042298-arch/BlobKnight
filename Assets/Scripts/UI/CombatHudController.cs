using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BlobKnight
{
    /// <summary>
    /// Complete Soul Knight Game Shell & HUD:
    /// Title Screen (live 3D orbit backdrop, pulsing start prompt, 3-stage biome selector, best record),
    /// Settings Overlay (Music/SFX sliders), Pause Overlay, 0.3s Palette Fade Transitions,
    /// Adaptive 5-7 Room Minimap, 3-Choice Roguelike Buff Cards, and Campaign / Endless End Screen.
    /// </summary>
    public class CombatHudController : MonoBehaviour
    {
        [Header("Root Containers & Transitions")]
        [SerializeField] private GameObject gameplayHudRoot;
        [SerializeField] private Image screenFlashOverlay;
        [SerializeField] private Image screenFadeOverlay;

        [Header("Title Screen Shell")]
        [SerializeField] private GameObject titleOverlay;
        [SerializeField] private Button titleStartButton;
        [SerializeField] private TextMeshProUGUI titlePromptText;
        [SerializeField] private Button[] stageSelectButtons;
        [SerializeField] private Image[] stageSelectBgs;
        [SerializeField] private TextMeshProUGUI[] stageSelectLabels;
        [SerializeField] private Button[] diffSelectButtons;
        [SerializeField] private Image[] diffSelectBgs;
        [SerializeField] private TextMeshProUGUI[] diffSelectLabels;
        [SerializeField] private TextMeshProUGUI titleRecordText;
        [SerializeField] private Button titleSettingsButton;
        [SerializeField] private Button titleQuitButton;

        [Header("Settings Overlay")]
        [SerializeField] private GameObject settingsOverlay;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private TextMeshProUGUI musicValueText;
        [SerializeField] private TextMeshProUGUI sfxValueText;
        [SerializeField] private Button settingsCloseButton;

        [Header("Vitals Bars")]
        [SerializeField] private Image hpFill;
        [SerializeField] private Image shieldFill;
        [SerializeField] private Image energyFill;
        [SerializeField] private TextMeshProUGUI hpText;
        [SerializeField] private TextMeshProUGUI shieldText;
        [SerializeField] private TextMeshProUGUI energyText;

        [Header("Goal, Counters & Active Buff Strip")]
        [SerializeField] private TextMeshProUGUI waveGoalText;
        [SerializeField] private TextMeshProUGUI statsCounterText;
        [SerializeField] private TextMeshProUGUI dashStatusText;
        [SerializeField] private TextMeshProUGUI skillStatusText;
        [SerializeField] private TextMeshProUGUI activeBuffsText;

        [Header("Top Boss Health Bar")]
        [SerializeField] private GameObject bossHpRoot;
        [SerializeField] private Image bossHpFill;
        [SerializeField] private TextMeshProUGUI bossNameText;
        [SerializeField] private TextMeshProUGUI bossHpNumbersText;

        [Header("Minimap & Interact Prompt")]
        [SerializeField] private TextMeshProUGUI minimapTitleText;
        [SerializeField] private RectTransform minimapContainer;
        [SerializeField] private Sprite uiBarSprite;
        [SerializeField] private TMP_FontAsset uiFont;
        [SerializeField] private GameObject interactPromptRoot;
        [SerializeField] private TextMeshProUGUI interactPromptText;

        [Header("Dual Weapon Dock")]
        [SerializeField] private Image slot0Bg;
        [SerializeField] private Image slot1Bg;
        [SerializeField] private TextMeshProUGUI slot0Text;
        [SerializeField] private TextMeshProUGUI slot1Text;

        [Header("Roguelike 3-Choice Buff Overlay")]
        [SerializeField] private GameObject buffOverlay;
        [SerializeField] private Button[] buffCardButtons;
        [SerializeField] private Image[] buffCardAccentBars;
        [SerializeField] private TextMeshProUGUI[] buffCardTitles;
        [SerializeField] private TextMeshProUGUI[] buffCardTags;
        [SerializeField] private TextMeshProUGUI[] buffCardDescs;

        [Header("Banners, Pause & Ended Overlays")]
        [SerializeField] private GameObject waveBannerRoot;
        [SerializeField] private TextMeshProUGUI waveBannerText;
        [SerializeField] private GameObject pauseOverlay;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseSettingsButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseTitleButton;
        [SerializeField] private Button pauseQuitButton;

        [SerializeField] private GameObject endOverlay;
        [SerializeField] private TextMeshProUGUI endTitleText;
        [SerializeField] private TextMeshProUGUI endSummaryText;
        [SerializeField] private TextMeshProUGUI endRecordText;
        [SerializeField] private Button endNextFloorButton;
        [SerializeField] private TextMeshProUGUI endNextFloorLabel;
        [SerializeField] private Button endRestartButton;
        [SerializeField] private Button endTitleButton;

        private HeroStats _heroStats;
        private HeroCombat _heroCombat;
        private BlobHeroController _heroController;
        private DungeonRunManager _dungeon;

        private float _targetHpFill = 1f;
        private float _targetShieldFill = 1f;
        private float _targetEnergyFill = 1f;
        private float _targetBossFill = 1f;
        private bool _settingsOpen;
        private bool _transitioning;
        private Coroutine _bannerRoutine;
        private Coroutine _flashRoutine;

        public bool IsTitleVisible => titleOverlay != null && titleOverlay.activeSelf;
        public bool IsSettingsVisible => settingsOverlay != null && settingsOverlay.activeSelf;
        public bool IsGameplayHudVisible => gameplayHudRoot != null && gameplayHudRoot.activeSelf;

        public void BindCoreHud(
            GameObject hudRoot, Image flashImg, Image fadeImg,
            Image hpImg, Image shImg, Image enImg,
            TextMeshProUGUI hpTxt, TextMeshProUGUI shTxt, TextMeshProUGUI enTxt,
            TextMeshProUGUI goalTxt, TextMeshProUGUI counterTxt, TextMeshProUGUI dashTxt, TextMeshProUGUI skillTxt, TextMeshProUGUI buffsTxt,
            TextMeshProUGUI mapTitleTxt, RectTransform mapContainer, Sprite barSprite, TMP_FontAsset fontAsset,
            GameObject promptObj, TextMeshProUGUI promptTxt,
            Image s0Bg, Image s1Bg, TextMeshProUGUI s0Txt, TextMeshProUGUI s1Txt,
            GameObject bannerObj, TextMeshProUGUI bannerTxt)
        {
            gameplayHudRoot = hudRoot;
            screenFlashOverlay = flashImg;
            screenFadeOverlay = fadeImg;
            hpFill = hpImg; shieldFill = shImg; energyFill = enImg;
            hpText = hpTxt; shieldText = shTxt; energyText = enTxt;
            waveGoalText = goalTxt; statsCounterText = counterTxt; dashStatusText = dashTxt; skillStatusText = skillTxt; activeBuffsText = buffsTxt;
            minimapTitleText = mapTitleTxt; minimapContainer = mapContainer; uiBarSprite = barSprite; uiFont = fontAsset;
            interactPromptRoot = promptObj; interactPromptText = promptTxt;
            slot0Bg = s0Bg; slot1Bg = s1Bg; slot0Text = s0Txt; slot1Text = s1Txt;
            waveBannerRoot = bannerObj; waveBannerText = bannerTxt;
        }

        public void BindBossBar(GameObject root, Image fill, TextMeshProUGUI nameTxt, TextMeshProUGUI numTxt)
        {
            bossHpRoot = root;
            bossHpFill = fill;
            bossNameText = nameTxt;
            bossHpNumbersText = numTxt;
        }

        public void BindStageSelector(Button[] btns, Image[] bgs, TextMeshProUGUI[] labels)
        {
            stageSelectButtons = btns;
            stageSelectBgs = bgs;
            stageSelectLabels = labels;
        }

        public void BindDifficultySelector(Button[] btns, Image[] bgs, TextMeshProUGUI[] labels)
        {
            diffSelectButtons = btns;
            diffSelectBgs = bgs;
            diffSelectLabels = labels;
        }

        public void BindShellOverlays(
            GameObject titleObj, Button startBtn, TextMeshProUGUI promptTxt,
            Button[] stageBtns, Image[] stageBgs, TextMeshProUGUI[] stageLabels,
            TextMeshProUGUI titleRecTxt, Button tSettingsBtn, Button tQuitBtn,
            GameObject settingsObj, Slider musSlider, Slider sfxSl, TextMeshProUGUI musVal, TextMeshProUGUI sfxVal, Button settingsCloseBtn,
            GameObject buffObj, Button[] cardBtns, Image[] cardAccents,
            TextMeshProUGUI[] cardTitles, TextMeshProUGUI[] cardTags, TextMeshProUGUI[] cardDescs,
            GameObject pauseObj, Button resBtn, Button pSettingsBtn, Button pRestartBtn, Button pTitleBtn, Button pQuitBtn,
            GameObject endObj, TextMeshProUGUI endTitle, TextMeshProUGUI endSummary, TextMeshProUGUI endRecTxt,
            Button eNextBtn, TextMeshProUGUI eNextLbl, Button eRestartBtn, Button eTitleBtn)
        {
            titleOverlay = titleObj; titleStartButton = startBtn; titlePromptText = promptTxt;
            stageSelectButtons = stageBtns; stageSelectBgs = stageBgs; stageSelectLabels = stageLabels;
            titleRecordText = titleRecTxt; titleSettingsButton = tSettingsBtn; titleQuitButton = tQuitBtn;

            settingsOverlay = settingsObj; musicSlider = musSlider; sfxSlider = sfxSl;
            musicValueText = musVal; sfxValueText = sfxVal; settingsCloseButton = settingsCloseBtn;

            buffOverlay = buffObj; buffCardButtons = cardBtns; buffCardAccentBars = cardAccents;
            buffCardTitles = cardTitles; buffCardTags = cardTags; buffCardDescs = cardDescs;

            pauseOverlay = pauseObj; resumeButton = resBtn; pauseSettingsButton = pSettingsBtn;
            pauseRestartButton = pRestartBtn; pauseTitleButton = pTitleBtn; pauseQuitButton = pQuitBtn;

            endOverlay = endObj; endTitleText = endTitle; endSummaryText = endSummary; endRecordText = endRecTxt;
            endNextFloorButton = eNextBtn; endNextFloorLabel = eNextLbl; endRestartButton = eRestartBtn; endTitleButton = eTitleBtn;
        }

        private void Start()
        {
            _heroStats = FindAnyObjectByType<HeroStats>();
            _heroCombat = FindAnyObjectByType<HeroCombat>();
            _heroController = FindAnyObjectByType<BlobHeroController>();
            _dungeon = FindAnyObjectByType<DungeonRunManager>();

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
                _heroCombat.ActiveSkillTriggered += () => TriggerScreenFlash(Palette.HeroBody, 0.26f, 0.18f);
            }

            if (_dungeon != null)
            {
                _dungeon.MinimapChanged += RebuildMinimap;
                _dungeon.BannerAnnounced += ShowBanner;
            }

            DungeonInteractable.PromptChanged += HandleInteractPrompt;

            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged += HandleStateChanged;
                GameLoop.Instance.GoalTextChanged += HandleGoalChanged;
                GameLoop.Instance.StatsChanged += RefreshCounters;
                GameLoop.Instance.SelectedStageChanged += _ => RefreshStageSelectorVisuals();
                GameLoop.Instance.DifficultyChanged += _ => RefreshDifficultyVisuals();
                GameLoop.Instance.BuffChoiceOpened += ShowBuffChoices;
                GameLoop.Instance.BuffChosen += _ => RefreshActiveBuffStrip();
            }

            if (LiveProfileService.Instance != null)
                LiveProfileService.Instance.ProfileUpdated += RefreshRecordTexts;

            WireButtonsAndSliders();

            if (screenFlashOverlay != null) screenFlashOverlay.color = Palette.TransparentClear;
            if (screenFadeOverlay != null) screenFadeOverlay.color = Palette.TransparentClear;
            if (waveBannerRoot != null) waveBannerRoot.SetActive(false);
            if (interactPromptRoot != null) interactPromptRoot.SetActive(false);
            if (settingsOverlay != null) settingsOverlay.SetActive(false);
            if (pauseOverlay != null) pauseOverlay.SetActive(false);
            if (endOverlay != null) endOverlay.SetActive(false);
            if (buffOverlay != null) buffOverlay.SetActive(false);

            RefreshVitals();
            RefreshCounters();
            RefreshWeaponDock();
            RefreshActiveBuffStrip();
            RefreshStageSelectorVisuals();
            RefreshDifficultyVisuals();
            RefreshRecordTexts();
            RebuildMinimap();

            RunState initial = GameLoop.Instance != null ? GameLoop.Instance.State : RunState.Ready;
            ApplyShellVisibility(initial);
            if (GameLoop.Instance != null) HandleGoalChanged(GameLoop.Instance.CurrentGoalText);
        }

        private void OnDestroy()
        {
            DungeonInteractable.PromptChanged -= HandleInteractPrompt;
            if (_heroStats != null)
            {
                _heroStats.StatsChanged -= RefreshVitals;
                _heroStats.Damaged -= HandleHeroDamaged;
            }
            if (_dungeon != null)
            {
                _dungeon.MinimapChanged -= RebuildMinimap;
                _dungeon.BannerAnnounced -= ShowBanner;
            }
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged -= HandleStateChanged;
                GameLoop.Instance.GoalTextChanged -= HandleGoalChanged;
                GameLoop.Instance.StatsChanged -= RefreshCounters;
                GameLoop.Instance.BuffChoiceOpened -= ShowBuffChoices;
            }
            if (LiveProfileService.Instance != null)
                LiveProfileService.Instance.ProfileUpdated -= RefreshRecordTexts;
        }

        private void WireButtonsAndSliders()
        {
            if (titleStartButton != null)
                titleStartButton.onClick.AddListener(RequestStartFromTitle);
            if (titleSettingsButton != null)
                titleSettingsButton.onClick.AddListener(() => { CombatAudio.Instance?.PlayUiClick(); OpenSettings(true); });
            if (titleQuitButton != null)
                titleQuitButton.onClick.AddListener(() => { CombatAudio.Instance?.PlayUiClick(); GameLoop.Instance?.QuitGame(); });

            if (stageSelectButtons != null)
            {
                for (int i = 0; i < stageSelectButtons.Length; i++)
                {
                    int stageNum = i + 1;
                    if (stageSelectButtons[i] != null)
                    {
                        stageSelectButtons[i].onClick.AddListener(() =>
                        {
                            CombatAudio.Instance?.PlayUiClick();
                            GameLoop.Instance?.SelectStartFloor(stageNum);
                        });
                    }
                }
            }

            if (diffSelectButtons != null)
            {
                for (int i = 0; i < diffSelectButtons.Length; i++)
                {
                    DifficultyMode mode = (DifficultyMode)i;
                    if (diffSelectButtons[i] != null)
                    {
                        diffSelectButtons[i].onClick.AddListener(() =>
                        {
                            CombatAudio.Instance?.PlayUiClick();
                            GameLoop.Instance?.SelectDifficulty(mode);
                        });
                    }
                }
            }

            if (musicSlider != null)
            {
                musicSlider.SetValueWithoutNotify(CombatAudio.MusicVolume);
                musicSlider.onValueChanged.AddListener(v =>
                {
                    CombatAudio.MusicVolume = v;
                    CombatAudio.Instance?.ApplyVolumeSettings(true);
                    UpdateVolumeLabels();
                });
            }
            if (sfxSlider != null)
            {
                sfxSlider.SetValueWithoutNotify(CombatAudio.SfxVolume);
                sfxSlider.onValueChanged.AddListener(v =>
                {
                    CombatAudio.SfxVolume = v;
                    CombatAudio.Instance?.ApplyVolumeSettings(true);
                    UpdateVolumeLabels();
                });
            }
            UpdateVolumeLabels();

            if (settingsCloseButton != null)
            {
                settingsCloseButton.onClick.AddListener(() =>
                {
                    CombatAudio.Instance?.PlayUiClick();
                    OpenSettings(false);
                    if (LiveProfileService.Instance != null)
                        _ = LiveProfileService.Instance.SaveAudioSettingsAsync();
                });
            }

            if (resumeButton != null)
                resumeButton.onClick.AddListener(() => { CombatAudio.Instance?.PlayUiClick(); GameLoop.Instance?.ResumeRun(); });
            if (pauseSettingsButton != null)
                pauseSettingsButton.onClick.AddListener(() => { CombatAudio.Instance?.PlayUiClick(); OpenSettings(true); });
            if (pauseRestartButton != null)
                pauseRestartButton.onClick.AddListener(() => FadeThen(() => GameLoop.Instance?.RestartRun()));
            if (pauseTitleButton != null)
                pauseTitleButton.onClick.AddListener(() => FadeThen(() => GameLoop.Instance?.ReturnToTitle()));
            if (pauseQuitButton != null)
                pauseQuitButton.onClick.AddListener(() => { CombatAudio.Instance?.PlayUiClick(); GameLoop.Instance?.QuitGame(); });

            if (endNextFloorButton != null)
            {
                endNextFloorButton.onClick.AddListener(() =>
                {
                    CombatAudio.Instance?.PlayUiClick();
                    FadeThen(() =>
                    {
                        if (endOverlay != null) endOverlay.SetActive(false);
                        DungeonRunManager.Instance?.GoToNextFloor();
                    });
                });
            }
            if (endRestartButton != null)
                endRestartButton.onClick.AddListener(() => FadeThen(() => GameLoop.Instance?.RestartRun()));
            if (endTitleButton != null)
                endTitleButton.onClick.AddListener(() => FadeThen(() => GameLoop.Instance?.ReturnToTitle()));

            if (buffCardButtons != null)
            {
                for (int i = 0; i < buffCardButtons.Length; i++)
                {
                    int idx = i;
                    if (buffCardButtons[i] != null)
                        buffCardButtons[i].onClick.AddListener(() => GameLoop.Instance?.SelectBuffChoice(idx));
                }
            }
        }

        private void Update()
        {
            // Pulsing Title Start Prompt (0.5 <-> 1.0 alpha over ~1.6s on unscaled time per game-shell floor)
            if (IsTitleVisible && !_settingsOpen)
            {
                if (titlePromptText != null)
                {
                    float pulse = 0.52f + 0.48f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (Mathf.PI * 2f / 1.6f)));
                    titlePromptText.color = Palette.WithAlpha(Palette.UiTextLight, pulse);
                }

                Keyboard kb = Keyboard.current;
                if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                    RequestStartFromTitle();
            }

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

            if (skillStatusText != null && _heroCombat != null)
            {
                bool ready = _heroCombat.SkillReadyNormalized >= 0.99f;
                skillStatusText.text = ready ? "大招 [F] 震荡波就绪!" : $"震荡波 {_heroCombat.SkillCooldownRemaining:F1}s";
                skillStatusText.color = ready ? Palette.HeroBody : Palette.UiTextMuted;
            }

            UpdateBossHealthBar(k);
        }

        private void UpdateBossHealthBar(float lerpK)
        {
            if (bossHpRoot == null) return;

            EnemyBase boss = null;
            bool playing = GameLoop.Instance != null && (GameLoop.Instance.State == RunState.Running || GameLoop.Instance.State == RunState.Paused);
            if (playing)
            {
                var list = WaveArenaManager.ActiveEnemies;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null && !list[i].IsDead && list[i].IsBoss)
                    {
                        boss = list[i];
                        break;
                    }
                }
            }

            bool show = boss != null;
            if (bossHpRoot.activeSelf != show)
                bossHpRoot.SetActive(show);

            if (!show) return;

            _targetBossFill = Mathf.Clamp01((float)boss.CurrentHp / Mathf.Max(1, boss.MaxHp));
            if (bossHpFill != null)
            {
                bossHpFill.fillAmount = Mathf.Lerp(bossHpFill.fillAmount, _targetBossFill, lerpK);
                if (boss.IsEnraged)
                {
                    float pulse = 0.78f + 0.22f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 8f));
                    bossHpFill.color = Color.Lerp(Palette.BossBarFill, Palette.BossBarEnrage, pulse);
                }
                else
                {
                    bossHpFill.color = _targetBossFill <= 0.5f ? Palette.BossBarEnrage : Palette.BossBarFill;
                }
            }
            if (bossNameText != null) bossNameText.text = boss.BossDisplayTitle;
            if (bossHpNumbersText != null) bossHpNumbersText.text = $"{boss.CurrentHp} / {boss.MaxHp}";
        }

        public void OpenSettings(bool open)
        {
            _settingsOpen = open;
            if (settingsOverlay != null)
            {
                settingsOverlay.SetActive(open);
                if (open)
                {
                    if (musicSlider != null) musicSlider.SetValueWithoutNotify(CombatAudio.MusicVolume);
                    if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(CombatAudio.SfxVolume);
                    UpdateVolumeLabels();
                    StartCoroutine(PopPanelIn(settingsOverlay.transform));
                }
            }
        }

        private void UpdateVolumeLabels()
        {
            if (musicValueText != null) musicValueText.text = $"背景音乐  {Mathf.RoundToInt(CombatAudio.MusicVolume * 100f)}%";
            if (sfxValueText != null) sfxValueText.text = $"战斗音效  {Mathf.RoundToInt(CombatAudio.SfxVolume * 100f)}%";
        }

        private void RequestStartFromTitle()
        {
            if (_transitioning || _settingsOpen) return;
            CombatAudio.Instance?.PlayMilestone();
            FadeThen(() => GameLoop.Instance?.StartRun());
        }

        private void FadeThen(Action action)
        {
            if (_transitioning) return;
            if (screenFadeOverlay == null)
            {
                action?.Invoke();
                return;
            }
            StartCoroutine(FadeSequence(action));
        }

        private IEnumerator FadeSequence(Action midpointAction)
        {
            _transitioning = true;
            // 0.30s total palette fade (0.15s fade out + 0.15s fade in on unscaled time)
            yield return Ease.Tween(0.15f, k =>
                screenFadeOverlay.color = Palette.WithAlpha(Palette.ShadowTint, k), Ease.OutCubic, unscaled: true);

            midpointAction?.Invoke();

            yield return Ease.Tween(0.15f, k =>
                screenFadeOverlay.color = Palette.WithAlpha(Palette.ShadowTint, 1f - k), Ease.OutCubic, unscaled: true);
            screenFadeOverlay.color = Palette.TransparentClear;
            _transitioning = false;
        }

        private void RefreshStageSelectorVisuals()
        {
            if (stageSelectBgs == null || GameLoop.Instance == null) return;
            int sel = GameLoop.Instance.SelectedStartFloor;
            for (int i = 0; i < stageSelectBgs.Length; i++)
            {
                bool active = (i + 1) == sel;
                if (stageSelectBgs[i] != null)
                    stageSelectBgs[i].color = active ? Palette.HeroBody : Palette.WithAlpha(Palette.BuffCardBg, 0.92f);
                if (stageSelectLabels != null && i < stageSelectLabels.Length && stageSelectLabels[i] != null)
                    stageSelectLabels[i].color = active ? Palette.ShadowTint : Palette.UiTextLight;
            }
        }

        private void RefreshDifficultyVisuals()
        {
            if (diffSelectBgs == null || GameLoop.Instance == null) return;
            int sel = (int)GameLoop.Instance.SelectedDifficulty;
            Color[] activeCols = { Palette.DiffNormal, Palette.DiffHard, Palette.DiffInferno };
            for (int i = 0; i < diffSelectBgs.Length; i++)
            {
                bool active = i == sel;
                if (diffSelectBgs[i] != null)
                    diffSelectBgs[i].color = active ? activeCols[Mathf.Clamp(i, 0, 2)] : Palette.WithAlpha(Palette.BuffCardBg, 0.90f);
                if (diffSelectLabels != null && i < diffSelectLabels.Length && diffSelectLabels[i] != null)
                    diffSelectLabels[i].color = active ? Palette.ShadowTint : Palette.UiTextLight;
            }
        }

        private void RefreshRecordTexts()
        {
            string badge = LiveProfileService.Instance != null
                ? LiveProfileService.Instance.BuildRecordBadgeText()
                : "尚无通关纪录 — 开启你的第一场黄胖团地牢冒险!";
            if (titleRecordText != null) titleRecordText.text = badge;
            if (endRecordText != null) endRecordText.text = badge;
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
            RefreshActiveBuffStrip();
        }

        private void RefreshActiveBuffStrip()
        {
            if (activeBuffsText == null || _heroStats == null) return;
            if (_heroStats.ActiveBuffNames.Count == 0)
            {
                activeBuffsText.text = "天赋: 暂无 (清房解锁三选一)";
                activeBuffsText.color = Palette.UiTextMuted;
            }
            else
            {
                activeBuffsText.text = "已获天赋: " + string.Join(" · ", _heroStats.ActiveBuffNames);
                activeBuffsText.color = Palette.AccentGold;
            }
        }

        private void RefreshCounters()
        {
            if (statsCounterText == null || GameLoop.Instance == null) return;
            StageInfo st = DungeonRunManager.GetStageInfo(GameLoop.Instance.CurrentFloor);
            string diff = GameLoop.Instance.ActiveDifficulty.DisplayName;
            string diffShort = diff.Length >= 2 ? diff.Substring(0, 2) : diff;
            statsCounterText.text = $"{diffShort} · {st.Code} · 币{GameLoop.Instance.Coins} · 杀{GameLoop.Instance.Kills}";
        }

        private void HandleGoalChanged(string text)
        {
            if (waveGoalText != null)
                waveGoalText.text = text;
        }

        private void HandleInteractPrompt(string prompt)
        {
            if (interactPromptRoot == null || interactPromptText == null) return;
            bool show = !string.IsNullOrEmpty(prompt) && GameLoop.Instance != null && GameLoop.Instance.State == RunState.Running;
            interactPromptRoot.SetActive(show);
            if (show) interactPromptText.text = prompt;
        }

        private void RefreshWeaponDock()
        {
            if (_heroCombat == null) return;
            var list = _heroCombat.Weapons;
            int active = _heroCombat.ActiveWeaponIndex;

            if (list.Count > 0 && slot0Text != null)
            {
                WeaponData w0 = list[0];
                slot0Text.text = $"[1] {w0.displayName}\n<size=72%>耗蓝 {w0.energyCost} · {w0.subtitle}</size>";
                if (slot0Bg != null) slot0Bg.color = active == 0 ? Palette.BuffCardHighlight : Palette.WithAlpha(Palette.UiPanelBg, 0.88f);
            }
            if (list.Count > 1 && slot1Text != null)
            {
                WeaponData w1 = list[1];
                slot1Text.text = $"[2] {w1.displayName}\n<size=72%>耗蓝 {w1.energyCost} · {w1.subtitle}</size>";
                if (slot1Bg != null) slot1Bg.color = active == 1 ? Palette.BuffCardHighlight : Palette.WithAlpha(Palette.UiPanelBg, 0.88f);
            }
        }

        private void RebuildMinimap()
        {
            if (minimapContainer == null || _dungeon == null || uiBarSprite == null) return;

            if (minimapTitleText != null)
                minimapTitleText.text = $"{_dungeon.CurrentStage.Code} · {_dungeon.CurrentStage.Name}";

            for (int i = minimapContainer.childCount - 1; i >= 0; i--)
                Destroy(minimapContainer.GetChild(i).gameObject);

            if (_dungeon.Rooms.Count == 0) return;

            int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
            foreach (var gp in _dungeon.Rooms.Keys)
            {
                if (gp.x < minX) minX = gp.x;
                if (gp.x > maxX) maxX = gp.x;
                if (gp.y < minY) minY = gp.y;
                if (gp.y > maxY) maxY = gp.y;
            }

            float rows = Mathf.Max(1, maxY - minY);
            float cols = Mathf.Max(1, maxX - minX);
            float cellX = cols >= 2 ? 48f : 52f;
            float cellY = rows >= 3 ? 33f : 38f;
            Vector2 centerGrid = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
            Vector2 mapCenterOffset = new Vector2(0f, -10f);

            Vector2 ToMapPos(Vector2 gp) => mapCenterOffset + new Vector2((gp.x - centerGrid.x) * cellX, (gp.y - centerGrid.y) * cellY);

            foreach (var kvp in _dungeon.Rooms)
            {
                Vector2Int gp = kvp.Key;
                Vector2Int north = gp + Vector2Int.up;
                Vector2Int east = gp + Vector2Int.right;
                if (_dungeon.Rooms.ContainsKey(north))
                    CreateMapRect("LinkN", ToMapPos(new Vector2(gp.x, gp.y + 0.5f)), new Vector2(7f, 14f), Palette.UiPanelBorder);
                if (_dungeon.Rooms.ContainsKey(east))
                    CreateMapRect("LinkE", ToMapPos(new Vector2(gp.x + 0.5f, gp.y)), new Vector2(18f, 7f), Palette.UiPanelBorder);
            }

            foreach (var kvp in _dungeon.Rooms)
            {
                DungeonRoomNode node = kvp.Value;
                bool isCurrent = _dungeon.ActiveRoom == node;
                Color col;
                string shortLabel;

                switch (node.Type)
                {
                    case DungeonRoomType.Treasure:
                        col = Palette.AccentGold;
                        shortLabel = "宝";
                        break;
                    case DungeonRoomType.Shop:
                        col = Palette.AccentEnergy;
                        shortLabel = "商";
                        break;
                    case DungeonRoomType.Shrine:
                        col = Palette.AltarGlow;
                        shortLabel = "祭";
                        break;
                    case DungeonRoomType.Trial:
                        col = node.Cleared ? Palette.DoorOpen : Palette.TrialViolet;
                        shortLabel = "试";
                        break;
                    case DungeonRoomType.Boss:
                        col = node.Cleared ? Palette.DoorOpen : Palette.UiHealth;
                        shortLabel = "王";
                        break;
                    case DungeonRoomType.Combat:
                        col = node.Cleared ? Palette.DoorOpen : Palette.AccentFire;
                        shortLabel = "战";
                        break;
                    default:
                        col = Palette.PropStone;
                        shortLabel = "起";
                        break;
                }

                if (isCurrent) col = Palette.HeroBody;
                else if (!node.Visited && node.Type != DungeonRoomType.Start) col = Palette.WithAlpha(col, 0.55f);

                Vector2 pos = ToMapPos(node.GridPos);
                var tile = CreateMapRect($"Room_{node.Type}", pos, isCurrent ? new Vector2(36f, 24f) : new Vector2(32f, 20f), col);

                if (uiFont != null)
                {
                    var txtGo = new GameObject("Tag");
                    txtGo.transform.SetParent(tile.transform, false);
                    var tmp = txtGo.AddComponent<TextMeshProUGUI>();
                    tmp.font = uiFont;
                    tmp.text = shortLabel;
                    tmp.fontSize = 14f;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.color = Palette.ShadowTint;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.raycastTarget = false;
                    var rt = tmp.rectTransform;
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                }
            }
        }

        private GameObject CreateMapRect(string name, Vector2 anchoredPos, Vector2 size, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(minimapContainer, false);
            var img = go.AddComponent<Image>();
            img.sprite = uiBarSprite;
            img.color = col;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return go;
        }

        private void ShowBuffChoices(List<RoguelikeBuffData> choices)
        {
            if (buffOverlay == null || choices == null) return;
            buffOverlay.SetActive(true);

            for (int i = 0; i < 3; i++)
            {
                bool has = i < choices.Count;
                if (buffCardButtons != null && i < buffCardButtons.Length && buffCardButtons[i] != null)
                    buffCardButtons[i].gameObject.SetActive(has);
                if (!has) continue;

                RoguelikeBuffData b = choices[i];
                Color rarityCol = b.GetRarityColor();
                if (buffCardButtons != null && i < buffCardButtons.Length && buffCardButtons[i] != null)
                {
                    var cardImg = buffCardButtons[i].GetComponent<Image>();
                    if (cardImg != null)
                        cardImg.color = b.rarity == BuffRarity.Cursed ? Palette.CursedCardBg : Palette.BuffCardBg;
                    var outline = buffCardButtons[i].GetComponent<Outline>();
                    if (outline != null)
                        outline.effectColor = rarityCol;
                }
                if (buffCardAccentBars != null && i < buffCardAccentBars.Length && buffCardAccentBars[i] != null)
                    buffCardAccentBars[i].color = rarityCol;
                if (buffCardTitles != null && i < buffCardTitles.Length && buffCardTitles[i] != null)
                    buffCardTitles[i].text = $"[{i + 1}] {b.title}";
                if (buffCardTags != null && i < buffCardTags.Length && buffCardTags[i] != null)
                {
                    buffCardTags[i].text = $"{b.GetRarityBadge()} {b.tag}";
                    buffCardTags[i].color = rarityCol;
                }
                if (buffCardDescs != null && i < buffCardDescs.Length && buffCardDescs[i] != null)
                    buffCardDescs[i].text = b.description;
            }

            StartCoroutine(PopPanelIn(buffOverlay.transform));
        }

        private void HandleHeroDamaged(int amount, bool shieldOnly)
        {
            TriggerScreenFlash(shieldOnly ? Palette.ShieldGlow : Palette.TelegraphRed, shieldOnly ? 0.25f : 0.42f, 0.18f);
        }

        private void HandleStateChanged(RunState state)
        {
            ApplyShellVisibility(state);

            if (state == RunState.Running && _dungeon != null)
            {
                StageInfo st = _dungeon.CurrentStage;
                ShowBanner($"{st.Code} · {st.Name} — 出发!");
            }

            if (endOverlay != null && (state == RunState.Won || state == RunState.Lost))
            {
                bool won = state == RunState.Won;
                int floor = GameLoop.Instance != null ? GameLoop.Instance.CurrentFloor : 1;
                StageInfo curSt = DungeonRunManager.GetStageInfo(floor);
                StageInfo nextSt = DungeonRunManager.GetStageInfo(floor + 1);

                if (endTitleText != null)
                {
                    if (!won)
                        endTitleText.text = "黄胖团倒下了...";
                    else if (floor == 4)
                        endTitleText.text = "全四关大通关! 极寒地牢霸主诞生!";
                    else
                        endTitleText.text = $"{curSt.Code} · {curSt.Name} 通关胜利!";
                    endTitleText.color = won ? Palette.HeroBody : Palette.UiHealth;
                }

                if (endSummaryText != null && GameLoop.Instance != null)
                {
                    int buffCount = _heroStats != null ? _heroStats.ActiveBuffNames.Count : 0;
                    string diff = GameLoop.Instance.ActiveDifficulty.DisplayName;
                    endSummaryText.text = $"难度: {diff}  ·  击杀: {GameLoop.Instance.Kills}  ·  金币: {GameLoop.Instance.Coins}  ·  天赋: {buffCount}  ·  用时: {GameLoop.Instance.RunElapsedSeconds:F1}s";
                }

                if (endNextFloorButton != null)
                    endNextFloorButton.gameObject.SetActive(won);
                if (endNextFloorLabel != null && won)
                {
                    endNextFloorLabel.text = floor < 4
                        ? $"进入{nextSt.Code}: {nextSt.Name}"
                        : $"挑战无尽 {floor + 1} 层 ({nextSt.Name})";
                }

                RefreshRecordTexts();
                TriggerScreenFlash(won ? Palette.HeroBody : Palette.TelegraphRed, 0.45f, 0.28f);
                if (!won) CombatAudio.Instance?.PlayDefeat();
                StartCoroutine(PopPanelIn(endOverlay.transform));
            }
        }

        private void ApplyShellVisibility(RunState state)
        {
            bool isTitle = state == RunState.Ready;
            if (titleOverlay != null) titleOverlay.SetActive(isTitle);
            if (gameplayHudRoot != null) gameplayHudRoot.SetActive(!isTitle);
            if (pauseOverlay != null) pauseOverlay.SetActive(state == RunState.Paused);
            if (buffOverlay != null && state != RunState.ChoosingBuff) buffOverlay.SetActive(false);
            if (endOverlay != null) endOverlay.SetActive(state == RunState.Won || state == RunState.Lost);
            if (isTitle && interactPromptRoot != null) interactPromptRoot.SetActive(false);
            if (state == RunState.Running && _settingsOpen) OpenSettings(false);
        }

        private void ShowBanner(string message)
        {
            if (waveBannerRoot == null || waveBannerText == null) return;
            if (GameLoop.Instance != null && GameLoop.Instance.State == RunState.Ready) return;
            waveBannerText.text = message;
            if (_bannerRoutine != null) StopCoroutine(_bannerRoutine);
            _bannerRoutine = StartCoroutine(WaveBannerSequence());
        }

        private IEnumerator WaveBannerSequence()
        {
            waveBannerRoot.SetActive(true);
            Transform t = waveBannerRoot.transform;
            yield return Ease.Tween(0.32f, k => t.localScale = Vector3.one * k, Ease.OutBack, unscaled: true);
            yield return new WaitForSecondsRealtime(1.55f);
            yield return Ease.Tween(0.22f, k => t.localScale = Vector3.one * (1f - k), Ease.OutCubic, unscaled: true);
            waveBannerRoot.SetActive(false);
            _bannerRoutine = null;
        }

        private IEnumerator PopPanelIn(Transform panel)
        {
            yield return Ease.Tween(0.30f, k => panel.localScale = Vector3.one * k, Ease.OutBack, unscaled: true);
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
