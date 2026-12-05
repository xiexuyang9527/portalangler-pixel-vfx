using UnityEngine;
using UnityEngine.Rendering;

namespace PortalAngler.PixelVfx
{
    // A continuous beam follows its caster across frames. Recycling a slot invalidates old handles.
    public struct PixelBeamHandle
    {
        internal ChunkyPixelBeamPool Pool;
        internal int Slot;
        internal uint Generation;

        public void Release()
        {
            Pool?.Release(Slot, Generation);
            this = default;
        }
    }

    internal sealed class ChunkyPixelBeamPool
    {
        private const int Capacity = 384;
        private struct Stroke
        {
            public LineRenderer line;
            public Vector3 start, end;
            public Color color;
            public float born, lifetime, width;
            public int lastStep;
            public bool jagged, driven;
            public uint seed;
        }

        private readonly Stroke[] strokes = new Stroke[Capacity];
        private readonly int[] active = new int[Capacity];
        private readonly int[] free = new int[Capacity];
        private int activeCount, freeCount = Capacity, recycle;
        private int frame = -1, emittedThisFrame;
        private uint serial;

        internal ChunkyPixelBeamPool(Transform parent, Material material)
        {
            var root = new GameObject("Pixel strokes").transform;
            root.SetParent(parent, false);
            for (int i = 0; i < Capacity; i++)
            {
                var line = new GameObject("Stroke").AddComponent<LineRenderer>();
                line.transform.SetParent(root, false);
                line.enabled = false;
                line.useWorldSpace = true;
                line.alignment = LineAlignment.View;
                line.textureMode = LineTextureMode.Tile;
                line.numCornerVertices = line.numCapVertices = 0;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.sharedMaterial = material;
                strokes[i].line = line;
                free[i] = Capacity - 1 - i;
            }
        }

        internal bool Show(Vector3 start, Vector3 end, Color color, float width, float duration, bool jagged)
        {
            return Acquire(start, end, color, width, duration, jagged, false) >= 0;
        }

        internal void Drive(ref PixelBeamHandle handle, Vector3 start, Vector3 end, Color color, float width, float duration)
        {
            if (!Valid(start, end, width, duration))
            {
                handle.Release();
                return;
            }
            if (handle.Pool != this || strokes[handle.Slot].seed != handle.Generation || !strokes[handle.Slot].driven)
            {
                int slot = Acquire(start, end, color, width, duration, false, true);
                if (slot >= 0)
                    handle = new PixelBeamHandle { Pool = this, Slot = slot, Generation = strokes[slot].seed };
                return;
            }
            ref Stroke s = ref strokes[handle.Slot];
            s.born = Time.time;
            s.lifetime = duration;
            var line = s.line;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = color;
        }

        internal void Release(int slot, uint generation)
        {
            ref Stroke s = ref strokes[slot];
            if (!s.driven || s.seed != generation) return;
            s.driven = false;
            s.lifetime = 0f;
            if (s.line) s.line.enabled = false;
        }

        private static bool Valid(Vector3 start, Vector3 end, float width, float duration)
        {
            float lengthSquared = (end - start).sqrMagnitude;
            return lengthSquared >= .000001f && lengthSquared < float.PositiveInfinity &&
                width > 0f && width < float.PositiveInfinity && duration > 0f && duration < float.PositiveInfinity;
        }

        private int Acquire(Vector3 start, Vector3 end, Color color, float width, float duration, bool jagged, bool driven)
        {
            if (!Valid(start, end, width, duration)) return -1;
            if (frame != Time.frameCount)
            {
                frame = Time.frameCount;
                emittedThisFrame = 0;
            }
            if (emittedThisFrame >= Capacity) return -1;
            emittedThisFrame++;
            int id;
            if (freeCount > 0)
            {
                id = free[--freeCount];
                active[activeCount++] = id;
            }
            else
            {
                id = recycle;
                recycle = (recycle + 1) % Capacity;
            }
            ref Stroke s = ref strokes[id];
            s.start = start;
            s.end = end;
            s.color = color;
            s.born = Time.time;
            s.lifetime = duration;
            s.width = width;
            s.jagged = jagged;
            s.driven = driven;
            s.seed = ++serial;
            s.lastStep = 0;
            s.line.startColor = s.line.endColor = color;
            s.line.startWidth = s.line.endWidth = driven ? width : width * WidthAt(0f);
            Draw(ref s, 0);
            s.line.enabled = true;
            return id;
        }

        internal static float WidthAt(float phase)
        {
            if (phase < .12f)
            {
                float left = 1f - phase / .12f;
                return 1.15f - .87f * left * left;
            }
            if (phase < .32f)
            {
                float left = (.32f - phase) / .20f;
                return 1f + .15f * left * left;
            }
            float tail = Mathf.Clamp01((1f - phase) / .68f);
            return tail * tail;
        }

        private static float Noise(ref uint value)
        {
            value ^= value << 13;
            value ^= value >> 17;
            value ^= value << 5;
            return (value >> 8) * (2f / 16777216f) - 1f;
        }

        private static void Draw(ref Stroke s, int step)
        {
            Vector3 axis = s.end - s.start;
            float distance = axis.magnitude;
            int bends = s.jagged ? Mathf.Clamp(Mathf.CeilToInt(distance * 1.3f), 2, 12) : 0;
            var line = s.line;
            line.positionCount = 2 + bends * 2;
            line.SetPosition(0, s.start);
            if (bends > 0)
            {
                Vector3 dir = axis / distance;
                Vector3 side = Vector3.Cross(dir, Mathf.Abs(dir.y) < .9f ? Vector3.up : Vector3.right).normalized;
                Vector3 up = Vector3.Cross(side, dir);
                float unit = Mathf.Min(s.width * .8f, distance / (bends + 1) * .23f);
                uint noise = (s.seed * 2654435761u) ^ ((uint)step * 2246822519u);
                Vector3 previous = Vector3.zero;
                for (int i = 0; i < bends; i++)
                {
                    float t = (i + 1f) / (bends + 1f);
                    Vector3 middle = s.start + axis * t;
                    Vector3 next = unit * (side * Mathf.Round(Noise(ref noise) * 3f) + up * Mathf.Round(Noise(ref noise) * 2f));
                    line.SetPosition(2*i+1, middle + previous);
                    line.SetPosition(2*i+2, middle + axis * (.18f / (bends+1)) + next);
                    previous = next;
                }
            }
            line.SetPosition(line.positionCount - 1, s.end);
        }

        internal void Tick(float now)
        {
            for (int i = activeCount - 1; i >= 0; i--)
            {
                int id = active[i];
                ref Stroke s = ref strokes[id];
                float age = now - s.born;
                if (age >= s.lifetime)
                {
                    s.driven = false;
                    s.line.enabled = false;
                    active[i] = active[--activeCount];
                    free[freeCount++] = id;
                    continue;
                }
                if (s.driven) continue;
                int step = Mathf.FloorToInt(age * 20f);
                if (s.jagged && step != s.lastStep)
                {
                    s.lastStep = step;
                    Draw(ref s, step);
                }
                float phase = age / s.lifetime;
                float highlight = 1f - .05f * Mathf.Floor(4f * phase);
                Color tint = s.color;
                tint.a *= highlight * Mathf.Clamp01((1f - phase) / .30f);
                s.line.startColor = s.line.endColor = tint;
                s.line.startWidth = s.line.endWidth = s.width * WidthAt(phase);
            }
        }

        internal void Clear()
        {
            while (activeCount > 0)
            {
                int id = active[--activeCount];
                strokes[id].line.enabled = false;
                strokes[id].driven = false;
                free[freeCount++] = id;
            }
            frame = -1;
        }
    }
}
