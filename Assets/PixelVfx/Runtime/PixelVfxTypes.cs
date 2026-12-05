using System;
using UnityEngine;

namespace PortalAngler.PixelVfx
{
    // Stable top-to-bottom atlas indices. Keep serialized values when extending this list.
    public enum PixelVfxLayer
    {
        ExplosionCore = 0, ShockRing = 1, Flame = 2, Spark = 3, Smoke = 4,
        WaterSplash = 5, ToxicBubble = 6, IceShard = 7, LavaGlob = 8, RockChunk = 9,
        LightningBolt = 10, SlashArc = 11, VortexRing = 12, MagicStar = 13, HealCross = 14,
        BloodDrop = 15, ShieldHex = 16, RainStreak = 17, MushroomCap = 18, PolyFish = 19,
        Droplet = 20, Fleck = 21, Flash = 22, Ripple = 23, Mist = 24
    }

    public enum PixelVfxSurfaceKind
    {
        Fire, Oil, Water, ToxicGas, Acid, Lava, Cryo, Sodium, Steam, Polymorph, Gravity, Repulse, Stone, Electric, OilFilm, OilSmoke, AcidFrost, ToxicFrost, Embers,
        Alcohol, Slime, DarkFlame, Gold, Spore
    }

    internal enum GroundParticleMesh { Ripple, OilDrop, Crystals, Basalt }

    public enum PixelVfxPresetId
    {
        Explosion, SupercriticalExplosion, SodiumWaterBlast, Fire, OilSmoke, Steam, WaterSplash,
        FrostShatter, CritShatter, AcidSplash, LavaSplash, ToxicCloud, SodiumSpark, PolymorphBurst,
        HealBurst, BloodBurst, ShieldBlock, TeleportBlink, CritStar, GravityVortex, RepulseVortex,
        SlashArc, LightningArc, Beam, RainStreaks,
        SurfaceFire, SurfaceOil, SurfaceWater, SurfaceToxicGas, SurfaceAcid, SurfaceLava, SurfaceCryo,
        SurfaceSodium, SurfaceSteam, SurfacePolymorph, SurfaceGravity, SurfaceRepulse, SurfaceStone, SurfaceElectric,
        DeathCross, ChainBoltJump, PropaneBurst, TentacleWhip, MeteorImpact, MidasSparkle,
        AlcoholIgnition, SlimeBurst, DarkFlameBurst, SporeBurst, PowerAbsorb, RainbowBurst,
        BubblePop, GlitterConfetti, HolyPillar, NukeMushroom, CursePulse, SawbladeOrbit
    }

    [Serializable]
    public sealed class PixelVfxBudgetProfile
    {
        [Range(0f, 4f)] public float particleMultiplier = 1f;
        [Min(0f)] public float minimumEmissionInterval;
        [Tooltip("Maximum live particles in each PixelVfxLayer, in atlas order. Zero disables a layer.")]
        public int[] layerLimits =
        {
            256, 320, 900, 900, 896, 832, 832, 800, 768, 640,
            360, 256, 256, 360, 192, 288, 216, 360, 180, 320, 360, 360, 224, 360, 288
        };

        internal int Capacity(int row) => Mathf.Clamp(
            layerLimits != null && row < layerLimits.Length ? layerLimits[row] : 192, 0, 8192);
    }
}
