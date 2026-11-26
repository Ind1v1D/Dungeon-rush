using UnityEngine;

namespace DungeonRush.Systems
{
    /// <summary>
    /// ART BIBLE — Dungeon Rush
    /// Style:   Low-poly fantasy seen through a fixed isometric camera; flat-shaded primitives with
    ///          chunky silhouettes. Light is the main art tool: bloom on embers, everything warm glows.
    /// Palette: below. Each act owns a colour (I ice blue, II orange-red, III violet-black);
    ///          Kael and Cinder's shards are always warm gold so the player never loses them.
    /// Mood:    Cold dark halls lit only by what Kael relights: braziers, campfires, lava, the Core.
    ///
    /// The single source of colour for materials, lights, fog, particles and UI.
    /// </summary>
    public static class Palette
    {
        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;

        // Shared / hero
        public static readonly Color Gold = Hex("#F2B134");
        public static readonly Color KaelCloak = Hex("#C9913A");
        public static readonly Color KaelBody = Hex("#5A4636");
        public static readonly Color Ember = Hex("#FF7A1A");
        public static readonly Color Steel = Hex("#C8CCD4");
        public static readonly Color Wood = Hex("#6A4A30");
        public static readonly Color Parchment = Hex("#F2E6CF");
        public static readonly Color Ink = Hex("#0E0F16");
        public static readonly Color Ghost = Hex("#9CCBF0");

        // Act I — The Crownhall (ice blue, frost, dim gold)
        public static readonly Color FrostFloor = Hex("#2E3646");
        public static readonly Color FrostWall = Hex("#4A5670");
        public static readonly Color FrostTrim = Hex("#6B7A99");
        public static readonly Color Ice = Hex("#9CCBF0");
        public static readonly Color FrostAmbientSky = Hex("#33456A");
        public static readonly Color FrostAmbientGround = Hex("#141824");
        public static readonly Color Moonlight = Hex("#A9C4FF");
        public static readonly Color DimGold = Hex("#7A6234");

        // Act II — The Molten Forge (black iron, orange lava, red smoke)
        public static readonly Color IronFloor = Hex("#2A2422");
        public static readonly Color IronWall = Hex("#3B3330");
        public static readonly Color IronTrim = Hex("#5A4A40");
        public static readonly Color Lava = Hex("#FF5A12");
        public static readonly Color LavaCool = Hex("#3A3534");
        public static readonly Color ForgeAmbientSky = Hex("#4A2418");
        public static readonly Color ForgeAmbientGround = Hex("#1A0E0A");
        public static readonly Color ForgeKey = Hex("#FFB27A");

        // Act III — The Hollow Throne (violet-black storm; the Core is the only warm light)
        public static readonly Color VoidFloor = Hex("#1E1A28");
        public static readonly Color VoidWall = Hex("#2E2640");
        public static readonly Color VoidTrim = Hex("#4A3D66");
        public static readonly Color Storm = Hex("#9A66FF");
        public static readonly Color VoidAmbientSky = Hex("#2E2248");
        public static readonly Color VoidAmbientGround = Hex("#100C18");
        public static readonly Color CoreWarm = Hex("#FFD27A");

        // Enemies
        public static readonly Color Shade = Hex("#1C1826");
        public static readonly Color EnemyEyes = Hex("#9A66FF");
        public static readonly Color Husk = Hex("#6E5A3A");
        public static readonly Color Crawler = Hex("#7FB8E6");
        public static readonly Color Imp = Hex("#E0531C");
        public static readonly Color Wraith = Hex("#4A4440");
        public static readonly Color Brute = Hex("#5A2E1E");
        public static readonly Color Sentinel = Hex("#8A6A3A");
        public static readonly Color Telegraph = Hex("#FF4A14");
    }
}
