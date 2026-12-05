using System.Collections.Generic;
using UnityEngine;

namespace PortalAngler.PixelVfx
{
    /// <summary>Unit-scale, collider-free meshes. All instances share the same uploaded vertex buffers.</summary>
    public static class PixelVfxMeshes
    {
        private static Mesh legacyPatch;
        public static Mesh SurfaceQuad => legacyPatch ? legacyPatch : (legacyPatch = CreateLegacyPatch());

        internal static Mesh RippleParticle { get; private set; }
        internal static Mesh OilParticle { get; private set; }
        public static Mesh CrystalCluster { get; private set; }
        public static Mesh BasaltCluster { get; private set; }
        public static Mesh CloudPuff { get; private set; }
        public static Mesh WaterGlob { get; private set; }
        public static Mesh WaterCrown { get; private set; }
        public static Mesh Facet { get; private set; }
        public static Mesh Crescent { get; private set; }
        public static Mesh SweptFin { get; private set; }
        public static Mesh OrbitRing { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Warm()
        {
            if (CrystalCluster) return;
            RippleParticle = BuildFoamRing();
            WaterCrown = BuildWaterCrown();
            OilParticle = HorizontalParticle("Pixel oil droplets", PixelVfxLayer.RockChunk,
                new Rect(-.62f, -.45f, .84f, .70f), new Rect(0f, -.11f, .54f, .38f), new Rect(-.20f, .16f, .34f, .30f));
            var builder = new Facets();
            Cluster(builder, false);
            CrystalCluster = builder.Finish("Split mineral crystals", true);
            Cluster(builder, true);
            BasaltCluster = builder.Finish("Fractured basalt", true);
            builder.Stone(new Vector3(0, -.50f, 0), .54f, 1f, 0f, .83f, Vector2.zero);
            Facet = builder.Finish("Faceted core");
            // Six flat shoulders and an off-center tail read as a droplet even head-on.
            for (int side = 0; side < 6; side++)
            {
                float a = side * Mathf.PI / 3f, b = (side + 1) * Mathf.PI / 3f;
                Vector3 p = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * .44f;
                Vector3 q = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0) * .44f;
                builder.Tri(Vector3.forward * .38f, p, q);
                builder.Tri(p, new Vector3(0, .13f, -.72f), q);
            }
            WaterGlob = builder.Finish("Chiselled water droplet", water: true);
            for (int latitude = 0; latitude < 6; latitude++)
                for (int side = 0; side < 12; side++)
                {
                    var a = PuffPoint(latitude, side); var b = PuffPoint(latitude, side + 1);
                    var c = PuffPoint(latitude + 1, side + 1); var d = PuffPoint(latitude + 1, side);
                    if (latitude > 0) builder.Tri(a, c, b);
                    if (latitude < 5) builder.Tri(a, d, c);
                }
            CloudPuff = builder.Finish("Cloud billow");

            for (int i = 0; i < 16; i++)
            {
                BladeSection(i / 16f, out var a, out var b, out var ridge);
                BladeSection((i + 1) / 16f, out var c, out var d, out var next);
                builder.Strip(a, c, next, ridge);
                builder.Strip(ridge, next, d, b);
                builder.Strip(b, d, c, a);
                if (i == 0) builder.Tri(a, ridge, b);
                if (i == 15) builder.Tri(c, d, next);
            }
            Crescent = builder.Finish("Swept crescent blade");
            Vector3 nose = new Vector3(0, 0, .62f), tip = new Vector3(.94f, .035f, -.41f);
            Vector3 tail = new Vector3(0, 0, -.21f), keel = new Vector3(.16f, .12f, -.06f);
            builder.Tri(nose, tip, keel); builder.Tri(tip, tail, keel);
            builder.Tri(tail, nose, keel); builder.Tri(nose, tail, tip);
            SweptFin = builder.Finish("Swept arrow fin");

            for (int i = 0; i < 32; i++)
            {
                if ((i & 7) == 7) continue;
                Vector3 a = RingDirection(i), b = RingDirection(i + 1);
                Vector3 up = Vector3.up * .015f;
                builder.Strip(a * .44f + up, b * .44f + up, b * .51f, a * .51f);
                builder.Strip(a * .51f, b * .51f, b * .44f - up, a * .44f - up);
                builder.Strip(a * .44f - up, b * .44f - up, b * .44f + up, a * .44f + up);
                if ((i & 7) == 0) builder.Tri(a * .44f + up, a * .51f, a * .44f - up);
                if ((i & 7) == 6) builder.Tri(b * .44f + up, b * .44f - up, b * .51f);
            }
            OrbitRing = builder.Finish("Segmented orbital ring");
        }

        // Only the optional legacy renderer requests this mesh. The live particle banks
        // warm their own small, world-horizontal sprites and low-relief mineral clusters.
        private static Mesh CreateLegacyPatch()
        {
            var mesh = new Mesh { name = "Ground tangent patch", hideFlags = HideFlags.DontSave };
            // Include the true ownership boundaries in the oversized patch. Neighbouring
            // patches then meet at identical projected points even at grazing camera angles.
            float halfCell = .5f / 1.38f;
            float[] axis = { -.5f, -halfCell, 0f, halfCell, .5f };
            var points = new Vector3[25];
            var uv = new Vector2[25];
            var triangles = new int[96];
            int index = 0;
            for (int z = 0; z < 5; z++)
                for (int x = 0; x < 5; x++)
                {
                    int i = z * 5 + x;
                    points[i] = new Vector3(axis[x], 0f, axis[z]);
                    uv[i] = new Vector2(axis[x] + .5f, axis[z] + .5f);
                    if (x == 4 || z == 4) continue;
                    triangles[index++] = i; triangles[index++] = i + 5; triangles[index++] = i + 6;
                    triangles[index++] = i; triangles[index++] = i + 6; triangles[index++] = i + 1;
                }
            mesh.vertices = points;
            mesh.uv = uv;
            mesh.triangles = triangles;
            // The shader expands the footprint along the tangent of an inclined plane.
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10f);
            mesh.UploadMeshData(true);

            return mesh;
        }

        private static float AtlasY(PixelVfxLayer row, float v) =>
            (ChunkyPixelVfxManager.AtlasRows - 1 - (int)row + v) / ChunkyPixelVfxManager.AtlasRows;

        // The ocean wake can span eight metres. Give its foam a real, hollow footprint
        // instead of magnifying the four-frame shock sprite's dark one-texel outline.
        private static Mesh BuildFoamRing()
        {
            const int segments = 72;
            var vertices = new Vector3[(segments + 1) * 2];
            var indices = new int[segments * 6];
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i <= segments; i++)
            {
                float a = i * (2f * Mathf.PI / segments);
                var radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float outer = .472f + .011f * Mathf.Sin(a * 5f) + .006f * Mathf.Cos(a * 11f);
                float width = .029f * Mathf.SmoothStep(.1f, 1f, .52f + .48f * Mathf.Cos(a * 6f + .33f));
                int v = i * 2;
                vertices[v] = radial * (outer - width);
                vertices[v + 1] = radial * outer;
                uv[v] = uv[v + 1] = new Vector2(.5f, -1f);
                if (i < segments)
                {
                    int t = i * 6;
                    indices[t] = v; indices[t + 1] = v + 2; indices[t + 2] = v + 1;
                    indices[t + 3] = v + 1; indices[t + 4] = v + 2; indices[t + 5] = v + 3;
                }
            }
            var mesh = new Mesh { name = "Thin hollow wake foam", hideFlags = HideFlags.DontSave };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = indices;
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Mesh BuildWaterCrown()
        {
            const int segments = 48, rows = 4;
            var vertices = new Vector3[(segments + 1) * rows];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[segments * (rows - 1) * 6];
            int triangle = 0;
            for (int i = 0; i <= segments; i++)
            {
                float u = (float)i / segments, a = u * 2f * Mathf.PI;
                var radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float tip = .55f + .39f * Mathf.Pow(.5f + .5f * Mathf.Sin(a * 9f + .7f), 1.65f) +
                    .06f * Mathf.Cos(a * 5f);
                for (int row = 0; row < rows; row++)
                {
                    float v = (float)row / (rows - 1);
                    int index = i * rows + row;
                    vertices[index] = radial * (.23f + .34f * v * v + .038f * Mathf.Sin(a * 7f) * v) + Vector3.up * (v * tip);
                    uv[index] = new Vector2(u, v);
                    if (i == segments || row == rows - 1) continue;
                    triangles[triangle++] = index; triangles[triangle++] = index + 1; triangles[triangle++] = index + rows;
                    triangles[triangle++] = index + rows; triangles[triangle++] = index + 1; triangles[triangle++] = index + rows + 1;
                }
            }
            var mesh = new Mesh { name = "Flared water crown", hideFlags = HideFlags.DontSave };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.UploadMeshData(true);
            return mesh;
        }
        private static Mesh HorizontalParticle(string name, PixelVfxLayer row, params Rect[] drops)
        {
            float bottom = AtlasY(row, .001f), top = AtlasY(row, .999f);
            // Three little ink drops travel as one particle. Even at full pool pressure
            // an oil cell keeps its low, broken footprint between the airborne beads.
            int count = drops.Length;
            var points = new Vector3[4 * count];
            var uv = new Vector2[points.Length];
            var triangles = new int[6 * count];
            for (int i = 0; i < count; i++)
            {
                var rect = drops[i];
                int v = 4 * i, t = 6 * i;
                points[v] = new Vector3(rect.xMin, 0, rect.yMin);
                points[v + 1] = new Vector3(rect.xMin, 0, rect.yMax);
                points[v + 2] = new Vector3(rect.xMax, 0, rect.yMax);
                points[v + 3] = new Vector3(rect.xMax, 0, rect.yMin);
                uv[v] = new Vector2(0, bottom); uv[v + 1] = new Vector2(0, top);
                uv[v + 2] = new Vector2(1, top); uv[v + 3] = new Vector2(1, bottom);
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.vertices = points;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Vector3 PuffPoint(int latitude, int side)
        {
            float h = Mathf.Lerp(-Mathf.PI * .5f, Mathf.PI * .5f, latitude / 6f);
            float a = (side % 12) * (Mathf.PI / 6f);
            float r = .5f * Mathf.Cos(h) * (1f + .055f * Mathf.Cos(3f * a + h));
            return new Vector3(r * Mathf.Cos(a), .48f * Mathf.Sin(h), r * Mathf.Sin(a));
        }

        private static Vector3 RingDirection(int i)
        {
            float a = i * (Mathf.PI / 16f);
            return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
        }

        private static void BladeSection(float t, out Vector3 outer, out Vector3 inner, out Vector3 ridge)
        {
            float a = Mathf.Lerp(-1.28f, 1.28f, t);
            float width = .022f + .27f * Mathf.Sin(t * Mathf.PI);
            outer = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a) - .52f);
            inner = outer - new Vector3(Mathf.Sin(a) * .25f, 0, 1) * width;
            ridge = Vector3.Lerp(outer, inner, .52f) + Vector3.up * (.008f + width * .29f);
        }

        private static void Cluster(Facets b, bool basalt)
        {
            float h = basalt ? .57f : 1f;
            float crown = basalt ? .82f : .52f;
            b.Stone(new Vector3(-.17f, -.04f, .05f), .19f, .57f * h, .3f, crown, new Vector2(-.14f, .07f));
            b.Stone(new Vector3(.15f, -.03f, -.08f), .16f, .40f * h, 1.2f, crown, new Vector2(.18f, -.10f));
            b.Stone(new Vector3(.08f, -.02f, .23f), .14f, .34f * h, 2.5f, crown, new Vector2(.06f, .11f));
            b.Stone(new Vector3(-.23f, -.02f, -.19f), .105f, .22f * h, .8f, crown, new Vector2(-.09f, -.08f));
        }

        // Vertices are split at facet boundaries so even flat-colored minerals catch the light.
        private sealed class Facets
        {
            private readonly List<Vector3> vertices = new List<Vector3>(384);
            private readonly List<int> indices = new List<int>(384);
            public void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                int first = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                indices.Add(first); indices.Add(first + 1); indices.Add(first + 2);
            }
            public void Strip(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Tri(a, b, c); Tri(a, c, d);
            }
            public void Stone(Vector3 at, float radius, float height, float turn, float crown, Vector2 lean)
            {
                Vector3 tilt = new Vector3(lean.x, 0, lean.y);
                Vector3 foot = at + Vector3.up * .025f;
                Vector3 apex = at + tilt + Vector3.up * height;
                for (int i = 0; i < 5; i++)
                {
                    int next = (i + 1) % 5;
                    Vector3 a = Shoulder(i, turn, radius), b = Shoulder(next, turn, radius);
                    Vector3 lowA = at + a * .73f, lowB = at + b * .73f;
                    Vector3 highA = at + a + tilt * .57f + Vector3.up * (height * (crown - .08f * (i % 2)));
                    Vector3 highB = at + b + tilt * .57f + Vector3.up * (height * (crown - .08f * (next % 2)));
                    Strip(lowA, highA, highB, lowB);
                    Tri(highA, apex, highB);
                    Tri(lowA, lowB, foot);
                }
            }
            private static Vector3 Shoulder(int i, float angle, float radius)
            {
                float a = angle + i * (2f * Mathf.PI / 5f);
                return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (radius * (i == 2 ? .78f : 1f));
            }
            public Mesh Finish(string name, bool mineral = false, bool water = false)
            {
                var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
                mesh.SetVertices(vertices); mesh.SetTriangles(indices, 0);
                mesh.RecalculateNormals();
                if (mineral || water)
                {
                    // Each face samples the charcoal, silver or highlight pixels of the ore cel.
                    var uv = new Vector2[vertices.Count];
                    for (int i = 0; i < uv.Length; i += 3)
                    {
                        Vector3 normal = Vector3.Cross(vertices[i + 1] - vertices[i], vertices[i + 2] - vertices[i]).normalized;
                        float light = Vector3.Dot(normal, new Vector3(-.4f, .8f, .45f));
                        // Centers of ore texels that stay opaque throughout all four 24px cels.
                        var sample = (light > .65f ? new Vector2(10.5f, 15.5f) :
                            light > .10f ? new Vector2(11.5f, 12.5f) : new Vector2(11.5f, 9.5f)) / 24f;
                        sample.y = AtlasY(PixelVfxLayer.RockChunk, sample.y);
                        if (water)
                        {
                            // Interior texel centers in frame zero of the 4 x 24-pixel surf strip.
                            var texel = light > .52f ? new Vector2(8.5f, 13.5f) :
                                light > -.12f ? new Vector2(10.5f, 11.5f) : new Vector2(12.5f, 9.5f);
                            sample = new Vector2(texel.x / 96f, texel.y / 24f);
                        }
                        uv[i] = uv[i + 1] = uv[i + 2] = sample;
                    }
                    mesh.uv = uv;
                }
                // Shuriken's CPU mesh path needs a readable copy.
                mesh.UploadMeshData(!mineral);
                vertices.Clear(); indices.Clear();
                return mesh;
            }
        }
    }
}
