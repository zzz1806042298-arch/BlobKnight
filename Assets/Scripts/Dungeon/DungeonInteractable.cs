using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BlobKnight
{
    public enum InteractableKind
    {
        TreasureChest,
        ShopHealPotion,
        ShopPowerCrystal,
        ShopWeaponStand,
        NextFloorPortal,
        BloodAltar,
        FortuneGacha
    }

    /// <summary>
    /// Interactive dungeon prop (Golden Treasure Chest, Shop Pedestals, Swirling Next-Floor Portal).
    /// Prompts [E] when hero steps close and triggers juicy feedback + rewards.
    /// </summary>
    public class DungeonInteractable : MonoBehaviour
    {
        public static DungeonInteractable ActiveHovered { get; private set; }
        public static event Action<string> PromptChanged;

        private InteractableKind _kind;
        private int _coinCost;
        private WeaponKind _rewardWeapon;
        private Transform _hero;
        private Transform _animatedPart;
        private bool _used;
        private int _usesRemaining = 1;
        private float _interactRadius = 2.75f;
        private Action _customAction;

        public string PromptLabel { get; private set; }
        public bool IsUsed => _used;

        public void Initialize(
            InteractableKind kind, Transform hero, Transform animatedPart,
            int coinCost = 0, WeaponKind rewardWeapon = WeaponKind.SaltedFishCannon, Action customAction = null)
        {
            _kind = kind;
            _hero = hero;
            _animatedPart = animatedPart;
            _coinCost = coinCost;
            _rewardWeapon = rewardWeapon;
            _customAction = customAction;
            _used = false;
            _usesRemaining = kind == InteractableKind.FortuneGacha ? 2 : 1;
            UpdatePromptLabel();
        }

        private void OnDisable()
        {
            if (ActiveHovered == this)
            {
                ActiveHovered = null;
                PromptChanged?.Invoke(null);
            }
        }

        private void Update()
        {
            if (GameLoop.Instance != null && GameLoop.Instance.State != RunState.Running) return;

            if (_animatedPart != null && !_used)
            {
                if (_kind == InteractableKind.NextFloorPortal)
                    _animatedPart.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
                else if (_kind != InteractableKind.TreasureChest)
                {
                    Vector3 lp = _animatedPart.localPosition;
                    lp.y = 1.18f + Mathf.Sin(Time.time * 3.2f + transform.position.x) * 0.12f;
                    _animatedPart.localPosition = lp;
                    _animatedPart.Rotate(0f, 75f * Time.deltaTime, 0f, Space.World);
                }
            }

            if (_used || _hero == null)
            {
                if (ActiveHovered == this)
                {
                    ActiveHovered = null;
                    PromptChanged?.Invoke(null);
                }
                return;
            }

            Vector3 d = _hero.position - transform.position;
            d.y = 0f;
            bool inRange = d.magnitude <= _interactRadius;

            if (inRange)
            {
                if (ActiveHovered != this)
                {
                    ActiveHovered = this;
                    PromptChanged?.Invoke(PromptLabel);
                }

                Keyboard kb = Keyboard.current;
                if (kb != null && kb.eKey.wasPressedThisFrame)
                    Interact();
            }
            else if (ActiveHovered == this)
            {
                ActiveHovered = null;
                PromptChanged?.Invoke(null);
            }
        }

        public bool Interact()
        {
            if (_used) return false;

            var loop = GameLoop.Instance;
            var stats = _hero != null ? _hero.GetComponent<HeroStats>() : null;
            var combat = _hero != null ? _hero.GetComponent<HeroCombat>() : null;

            if (_coinCost > 0 && (loop == null || !loop.TrySpendCoins(_coinCost)))
            {
                CombatAudio.Instance?.PlayUiClick();
                CombatPoolManager.Instance?.ShowFloatingText(
                    transform.position + new Vector3(0f, 1.8f, 0f), $"金币不足 (需 {_coinCost} G)", Palette.UiHealth, 4.8f, 0.8f);
                return false;
            }

            switch (_kind)
            {
                case InteractableKind.TreasureChest:
                    _used = true;
                    if (_animatedPart != null)
                        _animatedPart.localRotation = Quaternion.Euler(-75f, 0f, 0f); // pop chest lid open!
                    WeaponData chestWep = WeaponData.CreatePreset(_rewardWeapon);
                    combat?.AddOrReplaceSecondaryWeapon(chestWep);
                    stats?.RestoreEnergy(60);
                    CombatPoolManager.Instance?.PlayMilestoneConfetti(transform.position);
                    CombatPoolManager.Instance?.ShowFloatingText(
                        transform.position + new Vector3(0f, 1.9f, 0f), $"开出神器: {chestWep.displayName}!", Palette.AccentGold, 5.6f, 1.3f);
                    CombatAudio.Instance?.PlayMilestone();
                    CombatFeedback.Instance?.Shake(0.22f);
                    break;

                case InteractableKind.ShopHealPotion:
                    _used = true;
                    stats?.Heal(3);
                    stats?.RestoreEnergy(100);
                    if (_animatedPart != null) _animatedPart.gameObject.SetActive(false);
                    CombatPoolManager.Instance?.PlayHitSparks(transform.position + new Vector3(0f, 1.1f, 0f), Palette.AccentHeal, 16);
                    CombatPoolManager.Instance?.ShowFloatingText(
                        transform.position + new Vector3(0f, 1.8f, 0f), "回复 +3 HP & +100 能量!", Palette.AccentHeal, 5.2f, 1.0f);
                    CombatAudio.Instance?.PlayPickup();
                    break;

                case InteractableKind.ShopPowerCrystal:
                    _used = true;
                    if (stats != null)
                    {
                        stats.DamageMultiplier += 0.25f;
                        stats.UpgradeMaxShield(1);
                    }
                    if (_animatedPart != null) _animatedPart.gameObject.SetActive(false);
                    CombatPoolManager.Instance?.PlayHitSparks(transform.position + new Vector3(0f, 1.1f, 0f), Palette.AccentFire, 18);
                    CombatPoolManager.Instance?.ShowFloatingText(
                        transform.position + new Vector3(0f, 1.8f, 0f), "攻击 +25% · 护盾上限 +1!", Palette.AccentFire, 5.2f, 1.1f);
                    CombatAudio.Instance?.PlayMilestone();
                    break;

                case InteractableKind.ShopWeaponStand:
                    _used = true;
                    WeaponData shopWep = WeaponData.CreatePreset(_rewardWeapon);
                    combat?.AddOrReplaceSecondaryWeapon(shopWep);
                    if (_animatedPart != null) _animatedPart.gameObject.SetActive(false);
                    CombatPoolManager.Instance?.PlayMilestoneConfetti(transform.position);
                    CombatPoolManager.Instance?.ShowFloatingText(
                        transform.position + new Vector3(0f, 1.9f, 0f), $"购入: {shopWep.displayName}!", Palette.AccentEnergy, 5.4f, 1.2f);
                    CombatAudio.Instance?.PlayMilestone();
                    break;

                case InteractableKind.NextFloorPortal:
                    _used = true;
                    CombatAudio.Instance?.PlayMilestone();
                    CombatPoolManager.Instance?.PlayMilestoneConfetti(transform.position);
                    _customAction?.Invoke();
                    break;

                case InteractableKind.BloodAltar:
                    if (stats == null || !stats.TrySacrificeHp(2))
                    {
                        CombatAudio.Instance?.PlayUiClick();
                        CombatPoolManager.Instance?.ShowFloatingText(
                            transform.position + new Vector3(0f, 1.9f, 0f), "血量不足 (需保留 >2 HP)", Palette.UiHealth, 4.8f, 0.9f);
                        return false;
                    }
                    _used = true;
                    stats.DamageMultiplier += 0.35f;
                    WeaponKind[] epicPool =
                    {
                        WeaponKind.ThunderFishKing,
                        WeaponKind.OrbitalStarCannon,
                        WeaponKind.FrostBoomerang,
                        WeaponKind.GatlingBubble
                    };
                    WeaponData altarWep = WeaponData.CreatePreset(epicPool[UnityEngine.Random.Range(0, epicPool.Length)]);
                    combat?.AddOrReplaceSecondaryWeapon(altarWep);
                    if (_animatedPart != null) _animatedPart.gameObject.SetActive(false);
                    CombatPoolManager.Instance?.PlayHitSparks(transform.position + new Vector3(0f, 1.3f, 0f), Palette.AltarGlow, 24);
                    CombatPoolManager.Instance?.PlayMilestoneConfetti(transform.position);
                    CombatPoolManager.Instance?.ShowFloatingText(
                        transform.position + new Vector3(0f, 2.0f, 0f), $"血祭赐福: {altarWep.displayName} & 伤害+35%!", Palette.AltarGlow, 5.4f, 1.35f);
                    CombatAudio.Instance?.PlayMilestone();
                    CombatFeedback.Instance?.Shake(0.32f);
                    break;

                case InteractableKind.FortuneGacha:
                    _usesRemaining = Mathf.Max(0, _usesRemaining - 1);
                    if (_usesRemaining <= 0) _used = true;
                    int roll = UnityEngine.Random.Range(0, 4);
                    if (roll == 0)
                    {
                        WeaponData legWep = WeaponData.CreatePreset(
                            UnityEngine.Random.value < 0.5f ? WeaponKind.ThunderFishKing : WeaponKind.OrbitalStarCannon);
                        combat?.AddOrReplaceSecondaryWeapon(legWep);
                        stats?.RestoreEnergy(100);
                        CombatPoolManager.Instance?.PlayMilestoneConfetti(transform.position);
                        CombatPoolManager.Instance?.ShowFloatingText(
                            transform.position + new Vector3(0f, 2.0f, 0f), $"扭蛋大吉! {legWep.displayName}!", Palette.GachaGold, 5.6f, 1.3f);
                        CombatAudio.Instance?.PlayMilestone();
                    }
                    else if (roll == 1)
                    {
                        stats?.Heal(2);
                        stats?.RefillShield();
                        if (stats != null) stats.DamageMultiplier += 0.15f;
                        CombatPoolManager.Instance?.PlayHitSparks(transform.position + new Vector3(0f, 1.2f, 0f), Palette.AccentHeal, 18);
                        CombatPoolManager.Instance?.ShowFloatingText(
                            transform.position + new Vector3(0f, 2.0f, 0f), "扭蛋吉! +2血 满盾 伤害+15%!", Palette.AccentHeal, 5.2f, 1.2f);
                        CombatAudio.Instance?.PlayPickup();
                    }
                    else if (roll == 2)
                    {
                        for (int c = 0; c < 6; c++)
                            CombatPoolManager.Instance?.SpawnPickup(transform.position + new Vector3(0f, 0.8f, 0f), PickupKind.GoldCoin, 2, _hero, stats);
                        CombatPoolManager.Instance?.PlayHitSparks(transform.position + new Vector3(0f, 1.2f, 0f), Palette.GachaGold, 20);
                        CombatPoolManager.Instance?.ShowFloatingText(
                            transform.position + new Vector3(0f, 2.0f, 0f), "扭蛋暴富! 爆出金币喷泉!", Palette.GachaGold, 5.2f, 1.15f);
                        CombatAudio.Instance?.PlayMilestone();
                    }
                    else
                    {
                        for (int c = 0; c < 5; c++)
                            CombatPoolManager.Instance?.SpawnPickup(transform.position + new Vector3(0f, 0.8f, 0f), PickupKind.GoldCoin, 2, _hero, stats);
                        _customAction?.Invoke();
                        CombatPoolManager.Instance?.ShowFloatingText(
                            transform.position + new Vector3(0f, 2.0f, 0f), "整活陷阱! 自爆怪+双倍金币!", Palette.TrapWarn, 5.4f, 1.25f);
                        CombatAudio.Instance?.PlayHit(true);
                    }
                    if (_used && _animatedPart != null) _animatedPart.gameObject.SetActive(false);
                    UpdatePromptLabel();
                    break;
            }

            if (ActiveHovered == this)
            {
                ActiveHovered = null;
                PromptChanged?.Invoke(null);
            }
            return true;
        }

        private void UpdatePromptLabel()
        {
            switch (_kind)
            {
                case InteractableKind.TreasureChest:
                    PromptLabel = "[E] 开启黄金奇趣宝箱 (免费神器!)";
                    break;
                case InteractableKind.ShopHealPotion:
                    PromptLabel = $"[E] 购买 活力大药水 (+3血 +100蓝) · {_coinCost} 金币";
                    break;
                case InteractableKind.ShopPowerCrystal:
                    PromptLabel = $"[E] 购买 力量宝石 (+25%伤害 +1蓝盾) · {_coinCost} 金币";
                    break;
                case InteractableKind.ShopWeaponStand:
                    var w = WeaponData.CreatePreset(_rewardWeapon);
                    PromptLabel = $"[E] 购买 {w.displayName} ({w.subtitle}) · {_coinCost} 金币";
                    break;
                case InteractableKind.NextFloorPortal:
                    PromptLabel = "[E] 踏入传送门 — 挑战下一层地牢!";
                    break;
                case InteractableKind.BloodAltar:
                    PromptLabel = "[E] 血祭祭坛 (献祭 2 HP · 换传说神器+35%伤害!)";
                    break;
                case InteractableKind.FortuneGacha:
                    PromptLabel = $"[E] 命运扭蛋机 ({_coinCost} 金币 · 剩 {_usesRemaining} 次)";
                    break;
            }
        }
    }
}
