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

        // Multi-Stage Biomes (Stage 2 Magma Forge & Stage 3 Astral Sanctum; base stone hues baked into 512px textures)
        public static readonly Color CryptFloorBase = Hex("#384259");
        public static readonly Color CryptFloorAlt = Hex("#434F6B");
        public static readonly Color CryptFloorMortar = Hex("#212636");
        public static readonly Color CryptWallBase = Hex("#2A3142");
        public static readonly Color CryptWallMortar = Hex("#191D29");
        public static readonly Color CryptBanner = Hex("#3A6E8C");
        public static readonly Color CryptCarpet = Hex("#4B344D");
        public static readonly Color CryptFog = Hex("#1A2033");

        public static readonly Color MagmaFloor = Hex("#4A2E33");
        public static readonly Color MagmaFloorAlt = Hex("#57353B");
        public static readonly Color MagmaWall = Hex("#332026");
        public static readonly Color MagmaWallMortar = Hex("#1F1317");
        public static readonly Color MagmaTrim = Hex("#A66048");
        public static readonly Color MagmaGlow = Hex("#FF6A2B");
        public static readonly Color MagmaLavaHot = Hex("#FFC14D");
        public static readonly Color MagmaBoss = Hex("#D94B2B");
        public static readonly Color MagmaBanner = Hex("#B83B2A");
        public static readonly Color MagmaCarpet = Hex("#5C2527");
        public static readonly Color MagmaFog = Hex("#26151C");

        public static readonly Color AstralFloor = Hex("#2F2A52");
        public static readonly Color AstralFloorAlt = Hex("#3B3466");
        public static readonly Color AstralWall = Hex("#221E3D");
        public static readonly Color AstralWallMortar = Hex("#151226");
        public static readonly Color AstralTrim = Hex("#8276BA");
        public static readonly Color AstralGlow = Hex("#A87BFF");
        public static readonly Color AstralStarGold = Hex("#EBD286");
        public static readonly Color AstralBoss = Hex("#6D4CFF");
        public static readonly Color AstralBanner = Hex("#5A3E99");
        public static readonly Color AstralCarpet = Hex("#382866");
        public static readonly Color AstralFog = Hex("#1B1733");

        // v2.0 Contact Shadow, Specular, Magic Circles & Boss Bar
        public static readonly Color ContactShadow = Hex("#121524");
        public static readonly Color SpecWarm = Hex("#FFF8E3");
        public static readonly Color CryptRuneDecal = Hex("#4CE8FF");
        public static readonly Color MagmaRuneDecal = Hex("#FF7B33");
        public static readonly Color AstralRuneDecal = Hex("#C28CFF");
        public static readonly Color BossBarFill = Hex("#E63956");
        public static readonly Color BossBarEnrage = Hex("#FF7A1A");
        public static readonly Color UiGoldTrim = Hex("#E8B954");

        // v2.0 Step 2: Special Enemies, Elite Affix Auras & Difficulty Tiers
        public static readonly Color BombSlimeBody = Hex("#302638");
        public static readonly Color BombSlimeStripe = Hex("#FF3E4D");
        public static readonly Color LaserEyeBody = Hex("#382C54");
        public static readonly Color LaserBeamHot = Hex("#FF2E5B");
        public static readonly Color HealerRobe = Hex("#2F9E66");
        public static readonly Color HealerGlow = Hex("#5BFF9E");

        public static readonly Color EliteSwift = Hex("#3CE6FF");
        public static readonly Color EliteArmored = Hex("#FFD15C");
        public static readonly Color EliteSplitter = Hex("#70F26B");
        public static readonly Color EliteNova = Hex("#FF4D6D");

        public static readonly Color DiffNormal = Hex("#4E8B6E");
        public static readonly Color DiffHard = Hex("#FF9B3D");
        public static readonly Color DiffInferno = Hex("#E63956");

        // v2.0 Step 3: Stage 4 Frost Clockwork, Special Rooms, Traps, Elemental VFX & Buff Rarity
        public static readonly Color FrostFloor = Hex("#2B4059");
        public static readonly Color FrostFloorAlt = Hex("#35506E");
        public static readonly Color FrostFloorMortar = Hex("#162336");
        public static readonly Color FrostWall = Hex("#21344A");
        public static readonly Color FrostWallMortar = Hex("#142130");
        public static readonly Color FrostTrim = Hex("#C9A15B");
        public static readonly Color FrostGlow = Hex("#6BF2FF");
        public static readonly Color FrostBoss = Hex("#367CA8");
        public static readonly Color FrostBanner = Hex("#27658A");
        public static readonly Color FrostCarpet = Hex("#24425E");
        public static readonly Color FrostFog = Hex("#162438");
        public static readonly Color FrostRuneDecal = Hex("#7DF6FF");

        public static readonly Color TrapMetal = Hex("#3A4252");
        public static readonly Color TrapSpike = Hex("#D8E4F2");
        public static readonly Color TrapWarn = Hex("#FF5940");
        public static readonly Color AltarCrimson = Hex("#B82548");
        public static readonly Color AltarGlow = Hex("#FF3D6E");
        public static readonly Color GachaGold = Hex("#FFCA42");
        public static readonly Color GachaGlass = Hex("#52DCFF");
        public static readonly Color TrialViolet = Hex("#9E47FF");
        public static readonly Color FrostIce = Hex("#7AF4FF");
        public static readonly Color LightningCyan = Hex("#5CEBFF");

        public static readonly Color RarityBlue = Hex("#4EB8FF");
        public static readonly Color RarityPurple = Hex("#B86BFF");
        public static readonly Color RarityGold = Hex("#FFD045");
        public static readonly Color RarityCursed = Hex("#FF3E6C");
        public static readonly Color CursedCardBg = Hex("#381B2C");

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
