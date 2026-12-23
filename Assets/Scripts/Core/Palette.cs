using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Single source of truth for the Blob Knight cel-shaded dungeon color palette.
    /// Derived from the cute butter-yellow hero turnaround and a cool slate dungeon backdrop.
    /// </summary>
    public static class Palette
    {
        // Utility neutral values (keeps literal Color.* out of all other scripts)
        public static readonly Color TintWhite = Hex("#FFFFFF");
        public static readonly Color EmissionZero = new Color(0f, 0f, 0f, 1f);
        public static readonly Color TransparentClear = new Color(0f, 0f, 0f, 0f);

        // Protagonist (matched to user's yellow round-bellied hero)
        public static readonly Color HeroBody = Hex("#FFDA47");
        public static readonly Color HeroBelly = Hex("#F7EED8");
        public static readonly Color HeroEyeIris = Hex("#92C47C");
        public static readonly Color HeroEyePupil = Hex("#181A1F");
        public static readonly Color HeroEyeHighlight = Hex("#FFFDF5");
        public static readonly Color HeroSmile = Hex("#3A2B22");
        public static readonly Color HeroPawDark = Hex("#594B3D");

        // Dungeon Architecture
        public static readonly Color FloorPrimary = Hex("#363E52");
        public static readonly Color FloorTileAlt = Hex("#404A61");
        public static readonly Color FloorMortar = Hex("#282F40");
        public static readonly Color WallPrimary = Hex("#252A38");
        public static readonly Color WallTop = Hex("#1E2230");
        public static readonly Color WallTrim = Hex("#6E655A");
        public static readonly Color DoorLocked = Hex("#B84A4A");
        public static readonly Color DoorOpen = Hex("#4E8B6E");

        // Props & Environment
        public static readonly Color PropWood = Hex("#7C5A43");
        public static readonly Color PropWoodBand = Hex("#44495C");
        public static readonly Color PropStone = Hex("#535D73");
        public static readonly Color PropMoss = Hex("#4E8B6E");
        public static readonly Color TorchMetal = Hex("#3A363D");
        public static readonly Color DustMote = Hex("#D4DCEB");
        public static readonly Color DustPuff = Hex("#6E7891");

        // Lighting, Sky & Shadows (never pure black or pure white)
        public static readonly Color ShadowTint = Hex("#1B1F2E");
        public static readonly Color RimTint = Hex("#FFF4D4");
        public static readonly Color KeyLightWarm = Hex("#FFE8C8");
        public static readonly Color AmbientSky = Hex("#5B6B8C");
        public static readonly Color AmbientEquator = Hex("#3D455A");
        public static readonly Color AmbientGround = Hex("#26212C");
        public static readonly Color SkyTop = Hex("#1D2338");
        public static readonly Color SkyHorizon = Hex("#35405C");
        public static readonly Color SkyBottom = Hex("#161A29");

        // Gameplay Accents & Combat Readability
        public static readonly Color AccentEnergy = Hex("#3CE6FF");
        public static readonly Color AccentFire = Hex("#FF9B3D");
        public static readonly Color AccentFireCore = Hex("#FFF0A8");
        public static readonly Color AccentGold = Hex("#FFD15C");
        public static readonly Color AccentHeal = Hex("#52E082");
        public static readonly Color CritGold = Hex("#FFE652");
        public static readonly Color TelegraphRed = Hex("#FF3B5C");
        public static readonly Color HitFlashBright = Hex("#FFF7E0");
        public static readonly Color ShieldGlow = Hex("#63C5FF");

        // Weapons & Fun Roguelike Props
        public static readonly Color WeaponMetal = Hex("#4B556B");
        public static readonly Color WeaponGrip = Hex("#6B4C38");
        public static readonly Color WeaponGold = Hex("#F0B84B");
        public static readonly Color FishBlue = Hex("#5EA4D9");
        public static readonly Color FishBelly = Hex("#DCE8F2");
        public static readonly Color BananaGold = Hex("#FFE14D");
        public static readonly Color PortalViolet = Hex("#B66BFF");
        public static readonly Color ChestGold = Hex("#F5B841");
        public static readonly Color ChestWood = Hex("#6B422B");
        public static readonly Color BuffCardBg = Hex("#242B42");
        public static readonly Color BuffCardHighlight = Hex("#3A466B");

        // Enemies (distinct hues against cool slate floor and yellow hero)
        public static readonly Color EnemySlime = Hex("#E05263");
        public static readonly Color EnemySlimeCore = Hex("#FF8A96");
        public static readonly Color EnemyRanger = Hex("#9B6BFF");
        public static readonly Color EnemyCharger = Hex("#FF7A38");
        public static readonly Color EnemyBullet = Hex("#FF4D6D");
        public static readonly Color EnemyBoss = Hex("#C93B5B");

        // Multi-Stage Biomes (Stage 2 Magma Forge & Stage 3 Astral Sanctum; bright tints multiply over tiled stone textures)
        public static readonly Color MagmaFloor = Hex("#D18E82");
        public static readonly Color MagmaWall = Hex("#B87B72");
        public static readonly Color MagmaTrim = Hex("#A66048");
        public static readonly Color MagmaGlow = Hex("#FF6A2B");
        public static readonly Color MagmaBoss = Hex("#D94B2B");

        public static readonly Color AstralFloor = Hex("#A69EE0");
        public static readonly Color AstralWall = Hex("#8E84CC");
        public static readonly Color AstralTrim = Hex("#8276BA");
        public static readonly Color AstralGlow = Hex("#A87BFF");
        public static readonly Color AstralBoss = Hex("#6D4CFF");

        // UI Theme
        public static readonly Color UiPanelBg = Hex("#1C2030");
        public static readonly Color UiPanelBorder = Hex("#475370");
        public static readonly Color UiTextLight = Hex("#FAF3E0");
        public static readonly Color UiTextMuted = Hex("#A9B4CC");
        public static readonly Color UiHealth = Hex("#F25C66");
        public static readonly Color UiShield = Hex("#5BB8FF");
        public static readonly Color UiEnergy = Hex("#3CE6FF");

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
                return c;
            return new Color(0.95f, 0.85f, 0.35f, 1f);
        }

        public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
