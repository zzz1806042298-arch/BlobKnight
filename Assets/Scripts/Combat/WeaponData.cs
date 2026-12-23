using System;
using UnityEngine;

namespace BlobKnight
{
    public enum WeaponKind
    {
        ArcanePistol,
        StarburstShotgun,
        JadeStaff,
        SaltedFishCannon,
        BounceBubbleGun,
        LaserBanana,
        ThunderFishKing,
        GatlingBubble,
        FrostBoomerang,
        OrbitalStarCannon
    }

    /// <summary>
    /// Soul Knight inspired weapon stats and fun presets (including Salted Fish, Ricochet Bubble Gun, and Golden Banana!).
    /// </summary>
    [Serializable]
    public class WeaponData
    {
        public WeaponKind kind;
        public string displayName;
        public string subtitle;
        public int damage;
        public int energyCost;
        public float shotsPerSecond;
        public int pelletsPerShot;
        public float spreadAngleDeg;
        public float projectileSpeed;
        public float projectileScale;
        public float critChance;
        public float knockback;
        public float recoilKick;
        public float shakeImpulse;
        public int baseBounces;
        public int basePierce;
        public float baseSplashRadius;
        public bool grantsFreeze;
        public bool grantsChainLightning;
        public Color boltColor;

        public static WeaponData CreatePreset(WeaponKind kind)
        {
            switch (kind)
            {
                case WeaponKind.StarburstShotgun:
                    return new WeaponData
                    {
                        kind = WeaponKind.StarburstShotgun,
                        displayName = "星爆霰弹枪",
                        subtitle = "5弹散射 · 高爆发",
                        damage = 11,
                        energyCost = 3,
                        shotsPerSecond = 1.7f,
                        pelletsPerShot = 5,
                        spreadAngleDeg = 28f,
                        projectileSpeed = 22f,
                        projectileScale = 0.24f,
                        critChance = 0.18f,
                        knockback = 5.5f,
                        recoilKick = 0.22f,
                        shakeImpulse = 0.22f,
                        boltColor = Palette.AccentFire
                    };

                case WeaponKind.JadeStaff:
                    return new WeaponData
                    {
                        kind = WeaponKind.JadeStaff,
                        displayName = "翡翠双星杖",
                        subtitle = "极速双发 · 高暴击",
                        damage = 12,
                        energyCost = 2,
                        shotsPerSecond = 6.2f,
                        pelletsPerShot = 2,
                        spreadAngleDeg = 8f,
                        projectileSpeed = 27f,
                        projectileScale = 0.22f,
                        critChance = 0.28f,
                        knockback = 3.2f,
                        recoilKick = 0.10f,
                        shakeImpulse = 0.09f,
                        boltColor = Palette.AccentHeal
                    };

                case WeaponKind.SaltedFishCannon:
                    return new WeaponData
                    {
                        kind = WeaponKind.SaltedFishCannon,
                        displayName = "咸鱼冲击炮",
                        subtitle = "爆裂鱼弹 · 超强击退",
                        damage = 28,
                        energyCost = 4,
                        shotsPerSecond = 2.0f,
                        pelletsPerShot = 1,
                        spreadAngleDeg = 4f,
                        projectileSpeed = 19f,
                        projectileScale = 0.44f,
                        critChance = 0.25f,
                        knockback = 10.5f,
                        recoilKick = 0.26f,
                        shakeImpulse = 0.28f,
                        baseBounces = 1,
                        baseSplashRadius = 2.6f,
                        boltColor = Palette.FishBlue
                    };

                case WeaponKind.BounceBubbleGun:
                    return new WeaponData
                    {
                        kind = WeaponKind.BounceBubbleGun,
                        displayName = "弹弹彩虹枪",
                        subtitle = "3连弹墙 · 拐角清怪",
                        damage = 16,
                        energyCost = 2,
                        shotsPerSecond = 4.4f,
                        pelletsPerShot = 2,
                        spreadAngleDeg = 14f,
                        projectileSpeed = 23f,
                        projectileScale = 0.29f,
                        critChance = 0.20f,
                        knockback = 3.6f,
                        recoilKick = 0.13f,
                        shakeImpulse = 0.10f,
                        baseBounces = 3,
                        boltColor = Palette.PortalViolet
                    };

                case WeaponKind.LaserBanana:
                    return new WeaponData
                    {
                        kind = WeaponKind.LaserBanana,
                        displayName = "黄金大香蕉",
                        subtitle = "3连穿透 · 超高暴击",
                        damage = 14,
                        energyCost = 2,
                        shotsPerSecond = 3.8f,
                        pelletsPerShot = 3,
                        spreadAngleDeg = 16f,
                        projectileSpeed = 28f,
                        projectileScale = 0.27f,
                        critChance = 0.36f,
                        knockback = 4.2f,
                        recoilKick = 0.14f,
                        shakeImpulse = 0.14f,
                        basePierce = 2,
                        boltColor = Palette.BananaGold
                    };

                case WeaponKind.ThunderFishKing:
                    return new WeaponData
                    {
                        kind = WeaponKind.ThunderFishKing,
                        displayName = "雷神咸鱼王",
                        subtitle = "传说 · 弹射雷鱼+闪电",
                        damage = 34,
                        energyCost = 4,
                        shotsPerSecond = 2.3f,
                        pelletsPerShot = 1,
                        spreadAngleDeg = 3f,
                        projectileSpeed = 22f,
                        projectileScale = 0.48f,
                        critChance = 0.30f,
                        knockback = 11f,
                        recoilKick = 0.25f,
                        shakeImpulse = 0.28f,
                        baseBounces = 2,
                        baseSplashRadius = 2.8f,
                        grantsChainLightning = true,
                        boltColor = Palette.LightningCyan
                    };

                case WeaponKind.GatlingBubble:
                    return new WeaponData
                    {
                        kind = WeaponKind.GatlingBubble,
                        displayName = "加特林泡泡机",
                        subtitle = "史诗 · 11发/秒 弹墙风暴",
                        damage = 8,
                        energyCost = 1,
                        shotsPerSecond = 11.0f,
                        pelletsPerShot = 1,
                        spreadAngleDeg = 13f,
                        projectileSpeed = 24f,
                        projectileScale = 0.23f,
                        critChance = 0.16f,
                        knockback = 2.2f,
                        recoilKick = 0.08f,
                        shakeImpulse = 0.06f,
                        baseBounces = 2,
                        boltColor = Palette.PortalViolet
                    };

                case WeaponKind.FrostBoomerang:
                    return new WeaponData
                    {
                        kind = WeaponKind.FrostBoomerang,
                        displayName = "极寒回旋镖",
                        subtitle = "史诗 · 3穿冰晶+强力冻结",
                        damage = 20,
                        energyCost = 2,
                        shotsPerSecond = 3.1f,
                        pelletsPerShot = 1,
                        spreadAngleDeg = 4f,
                        projectileSpeed = 25f,
                        projectileScale = 0.38f,
                        critChance = 0.24f,
                        knockback = 4.5f,
                        recoilKick = 0.13f,
                        shakeImpulse = 0.12f,
                        basePierce = 3,
                        grantsFreeze = true,
                        boltColor = Palette.FrostIce
                    };

                case WeaponKind.OrbitalStarCannon:
                    return new WeaponData
                    {
                        kind = WeaponKind.OrbitalStarCannon,
                        displayName = "轨道星光炮",
                        subtitle = "传说 · 4穿重炮+星爆",
                        damage = 44,
                        energyCost = 6,
                        shotsPerSecond = 1.45f,
                        pelletsPerShot = 1,
                        spreadAngleDeg = 2f,
                        projectileSpeed = 30f,
                        projectileScale = 0.46f,
                        critChance = 0.38f,
                        knockback = 12f,
                        recoilKick = 0.30f,
                        shakeImpulse = 0.32f,
                        basePierce = 4,
                        baseSplashRadius = 3.0f,
                        boltColor = Palette.RarityGold
                    };

                default:
                    return new WeaponData
                    {
                        kind = WeaponKind.ArcanePistol,
                        displayName = "奥术小手枪",
                        subtitle = "0耗蓝 · 精准连射",
                        damage = 15,
                        energyCost = 0,
                        shotsPerSecond = 4.8f,
                        pelletsPerShot = 1,
                        spreadAngleDeg = 3.5f,
                        projectileSpeed = 25f,
                        projectileScale = 0.26f,
                        critChance = 0.16f,
                        knockback = 3.8f,
                        recoilKick = 0.12f,
                        shakeImpulse = 0.08f,
                        boltColor = Palette.AccentEnergy
                    };
            }
        }
    }
}
