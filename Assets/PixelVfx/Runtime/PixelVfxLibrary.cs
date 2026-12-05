using UnityEngine;
using Layer = PortalAngler.PixelVfx.PixelVfxLayer;

namespace PortalAngler.PixelVfx
{
    /// <summary>World-space effects. All positions, distances and velocities use Unity world units.</summary>
    public static class PixelVfxLibrary
    {
        private static readonly Color White = Color.white;
        private static readonly Color Soot = new Color32(56, 49, 64, 226);
        private static readonly Color Silver = new Color32(215, 235, 255, 255);
        private static readonly Color Gold = new Color32(255, 235, 153, 255);
        private static readonly Color Steam = new Color32(240, 250, 255, 228);
        private static readonly Color Lime = new Color32(185, 255, 96, 255);
        private static readonly Color Arc = new Color32(155, 244, 255, 255);
        private static ChunkyPixelVfxManager Bank => ChunkyPixelVfxManager.GetOrCreate();

        /// <summary>Shared, Resources-backed material for an external tiled TrailRenderer or LineRenderer.</summary>
        public static Material WaterGlobMaterial => Bank.WaterGlobMaterial;
        public static Material BeamMaterial => Bank.BeamMaterial;
        private static float Scale(float value) => value > 0f ? Mathf.Min(value, 32f) : .15f;

        private static void Stamp(Layer layer, Vector3 pos, Color tint, float size, float life,
            Vector3 velocity = default, float rotation = 0f)
        {
            var bank = Bank;
            if (bank.Reserve(layer, 1, single: true) > 0)
                bank.Emit(layer, pos, velocity, tint, size, life, rotation);
        }

        // Footprint, lateral velocity and lift are independent: smoke rises from a broad base,
        // whereas a shatter starts at the contact point and fans out rapidly.
        public static void Spray(Layer layer, Vector3 pos, Color tint, int count, float size,
            float footprint, float lateral, float lift, float life, float tumble = 0f)
        {
            var bank = Bank;
            int granted = bank.Reserve(layer, count);
            for (int i = 0; i < granted; i++)
            {
                Vector3 dir = bank.Radial();
                Vector3 start = pos + dir * (Mathf.Sqrt(bank.Unit()) * footprint);
                Vector3 velocity = dir * (lateral * (.3f + .7f * bank.Unit()))
                    + Vector3.up * (lift * (.55f + .75f * bank.Unit()));
                float variation = layer == Layer.Flame ? .55f + .70f*bank.Unit() : .75f + .50f*bank.Unit();
                bank.Emit(layer, start, velocity, tint, size * variation,
                    life * (.83f + .34f * bank.Unit()), (bank.Unit() * 2f - 1f) * tumble);
            }
        }

        public static void EmitExplosion(Vector3 pos, float radius, bool isSupercritical = false, Color? tint = null)
        {
            float r = Scale(radius);
            Color fire = tint ?? White;
            Stamp(Layer.Flash, pos + Vector3.up * (.20f * r), White, 1.34f * r, .09f);
            Stamp(Layer.ShockRing, pos + Vector3.up * .14f, fire, r * 2f, .52f);
            Stamp(Layer.ExplosionCore, pos + Vector3.up * (.22f * r), fire, 1.65f * r, .42f);
            Spray(Layer.Spark, pos, Gold, isSupercritical ? 84 : 38, .25f + .13f * r, .12f * r, 2.8f * r, 2f + r, .48f);
            Spray(Layer.RockChunk, pos, new Color(.56f, .48f, .5f), isSupercritical ? 46 : 19, .18f + .13f * r, .18f * r, 1.5f * r, 2.4f + r, .72f, 160f);
            Bank.DelaySpray(.12f, Layer.Smoke, pos + Vector3.up * .23f * r, Soot,
                12, .92f * r, .32f * r, .52f * r, .8f + .38f * r, 1.17f, 32f);
            Bank.DelaySpray(.23f, Layer.Smoke, pos + Vector3.up * .37f * r, new Color(.54f, .52f, .55f, .81f),
                9, .88f * r, .39f * r, .39f * r, 1.1f + .51f * r, 1.32f, 42f);
            if (!isSupercritical) return;

            // Stack billboards vertically, with one continuous stem and a separate rising crown.
            for (int i = 0; i < 7; i++)
            {
                float h = (i + .4f) / 7f;
                Stamp(Layer.Flame, pos + Vector3.up * (h * 1.35f * r), White, (.84f - .32f * h) * r,
                    1.42f, Vector3.up * (.35f * r));
            }
            Bank.DelaySpray(.13f, Layer.ShockRing, pos + Vector3.up * .16f, Gold, 1, 2.95f * r, 0f, 0f, 0f, .84f);
            Bank.DelaySpray(.27f, Layer.ShockRing, pos + Vector3.up * .24f, Steam, 1, 3.8f * r, 0f, 0f, 0f, 1.02f);
            Bank.DelaySpray(.16f, Layer.Spark, pos + Vector3.up * .75f * r, Gold, 38, .18f * r, .35f * r, 2.15f * r, 1.48f * r, .80f);
            Bank.DelaySpray(.18f, Layer.Smoke, pos + Vector3.up * (.76f * r), Soot, 6, .71f * r, .13f * r, .12f * r, .65f * r, 1.66f, 28f);
            Bank.DelaySpray(.24f, Layer.MushroomCap, pos + Vector3.up * (1.55f * r), new Color(.84f, .72f, .66f, .88f),
                8, 1.49f * r, .54f * r, .33f * r, .43f * r, 1.82f, 16f);
            Stamp(Layer.MushroomCap, pos + Vector3.up * (1.35f * r), White, 2.80f * r, 2.05f, Vector3.up * (.43f * r));
            Spray(Layer.Smoke, pos + Vector3.up * (1.48f * r), new Color(.81f, .55f, .49f, .87f),
                12, .87f * r, .39f * r, .48f * r, .49f * r, 1.68f, 18f);
        }

        public static void EmitGasFlash(Vector3 pos, float radius)
        {
            float r = Mathf.Min(Scale(radius), 2.4f);
            Color emerald = new Color32(55, 255, 108, 185);
            Color amber = new Color32(255, 132, 32, 225);
            Vector3 core = pos + Vector3.up * (.13f * r);
            Stamp(Layer.Flash, core, emerald, .67f * r, .23f);
            Stamp(Layer.Flash, core + Vector3.up * (.09f * r), new Color32(255, 173, 64, 190),
                .43f * r, .14f, Vector3.up * 1.3f, 34f);
            Stamp(Layer.ShockRing, pos + Vector3.up * .12f, new Color32(255, 146, 45, 100), .86f * r, .27f);
            Spray(Layer.Spark, core, amber, 23, .097f * r, .14f * r, 1.45f * r, 2.18f, .53f, 40f);
            Spray(Layer.Spark, core, emerald, 8, .075f * r, .11f * r, .67f * r, 2.15f, .43f, 25f);
            Spray(Layer.Fleck, core, emerald, 14, .056f * r, .28f * r, .63f * r, 1.72f, .61f, 32f);
            Bank.DelaySpray(.065f, Layer.Smoke, core, new Color32(83, 161, 67, 69),
                3, .37f * r, .25f * r, .26f * r, 1.31f, .62f, 22f);
            Spray(Layer.Mist, core, new Color32(106, 250, 133, 112),
                4, .41f * r, .17f * r, .20f * r, .84f, .45f, 21f);
            Bank.DelaySpray(.09f, Layer.Mist, core, new Color32(143, 239, 157, 77),
                5, .35f * r, .32f * r, .25f * r, 1.58f, .70f, 25f);
        }

        public static void EmitSodiumWaterBlast(Vector3 pos, float radius)
        {
            float r = Scale(radius);
            Stamp(Layer.ExplosionCore, pos + Vector3.up * .21f * r, White, 1.65f * r, .36f);
            Stamp(Layer.Flash, pos + Vector3.up * .24f * r, White, 1.56f * r, .095f);
            Spray(Layer.Flash, pos, Silver, 7, .35f * r, .12f * r, 1.72f * r, 2.2f + r, .41f, 130f);
            Stamp(Layer.ShockRing, pos + Vector3.up * .10f, Silver, 1.8f * r, .48f);
            Spray(Layer.RockChunk, pos, Silver, 23, .29f * r, .1f * r, 1.5f * r, 2f + r, .65f, 170f);
            Spray(Layer.Fleck, pos, Silver, 32, .25f * r, .14f * r, 2.2f * r, 2f + r, .55f);
            Spray(Layer.Spark, pos, White, 21, .22f * r, .10f * r, 1.4f * r, 1.6f + r, .30f);
            Bank.DelaySpray(.10f, Layer.ShockRing, pos + Vector3.up * .14f, Arc, 1, 2.48f * r, 0f, 0f, 0f, .57f);
            EmitWaterSplash(pos, r);
            EmitSteam(pos + Vector3.up * .35f * r, r);
            Spray(Layer.Droplet, pos, Silver, 28, .12f * r, .12f * r, .55f * r, 3.8f * r, .88f, 24f);
            Bank.DelaySpray(.13f, Layer.Smoke, pos + Vector3.up * .53f * r, Steam, 8, 1.05f * r, .20f * r, .25f * r, 2.6f + .44f * r, 1.26f, 24f);
        }

        public static void EmitFire(Vector3 pos, float radius, int intensity = 1)
        {
            float r = Scale(radius);
            int n = Mathf.Clamp(intensity, 0, 12);
            Spray(Layer.Flame, pos + Vector3.up * .17f * r, White, 4 * n, .88f * r, .32f * r, .28f * r, 1.45f, .65f, 14f);
            Spray(Layer.Fleck, pos, Gold, 3 * n, .14f * r, .23f * r, .37f * r, 2.15f, .68f, 18f);
            Spray(Layer.Spark, pos + Vector3.up * .30f * r, Gold, n, .24f * r, .18f * r, .46f * r, 2.45f, .54f);
        }

        public const float OilSmokeDelay = .08f;
        public const float FreezeShardDelay = .065f;
        public const float QuenchStoneDelay = .11f;

        public static void EmitOilIgnition(Vector3 pos, float radius)
        {
            float r = Scale(radius);
            Color amber = new Color32(255, 162, 34, 255);
            Stamp(Layer.Flame, pos + Vector3.up * .42f * r, amber, 1.34f * r, .88f, Vector3.up * 1.8f);
            Spray(Layer.Flame, pos + Vector3.up * .23f * r, amber, 18, .80f * r, .24f * r, .42f * r, 3.2f, .85f, 16f);
            Spray(Layer.Fleck, pos, Gold, 19, .145f * r, .26f * r, 1.2f * r, 2.6f, .66f, 65f);
            Bank.DelaySpray(OilSmokeDelay, Layer.Smoke, pos + Vector3.up * (.24f * r), Soot,
                12, 1.03f * r, .31f * r, .37f * r, 2.65f, 1.38f, 39f);
        }

        public static void EmitFreezeFront(Vector3 pos, float radius, Color crystals)
        {
            float r = Scale(radius);
            Spray(Layer.Mist, pos + Vector3.up * .10f, new Color(.78f, .94f, 1f, .67f), 7, .61f * r, .18f * r, 1.1f * r, .24f, .59f, 18f);
            Spray(Layer.Fleck, pos, crystals, 14, .13f * r, .16f * r, 1.34f * r, 1.8f, .46f);
            Bank.DelaySpray(FreezeShardDelay, Layer.IceShard, pos, crystals, 14, .25f * r, .26f * r, 1.2f * r, 2.15f, .62f, 120f);
        }

        public static void EmitLavaQuench(Vector3 pos, float radius)
        {
            float r = Scale(radius);
            Spray(Layer.Spark, pos + Vector3.up * .13f, new Color(1f, .48f, .14f), 12, .29f * r, .25f * r, 1.36f * r, 2.2f, .39f);
            EmitThermalShock(pos, r * .8f);
            Spray(Layer.RockChunk, pos, new Color32(49, 39, 51, 255), 13, .32f * r, .19f * r, 1.8f * r, 2.4f, .69f, 165f);
            Bank.DelaySpray(QuenchStoneDelay, Layer.RockChunk, pos, new Color(.41f, .39f, .43f),
                9, .34f * r, .32f * r, .82f * r, 1.65f, .58f, 110f);
        }

        public static void EmitThermalShock(Vector3 pos, float radius)
        {
            float r = Mathf.Min(Scale(radius), 1.72f);
            Stamp(Layer.Flash, pos + Vector3.up * .16f * r, new Color32(255, 233, 178, 150), .48f * r, .11f);
            Spray(Layer.Mist, pos + Vector3.up * .16f * r, new Color32(234, 247, 255, 81),
                6, .49f * r, .25f * r, .49f * r, 1.45f, .64f, 24f);
            Bank.DelaySpray(.07f, Layer.Mist, pos + Vector3.up * .28f * r, new Color32(219, 246, 255, 68),
                3, .43f * r, .19f * r, .38f * r, 1.81f, .72f, 21f);
            Spray(Layer.Droplet, pos, new Color32(175, 239, 255, 173), 13, .065f * r, .12f * r, 1.27f * r, 1.86f, .49f, 28f);
        }

        public static void EmitAcidBoil(Vector3 pos, float radius)
        {
            float r = Mathf.Min(Scale(radius), 2.0f);
            Color chartreuse = new Color32(208, 255, 50, 182);
            Spray(Layer.Mist, pos + Vector3.up * .12f * r, new Color32(208, 255, 50, 103),
                8, .47f * r, .47f * r, .24f * r, 1.36f, .78f, 31f);
            Spray(Layer.Droplet, pos + Vector3.up * .16f, chartreuse, 15, .09f * r, .38f * r, .51f * r, 2.42f, .53f);
            Spray(Layer.Fleck, pos, Lime, 9, .071f * r, .46f * r, .72f * r, 1.5f, .54f);
        }

        public static void EmitOilSmoke(Vector3 pos, float radius)
        {
            float r = Scale(radius);
            Spray(Layer.Smoke, pos, new Color(.14f, .13f, .16f, .86f), 5, .79f * r, .27f * r, .29f * r, 1.35f, 1.16f, 23f);
            Spray(Layer.Smoke, pos + Vector3.up * .38f * r, Soot, 4, 1.08f * r, .33f * r, .41f * r, 1.8f, 1.48f, 35f);
        }

        public static void EmitSteam(Vector3 pos, float radius)
        {
            float r = Scale(radius);
            Spray(Layer.Mist, pos + Vector3.up * .06f, new Color(.85f, .94f, 1f, .70f),
                7, .77f * r, .26f * r, .30f * r, 1.48f, 1.05f, 24f);
            Bank.DelaySpray(.085f, Layer.Mist, pos + Vector3.up * (.19f * r), Steam, 6,
                1.03f * r, .26f * r, .36f * r, 1.97f, 1.18f, 30f);
            Spray(Layer.Droplet, pos, new Color(.84f, .96f, 1f, .68f), 7, .082f * r, .13f * r, .67f * r, 1.4f, .43f);
        }

        public static void EmitGoldenShimmer(Vector3 pos, int count)
        {
            Spray(Layer.MagicStar, pos, Gold, count, .28f, .22f, .32f, .59f, .58f, 18f);
            Spray(Layer.Spark, pos, new Color(1f, .67f, .26f), count, .13f, .24f, .4f, 1.18f, .52f);
        }

        public static void EmitSurfaceRing(Vector3 pos, float diameter, bool vortex = false)
        {
            if (vortex) EmitSurfaceVortex(pos, pos + Vector3.right * (diameter * .30f), diameter, Silver);
            else Stamp(Layer.Ripple, pos + Vector3.up * .034f, Silver, diameter, .65f);
        }

        public static void EmitSurfaceVortex(Vector3 center, Vector3 crest, float diameter, Color foam)
        {
            // The broad wake has an open center. Painted swirls sit only on the small wave crests.
            Stamp(Layer.Ripple, center + Vector3.up * .034f, foam, diameter, .65f);
            Stamp(Layer.VortexRing, crest + Vector3.up * .055f, foam, Mathf.Min(.30f, diameter * .10f), .65f);
        }

        public static void EmitWaterSplash(Vector3 pos, float radius) => EmitWaterSplash(pos, radius, false);
        public static void EmitBiteSplash(Vector3 pos, float radius) => EmitWaterSplash(pos, radius, true);

        private static void EmitWaterSplash(Vector3 pos, float radius, bool bite)
        {
            float r = Scale(radius);
            if (bite) Bank.EmitBiteRipple(pos);
            else Stamp(Layer.Ripple, pos + Vector3.up * .034f, Arc, 1.58f * r, .48f);
            Spray(Layer.WaterSplash, pos, White, 6, .38f * r, .12f * r, .92f * r, 1.8f + .44f * r, .56f, 28f);
            Spray(Layer.Droplet, pos, Steam, 15, .12f * r, .15f * r, 1.64f * r, 2.45f, .64f);
            Bank.DelaySpray(.49f, Layer.Ripple, pos + Vector3.up * .04f, Silver, 3, .65f * r, .83f * r, 0f, 0f, .37f);
        }

        public static void EmitFrostShatter(Vector3 pos, float radius, bool isCritShatter = false)
        {
            float r = Scale(radius);
            Stamp(Layer.ShockRing, pos + Vector3.up * .12f, Arc, 1.6f * r, .37f);
            Spray(Layer.IceShard, pos, White, isCritShatter ? 36 : 15, .52f * r, .14f * r, 2.1f * r, 2f + .6f * r, .72f, 165f);
            if (isCritShatter)
            {
                Crit(pos + Vector3.up * .4f * r, Arc, r);
                Stamp(Layer.Flash, pos, White, 1.72f * r, .11f);
                Spray(Layer.Droplet, pos, Arc, 9, .25f * r, .18f * r, 2.65f * r, 2.55f, .78f, 150f);
                Bank.DelaySpray(.075f, Layer.Smoke, pos, new Color(.72f, .90f, 1f, .56f), 6, .81f * r, .24f * r, 1.23f * r, .65f, .85f, 45f);
            }
        }

        public static void EmitAcidSplash(Vector3 pos, float radius)
        {
            float r = Mathf.Min(Scale(radius), 2.4f);
            Color acid = new Color32(214, 255, 31, 180);
            Spray(Layer.ToxicBubble, pos, new Color32(214, 255, 31, 123), 3, .17f * r, .16f * r, .76f * r, 1.22f, .42f, 30f);
            Spray(Layer.Droplet, pos, acid, 11, .107f * r, .19f * r, 1.27f * r, 2.07f, .54f, 95f);
            Spray(Layer.Mist, pos, new Color32(189, 255, 47, 83), 4, .33f * r, .29f * r, .26f * r, .98f, .56f, 21f);
        }

        public static void EmitLavaSplash(Vector3 pos, float radius)
        {
            float r = Scale(radius);
            Spray(Layer.LavaGlob, pos, White, 10, .65f * r, .22f * r, 1.35f * r, 2.6f + .44f * r, .77f, 35f);
            Spray(Layer.Fleck, pos, new Color(1f, .24f, .08f), 10, .26f * r, .26f * r, 1.55f * r, 2.35f, .71f, 80f);
            Stamp(Layer.Flash, pos + Vector3.up * .15f * r, Gold, .64f * r, .12f);
        }

        public static void EmitToxicCloud(Vector3 pos, float radius)
        {
            float r = Mathf.Min(Scale(radius), 2.4f);
            Spray(Layer.Smoke, pos, new Color32(104, 189, 103, 80), 2, .40f * r, .32f * r, .32f * r, .71f, .72f, 29f);
            Spray(Layer.Mist, pos, new Color32(110, 231, 153, 89), 6, .39f * r, .38f * r, .36f * r, .87f, .83f, 22f);
            Spray(Layer.ToxicBubble, pos, new Color32(154, 255, 174, 125), 2, .18f * r, .38f * r, .37f * r, 1.10f, .58f, 40f);
            Spray(Layer.Fleck, pos, new Color32(123, 245, 137, 161), 5, .061f * r, .40f * r, .35f * r, 1.13f, .55f, 36f);
        }

        public static void EmitSodiumSpark(Vector3 pos, float radius)
        {
            float r = Scale(radius);
            Spray(Layer.RockChunk, pos, Silver, 5, .47f*r, .19f*r, .83f*r, 2.1f, .64f, 120f);
            Spray(Layer.Spark, pos, Silver, 8, .30f*r, .22f*r, 1.35f*r, 2.3f, .49f);
        }

        public static void EmitPolymorphBurst(Vector3 pos, float radius)
        {
            float r = Scale(radius);
            Spray(Layer.PolyFish, pos, White, 9, .82f*r, .23f*r, 1.05f*r, 1.15f, .84f, 32f);
            Spray(Layer.MagicStar, pos, new Color(1f,.57f,.95f), 6, .44f*r, .41f*r, 1.3f*r, 1.6f, .58f, 40f);
        }

        public static void EmitHealBurst(Vector3 pos) => Heal(pos, 1f);
        private static void Heal(Vector3 pos, float s)
        {
            Stamp(Layer.HealCross, pos, White, 1.15f*s, .87f, Vector3.up*1.2f);
            Spray(Layer.HealCross, pos, White, 5, .46f*s, .36f*s, .68f*s, 1.4f, .88f);
        }

        public static void EmitBloodBurst(Vector3 pos, int count = 10) => Blood(pos, count, 1f);
        private static void Blood(Vector3 pos, int count, float s) =>
            Spray(Layer.BloodDrop, pos, White, count, .42f*s, .1f*s, 2.6f*s, 2.3f*s, .68f, 30f);

        public static void EmitShieldBlock(Vector3 pos, Vector3 normal) => Shield(pos, normal, 1f);
        private static void Shield(Vector3 pos, Vector3 normal, float s)
        {
            Vector3 n = normal.sqrMagnitude > .0001f ? normal.normalized : Vector3.forward;
            Stamp(Layer.ShieldHex, pos, White, 1.65f*s, .48f, n*.32f);
            Vector3 right = Vector3.Cross(n, Mathf.Abs(n.y) < .9f ? Vector3.up : Vector3.right).normalized;
            Vector3 up = Vector3.Cross(n, right);
            var bank = Bank;
            int count = bank.Reserve(Layer.ShieldHex, 6);
            for (int i = 0; i < count; i++)
            {
                float a = i * (2f * Mathf.PI / count);
                Vector3 edge = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                bank.Emit(Layer.ShieldHex, pos + edge * (.38f*s), (edge*1.6f + n*.7f)*s,
                    Arc, .40f*s, .48f, a*Mathf.Rad2Deg);
            }
            Spray(Layer.Spark, pos+n*.23f*s, Arc, 8, .19f*s, .2f*s, 1.65f*s, 1.6f, .37f);
        }

        public static void EmitTeleportBlink(Vector3 pos) => Blink(pos, 1f);
        private static void Blink(Vector3 pos, float s)
        {
            Stamp(Layer.VortexRing, pos+Vector3.up*.1f, new Color(.8f,.55f,1f), 2f*s, .49f);
            Stamp(Layer.MagicStar, pos+Vector3.up*.65f*s, Arc, 1.65f*s, .39f);
            EmitBeam(pos, pos+Vector3.up*1.8f*s, Arc, .19f*s, .26f);
        }

        public static void EmitCritStar(Vector3 pos, Color color) => Crit(pos, color, 1f);
        private static void Crit(Vector3 pos, Color color, float s)
        {
            Stamp(Layer.MagicStar, pos, color, 1.55f*s, .5f);
            Spray(Layer.MagicStar, pos, color, 4, .45f*s, .2f*s, 1.72f*s, .85f, .46f, 35f);
        }

        public static void EmitGravityVortex(Vector3 pos, bool isRepulse) => Vortex(pos, isRepulse, 1f);
        private static void Vortex(Vector3 pos, bool repel, float s)
        {
            Color tint = repel ? White : new Color(.52f,.30f,.73f);
            Stamp(Layer.VortexRing, pos+Vector3.up*.12f, tint, 2.4f*s, .83f);
            var bank = Bank;
            int n = bank.Reserve(Layer.MagicStar, 12);
            for (int i = 0; i < n; i++)
            {
                Vector3 ray = bank.Radial();
                Vector3 tangent = Vector3.Cross(Vector3.up, ray);
                float r = (.65f+.45f*bank.Unit())*s;
                float life = .56f+.13f*bank.Unit();
                Vector3 rim = ray*r + Vector3.up*(.15f+.4f*bank.Unit())*s;
                Vector3 from = pos + (repel ? Vector3.up*.28f*s : rim);
                Vector3 velocity = (repel ? rim : -rim) / life + tangent*(.32f*s);
                bank.Emit(Layer.MagicStar, from, velocity, repel ? Arc : new Color(.89f,.48f,1f),
                    (.23f+.18f*bank.Unit())*s, life, bank.Unit()*90f);
            }
        }

        public static void EmitSlashArc(Vector3 pos, Vector3 forward, Color color, float scale = 1f)
        {
            float s = Scale(scale);
            Vector3 dir = forward.sqrMagnitude > .0001f ? forward.normalized : Vector3.forward;
            // A view-facing blade remains readable when fired horizontally at eye height.
            Stamp(Layer.SlashArc, pos, color, 2.6f*s, .29f, dir*(2.5f*s), -12f + 24f*dir.y);
        }

        public static void EmitLightningArc(Vector3 start, Vector3 end, Color color, float width = .16f, float duration = .22f)
        {
            if (Bank.Beams.Show(start, end, color, width, duration, true))
                Stamp(Layer.LightningBolt, end, color, width*5f, duration);
        }

        public static void EmitHydroElectroChain(Vector3 start, Vector3 end, bool venom = false)
        {
            Vector3 line = end - start;
            if (line.sqrMagnitude < .01f) end += Vector3.up * .65f;
            line = end - start;
            Vector3 side = Vector3.Cross(line.normalized, Mathf.Abs(line.normalized.y) < .9f ? Vector3.up : Vector3.forward);
            float spread = Mathf.Clamp(line.magnitude * .18f, .22f, 1.1f);
            Vector3 fork = Vector3.Lerp(start, end, .46f);
            Color cyan = new Color32(64, 230, 255, 255);
            Color branch = venom ? new Color32(58, 255, 111, 255) : Arc;
            EmitLightningArc(start, end, cyan, .165f, .31f);
            EmitLightningArc(fork, Vector3.Lerp(start, end, .82f) + side * spread + Vector3.up * .35f, branch, .105f, .27f);
            EmitLightningArc(start + Vector3.up * .12f, end - side * spread * .65f, branch, .075f, .23f);
            Spray(Layer.Spark, end, branch, 12, .14f, .22f, 2.4f, 1.75f, .40f);
        }

        public static void EmitMicroArc(Vector3 start, Vector3 end, Color color, float width)
        {
            Vector3 axis = end - start;
            if (axis.sqrMagnitude < .0001f) return;
            var bank = Bank;
            bank.Beams.Show(start, end, color, width, .095f, true);
            Vector3 side = Vector3.Cross(axis.normalized, Mathf.Abs(axis.normalized.y) < .92f ? Vector3.up : Vector3.forward);
            Vector3 fork = Vector3.Lerp(start, end, .48f);
            bank.Beams.Show(fork, Vector3.Lerp(start, end, .84f) + side * (.24f * axis.magnitude) * (bank.Unit() < .5f ? -1f : 1f),
                color, width * .58f, .075f, true);
        }

        public static void EmitMuzzle(Vector3 origin, Vector3 forward, Color tint, float scale, float spread)
        {
            Vector3 at = origin + forward * (.075f * scale);
            Stamp(Layer.Flash, at, new Color(1f, .92f, .74f), .20f * scale, .061f, forward * .55f);
            Stamp(Layer.Flash, at + forward * .049f, tint, .28f * scale, .089f, forward * .65f, 32f);
            EmitDirectedPixels(Layer.Spark, at, forward, tint, 4, .071f * scale, 4.3f, spread, .14f);
            EmitDirectedPixels(Layer.Mist, at + forward * .055f, (forward * .40f + Vector3.up * .60f).normalized,
                new Color(.79f, .77f, .72f, .49f), 2, .19f * scale, .70f, .15f, .59f);
        }

        public static void EmitBeam(Vector3 start, Vector3 end, Color color, float width = .18f, float duration = .20f) =>
            Bank.Beams.Show(start, end, color, width, duration, false);

        public static void UpdateBeam(ref PixelBeamHandle handle, Vector3 start, Vector3 end, Color color, float width, float remaining) =>
            Bank.Beams.Drive(ref handle, start, end, color, width, remaining);

        public static void EmitRainStreaks(Vector3 cloudPos, Vector3 groundPos, Color color, int count = 5)
        {
            Vector3 fall = groundPos-cloudPos;
            if (fall.sqrMagnitude < .0001f || count <= 0) return;
            var bank = Bank;
            int n = bank.Reserve(Layer.RainStreak, count);
            for (int i = 0; i < n; i++)
            {
                float life = Mathf.Clamp(fall.magnitude / (9f+4f*bank.Unit()), .12f, 1.4f);
                Vector3 offset = bank.Radial() * (.72f*Mathf.Sqrt(bank.Unit()));
                bank.Emit(Layer.RainStreak, cloudPos+offset, fall/life, color, .30f+.19f*bank.Unit(), life, 0f);
            }
        }

        /// <summary>A single budgeted particle. Velocity is in world units per second.</summary>
        public static void EmitTrailPixel(PixelVfxLayer layer, Vector3 pos, Vector3 velocity, Color color,
            float size, float life)
        {
            if ((uint)layer >= ChunkyPixelVfxManager.LayerCount || !(size > 0f && life > 0f)) return;
            Stamp(layer, pos, color, size, life, velocity, Bank.Unit() * 80f - 40f);
        }

        public static void EmitImpactSparks(Vector3 pos, Vector3 normal, Color color, float scale, int count = 7)
        {
            var bank = Bank;
            float s = Scale(scale);
            int granted = bank.Reserve(Layer.Spark, count);
            for (int i = 0; i < granted; i++)
            {
                Vector3 speed = normal * (1.5f + 2.6f * bank.Unit()) + bank.Radial() * (.65f + 1.25f * bank.Unit());
                bank.Emit(Layer.Spark, pos, speed, color, (.074f + .077f * bank.Unit()) * s,
                    .18f + .13f * bank.Unit(), 0f);
            }
        }

        public static bool TakeFieldDetail(Vector3 pos) => Bank.TakeDetail(pos, false);
        public static bool TakeTrailDetail(Vector3 pos) => Bank.TakeDetail(pos, true);

        public static void EmitSurfaceCellPulse(Vector3 pos, PixelVfxSurfaceKind kind, float scale = 1f) =>
            EmitSurfaceCellField(pos, kind, scale, TakeFieldDetail(pos));

        private readonly struct Footprint
        {
            public readonly Vector3 Center;
            public readonly float Size;
            private readonly Vector2 slope;
            public Footprint(Vector3 center, float size, Vector2 slope)
            {
                Center = center;
                Size = size;
                this.slope = slope;
            }

            // Only the spawn height follows walkable ground. Particle orientation stays world-up.
            public Vector3 At(float x, float z, float height) =>
                Center + new Vector3(x * Size, height + (x * slope.x + z * slope.y) * Size, z * Size);
        }

        // Positions are stratified over the square footprint. Muting secondary detail still
        // leaves the material's characteristic sprite. Ambient emissions reserve headroom for hits.
        private static void Grains(Layer layer, in Footprint patch, int count, Color tint,
            float size, float lift, float drift, float life, float height = .06f, float depth = 0f,
            GroundParticleMesh mesh = GroundParticleMesh.Ripple)
        {
            var bank = Bank;
            int granted = bank.Reserve(layer, count, field: true);
            bool upright = layer is Layer.Flame or Layer.IceShard or Layer.WaterSplash or Layer.PolyFish or Layer.Smoke;
            float spread = mesh == GroundParticleMesh.OilDrop ? .55f : 1f;
            int corner = (int)(bank.Unit() * 4f);
            for (int i = 0; i < granted; i++)
            {
                int quadrant = (corner + i * 3) & 3;
                float x = ((quadrant & 1) == 0 ? -1f : 1f) * (.035f + .425f * bank.Unit());
                float z = ((quadrant & 2) == 0 ? -1f : 1f) * (.035f + .425f * bank.Unit());
                Vector3 at = patch.At(x * spread, z * spread, height + depth * bank.Unit());
                Vector3 v = bank.Radial() * (drift * (.4f + .6f * bank.Unit())) + Vector3.up * (lift * (.82f + .34f * bank.Unit()));
                float angle = upright ? (bank.Unit() - .5f) * 38f : bank.Unit() * 360f;
                bank.Emit(layer, at, v, tint, patch.Size * size * (.78f + .44f * bank.Unit()),
                    life * (.94f + .12f * bank.Unit()), angle, mesh);
            }
        }

        private static void SettledCluster(in Footprint patch, Color tint, GroundParticleMesh mesh)
        {
            var bank = Bank;
            if (bank.Reserve(Layer.Ripple, 1, single: true, field: true) == 0) return;
            // Keep the four stones in the same place across pulses and independent of the order of the brush.
            Vector3 center = patch.Center;
            uint hash = unchecked((uint)(Mathf.FloorToInt(center.x * 17f) * 73856093 ^ Mathf.FloorToInt(center.z * 17f) * 83492791));
            Vector3 offset = new Vector3(((hash & 255) / 255f - .5f) * .28f, 0f, (((hash >> 8) & 255) / 255f - .5f) * .28f);
            bank.Emit(Layer.Ripple, patch.At(offset.x, offset.z, 0f), Vector3.zero, tint, patch.Size * .54f, .33f, (hash >> 16) % 360, mesh);
        }

        public static void EmitSurfaceCellField(Vector3 pos, PixelVfxSurfaceKind kind, float cellSize, bool detail = true, Vector2 groundSlope = default)
        {
            float s = Scale(cellSize);
            var patch = new Footprint(pos, s, groundSlope);
            switch (kind)
            {
                case PixelVfxSurfaceKind.Fire:
                    Grains(Layer.Flame, patch, detail && Bank.Unit() > .48f ? 3 : 2, White, .70f, 1.24f, .25f, .36f, .16f);
                    Grains(Layer.Spark, patch, detail ? 3 : 1, Gold, .23f, 2.15f, .46f, .49f, .19f);
                    break;
                case PixelVfxSurfaceKind.Embers:
                    Grains(Layer.Spark, patch, detail ? 2 : 1, Gold, .27f, .61f, .22f, .34f, .07f);
                    Grains(Layer.Smoke, patch, 1, new Color(.61f, .58f, .62f, .66f), .49f, .86f, .15f, .67f, .10f);
                    break;
                case PixelVfxSurfaceKind.Oil:
                case PixelVfxSurfaceKind.OilFilm:
                    Grains(Layer.Ripple, patch, 1, new Color(.24f, .14f, .34f), 1.14f, 0f, .065f, .33f, .008f,
                        mesh: GroundParticleMesh.OilDrop);
                    Grains(Layer.Droplet, patch, detail ? 3 : 1, new Color(.33f, .19f, .43f), .29f, .95f, .31f, .23f);
                    Grains(Layer.ToxicBubble, patch, detail ? 2 : 1, new Color(.40f,.14f,.54f), .37f, .32f, .18f, .40f);
                    if (detail) Grains(Layer.Fleck, patch, 1, Bank.Unit() < .5f ? new Color(.62f,.35f,.83f) : new Color(.25f,.76f,.72f),
                        .12f, .25f, .18f, .29f);
                    break;
                case PixelVfxSurfaceKind.OilSmoke:
                    Grains(Layer.Smoke, patch, detail ? 3 : 2, Soot, .82f, 1.12f, .33f, .88f, .27f, .26f);
                    break;
                case PixelVfxSurfaceKind.Water:
                    Grains(Layer.Ripple, patch, 1, new Color(.56f, .91f, 1f, .90f), .90f, 0f, .08f, .41f, .015f);
                    Grains(Layer.WaterSplash, patch, detail ? 3 : 2, White, .45f, 1.47f, .31f, .34f, .08f);
                    if (detail) Grains(Layer.Droplet, patch, 2, Arc, .19f, 2.1f, .46f, .46f);
                    break;
                case PixelVfxSurfaceKind.Electric:
                    Grains(Layer.LightningBolt, patch, detail ? 4 : 2, White, .50f, .54f, .38f, .16f, .13f, .14f);
                    Grains(Layer.Fleck, patch, 2, Arc, .19f, 1.25f, .76f, .27f);
                    break;
                case PixelVfxSurfaceKind.Cryo:
                    SettledCluster(patch, new Color(.65f,.92f,1f), GroundParticleMesh.Crystals);
                    Grains(Layer.IceShard, patch, detail ? 4 : 2, White, .49f, 1.38f, .16f, .34f, .13f);
                    Grains(Layer.Fleck, patch, 2, Steam, .20f, .49f, .59f, .59f, .14f, .20f);
                    break;
                case PixelVfxSurfaceKind.AcidFrost:
                case PixelVfxSurfaceKind.ToxicFrost:
                    Color frost = kind == PixelVfxSurfaceKind.AcidFrost ? Lime : new Color(.22f, 1f, .60f);
                    Grains(Layer.Smoke, patch, detail ? 2 : 1, frost, .40f, .33f, .22f, .55f, .12f, .12f);
                    break;
                case PixelVfxSurfaceKind.Acid:
                    if (detail) Grains(Layer.ToxicBubble, patch, 1, new Color32(214, 255, 31, 118), .12f, .55f, .21f, .39f, .10f);
                    Grains(Layer.Droplet, patch, detail ? 3 : 2, new Color32(214, 255, 31, 179), .105f, 1.62f, .40f, .40f);
                    Grains(Layer.Mist, patch, detail ? 2 : 1, new Color32(167, 246, 58, 87), .33f, .67f, .27f, .56f, .14f);
                    break;
                case PixelVfxSurfaceKind.ToxicGas:
                    if (detail) Grains(Layer.Smoke, patch, 1, new Color32(77, 198, 108, 75), .39f, .60f, .32f, .65f, .16f, .45f);
                    Grains(Layer.Mist, patch, detail ? 3 : 2, new Color32(91, 220, 136, 88), .48f, .60f, .39f, .72f, .16f, .48f);
                    Grains(Layer.ToxicBubble, patch, 1, new Color32(134, 255, 179, 126), .15f, .60f, .33f, .53f, .08f, .40f);
                    break;
                case PixelVfxSurfaceKind.Lava:
                    Grains(Layer.LavaGlob, patch, detail ? 4 : 2, White, .55f, 1.52f, .22f, .32f, .09f);
                    if (detail) Grains(Layer.LavaGlob, patch, 1, Gold, .38f, 3.15f, .82f, .58f, .12f);
                    Grains(Layer.Spark, patch, 2, new Color(1f,.30f,.11f), .21f, 1.74f, .46f, .48f);
                    break;
                case PixelVfxSurfaceKind.Steam:
                    Grains(Layer.Smoke, patch, detail ? 5 : 3, Steam, .88f, 1.57f, .57f, .87f, .19f, .27f);
                    break;
                case PixelVfxSurfaceKind.Polymorph:
                    Grains(Layer.PolyFish, patch, detail ? 2 : 1, White, .54f, 1.16f, .55f, .55f, .14f);
                    Grains(Layer.MagicStar, patch, detail ? 4 : 2, new Color(1f,.46f,.92f), .31f, .77f, .46f, .47f);
                    break;
                case PixelVfxSurfaceKind.Sodium:
                    SettledCluster(patch, Silver, GroundParticleMesh.Crystals);
                    Grains(Layer.Fleck, patch, detail ? 2 : 1, Silver, .18f, 1.12f, .46f, .33f);
                    break;
                case PixelVfxSurfaceKind.Stone:
                    SettledCluster(patch, new Color(.37f,.33f,.36f), GroundParticleMesh.Basalt);
                    Grains(Layer.Smoke, patch, detail ? 2 : 1, new Color(.83f,.86f,.91f,.64f), .32f, .70f, .16f, .60f, .11f);
                    break;
                case PixelVfxSurfaceKind.Gravity:
                case PixelVfxSurfaceKind.Repulse:
                    FieldVortex(pos, s, kind == PixelVfxSurfaceKind.Repulse, detail);
                    break;
                case PixelVfxSurfaceKind.Alcohol:
                    Grains(Layer.Ripple, patch, 1, new Color32(238, 154, 42, 200), 1.05f, 0f, .07f, .35f, .012f,
                        mesh: GroundParticleMesh.OilDrop);
                    Grains(Layer.Droplet, patch, detail ? 3 : 1, new Color32(255, 184, 72, 220), .24f, 1.05f, .30f, .28f);
                    if (detail) Grains(Layer.Fleck, patch, 2, Gold, .14f, .55f, .26f, .34f);
                    break;
                case PixelVfxSurfaceKind.Slime:
                    Grains(Layer.Ripple, patch, 1, new Color32(194, 76, 245, 205), 1.08f, 0f, .05f, .38f, .012f,
                        mesh: GroundParticleMesh.OilDrop);
                    Grains(Layer.ToxicBubble, patch, detail ? 3 : 2, new Color32(218, 92, 255, 220), .30f, .42f, .22f, .46f);
                    Grains(Layer.Droplet, patch, detail ? 2 : 1, new Color32(172, 255, 118, 195), .20f, .92f, .26f, .34f);
                    break;
                case PixelVfxSurfaceKind.DarkFlame:
                    Grains(Layer.Flame, patch, detail ? 3 : 2, new Color32(128, 46, 255, 235), .76f, 1.42f, .26f, .44f, .16f);
                    Grains(Layer.Mist, patch, detail ? 2 : 1, new Color32(46, 18, 84, 155), .56f, .92f, .22f, .62f, .14f);
                    Grains(Layer.Spark, patch, detail ? 2 : 1, new Color32(204, 118, 255, 240), .18f, 1.95f, .38f, .46f, .18f);
                    break;
                case PixelVfxSurfaceKind.Gold:
                    Grains(Layer.MagicStar, patch, detail ? 3 : 1, Gold, .26f, .72f, .24f, .48f, .10f);
                    Grains(Layer.Fleck, patch, detail ? 3 : 2, new Color32(255, 214, 48, 255), .16f, .95f, .35f, .42f, .08f);
                    break;
                case PixelVfxSurfaceKind.Spore:
                    Grains(Layer.MushroomCap, patch, 1, new Color32(142, 244, 134, 215), .42f, .22f, .08f, .52f, .08f);
                    Grains(Layer.Mist, patch, detail ? 3 : 2, new Color32(118, 236, 138, 120), .44f, .68f, .30f, .66f, .14f);
                    Grains(Layer.Fleck, patch, detail ? 2 : 1, new Color32(214, 255, 128, 210), .13f, 1.05f, .38f, .50f, .12f);
                    break;
            }
        }

        // ==================== V39 New Chunky-Pixel Spell & Reaction VFX ====================

        private static readonly Color[] RainbowPalette =
        {
            new Color32(255, 76, 76, 255),
            new Color32(255, 168, 42, 255),
            new Color32(255, 236, 68, 255),
            new Color32(72, 245, 126, 255),
            new Color32(62, 214, 255, 255),
            new Color32(216, 108, 255, 255)
        };

        public static void EmitDeathCross(Vector3 pos, float armLength = 8.5f)
        {
            float arm = Mathf.Clamp(armLength, 2f, 18f);
            Color violet = new Color32(204, 112, 255, 255);
            Color core = new Color32(255, 235, 255, 255);
            Stamp(Layer.Flash, pos, White, 1.6f, .16f);
            Stamp(Layer.ShockRing, pos, violet, arm * .62f, .46f);
            Vector3[] axes = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            for (int i = 0; i < axes.Length; i++)
            {
                Vector3 tip = pos + axes[i] * arm;
                EmitBeam(pos, tip, violet, .42f, .34f);
                EmitBeam(pos, tip, core, .16f, .28f);
                Spray(Layer.Spark, tip, violet, 6, .20f, .16f, 2.2f, 1.4f, .38f);
            }
            Spray(Layer.MagicStar, pos, core, 10, .32f, .30f, 2.6f, 1.8f, .45f, 45f);
        }

        public static void EmitChainBoltJump(Vector3 from, Vector3 to, int hopIndex = 0)
        {
            Color bolt = hopIndex % 2 == 0 ? new Color32(114, 232, 255, 255) : new Color32(198, 134, 255, 255);
            EmitLightningArc(from, to, bolt, .19f, .26f);
            Vector3 mid = Vector3.Lerp(from, to, .5f) + Vector3.up * .24f;
            EmitMicroArc(mid, to + Vector3.up * .18f, White, .07f);
            Stamp(Layer.ShockRing, to, bolt, 1.25f, .22f);
            Spray(Layer.Spark, to, bolt, 10, .14f, .18f, 2.5f, 1.7f, .32f);
        }

        public static void EmitPropaneBurst(Vector3 pos, float radius)
        {
            float r = Scale(radius);
            Color cryoCyan = new Color32(112, 236, 255, 220);
            Stamp(Layer.Flash, pos + Vector3.up * .20f * r, White, 1.55f * r, .12f);
            Stamp(Layer.ShockRing, pos + Vector3.up * .12f, cryoCyan, 2.25f * r, .54f);
            Stamp(Layer.ExplosionCore, pos + Vector3.up * .22f * r, cryoCyan, 1.45f * r, .38f);
            Spray(Layer.IceShard, pos, White, 34, .44f * r, .22f * r, 2.7f * r, 2.4f + .6f * r, .76f, 175f);
            Spray(Layer.Mist, pos + Vector3.up * .18f, new Color32(170, 242, 255, 145), 18, .92f * r, .38f * r, 1.4f * r, 1.5f, 1.05f, 28f);
            Bank.DelaySpray(.09f, Layer.ShockRing, pos + Vector3.up * .18f, Silver, 1, 2.85f * r, 0f, 0f, 0f, .62f);
        }

        public static void EmitTentacleWhip(Vector3 origin, Vector3 target)
        {
            Color whip = new Color32(204, 46, 178, 255);
            Color glow = new Color32(255, 142, 232, 255);
            Vector3 mid = Vector3.Lerp(origin, target, .5f) + Vector3.up * .65f;
            EmitBeam(origin, mid, whip, .22f, .26f);
            EmitBeam(mid, target, whip, .18f, .26f);
            EmitBeam(origin, target, glow, .08f, .20f);
            Spray(Layer.Droplet, target, whip, 10, .14f, .22f, 2.2f, 1.6f, .38f);
            Stamp(Layer.ShockRing, target, glow, 1.15f, .24f);
        }

        public static void EmitMeteorImpact(Vector3 pos, float radius)
        {
            float r = Scale(radius);
            Vector3 sky = pos + new Vector3(-4.5f, 22f, -3.0f);
            EmitBeam(sky, pos, new Color32(255, 102, 22, 245), .78f, .38f);
            EmitBeam(sky, pos, Gold, .34f, .28f);
            EmitExplosion(pos, r, isSupercritical: false, tint: new Color32(255, 110, 32, 255));
            Spray(Layer.LavaGlob, pos + Vector3.up * .25f, White, 18, .62f * r, .26f * r, 2.2f * r, 3.4f + .5f * r, .88f, 45f);
            Spray(Layer.RockChunk, pos, new Color32(62, 52, 56, 255), 22, .34f * r, .24f * r, 2.4f * r, 3.0f + .5f * r, .92f, 180f);
            Bank.DelaySpray(.10f, Layer.ShockRing, pos + Vector3.up * .16f, Gold, 1, 2.75f * r, 0f, 0f, 0f, .62f);
        }

        public static void EmitMidasSparkle(Vector3 pos, float radius = 1.2f)
        {
            float r = Scale(radius);
            Color brightGold = new Color32(255, 224, 64, 255);
            Stamp(Layer.Flash, pos + Vector3.up * .20f, brightGold, .95f * r, .14f);
            Spray(Layer.MagicStar, pos + Vector3.up * .15f, brightGold, 16, .34f * r, .28f * r, 1.9f * r, 2.0f, .64f, 40f);
            Spray(Layer.Spark, pos, Gold, 18, .15f * r, .24f * r, 2.2f * r, 2.4f, .52f);
        }

        public static void EmitAlcoholIgnition(Vector3 pos, float radius)
        {
            float r = Scale(radius);
            Color amber = new Color32(255, 164, 40, 240);
            Color spiritBlue = new Color32(84, 198, 255, 210);
            Stamp(Layer.Flash, pos + Vector3.up * .22f * r, spiritBlue, 1.25f * r, .16f);
            Stamp(Layer.ShockRing, pos + Vector3.up * .12f, amber, 1.95f * r, .40f);
            Spray(Layer.Flame, pos + Vector3.up * .20f * r, amber, 22, .85f * r, .30f * r, 1.4f * r, 3.0f, .78f, 22f);
            Spray(Layer.Flame, pos + Vector3.up * .14f * r, spiritBlue, 10, .62f * r, .22f * r, 1.1f * r, 2.2f, .52f, 18f);
            Spray(Layer.Spark, pos, Gold, 24, .14f * r, .24f * r, 2.1f * r, 2.7f, .58f);
        }

        public static void EmitSlimeBurst(Vector3 pos, float radius, bool exploded = false)
        {
            float r = Scale(radius);
            Color slimeMagenta = new Color32(212, 82, 255, 230);
            Color slimeLime = new Color32(158, 255, 114, 210);
            if (exploded)
            {
                Stamp(Layer.Flash, pos + Vector3.up * .18f, slimeMagenta, 1.15f * r, .14f);
                Stamp(Layer.ShockRing, pos + Vector3.up * .10f, slimeMagenta, 1.85f * r, .38f);
            }
            Spray(Layer.ToxicBubble, pos + Vector3.up * .16f, slimeMagenta, exploded ? 20 : 10, .30f * r, .26f * r, (exploded ? 2.2f : 1.1f) * r, 2.1f, .64f, 45f);
            Spray(Layer.Droplet, pos, slimeLime, exploded ? 18 : 9, .15f * r, .22f * r, (exploded ? 2.4f : 1.2f) * r, 2.3f, .56f, 80f);
        }

        public static void EmitDarkFlame(Vector3 pos, float radius)
        {
            float r = Scale(radius);
            Color darkPurple = new Color32(124, 42, 255, 235);
            Color shadow = new Color32(34, 14, 62, 190);
            Stamp(Layer.Flash, pos + Vector3.up * .16f, new Color32(178, 92, 255, 215), .92f * r, .16f);
            Spray(Layer.Flame, pos + Vector3.up * .18f * r, darkPurple, 16, .84f * r, .28f * r, .95f * r, 2.3f, .76f, 20f);
            Spray(Layer.Mist, pos + Vector3.up * .14f, shadow, 10, .68f * r, .32f * r, .65f * r, 1.45f, .86f, 24f);
            Spray(Layer.Spark, pos, new Color32(212, 134, 255, 255), 14, .14f * r, .22f * r, 1.6f * r, 2.2f, .52f);
        }

        public static void EmitSporeBurst(Vector3 pos, float radius)
        {
            float r = Scale(radius);
            Color sporeGreen = new Color32(132, 244, 138, 235);
            Stamp(Layer.MushroomCap, pos + Vector3.up * .20f, sporeGreen, 1.15f * r, .54f, Vector3.up * .85f);
            Stamp(Layer.ShockRing, pos + Vector3.up * .10f, sporeGreen, 1.55f * r, .34f);
            Spray(Layer.Fleck, pos + Vector3.up * .16f, Lime, 22, .14f * r, .20f * r, 2.8f * r, 1.8f, .56f, 90f);
            Spray(Layer.Mist, pos + Vector3.up * .16f, new Color32(112, 232, 132, 135), 10, .58f * r, .32f * r, .95f * r, 1.25f, .78f, 24f);
        }

        public static void EmitDeathTriggerRing(Vector3 pos, float radius = 1.6f)
        {
            float r = Scale(radius);
            Color crimson = new Color32(255, 68, 96, 245);
            Stamp(Layer.ShockRing, pos + Vector3.up * .14f, crimson, 1.85f * r, .34f);
            Stamp(Layer.Flash, pos + Vector3.up * .14f, White, .78f * r, .10f);
            Spray(Layer.Fleck, pos, White, 12, .14f * r, .18f * r, 2.4f * r, 1.5f, .42f);
        }

        public static void EmitPowerAbsorb(Vector3 from, Vector3 whalePos)
        {
            Color aura = new Color32(255, 198, 56, 240);
            EmitBeam(from, whalePos, aura, .16f, .18f);
            Stamp(Layer.VortexRing, whalePos, new Color32(198, 112, 255, 225), 1.45f, .26f);
            Spray(Layer.MagicStar, whalePos, aura, 6, .24f, .16f, 1.4f, 1.1f, .32f, 60f);
        }

        public static void EmitQuantumGhost(Vector3 pos, int channel)
        {
            Color tint = (channel % 3) switch
            {
                0 => new Color32(72, 186, 255, 235),
                1 => new Color32(245, 250, 255, 235),
                _ => new Color32(255, 86, 112, 235)
            };
            Stamp(Layer.VortexRing, pos, tint, 1.35f, .28f);
            Spray(Layer.MagicStar, pos, tint, 8, .26f, .18f, 1.8f, 1.2f, .36f, 40f);
        }

        public static void EmitRainbowBurst(Vector3 pos, float scale = 1f, float phase = 0f)
        {
            float s = Scale(scale);
            int start = Mathf.Abs(Mathf.FloorToInt(phase * 6f)) % RainbowPalette.Length;
            Stamp(Layer.MagicStar, pos, RainbowPalette[start], .95f * s, .32f);
            for (int i = 0; i < RainbowPalette.Length; i++)
            {
                float a = (i / (float)RainbowPalette.Length) * (2f * Mathf.PI) + phase;
                Vector3 dir = new Vector3(Mathf.Cos(a), .35f, Mathf.Sin(a)).normalized;
                EmitTrailPixel(Layer.Spark, pos + dir * (.16f * s), dir * (2.6f * s), RainbowPalette[(start + i) % RainbowPalette.Length], .18f * s, .36f);
            }
        }

        public static void EmitBubblePop(Vector3 pos, float scale = 1f)
        {
            float s = Scale(scale);
            Color bubbleCyan = new Color32(102, 242, 255, 230);
            Color bubblePink = new Color32(255, 138, 224, 230);
            Stamp(Layer.Ripple, pos, bubbleCyan, .92f * s, .24f);
            Spray(Layer.Droplet, pos, bubblePink, 7, .16f * s, .18f * s, 2.2f * s, 1.4f, .38f, 65f);
            Spray(Layer.Spark, pos, bubbleCyan, 5, .12f * s, .16f * s, 1.8f * s, 1.2f, .32f);
        }

        public static void EmitGlitterConfetti(Vector3 pos, float radius = 1.4f)
        {
            float r = Scale(radius);
            Stamp(Layer.Flash, pos + Vector3.up * .18f, White, 1.05f * r, .14f);
            Stamp(Layer.ShockRing, pos + Vector3.up * .12f, new Color32(215, 128, 255, 235), 1.75f * r, .32f);
            for (int i = 0; i < RainbowPalette.Length; i++)
            {
                float a = i * (2f * Mathf.PI / RainbowPalette.Length);
                Vector3 outDir = new Vector3(Mathf.Cos(a), .55f, Mathf.Sin(a)).normalized;
                EmitTrailPixel(Layer.MagicStar, pos + outDir * (.22f * r), outDir * (3.8f * r), RainbowPalette[i], .28f * r, .54f);
                EmitTrailPixel(Layer.Fleck, pos + outDir * (.12f * r), outDir * (4.6f * r), RainbowPalette[(i + 2) % RainbowPalette.Length], .20f * r, .62f);
            }
        }

        public static void EmitHolyPillar(Vector3 pos, float radius = 2.0f)
        {
            float r = Scale(radius);
            Color holyGold = new Color32(255, 226, 118, 245);
            Color radiantWhite = new Color32(255, 252, 230, 245);
            EmitBeam(pos + Vector3.up * (9.5f * r), pos + Vector3.up * .12f, holyGold, .65f * r, .44f);
            EmitBeam(pos + Vector3.up * (9.5f * r), pos + Vector3.up * .12f, radiantWhite, .24f * r, .38f);
            Stamp(Layer.ShockRing, pos + Vector3.up * .16f, holyGold, 2.85f * r, .46f);
            Stamp(Layer.Flash, pos + Vector3.up * .35f, radiantWhite, 1.85f * r, .22f);
            Spray(Layer.MagicStar, pos + Vector3.up * .4f, holyGold, 18, .36f * r, .55f * r, 3.6f * r, 2.2f, .64f, 45f);
        }

        public static void EmitNukeMushroom(Vector3 pos, float radius = 2.4f)
        {
            float r = Scale(radius);
            Color nukeOrange = new Color32(255, 134, 34, 245);
            Color nukeLime = new Color32(158, 255, 68, 225);
            Stamp(Layer.ExplosionCore, pos + Vector3.up * .55f, nukeOrange, 2.45f * r, .48f);
            Stamp(Layer.ShockRing, pos + Vector3.up * .16f, nukeLime, 3.40f * r, .52f);
            Stamp(Layer.Flash, pos + Vector3.up * .65f, White, 2.10f * r, .22f);
            // Chunky pixel stem + mushroom cap
            for (int step = 0; step < 5; step++)
            {
                Vector3 stemAt = pos + Vector3.up * (.55f + step * .72f) * r;
                Stamp(Layer.Smoke, stemAt, new Color32(64, 52, 46, 220), (.85f + step * .14f) * r, .95f, Vector3.up * 1.4f);
                Stamp(Layer.Flame, stemAt, nukeOrange, (.70f + step * .10f) * r, .62f, Vector3.up * 1.8f);
            }
            Vector3 cap = pos + Vector3.up * (3.85f * r);
            Spray(Layer.Flame, cap, nukeOrange, 16, 1.15f * r, 1.45f * r, 2.4f * r, 1.2f, .86f, 20f);
            Spray(Layer.Smoke, cap + Vector3.up * (.45f * r), new Color32(48, 42, 40, 215), 14, 1.35f * r, 1.65f * r, 1.9f * r, 1.0f, 1.15f, 18f);
            Spray(Layer.Spark, pos + Vector3.up * .4f, nukeLime, 20, .20f * r, .55f * r, 4.4f * r, 2.4f, .68f);
        }

        public static void EmitCursePulse(Vector3 pos, float radius = 1.4f)
        {
            float r = Scale(radius);
            Color indigo = new Color32(138, 44, 255, 235);
            Color magenta = new Color32(255, 58, 178, 235);
            Stamp(Layer.VortexRing, pos + Vector3.up * .18f, indigo, 1.85f * r, .36f);
            Stamp(Layer.ShockRing, pos + Vector3.up * .16f, magenta, 1.45f * r, .28f);
            Spray(Layer.MagicStar, pos + Vector3.up * .20f, magenta, 10, .22f * r, .35f * r, 2.1f * r, 1.5f, .46f, 55f);
        }

        public static void EmitSawbladeOrbit(Vector3 pos, float radius = 1.15f, float angle = 0f)
        {
            Color bronze = new Color32(255, 194, 96, 240);
            for (int i = 0; i < 3; i++)
            {
                float a = angle + i * (2f * Mathf.PI / 3f);
                Vector3 pt = pos + new Vector3(Mathf.Cos(a) * radius, 0.08f, Mathf.Sin(a) * radius);
                EmitTrailPixel(Layer.SlashArc, pt, Vector3.up * .25f, bronze, .34f, .16f);
            }
        }

        private static void FieldVortex(Vector3 pos, float cell, bool repel, bool detail)
        {
            var bank = Bank;
            var center = pos + Vector3.up * .18f;
            var tint = repel ? Arc : new Color(.56f, .27f, .82f);
            if (bank.Reserve(Layer.VortexRing, 1, single: true, field: true) > 0)
                bank.Emit(Layer.VortexRing, center, Vector3.zero, tint, cell * (repel ? 2.22f : 2.05f),
                    .45f, bank.Unit() * 360f);
            if (repel && detail && bank.Reserve(Layer.Ripple, 1, single: true, field: true) > 0)
                bank.Emit(Layer.Ripple, pos + Vector3.up * .05f, Vector3.zero, Arc, 1.824f * cell, .40f, 0f);
            float phase = bank.Unit() * (2f * Mathf.PI);
            int orbiters = bank.Reserve(Layer.Smoke, detail ? 7 : 4, field: true);
            for (int i = 0; i < orbiters; i++)
            {
                float angle = phase + i * (2f * Mathf.PI / orbiters);
                var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var tangent = Vector3.Cross(Vector3.up, radial);
                var at = center + radial * (cell * (.35f + .12f * bank.Unit()));
                var velocity = tangent * (repel ? -1.65f : 1.65f) + radial * (repel ? 1.9f : -1.2f);
                bank.Emit(Layer.Smoke, at, velocity, repel ? new Color(.25f,.89f,1f) : new Color(.36f,.14f,.58f),
                    cell * (.30f + .15f * bank.Unit()), .35f, angle * Mathf.Rad2Deg);
            }
            int count = bank.Reserve(Layer.MagicStar, detail ? 15 : 7, field: true);
            for (int i = 0; i < count; i++)
            {
                Vector3 radial = bank.Radial();
                Vector3 rim = radial * (2.20f + .80f * bank.Unit()) + Vector3.up * (.16f + .65f * bank.Unit());
                float life = .38f + .12f * bank.Unit();
                Vector3 tangent = Vector3.Cross(Vector3.up, radial) * .48f;
                bank.Emit(Layer.MagicStar, repel ? center : center + rim, (repel ? rim : -rim) / life + tangent,
                    repel ? Silver : new Color(.88f,.58f,1f), cell * (.21f + .15f * bank.Unit()), life, bank.Unit() * 180f);
            }
        }

        public static void EmitOrbDust(Vector3 center, bool repel, float scale, bool detail) =>
            EmitOrbDust(center, repel, scale, detail, detail ? 5 : 2);

        public static void EmitOrbDust(Vector3 center, bool repel, float scale, bool detail, int count)
        {
            var bank = Bank;
            int n = bank.Reserve(Layer.MagicStar, count >= 0 ? count : detail ? 5 : 2);
            for (int i = 0; i < n; i++)
            {
                Vector3 radial = bank.Radial();
                Vector3 rim = (radial * (.44f + .46f * bank.Unit()) + Vector3.up * ((bank.Unit() - .50f) * .68f)) * scale;
                Vector3 from = repel ? center : center + rim;
                float life = .21f + .08f * bank.Unit();
                Vector3 travel = (repel ? rim : -rim) / life + Vector3.Cross(Vector3.up, radial) * .25f;
                bank.Emit(Layer.MagicStar, from, travel, repel ? Arc : new Color(.77f, .42f, 1f), .14f * scale, life, bank.Unit() * 180f);
                if (detail && (i & 1) == 0)
                    Stamp(Layer.Mist, from, new Color(.19f, .12f, .29f, .52f), .27f * scale, life * 1.4f, travel * .61f);
            }
        }

        // Directional emissions are shared by flight, contact and the muzzle. Tint neutral
        // chips independently; keep the painted outlines and highlights on the colored atlas rows.
        public static void EmitDirectedPixels(Layer layer, Vector3 pos, Vector3 direction, Color tint,
            int count, float size, float speed, float spread, float life) =>
            EmitDirectedPixels(layer, pos, direction, tint, count, size, speed, spread, life, null);

        public static void EmitDirectedPixels(Layer layer, Vector3 pos, Vector3 direction, Color tint,
            int count, float size, float speed, float spread, float life, ParticleSystem destination, int maxBurst = int.MaxValue)
        {
            var bank = Bank;
            int granted = bank.Reserve(layer, count, maxBurst: maxBurst);
            if (destination && !destination.isPlaying) destination.Play(false);
            for (int i = 0; i < granted; i++)
            {
                Vector3 scatter = bank.Radial() + Vector3.up * (bank.Unit() * 2f - 1f);
                Vector3 at = pos + scatter * (.13f * size);
                Vector3 velocity = direction * (speed * (.72f + .56f * bank.Unit())) + scatter * spread;
                bank.Emit(layer, at, velocity, tint, size * (.78f + .46f * bank.Unit()),
                    life * (.85f + .30f * bank.Unit()), (bank.Unit() - .5f) * 62f, destination: destination);
            }
        }

        public static void EmitPreset(PixelVfxPresetId preset, Vector3 pos, Vector3 forward, float scale = 1f)
        {
            float s = Scale(scale);
            Vector3 dir = forward.sqrMagnitude > .0001f ? forward.normalized : Vector3.forward;
            switch (preset)
            {
                case PixelVfxPresetId.Explosion: EmitExplosion(pos, 1.4f*s); break;
                case PixelVfxPresetId.SupercriticalExplosion: EmitExplosion(pos, 2f*s, true); break;
                case PixelVfxPresetId.SodiumWaterBlast: EmitSodiumWaterBlast(pos, 1.35f*s); break;
                case PixelVfxPresetId.Fire: EmitFire(pos, s); break;
                case PixelVfxPresetId.OilSmoke: EmitOilSmoke(pos, s); break;
                case PixelVfxPresetId.Steam: EmitSteam(pos, s); break;
                case PixelVfxPresetId.WaterSplash: EmitWaterSplash(pos, s); break;
                case PixelVfxPresetId.FrostShatter: EmitFrostShatter(pos, s); break;
                case PixelVfxPresetId.CritShatter: EmitFrostShatter(pos, s, true); break;
                case PixelVfxPresetId.AcidSplash: EmitAcidSplash(pos, s); break;
                case PixelVfxPresetId.LavaSplash: EmitLavaSplash(pos, s); break;
                case PixelVfxPresetId.ToxicCloud: EmitToxicCloud(pos, s); break;
                case PixelVfxPresetId.SodiumSpark: EmitSodiumSpark(pos, s); break;
                case PixelVfxPresetId.PolymorphBurst: EmitPolymorphBurst(pos, s); break;
                case PixelVfxPresetId.HealBurst: Heal(pos, s); break;
                case PixelVfxPresetId.BloodBurst: Blood(pos, 10, s); break;
                case PixelVfxPresetId.ShieldBlock: Shield(pos, dir, s); break;
                case PixelVfxPresetId.TeleportBlink: Blink(pos, s); break;
                case PixelVfxPresetId.CritStar: Crit(pos, Gold, s); break;
                case PixelVfxPresetId.GravityVortex: Vortex(pos, false, s); break;
                case PixelVfxPresetId.RepulseVortex: Vortex(pos, true, s); break;
                case PixelVfxPresetId.SlashArc: EmitSlashArc(pos, dir, Silver, s); break;
                case PixelVfxPresetId.LightningArc: EmitLightningArc(pos, pos+(dir+Vector3.up*.6f)*2.1f*s, Arc, .18f*s); break;
                case PixelVfxPresetId.Beam: EmitBeam(pos, pos+(dir+Vector3.up*.35f)*2.8f*s, Gold, .23f*s); break;
                case PixelVfxPresetId.RainStreaks: EmitRainStreaks(pos+Vector3.up*2.7f*s, pos, Silver, 9); break;
                case PixelVfxPresetId.DeathCross: EmitDeathCross(pos, 6f * s); break;
                case PixelVfxPresetId.ChainBoltJump: EmitChainBoltJump(pos, pos + dir * 3f * s, 0); break;
                case PixelVfxPresetId.PropaneBurst: EmitPropaneBurst(pos, 1.6f * s); break;
                case PixelVfxPresetId.TentacleWhip: EmitTentacleWhip(pos, pos + dir * 3f * s); break;
                case PixelVfxPresetId.MeteorImpact: EmitMeteorImpact(pos, 1.8f * s); break;
                case PixelVfxPresetId.MidasSparkle: EmitMidasSparkle(pos, s); break;
                case PixelVfxPresetId.AlcoholIgnition: EmitAlcoholIgnition(pos, 1.4f * s); break;
                case PixelVfxPresetId.SlimeBurst: EmitSlimeBurst(pos, 1.3f * s, true); break;
                case PixelVfxPresetId.DarkFlameBurst: EmitDarkFlame(pos, 1.3f * s); break;
                case PixelVfxPresetId.SporeBurst: EmitSporeBurst(pos, 1.3f * s); break;
                case PixelVfxPresetId.PowerAbsorb: EmitPowerAbsorb(pos + dir * 2.5f * s, pos); break;
                case PixelVfxPresetId.RainbowBurst: EmitRainbowBurst(pos, s, Time.time); break;
                case PixelVfxPresetId.BubblePop: EmitBubblePop(pos, s); break;
                case PixelVfxPresetId.GlitterConfetti: EmitGlitterConfetti(pos, 1.4f * s); break;
                case PixelVfxPresetId.HolyPillar: EmitHolyPillar(pos, 1.8f * s); break;
                case PixelVfxPresetId.NukeMushroom: EmitNukeMushroom(pos, 2.0f * s); break;
                case PixelVfxPresetId.CursePulse: EmitCursePulse(pos, 1.4f * s); break;
                case PixelVfxPresetId.SawbladeOrbit: EmitSawbladeOrbit(pos, 1.1f * s, Time.time * 8f); break;
                default:
                    int surface = (int)preset - (int)PixelVfxPresetId.SurfaceFire;
                    if ((uint)surface <= (uint)PixelVfxSurfaceKind.Electric)
                        EmitSurfaceCellPulse(pos, (PixelVfxSurfaceKind)surface, s);
                    break;
            }
        }
    }
}
