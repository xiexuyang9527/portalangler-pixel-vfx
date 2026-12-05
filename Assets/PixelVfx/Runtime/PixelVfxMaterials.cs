using UnityEngine;

namespace PortalAngler.PixelVfx
{
    internal sealed class PixelVfxMaterials
    {
        internal const int GroundQueue = 3020;
        internal const int SmokeQueue = 3030;
        internal const int BodyQueue = 3040;
        internal const int EnergyQueue = 3050;
        private readonly Material ground, smoke, body, energy;
        private readonly Material[] fine = new Material[ChunkyPixelVfxManager.LayerCount];
        private readonly Texture2D[] silhouettes = new Texture2D[ChunkyPixelVfxManager.LayerCount];
        internal readonly Material Beam, WaterGlob;
        private readonly Texture2D fallbackAtlas, fallbackBeam;

        internal PixelVfxMaterials()
        {
            var atlas = Resources.Load<Texture2D>("PixelVfx/ChunkyPixelVfxAtlas");
            var beam = Resources.Load<Texture2D>("PixelVfx/ChunkyPixelBeamTex");
            if (!atlas) atlas = fallbackAtlas = MakeFallback(false);
            if (!beam) beam = fallbackBeam = MakeFallback(true);
            body = Load("ChunkyPixelAlpha", "ChunkyPixelVfxAlpha", atlas, BodyQueue);
            if (body)
            {
                WaterGlob = new Material(body) { name = "Water glob · chunky atlas", hideFlags = HideFlags.DontSave };
                WaterGlob.SetVector("_PixelBand", new Vector4(ChunkyPixelVfxManager.AtlasRows - 1 - (int)PixelVfxLayer.WaterSplash,
                    1f / ChunkyPixelVfxManager.AtlasRows, 0, 0));
                ground = new Material(body) { renderQueue = GroundQueue, hideFlags = HideFlags.DontSave };
                smoke = new Material(body) { renderQueue = SmokeQueue, hideFlags = HideFlags.DontSave };
                if (ground.HasProperty("_SoftDepthFade")) ground.SetFloat("_SoftDepthFade", 0f);
            }
            energy = Load("ChunkyPixelAdditive", "ChunkyPixelVfxAdditive", atlas, EnergyQueue);
            Beam = Load("ChunkyPixelBeam", "ChunkyPixelBeam", beam, EnergyQueue);
            for (int i = 0; i < fine.Length; i++)
            {
                var layer = (PixelVfxLayer)i;
                if (!IsFine(layer)) continue;
                var basis = layer is PixelVfxLayer.Spark or PixelVfxLayer.Flash ? energy : layer == PixelVfxLayer.Mist ? smoke : body;
                if (!basis) continue;
                var texture = silhouettes[i] = MakeSilhouette(layer);
                var material = new Material(basis) { mainTexture = texture, hideFlags = HideFlags.DontSave, name = "Fine " + layer };
                material.SetFloat("_FineParticle", 1f);
                material.SetVector("_PixelBand", new Vector4(0f, 1f, 0f, 0f));
                fine[i] = material;
            }
        }

        internal static bool IsFine(PixelVfxLayer layer) => layer is PixelVfxLayer.Spark or PixelVfxLayer.Droplet
            or PixelVfxLayer.Fleck or PixelVfxLayer.BloodDrop or PixelVfxLayer.Mist or PixelVfxLayer.Flash;

        internal static int QueueFor(PixelVfxLayer layer) => layer switch
        {
            PixelVfxLayer.Ripple or PixelVfxLayer.ShockRing or PixelVfxLayer.VortexRing => GroundQueue,
            PixelVfxLayer.Smoke or PixelVfxLayer.MushroomCap or PixelVfxLayer.Mist => SmokeQueue,
            PixelVfxLayer.ExplosionCore => BodyQueue,
            PixelVfxLayer.LightningBolt or PixelVfxLayer.Spark
                or PixelVfxLayer.SlashArc or PixelVfxLayer.MagicStar or PixelVfxLayer.Flash => EnergyQueue,
            _ => BodyQueue
        };

        internal Material ForLayer(PixelVfxLayer layer) => fine[(int)layer] ? fine[(int)layer] :
            QueueFor(layer) switch
            {
                GroundQueue => ground,
                SmokeQueue => smoke,
                EnergyQueue => energy,
                _ => body
            };

        private static Material Load(string name, string shaderName, Texture2D texture, int queue)
        {
            var saved = Resources.Load<Material>("PixelVfx/" + name);
            string qualified = "PortalAngler/" + shaderName;
            if (saved && saved.shader && saved.shader.name == qualified)
                return new Material(saved) { mainTexture = texture, renderQueue = queue, hideFlags = HideFlags.DontSave };
            var shader = Shader.Find(qualified);
            if (!shader) shader = Shader.Find("Sprites/Default");
            if (!shader) return null;
            return new Material(shader) { mainTexture = texture, renderQueue = queue, hideFlags = HideFlags.DontSave };
        }

        private static Texture2D MakeFallback(bool beam)
        {
            // An uncompressed, point-sampled four-exposure atlas also works in a texture-less copy.
            int width = beam ? 64 : 48;
            int height = beam ? 16 : ChunkyPixelVfxManager.AtlasRows * 12;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = beam ? TextureWrapMode.Repeat : TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                Color32 color = default;
                if (beam)
                {
                    int d = Mathf.Min(Mathf.Abs(y - 7), Mathf.Abs(y - 8));
                    if (d <= 1) color = Color.white;
                    else if (d <= 2 + (x / 4 % 2)) color = new Color32(132, 205, 244, 220);
                }
                else
                {
                    int frame = x / 12;
                    int d = Mathf.Abs(x % 12 - 5) + Mathf.Abs(y % 12 - 5);
                    int radius = frame == 0 ? 3 : frame == 1 ? 4 : 5;
                    if (d <= radius && (frame != 3 || ((x + y / 2) & 1) == 0))
                        color = d == radius ? new Color32(65, 60, 75, 255) :
                            d >= radius - 2 ? new Color32(182, 191, 207, 255) : (Color32)Color.white;
                }
                tex.SetPixel(x, y, color);
            }
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D MakeSilhouette(PixelVfxLayer layer)
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                name = layer + " silhouette", filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[size * size];
            for (int row = 0; row < size; row++)
            for (int column = 0; column < size; column++)
            {
                float x = 2f * (column + .5f) / size - 1f;
                float y = 2f * (row + .5f) / size - 1f;
                float a, shade;
                if (layer == PixelVfxLayer.Mist)
                {
                    float ellipse = Mathf.Sqrt(x * x * 1.22f + y * y * .98f);
                    float scallop = .85f + .23f * Mathf.PerlinNoise(x * 2.4f + 4f, y * 2.9f + 3f);
                    a = Mathf.Pow(Mathf.Max(0f, 1f - ellipse / scallop), 1.65f);
                    shade = .81f + .19f * Mathf.PerlinNoise(x * 2.2f + 1f, y * 3f + 2f);
                }
                else if (layer == PixelVfxLayer.Flash)
                {
                    float radius = Mathf.Sqrt(x * x + y * y);
                    float diagonal = Mathf.Abs(x + y) * .707f;
                    float cross = Mathf.Max(Mathf.Exp(-Mathf.Abs(x) * 21f), Mathf.Exp(-diagonal * 29f) * .58f);
                    a = Mathf.Clamp01(Mathf.Exp(-radius * radius * 39f) + cross * .65f) *
                        (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.16f, .85f, radius)));
                    shade = .72f + .28f * Mathf.Exp(-radius * radius * 11f);
                }
                else
                {
                    float v = Mathf.Clamp01((y + .92f) / 1.81f);
                    float width = layer switch
                    {
                        PixelVfxLayer.Spark => .036f + .24f * Mathf.Pow(v, .73f) * Mathf.Sqrt(1f - v),
                        PixelVfxLayer.Fleck => .41f * Mathf.Min(1f, Mathf.Min(v * 2.2f, (1f - v) * 2.8f)),
                        _ => .50f * Mathf.Pow(v, .83f) * Mathf.Sqrt(1f - v) * 2.14f
                    };
                    float center = layer == PixelVfxLayer.Fleck ? .16f * y : .047f * Mathf.Sin(y * 4f);
                    float contour = Mathf.Abs(x - center) - width;
                    a = (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.022f, .046f, contour))) *
                        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .16f, v)) *
                        (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.82f, 1f, v)));
                    float highlight = Mathf.Exp(-Mathf.Pow((x - center + .095f) * 11f, 2f)) * v;
                    shade = layer == PixelVfxLayer.Spark ? .79f + .21f * v : .53f + .39f * highlight + .08f * v;
                }
                byte value = (byte)Mathf.RoundToInt(shade * 255f);
                pixels[row * size + column] = new Color32(value, value, value, (byte)Mathf.RoundToInt(a * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        internal void Dispose()
        {
            if (WaterGlob) Object.Destroy(WaterGlob);
            if (ground) Object.Destroy(ground);
            if (smoke) Object.Destroy(smoke);
            if (body) Object.Destroy(body);
            if (energy) Object.Destroy(energy);
            if (Beam) Object.Destroy(Beam);
            if (fallbackAtlas) Object.Destroy(fallbackAtlas);
            if (fallbackBeam) Object.Destroy(fallbackBeam);
            for (int i = 0; i < fine.Length; i++)
            {
                if (fine[i]) Object.Destroy(fine[i]);
                if (silhouettes[i]) Object.Destroy(silhouettes[i]);
            }
        }
    }
}
