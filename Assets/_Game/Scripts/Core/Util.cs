using System;
using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    public static class Fmt
    {
        static readonly string[] suffix = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx" };

        public static string Num(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "0";
            bool neg = v < 0; v = Math.Abs(v);
            int i = 0;
            while (v >= 1000 && i < suffix.Length - 1) { v /= 1000; i++; }
            string s = i == 0 ? Math.Floor(v).ToString("0") : (v >= 100 ? v.ToString("0") : v >= 10 ? v.ToString("0.#") : v.ToString("0.##"));
            return (neg ? "-" : "") + s + suffix[i];
        }

        public static string Cash(double v) => "$" + Num(v);

        public static string Time(double seconds)
        {
            var t = TimeSpan.FromSeconds(Math.Max(0, seconds));
            if (t.TotalHours >= 1) return $"{(int)t.TotalHours}h {t.Minutes}m";
            if (t.TotalMinutes >= 1) return $"{t.Minutes}m {t.Seconds}s";
            return $"{t.Seconds}s";
        }
    }

    public static class TimeUtil
    {
        public static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    public static class Analytics
    {
        public static readonly Dictionary<string, int> Counts = new Dictionary<string, int>();

        public static void Log(string evt, params (string key, object value)[] p)
        {
            Counts.TryGetValue(evt, out var c);
            Counts[evt] = c + 1;
            var s = evt;
            foreach (var kv in p) s += $" {kv.key}={kv.value}";
            Debug.Log("[Analytics] " + s);
        }
    }

    public static class Layers
    {
        public const int Default = 0;
        public const int IgnoreRaycast = 2;
        public static int GroundMask => ~((1 << IgnoreRaycast) | (1 << 5));
    }

    public static class Extensions
    {
        public static Transform FindDeep(this Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                var r = c.FindDeep(name);
                if (r) return r;
            }
            return null;
        }

        public static void SetLayerRecursive(this GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform c in go.transform) c.gameObject.SetLayerRecursive(layer);
        }

        public static Bounds RendererBounds(this GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            bool has = false;
            var b = new Bounds(go.transform.position, Vector3.one);
            foreach (var r in rs)
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (r.gameObject.name == "TargetRing" || r.gameObject.name == "Disc") continue;
                if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        /// <summary>
        /// World bounds from the actual (skinned/posed) vertices. Ripped skinned meshes carry wrong
        /// localBounds, so <see cref="RendererBounds"/> can be metres off; this bakes them instead.
        /// Falls back to renderer bounds for non-readable meshes.
        /// </summary>
        public static Bounds MeshBounds(this GameObject go)
        {
            bool has = false;
            var b = new Bounds(go.transform.position, Vector3.zero);
            var verts = new List<Vector3>();
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (r.gameObject.name == "TargetRing" || r.gameObject.name == "Disc") continue;
                verts.Clear();
                Matrix4x4 m;
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh && smr.sharedMesh.isReadable)
                {
                    var baked = new Mesh();
                    smr.BakeMesh(baked, true);
                    baked.GetVertices(verts);
                    m = smr.transform.localToWorldMatrix;   // BakeMesh(useScale) output is in the renderer's local space
                    if (Application.isPlaying) UnityEngine.Object.Destroy(baked); else UnityEngine.Object.DestroyImmediate(baked);
                }
                else if (r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh && mf.sharedMesh.isReadable)
                {
                    mf.sharedMesh.GetVertices(verts);
                    m = r.transform.localToWorldMatrix;
                }
                else
                {
                    if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
                    continue;
                }
                for (int i = 0; i < verts.Count; i++)
                {
                    var w = m.MultiplyPoint3x4(verts[i]);
                    if (!has) { b = new Bounds(w, Vector3.zero); has = true; } else b.Encapsulate(w);
                }
            }
            return has ? b : go.RendererBounds();
        }
    }

    /// <summary>Weighted random helper.</summary>
    public static class Weighted
    {
        public static T Pick<T>(IList<T> items, Func<T, float> weight)
        {
            float total = 0;
            foreach (var i in items) total += Mathf.Max(0, weight(i));
            if (total <= 0) return items.Count > 0 ? items[0] : default;
            float r = UnityEngine.Random.value * total;
            foreach (var i in items)
            {
                r -= Mathf.Max(0, weight(i));
                if (r <= 0) return i;
            }
            return items[items.Count - 1];
        }
    }
}
