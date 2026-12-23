using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlobKnight
{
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
        LootMagnet
    }

    /// <summary>
    /// Roguelike 3-choice talent card definitions that noticeably transform the player's build mid-run.
    /// </summary>
    public class RoguelikeBuffData
    {
        public RoguelikeBuffId id;
        public string title;
        public string tag;
        public string description;
        public Color accentColor;

        public static List<RoguelikeBuffData> GetAllBuffs()
        {
            return new List<RoguelikeBuffData>
            {
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.Multishot,
                    title = "多重弹幕",
                    tag = "输出质变",
                    description = "所有武器每次开火额外 +1 发子弹，满屏弹幕爽感翻倍!",
                    accentColor = Palette.AccentFire
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.Ricochet,
                    title = "墙壁弹射",
                    tag = "花式清房",
                    description = "所有子弹额外获得 +2 次撞墙弹射，躲在柱子后也能打怪!",
                    accentColor = Palette.PortalViolet
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.Piercing,
                    title = "穿透射线",
                    tag = "群怪克星",
                    description = "子弹可穿透 +2 名敌人，一发串联整排史莱姆!",
                    accentColor = Palette.AccentEnergy
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.ExplosiveCrits,
                    title = "爆裂暴击",
                    tag = "范围轰炸",
                    description = "暴击率 +12%，每次暴击触发范围爆炸轰飞周围怪物!",
                    accentColor = Palette.CritGold
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.RapidTrigger,
                    title = "极速扳机",
                    tag = "手感起飞",
                    description = "全武器射速 +32%，同时提升 15% 移动速度!",
                    accentColor = Palette.AccentHeal
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.TitanShield,
                    title = "泰坦蓝盾",
                    tag = "生存拉满",
                    description = "护盾上限 +3 并立刻回满，脱战自动回盾速度提升 50%!",
                    accentColor = Palette.UiShield
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.ThunderCrit,
                    title = "雷霆重击",
                    tag = "暴力伤害",
                    description = "全武器伤害 +28%，暴击率 +20%!",
                    accentColor = Palette.HeroBody
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.HyperDashNova,
                    title = "疾风胖团",
                    tag = "冲刺放弹",
                    description = "移速 +20%，冲刺落地时向四周发射 6 颗奥术追踪星弹!",
                    accentColor = Palette.AccentEnergy
                },
                new RoguelikeBuffData
                {
                    id = RoguelikeBuffId.LootMagnet,
                    title = "暴富磁铁",
                    tag = "续航经济",
                    description = "拾取磁吸范围翻倍，金币双倍掉落，击杀额外回复 15 能量!",
                    accentColor = Palette.AccentGold
                }
            };
        }

        public static List<RoguelikeBuffData> RollThreeChoices()
        {
            var pool = GetAllBuffs();
            var picks = new List<RoguelikeBuffData>(3);
            for (int i = 0; i < 3 && pool.Count > 0; i++)
            {
                int idx = UnityEngine.Random.Range(0, pool.Count);
                picks.Add(pool[idx]);
                pool.RemoveAt(idx);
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
                    stats.KillEnergyBonus += 15;
                    break;
            }

            stats.NotifyBuffAdded(title);
        }
    }
}
