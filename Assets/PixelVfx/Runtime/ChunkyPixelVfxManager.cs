using UnityEngine;
using UnityEngine.Rendering;

namespace PortalAngler.PixelVfx
{
    [DisallowMultipleComponent]
    public sealed class ChunkyPixelVfxManager : MonoBehaviour
    {
        public const int AtlasRows = (int)PixelVfxLayer.PolyFish + 1;
        public const int LayerCount = (int)PixelVfxLayer.Mist + 1;
        public PixelVfxBudgetProfile budget = new PixelVfxBudgetProfile();

        private static ChunkyPixelVfxManager instance;
        private static ParticleSystem.EmitParams particle;
        private static readonly int BandId = Shader.PropertyToID("_PixelBand");

        private struct Bank
        {
            public ParticleSystem system;
            public int frame, available, free, capacity;
            public float nextBatch, fraction;
        }

        private struct Region
        {
            public int frame, fields, trails;
        }

        private readonly Region[] regions = new Region[128];

        // Limit secondary detail locally. A crowded impact never suppresses a whole
        // cell or the identifying core of a projectile in another part of the arena.
        internal bool TakeDetail(Vector3 position, bool trail)
        {
            if (!(budget.particleMultiplier > 0f)) return false;
            int x = Mathf.FloorToInt(position.x * .25f), z = Mathf.FloorToInt(position.z * .25f);
            int hash = unchecked(x * 73856093 ^ z * 83492791);
            ref Region region = ref regions[hash & (regions.Length - 1)];
            int frame = Time.frameCount;
            if (region.frame != frame) region = new Region { frame = frame };
            if (trail) return region.trails++ < 10;
            return region.fields++ < 6;
        }

        private struct DelayedSpray
        {
            public PixelVfxLayer Layer;
            public Vector3 Position;
            public Color Tint;
            public int Count;
            public float Due, Size, Footprint, Lateral, Lift, Life, Tumble;
        }
        private readonly DelayedSpray[] delayed = new DelayedSpray[128];
        private int delayedCount;
        private readonly Bank[] banks = new Bank[LayerCount];
        private GameObject bankRoot;
        private ParticleSystem biteRipple;
        private PixelVfxMaterials materials;
        internal ChunkyPixelBeamPool Beams { get; private set; }
        internal Material WaterGlobMaterial => materials.WaterGlob;
        internal Material BeamMaterial => materials.Beam;
        private uint seed = 0xb518a1efu;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance() => instance = null;

        public static ChunkyPixelVfxManager GetOrCreate()
        {
            if (instance) return instance;
            instance = FindAnyObjectByType<ChunkyPixelVfxManager>();
            if (!instance) return new GameObject("Chunky Pixel VFX").AddComponent<ChunkyPixelVfxManager>();
            instance.enabled = true;
            instance.Initialize();
            return instance;
        }

        private void Initialize()
        {
            if (materials != null) return;
            if (budget == null) budget = new PixelVfxBudgetProfile();
            materials = new PixelVfxMaterials();
            bankRoot = new GameObject("Particle banks");
            bankRoot.transform.SetParent(transform, false);
            PixelVfxMeshes.Warm();
            var band = new MaterialPropertyBlock();
            var frames = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, .999f));
            var white = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) };
            var opacity = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.96f, .66f),
                new GradientAlphaKey(.72f, .86f), new GradientAlphaKey(0f, 1f) };
            var fade = new Gradient();
            fade.SetKeys(white, opacity);
            var billowAlpha = new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.60f, .045f),
                new GradientAlphaKey(1f, .14f), new GradientAlphaKey(1f, .70f),
                new GradientAlphaKey(.32f, .85f), new GradientAlphaKey(0f, 1f) };
            var volumeFade = new Gradient();
            volumeFade.SetKeys(white, billowAlpha);
            var impactFade = new Gradient();
            impactFade.SetKeys(white, new[] { new GradientAlphaKey(.76f, 0f), new GradientAlphaKey(1f, .06f),
                new GradientAlphaKey(.95f, .62f), new GradientAlphaKey(.26f, .88f), new GradientAlphaKey(0f, 1f) });
            var streakFade = new Gradient();
            streakFade.SetKeys(white, new[] { new GradientAlphaKey(.76f, 0f), new GradientAlphaKey(1f, .10f),
                new GradientAlphaKey(.61f, .48f), new GradientAlphaKey(.19f, .80f), new GradientAlphaKey(0f, 1f) });
            var dropletFade = new Gradient();
            dropletFade.SetKeys(white, new[] { new GradientAlphaKey(.92f, 0f), new GradientAlphaKey(.92f, .46f),
                new GradientAlphaKey(.52f, .75f), new GradientAlphaKey(0f, 1f) });
            var flameFade = new Gradient();
            flameFade.SetKeys(new[] { new GradientColorKey(new Color(1f, 1f, .84f), 0f),
                new GradientColorKey(new Color(1f, .80f, .48f), .58f),
                new GradientColorKey(new Color(1f, .43f, .22f), 1f) }, billowAlpha);
            var settledFade = new Gradient();
            settledFade.SetKeys(white,
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.72f, .065f), new GradientAlphaKey(1f, .15f),
                    new GradientAlphaKey(1f, .78f), new GradientAlphaKey(.30f, .89f), new GradientAlphaKey(0f, 1f) });
            var impactSize = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, .60f, 0f, 17f), new Keyframe(.06f, 1.12f, 0f, -.85f),
                new Keyframe(.34f, 1f, 0f, -.32f), new Keyframe(1f, .88f, 0f, 0f)));
            var volumeSize = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, .38f, 0f, 8.8f), new Keyframe(.14f, 1f, 0f, .45f),
                new Keyframe(.70f, 1.13f, 0f, -1.6f), new Keyframe(1f, .88f, 0f, 0f)));
            var taperSize = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, .92f), new Keyframe(.12f, 1f), new Keyframe(.47f, .76f), new Keyframe(1f, .21f)));
            for (int i = 0; i < LayerCount; i++)
            {
                var layer = (PixelVfxLayer)i;
                GetStyle(layer, out var mode, out float gravity);
                bool impact = PixelVfxMaterials.QueueFor(layer) == PixelVfxMaterials.EnergyQueue || layer == PixelVfxLayer.ShockRing;
                bool volume = layer is PixelVfxLayer.Smoke or PixelVfxLayer.Flame or PixelVfxLayer.ToxicBubble or PixelVfxLayer.WaterSplash
                    or PixelVfxLayer.VortexRing or PixelVfxLayer.HealCross or PixelVfxLayer.PolyFish or PixelVfxLayer.MushroomCap or PixelVfxLayer.Mist;
                bool fine = PixelVfxMaterials.IsFine(layer);
                var child = new GameObject(layer.ToString());
                child.transform.SetParent(bankRoot.transform, false);
                var ps = child.AddComponent<ParticleSystem>();
                ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.loop = true;
                main.playOnAwake = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Shape;
                main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                main.startSpeed = 0f;
                main.gravityModifier = gravity;
                main.startRotation3D = layer == PixelVfxLayer.Ripple;
                main.startSize3D = layer == PixelVfxLayer.Ripple;
                int capacity = budget.Capacity(i);
                main.maxParticles = Mathf.Max(1, capacity);
                var damping = ps.limitVelocityOverLifetime;
                damping.enabled = mode != ParticleSystemRenderMode.HorizontalBillboard && layer != PixelVfxLayer.Ripple;
                damping.limit = 1000f;
                damping.drag = layer is PixelVfxLayer.Smoke or PixelVfxLayer.Mist ? .76f : layer == PixelVfxLayer.Fleck ? .34f : .12f;
                damping.multiplyDragByParticleSize = false;
                damping.multiplyDragByParticleVelocity = false;
                if (impact || volume || fine)
                {
                    var growth = ps.sizeOverLifetime;
                    growth.enabled = true;
                    growth.size = volume ? volumeSize : fine ? taperSize : impactSize;
                }
                if (layer is PixelVfxLayer.Smoke or PixelVfxLayer.Flame or PixelVfxLayer.Mist)
                {
                    var noise = ps.noise;
                    noise.enabled = true;
                    noise.separateAxes = true;
                    noise.strengthX = .20f; noise.strengthY = .045f; noise.strengthZ = .17f;
                    noise.frequency = .67f; noise.scrollSpeed = .52f;
                    noise.quality = ParticleSystemNoiseQuality.Low;
                    var spin = ps.rotationOverLifetime;
                    spin.enabled = layer is PixelVfxLayer.Smoke or PixelVfxLayer.Mist;
                    spin.z = new ParticleSystem.MinMaxCurve(-.43f, .43f);
                }
                if (layer == PixelVfxLayer.VortexRing)
                {
                    var spin = ps.rotationOverLifetime;
                    spin.enabled = true;
                    spin.z = 2.8f;
                }
                var emission = ps.emission;
                emission.enabled = false;
                var shape = ps.shape;
                shape.enabled = false;
                var color = ps.colorOverLifetime;
                color.enabled = true;
                color.color = layer switch
                {
                    PixelVfxLayer.Ripple => settledFade,
                    PixelVfxLayer.Flame => flameFade,
                    PixelVfxLayer.Spark or PixelVfxLayer.Fleck => streakFade,
                    PixelVfxLayer.Droplet or PixelVfxLayer.BloodDrop => dropletFade,
                    _ => volume ? volumeFade : impact ? impactFade : fade
                };
                var sheet = ps.textureSheetAnimation;
                sheet.enabled = !fine;
                sheet.mode = ParticleSystemAnimationMode.Grid;
                sheet.timeMode = ParticleSystemAnimationTimeMode.Lifetime;
                sheet.numTilesX = 4;
                sheet.numTilesY = 1;
                sheet.animation = ParticleSystemAnimationType.WholeSheet;
                sheet.startFrame = 0f;
                sheet.frameOverTime = frames;
                sheet.cycleCount = 1;
                sheet.uvChannelMask = UVChannelFlags.UV0;

                var renderer = ps.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = mode;
                renderer.alignment = layer == PixelVfxLayer.Ripple ? ParticleSystemRenderSpace.World : ParticleSystemRenderSpace.View;
                if (layer == PixelVfxLayer.Ripple)
                {
                    renderer.SetMeshes(new[] { PixelVfxMeshes.RippleParticle, PixelVfxMeshes.OilParticle,
                        PixelVfxMeshes.CrystalCluster, PixelVfxMeshes.BasaltCluster });
                    renderer.enableGPUInstancing = false;
                }
                renderer.sortMode = ParticleSystemSortMode.Distance;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                bool small = fine && layer is not (PixelVfxLayer.Mist or PixelVfxLayer.Flash);
                renderer.minParticleSize = small ? .00065f : .0019f;
                renderer.maxParticleSize = layer == PixelVfxLayer.MushroomCap ? .94f :
                    mode == ParticleSystemRenderMode.HorizontalBillboard ? .84f : small ? .11f : .52f;
                renderer.lengthScale = layer is PixelVfxLayer.RainStreak or PixelVfxLayer.Droplet ? 1.30f : 1f;
                renderer.velocityScale = layer switch
                {
                    PixelVfxLayer.Spark => .032f,
                    PixelVfxLayer.Droplet or PixelVfxLayer.BloodDrop => .019f,
                    PixelVfxLayer.Fleck => .026f,
                    PixelVfxLayer.RainStreak => .024f,
                    _ => 0f
                };
                renderer.sharedMaterial = materials.ForLayer(layer);
                renderer.sortingFudge = layer switch
                {
                    PixelVfxLayer.Flame or PixelVfxLayer.IceShard or PixelVfxLayer.ShieldHex => -.35f,
                    PixelVfxLayer.ToxicBubble => .45f,
                    PixelVfxLayer.Smoke or PixelVfxLayer.Mist => .25f,
                    _ => 0f
                };
                var row = layer switch
                {
                    PixelVfxLayer.Flash => PixelVfxLayer.MagicStar,
                    _ => layer
                };
                // Ground meshes carry the atlas row in UV0 and share this one world-aligned bank.
                band.SetVector(BandId, fine ? new Vector4(0f, 1f, 0f, 0f) :
                    layer == PixelVfxLayer.Ripple ? new Vector4(0f, 1f, 1f, 0f) :
                    new Vector4(AtlasRows - 1 - (int)row, 1f / AtlasRows, layer == row ? 0f : 1f, layer == PixelVfxLayer.Smoke ? 1f : 0f));
                renderer.SetPropertyBlock(band);
                banks[i] = new Bank { system = ps, frame = -1, capacity = capacity };
                ps.Play(false);
            }
            // A bite expands from a single center. Other foam and settled surface meshes keep their authored size.
            biteRipple = Instantiate(banks[(int)PixelVfxLayer.Ripple].system, bankRoot.transform);
            biteRipple.name = "Bite ripple";
            biteRipple.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var rippleMain = biteRipple.main;
            rippleMain.maxParticles = 4;
            var biteColor = biteRipple.colorOverLifetime;
            biteColor.color = fade;
            var rippleGrowth = biteRipple.sizeOverLifetime;
            rippleGrowth.enabled = true;
            rippleGrowth.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, .55f, 1f, 1f));
            banks[(int)PixelVfxLayer.Ripple].system.GetComponent<ParticleSystemRenderer>().GetPropertyBlock(band);
            band.SetVector("_HollowFoam", Vector4.one);
            biteRipple.GetComponent<ParticleSystemRenderer>().SetPropertyBlock(band);
            biteRipple.Play(false);
            Beams = new ChunkyPixelBeamPool(bankRoot.transform, materials.Beam);
        }

        private void OnEnable()
        {
            if (instance && instance != this) { enabled = false; return; }
            instance = this;
            Initialize();
            if (!bankRoot || bankRoot.activeSelf) return;
            bankRoot.SetActive(true);
            for (int i = 0; i < banks.Length; i++) banks[i].system.Play(false);
            biteRipple.Play(false);
        }

        private void OnDisable()
        {
            if (instance == this) instance = null;
            delayedCount = 0;
            Beams?.Clear();
            if (bankRoot) bankRoot.SetActive(false);
        }

        private static void GetStyle(PixelVfxLayer layer, out ParticleSystemRenderMode mode, out float gravity)
        {
            mode = layer switch
            {
                PixelVfxLayer.Spark or PixelVfxLayer.RainStreak or PixelVfxLayer.Droplet or PixelVfxLayer.Fleck
                    or PixelVfxLayer.BloodDrop => ParticleSystemRenderMode.Stretch,
                PixelVfxLayer.Ripple => ParticleSystemRenderMode.Mesh,
                PixelVfxLayer.ShockRing or PixelVfxLayer.VortexRing => ParticleSystemRenderMode.HorizontalBillboard,
                _ => ParticleSystemRenderMode.Billboard
            };
            gravity = layer switch
            {
                PixelVfxLayer.RockChunk => .85f,
                PixelVfxLayer.LavaGlob => 1.16f,
                PixelVfxLayer.BloodDrop or PixelVfxLayer.Droplet => .88f,
                PixelVfxLayer.WaterSplash or PixelVfxLayer.IceShard => .86f,
                PixelVfxLayer.Spark => .22f,
                PixelVfxLayer.Flame or PixelVfxLayer.Smoke or PixelVfxLayer.ToxicBubble or PixelVfxLayer.Mist => -.08f,
                _ => 0f
            };
        }

        // Accept an entire simulation frame as one batch. Concurrent shots in the same frame
        // share its remaining capacity; fractional density carries forward for sparse emitters.
        internal int Reserve(PixelVfxLayer layer, int count, bool single = false, bool field = false, int maxBurst = int.MaxValue)
        {
            if (count <= 0 || !(budget.particleMultiplier > 0f)) return 0;
            int i = (int)layer;
            ref Bank bank = ref banks[i];
            int frame = Time.frameCount;
            if (frame != bank.frame)
            {
                bank.frame = frame;
                int limit = budget.Capacity(i);
                if (bank.capacity != limit)
                {
                    var main = bank.system.main;
                    main.maxParticles = Mathf.Max(1, limit);
                    bank.capacity = limit;
                }
                float now = Time.time;
                bank.free = Mathf.Max(0, limit - bank.system.particleCount);
                bank.available = now >= bank.nextBatch ? Mathf.Min(bank.free, Mathf.Max(48, limit / 3)) : 0;
                if (bank.available > 0) bank.nextBatch = now + Mathf.Max(0f, budget.minimumEmissionInterval);
            }
            int available = field ? Mathf.Min(bank.available, bank.free - bank.capacity / 10) : bank.available;
            if (available <= 0) return 0;
            // Reduce optional grains before an ambient layer fills. Otherwise early cells
            // in a circuit can consume every slot and leave the same later cells dark.
            if (field && bank.free < bank.capacity / 2)
            {
                int perCell = layer == PixelVfxLayer.Flame || bank.free >= bank.capacity / 3 ? 2 : 1;
                count = Mathf.Min(count, perCell);
            }
            float scaled = Mathf.Min(count, 8192) * Mathf.Min(budget.particleMultiplier, 4f) + bank.fraction;
            int whole = Mathf.FloorToInt(scaled);
            bank.fraction = scaled - whole;
            int granted = Mathf.Min(available, Mathf.Min(whole, single ? 1 : maxBurst));
            bank.available -= granted;
            bank.free -= granted;
            return granted;
        }

        public void EmitBiteRipple(Vector3 surface)
        {
            if (!(budget.particleMultiplier > 0f) || budget.Capacity((int)PixelVfxLayer.Ripple) <= 0) return;
            var ring = new ParticleSystem.EmitParams {
                position = surface + Vector3.up * .095f, velocity = Vector3.zero, startColor = Color.white,
                startSize3D = Vector3.one * 3.8f, startLifetime = .68f, rotation3D = Vector3.zero,
                meshIndex = (int)GroundParticleMesh.Ripple
            };
            biteRipple.Emit(ring, 1);
        }

        public ParticleSystem CreateViewBank(PixelVfxLayer layer, Transform nozzle, int capacity)
        {
            var template = banks[(int)layer].system;
            var spray = Instantiate(template, nozzle, false);
            spray.name = layer.ToString();
            spray.gameObject.layer = nozzle.gameObject.layer;
            spray.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = spray.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = capacity;
            var band = new MaterialPropertyBlock();
            template.GetComponent<ParticleSystemRenderer>().GetPropertyBlock(band);
            band.SetFloat("_SoftDepthFade", -1f);
            spray.GetComponent<ParticleSystemRenderer>().SetPropertyBlock(band);
            return spray;
        }

        internal float Unit()
        {
            seed ^= seed << 13;
            seed ^= seed >> 17;
            seed ^= seed << 5;
            return (seed >> 8) * (1f / 16777216f);
        }

        internal Vector3 Radial()
        {
            float a = Unit() * (2f * Mathf.PI);
            return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
        }

        internal void Emit(PixelVfxLayer layer, Vector3 pos, Vector3 velocity, Color tint, float size, float life, float angle,
            GroundParticleMesh mesh = GroundParticleMesh.Ripple, ParticleSystem destination = null)
        {
            particle.position = pos;
            particle.velocity = velocity;
            particle.startColor = tint;
            if (layer == PixelVfxLayer.Ripple)
            {
                float height = mesh is GroundParticleMesh.Crystals or GroundParticleMesh.Basalt ? .58f * size : size;
                particle.startSize3D = new Vector3(size, height, size);
            }
            else particle.startSize = size * (PixelVfxMaterials.IsFine(layer) ? 1f : 1.12f);
            particle.startLifetime = life;
            particle.meshIndex = (int)mesh;
            particle.rotation3D = layer == PixelVfxLayer.Ripple ? new Vector3(0f, angle, 0f) : new Vector3(0f, 0f, angle);
            particle.randomSeed = seed | 1u;
            (destination ? destination : banks[(int)layer].system).Emit(particle, 1);
        }

        internal void DelaySpray(float delay, PixelVfxLayer layer, Vector3 position, Color tint, int count,
            float size, float footprint, float lateral, float lift, float life, float tumble = 0f)
        {
            if (delayedCount == delayed.Length || budget.particleMultiplier <= 0f || budget.Capacity((int)layer) == 0) return;
            delayed[delayedCount++] = new DelayedSpray
            {
                Due = Time.time + delay,
                Layer = layer,
                Position = position,
                Tint = tint,
                Count = count,
                Size = size,
                Footprint = footprint,
                Lateral = lateral,
                Lift = lift,
                Life = life,
                Tumble = tumble
            };
        }

        private void Update()
        {
            float now = Time.time;
            Beams?.Tick(now);
            for (int i = delayedCount - 1; i >= 0; i--)
            {
                var job = delayed[i];
                if (job.Due > now) continue;
                delayed[i] = delayed[--delayedCount];
                PixelVfxLibrary.Spray(job.Layer, job.Position, job.Tint, job.Count, job.Size, job.Footprint,
                    job.Lateral, job.Lift, job.Life, job.Tumble);
            }
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            if (bankRoot) Destroy(bankRoot);
            materials?.Dispose();
        }
    }
}
