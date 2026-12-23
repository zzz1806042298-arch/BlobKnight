using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlobKnight
{
    public enum BuffRarity
    {
        Rare,
        Epic,
        Legendary,
        Cursed
    }

    public enum RoguelikeBuffId
    {
        Multishot,
        Ricochet,
        Piercing,
        ExplosiveCrits,
        RapidTrigger,
        TitanShield,
        ThunderCrit,
        HyperDashNova,
        LootMagnet,
        Frostbite,
        ChainLightning,
        VampireBlob,
        OrbitingBlades,
        BulletTimeDash,
        GlassCannonCurse,
        GreedCurse
    }

    /// <summary>
    /// Roguelike 3-choice talent card definitions with rarity tiers (Rare/Epic/Legendary/Cursed)
    /// that dramatically reshape combat builds mid-run.
    /// </summary>
    public class RoguelikeBuffData
    {
        public RoguelikeBuffId id;
        public BuffRarity rarity;
        public string title;
        public string tag;
        public string description;
        public Color accentColor;

        public Color GetRarityColor()
        {
            switch (rarity)
            {
                case BuffRarity.Epic: return Palette.RarityPurple;
                case BuffRarity.Legendary: return Palette.RarityGold;
                case BuffRarity.Cursed: return Palette.RarityCursed;
                default: return Palette.RarityBlue;
            }
        }

        public string GetRarityBadge()
        {
            switch (rarity)
            {
                case BuffRarity.Epic: return "[史诗]";
                case BuffRarity.Legendary: return "[传说]";
                case BuffRarity.Cursed: return "[诅咒!]";
                default: return "[精良]";
            }
        }

        public static List<RoguelikeBuffData> GetAllBuffs()
        {
            return new List<RoguelikeBuffData>
            {
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.Multishot,
                    rarity = BuffRarity.Legendary,
                    title = "多重弹幕",
                    tag = "输出质变",
                    description = "所有武器每次开火额外 +1 发子弹，满屏弹幕爽感翻倍!",
                    accentColor = Palette.RarityGold
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.Ricochet,
                    rarity = BuffRarity.Rare,
                    title = "墙壁弹射",
                    tag = "花式清房",
                    description = "所有子弹额外获得 +2 次撞墙弹射，躲在柱子后也能打怪!",
                    accentColor = Palette.PortalViolet
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.Piercing,
                    rarity = BuffRarity.Rare,
                    title = "穿透射线",
                    tag = "群怪克星",
                    description = "子弹可穿透 +2 名敌人，一发串联整排史莱姆!",
                    accentColor = Palette.AccentEnergy
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.ExplosiveCrits,
                    rarity = BuffRarity.Epic,
                    title = "爆裂暴击",
                    tag = "范围轰炸",
                    description = "暴击率 +12%，每次暴击触发范围爆炸轰飞周围怪物!",
                    accentColor = Palette.CritGold
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.RapidTrigger,
                    rarity = BuffRarity.Rare,
                    title = "极速扳机",
                    tag = "手感起飞",
                    description = "全武器射速 +32%，同时提升 15% 移动速度!",
                    accentColor = Palette.AccentHeal
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.TitanShield,
                    rarity = BuffRarity.Rare,
                    title = "泰坦蓝盾",
                    tag = "生存拉满",
                    description = "护盾上限 +3 并立刻回满，脱战自动回盾速度提升 50%!",
                    accentColor = Palette.UiShield
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.ThunderCrit,
                    rarity = BuffRarity.Epic,
                    title = "雷霆重击",
                    tag = "暴力伤害",
                    description = "全武器伤害 +28%，暴击率 +20%!",
                    accentColor = Palette.HeroBody
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.HyperDashNova,
                    rarity = BuffRarity.Epic,
                    title = "疾风胖团",
                    tag = "冲刺放弹",
                    description = "移速 +20%，冲刺落地时向四周发射 6 颗奥术星弹!",
                    accentColor = Palette.AccentEnergy
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.LootMagnet,
                    rarity = BuffRarity.Rare,
                    title = "暴富磁铁",
                    tag = "续航经济",
                    description = "拾取磁吸范围翻倍，金币双倍掉落，击杀额外回复 15 能量!",
                    accentColor = Palette.AccentGold
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.Frostbite,
                    rarity = BuffRarity.Epic,
                    title = "寒冰冻结",
                    tag = "控制碎冰",
                    description = "暴击冻结敌人 1.35s! 对冰冻目标暴击造成额外 +25% 碎冰伤害!",
                    accentColor = Palette.FrostIce
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.ChainLightning,
                    rarity = BuffRarity.Legendary,
                    title = "连锁闪电",
                    tag = "全屏电弧",
                    description = "命中怪物时自动跃迁电弧打击 5.2m 内最多 2 名周围敌人!",
                    accentColor = Palette.LightningCyan
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.VampireBlob,
                    rarity = BuffRarity.Epic,
                    title = "吸血胖团",
                    tag = "越战越勇",
                    description = "每击杀 5 名敌人立刻回复 +1 点生命值，高难续航神器!",
                    accentColor = Palette.AltarGlow
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.OrbitingBlades,
                    rarity = BuffRarity.Legendary,
                    title = "环绕星刃",
                    tag = "攻防一体",
                    description = "召唤 2 把旋转黄金星刃围绕黄胖团，切怪同时蒸发敌方弹幕!",
                    accentColor = Palette.RarityGold
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.BulletTimeDash,
                    rarity = BuffRarity.Epic,
                    title = "子弹时间",
                    tag = "极限闪避",
                    description = "冲刺瞬间触发 0.45s 战术慢动作并回复 22 点能量!",
                    accentColor = Palette.FrostGlow
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.GlassCannonCurse,
                    rarity = BuffRarity.Cursed,
                    title = "狂暴血契",
                    tag = "高危高爆",
                    description = "伤害 +65%、射速 +30%、暴击 +15%，代价：护盾上限 -2!",
                    accentColor = Palette.RarityCursed
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.GreedCurse,
                    rarity = BuffRarity.Cursed,
                    title = "贪婪魔契",
                    tag = "豪赌翻盘",
                    description = "金币 3 倍掉落并额外 +1 发子弹，代价：生命上限 -1!",
                    accentColor = Palette.RarityCursed
                }
            };
        }

        public static List<RoguelikeBuffData> RollThreeChoices(bool guaranteeEpicOrHigher = false)
        {
            var all = GetAllBuffs();
            var pool = new List<RoguelikeBuffData>();
            for (int i = 0; i < all.Count; i++)
            {
                if (guaranteeEpicOrHigher && (all[i].rarity == BuffRarity.Rare || all[i].rarity == BuffRarity.Cursed))
                    continue;
                pool.Add(all[i]);
            }

            var picks = new List<RoguelikeBuffData>(3);
            bool pickedCurse = false;
            for (int i = 0; i < 3 && pool.Count > 0; i++)
            {
                int idx = UnityEngine.Random.Range(0, pool.Count);
                RoguelikeBuffData candidate = pool[idx];
                pool.RemoveAt(idx);
                if (candidate.rarity == BuffRarity.Cursed)
                {
                    if (pickedCurse)
                    {
                        i--;
                        continue;
                    }
                    pickedCurse = true;
                }
                picks.Add(candidate);
            }
            return picks;
        }

        public void ApplyTo(HeroStats stats, BlobHeroController ctrl)
        {
            if (stats == null) return;

            switch (id)
            {
                case RoguelikeBuffId.Multishot:
                    stats.BonusProjectiles += 1;
                    break;
                case RoguelikeBuffId.Ricochet:
                    stats.BonusBounces += 2;
                    break;
                case RoguelikeBuffId.Piercing:
                    stats.BonusPierce += 2;
                    break;
                case RoguelikeBuffId.ExplosiveCrits:
                    stats.ExplosiveCrits = true;
                    stats.CritChanceBonus += 0.12f;
                    break;
                case RoguelikeBuffId.RapidTrigger:
                    stats.FireRateMultiplier += 0.32f;
                    if (ctrl != null) ctrl.MoveSpeedMultiplier += 0.15f;
                    break;
                case RoguelikeBuffId.TitanShield:
                    stats.UpgradeMaxShield(3);
                    stats.ShieldRegenSpeedMult += 0.5f;
                    break;
                case RoguelikeBuffId.ThunderCrit:
                    stats.DamageMultiplier += 0.28f;
                    stats.CritChanceBonus += 0.20f;
                    break;
                case RoguelikeBuffId.HyperDashNova:
                    stats.DashShootsNova = true;
                    if (ctrl != null) ctrl.MoveSpeedMultiplier += 0.20f;
                    break;
                case RoguelikeBuffId.LootMagnet:
                    stats.PickupMagnetRadius += 5.5f;
                    stats.DoubleCoins = true;
                    stats.CoinMultiplier = Mathf.Max(stats.CoinMultiplier, 2);
                    stats.KillEnergyBonus += 15;
                    break;
                case RoguelikeBuffId.Frostbite:
                    stats.FrostbiteEnabled = true;
                    stats.CritChanceBonus += 0.10f;
                    break;
                case RoguelikeBuffId.ChainLightning:
                    stats.ChainLightningEnabled = true;
                    break;
                case RoguelikeBuffId.VampireBlob:
                    stats.VampireKillsPerHeal = stats.VampireKillsPerHeal > 0
                        ? Mathf.Max(3, stats.VampireKillsPerHeal - 1)
                        : 5;
                    break;
                case RoguelikeBuffId.OrbitingBlades:
                    stats.OrbitalBladeStacks += 1;
                    var blades = stats.GetComponent<HeroOrbitalBlades>();
                    if (blades != null) blades.AddBlades(2);
                    break;
                case RoguelikeBuffId.BulletTimeDash:
                    stats.BulletTimeDashEnabled = true;
                    break;
                case RoguelikeBuffId.GlassCannonCurse:
                    stats.DamageMultiplier += 0.65f;
                    stats.FireRateMultiplier += 0.30f;
                    stats.CritChanceBonus += 0.15f;
                    stats.ModifyMaxShield(-2);
                    break;
                case RoguelikeBuffId.GreedCurse:
                    stats.CoinMultiplier = Mathf.Max(stats.CoinMultiplier, 3);
                    stats.BonusProjectiles += 1;
                    stats.ModifyMaxHp(-1);
                    break;
            }

            stats.NotifyBuffAdded(title);
        }
    }
}
