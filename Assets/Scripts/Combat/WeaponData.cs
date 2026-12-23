using System;
using UnityEngine;

namespace BlobKnight
{
    public enum WeaponKind
    {
        ArcanePistol,
        StarburstShotgun,
        JadeStaff
    }

    /// <summary>
    /// Soul Knight inspired weapon stats and presets (0-energy sidearm, high-burst shotgun, rapid energy staff).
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
                        shotsPerSecond = 1.65f,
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
                        subtitle = "极速双发 · 暴击高",
                        damage = 12,
                        energyCost = 2,
                        shotsPerSecond = 6.2f,
                        pelletsPerShot = 2,
                        spreadAngleDeg = 8f,
                        projectileSpeed = 27f,
                        projectileScale = 0.22f,
                        critChance = 0.25f,
                        knockback = 3.2f,
                        recoilKick = 0.10f,
                        shakeImpulse = 0.09f,
                        boltColor = Palette.AccentHeal
                    };

                default:
                    return new WeaponData
                    {
                        kind = WeaponKind.ArcanePistol,
                        displayName = "奥术小手枪",
                        subtitle = "0耗蓝 · 精准连射",
                        damage = 15,
                        energyCost = 0,
                        shotsPerSecond = 4.6f,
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
