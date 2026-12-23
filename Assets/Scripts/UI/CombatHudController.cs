using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Soul Knight HUD + Live Dungeon Minimap + Interactive [E] Prompt + [F] Skill Badge +
    /// 3-Choice Roguelike Buff Card Overlay + Pause & Endless-Floor Victory/Defeat Screens.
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

        [Header("Goal, Counters & Active Buff Strip")]
        [SerializeField] private TextMeshProUGUI waveGoalText;
        [SerializeField] private TextMeshProUGUI statsCounterText;
        [SerializeField] private TextMeshProUGUI dashStatusText;
        [SerializeField] private TextMeshProUGUI skillStatusText;
        [SerializeField] private TextMeshProUGUI activeBuffsText;

        [Header("Minimap & Interact Prompt")]
        [SerializeField] private RectTransform minimapContainer;
        [SerializeField] private Sprite uiBarSprite;
        [SerializeField] private TMP_FontAsset uiFont;
        [SerializeField] private GameObject interactPromptRoot;
        [SerializeField] private TextMeshProUGUI interactPromptText;

        [Header("Dual Weapon Dock")]
        [SerializeField] private UnityEngine.UI.Image slot0Bg;
        [SerializeField] private UnityEngine.UI.Image slot1Bg;
        [SerializeField] private TextMeshProUGUI slot0Text;
        [SerializeField] private TextMeshProUGUI slot1Text;

        [Header("Roguelike 3-Choice Buff Overlay")]
        [SerializeField] private GameObject buffOverlay;
        [SerializeField] private UnityEngine.UI.Button[] buffCardButtons;
        [SerializeField] private UnityEngine.UI.Image[] buffCardAccentBars;
        [SerializeField] private TextMeshProUGUI[] buffCardTitles;
        [SerializeField] private TextMeshProUGUI[] buffCardTags;
        [SerializeField] private TextMeshProUGUI[] buffCardDescs;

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
        [SerializeField] private UnityEngine.UI.Button endNextFloorButton;
        [SerializeField] private UnityEngine.UI.Image screenFlashOverlay;

        private HeroStats _heroStats;
        private HeroCombat _heroCombat;
        private BlobHeroController _heroController;
        private DungeonRunManager _dungeon;

        private float _targetHpFill = 1f;
        private float _targetShieldFill = 1f;
        private float _targetEnergyFill = 1f;
        private Coroutine _bannerRoutine;
        private Coroutine _flashRoutine;

        public void BindAllWidgets(
            UnityEngine.UI.Image hpImg, UnityEngine.UI.Image shImg, UnityEngine.UI.Image enImg,
            TextMeshProUGUI hpTxt, TextMeshProUGUI shTxt, TextMeshProUGUI enTxt,
            TextMeshProUGUI goalTxt, TextMeshProUGUI counterTxt, TextMeshProUGUI dashTxt, TextMeshProUGUI skillTxt, TextMeshProUGUI buffsTxt,
            RectTransform mapContainer, Sprite barSprite, TMP_FontAsset fontAsset,
            GameObject promptObj, TextMeshProUGUI promptTxt,
            UnityEngine.UI.Image s0Bg, UnityEngine.UI.Image s1Bg, TextMeshProUGUI s0Txt, TextMeshProUGUI s1Txt,
            GameObject buffObj, UnityEngine.UI.Button[] cardBtns, UnityEngine.UI.Image[] cardAccents,
            TextMeshProUGUI[] cardTitles, TextMeshProUGUI[] cardTags, TextMeshProUGUI[] cardDescs,
            GameObject bannerObj, TextMeshProUGUI bannerTxt,
            GameObject pauseObj, UnityEngine.UI.Button resBtn, UnityEngine.UI.Button pRestartBtn,
            GameObject endObj, TextMeshProUGUI endTitle, TextMeshProUGUI endSummary, UnityEngine.UI.Button eRestartBtn, UnityEngine.UI.Button eNextFloorBtn,
            UnityEngine.UI.Image flashImg)
        {
            hpFill = hpImg; shieldFill = shImg; energyFill = enImg;
            hpText = hpTxt; shieldText = shTxt; energyText = enTxt;
            waveGoalText = goalTxt; statsCounterText = counterTxt; dashStatusText = dashTxt; skillStatusText = skillTxt; activeBuffsText = buffsTxt;
            minimapContainer = mapContainer; uiBarSprite = barSprite; uiFont = fontAsset;
            interactPromptRoot = promptObj; interactPromptText = promptTxt;
            slot0Bg = s0Bg; slot1Bg = s1Bg; slot0Text = s0Txt; slot1Text = s1Txt;
            buffOverlay = buffObj; buffCardButtons = cardBtns; buffCardAccentBars = cardAccents;
            buffCardTitles = cardTitles; buffCardTags = cardTags; buffCardDescs = cardDescs;
            waveBannerRoot = bannerObj; waveBannerText = bannerTxt;
            pauseOverlay = pauseObj; resumeButton = resBtn; pauseRestartButton = pRestartBtn;
            endOverlay = endObj; endTitleText = endTitle; endSummaryText = endSummary; endRestartButton = eRestartBtn; endNextFloorButton = eNextFloorBtn;
            screenFlashOverlay = flashImg;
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
                GameLoop.Instance.BuffChoiceOpened += ShowBuffChoices;
                GameLoop.Instance.BuffChosen += _ => RefreshActiveBuffStrip();
            }

            if (resumeButton != null)
                resumeButton.onClick.AddListener(() => { CombatAudio.Instance?.PlayUiClick(); GameLoop.Instance?.ResumeRun(); });
            if (pauseRestartButton != null)
                pauseRestartButton.onClick.AddListener(() => { CombatAudio.Instance?.PlayUiClick(); GameLoop.Instance?.RestartRun(); });
            if (endRestartButton != null)
                endRestartButton.onClick.AddListener(() => { CombatAudio.Instance?.PlayUiClick(); GameLoop.Instance?.RestartRun(); });
            if (endNextFloorButton != null)
                endNextFloorButton.onClick.AddListener(() =>
                {
                    CombatAudio.Instance?.PlayUiClick();
                    if (endOverlay != null) endOverlay.SetActive(false);
                    DungeonRunManager.Instance?.GoToNextFloor();
                });

            if (buffCardButtons != null)
            {
                for (int i = 0; i < buffCardButtons.Length; i++)
                {
                    int idx = i;
                    if (buffCardButtons[i] != null)
                        buffCardButtons[i].onClick.AddListener(() => GameLoop.Instance?.SelectBuffChoice(idx));
                }
            }

            if (pauseOverlay != null) pauseOverlay.SetActive(false);
            if (endOverlay != null) endOverlay.SetActive(false);
            if (buffOverlay != null) buffOverlay.SetActive(false);
            if (waveBannerRoot != null) waveBannerRoot.SetActive(false);
            if (interactPromptRoot != null) interactPromptRoot.SetActive(false);
            if (screenFlashOverlay != null) screenFlashOverlay.color = Palette.TransparentClear;

            RefreshVitals();
            RefreshCounters();
            RefreshWeaponDock();
            RefreshActiveBuffStrip();
            RebuildMinimap();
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
        }

        private void Update()
        {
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
            statsCounterText.text = $"第 {GameLoop.Instance.CurrentFloor} 层 · 金币 {GameLoop.Instance.Coins} · 击杀 {GameLoop.Instance.Kills}";
        }

        private void HandleGoalChanged(string text)
        {
            if (waveGoalText != null)
                waveGoalText.text = text;
        }

        private void HandleInteractPrompt(string prompt)
        {
            if (interactPromptRoot == null || interactPromptText == null) return;
            bool show = !string.IsNullOrEmpty(prompt);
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

            for (int i = minimapContainer.childCount - 1; i >= 0; i--)
                Destroy(minimapContainer.GetChild(i).gameObject);

            const float cellX = 52f;
            const float cellY = 38f;
            Vector2 originOffset = new Vector2(0f, -34f);

            // Draw corridor connectors first
            foreach (var kvp in _dungeon.Rooms)
            {
                Vector2Int gp = kvp.Key;
                Vector2Int north = gp + Vector2Int.up;
                Vector2Int east = gp + Vector2Int.right;
                if (_dungeon.Rooms.ContainsKey(north))
                    CreateMapRect("LinkN", originOffset + new Vector2(gp.x * cellX, (gp.y + 0.5f) * cellY), new Vector2(8f, 16f), Palette.UiPanelBorder);
                if (_dungeon.Rooms.ContainsKey(east))
                    CreateMapRect("LinkE", originOffset + new Vector2((gp.x + 0.5f) * cellX, gp.y * cellY), new Vector2(18f, 8f), Palette.UiPanelBorder);
            }

            // Draw room tiles with semantic roguelike color coding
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

                Vector2 pos = originOffset + new Vector2(node.GridPos.x * cellX, node.GridPos.y * cellY);
                var tile = CreateMapRect($"Room_{node.Type}", pos, isCurrent ? new Vector2(38f, 26f) : new Vector2(34f, 22f), col);

                if (uiFont != null)
                {
                    var txtGo = new GameObject("Tag");
                    txtGo.transform.SetParent(tile.transform, false);
                    var tmp = txtGo.AddComponent<TextMeshProUGUI>();
                    tmp.font = uiFont;
                    tmp.text = shortLabel;
                    tmp.fontSize = 15f;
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
            var img = go.AddComponent<UnityEngine.UI.Image>();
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
                if (buffCardAccentBars != null && i < buffCardAccentBars.Length && buffCardAccentBars[i] != null)
                    buffCardAccentBars[i].color = b.accentColor;
                if (buffCardTitles != null && i < buffCardTitles.Length && buffCardTitles[i] != null)
                    buffCardTitles[i].text = $"[{i + 1}] {b.title}";
                if (buffCardTags != null && i < buffCardTags.Length && buffCardTags[i] != null)
                {
                    buffCardTags[i].text = b.tag;
                    buffCardTags[i].color = b.accentColor;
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
            if (pauseOverlay != null) pauseOverlay.SetActive(state == RunState.Paused);
            if (buffOverlay != null && state != RunState.ChoosingBuff) buffOverlay.SetActive(false);

            if (endOverlay != null)
            {
                bool ended = state == RunState.Won || state == RunState.Lost;
                endOverlay.SetActive(ended);
                if (ended)
                {
                    bool won = state == RunState.Won;
                    int floor = GameLoop.Instance != null ? GameLoop.Instance.CurrentFloor : 1;
                    if (endTitleText != null)
                    {
                        endTitleText.text = won ? $"第 {floor} 层地牢通关胜利!" : "黄胖团倒下了...";
                        endTitleText.color = won ? Palette.HeroBody : Palette.UiHealth;
                    }
                    if (endSummaryText != null && GameLoop.Instance != null)
                    {
                        int buffCount = _heroStats != null ? _heroStats.ActiveBuffNames.Count : 0;
                        endSummaryText.text = $"击杀怪物: {GameLoop.Instance.Kills}  ·  金币: {GameLoop.Instance.Coins}  ·  天赋: {buffCount}  ·  用时: {GameLoop.Instance.RunElapsedSeconds:F1}s";
                    }
                    if (endNextFloorButton != null)
                        endNextFloorButton.gameObject.SetActive(won);

                    TriggerScreenFlash(won ? Palette.HeroBody : Palette.TelegraphRed, 0.45f, 0.28f);
                    if (!won) CombatAudio.Instance?.PlayDefeat();
                    StartCoroutine(PopPanelIn(endOverlay.transform));
                }
            }
        }

        private void ShowBanner(string message)
        {
            if (waveBannerRoot == null || waveBannerText == null) return;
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
            yield return Ease.Tween(0.32f, k => panel.localScale = Vector3.one * k, Ease.OutBack, unscaled: true);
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
