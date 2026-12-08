using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    /// <summary>
    /// Props on the catching track (rocks, crystals, cacti, bones, coral, bushes) that shatter or vanish when you ride
    /// or land into them. A handful are kept ahead of the player during a run, picked to fit each zone's biome.
    /// </summary>
    public class BreakableSpawner : MonoBehaviour
    {
        public GameObject[] templates;    // inactive, named by kind (built by GameSceneBuilder)
        public AudioClip breakClip;
        public int alive = 8;
        public float aheadMin = 55f, aheadMax = 160f;

        class Live { public Transform t; public float radius; public bool shatter; public Color color; }
        readonly List<Live> live = new List<Live>();
        readonly Dictionary<string, GameObject> byKind = new Dictionary<string, GameObject>();
        float nextSpawn;

        // biome kinds per zone (Plains, Forest, Desert, Jungle, Snow, Giant Forest, Abyss Ocean, Volcano, Extinction, Cosmic)
        static readonly string[][] ZoneKinds =
        {
            new[] { "rock", "bush" }, new[] { "bush", "rock" }, new[] { "cactus", "bone", "dryplant" }, new[] { "bush", "rock" },
            new[] { "crystal", "rock" }, new[] { "bush", "rock" }, new[] { "coral", "crystal" }, new[] { "rock" },
            new[] { "bone", "dryplant", "rock" }, new[] { "crystal", "rock" },
        };
        static readonly Dictionary<string, Color> KindColor = new Dictionary<string, Color>
        {
            {"rock", new Color(0.55f, 0.53f, 0.52f)}, {"crystal", new Color(0.55f, 0.85f, 1f)}, {"cactus", new Color(0.3f, 0.65f, 0.3f)},
            {"bone", new Color(0.93f, 0.9f, 0.82f)}, {"coral", new Color(1f, 0.5f, 0.55f)}, {"bush", new Color(0.35f, 0.75f, 0.25f)},
            {"dryplant", new Color(0.75f, 0.62f, 0.38f)},
        };

        void Awake()
        {
            if (templates != null) foreach (var t in templates) if (t) byKind[t.name] = t;
        }

        void Update()
        {
            var rc = RunController.I; var map = WorldMap.I; var p = PlayerController.I;
            if (!rc || !map || !p) return;
            if (!rc.IsBusy) { if (live.Count > 0) Clear(); return; }
            Vector3 pp = p.transform.position;

            for (int i = live.Count - 1; i >= 0; i--)
                if (!live[i].t || live[i].t.position.z < pp.z - 20f) { if (live[i].t) Destroy(live[i].t.gameObject); live.RemoveAt(i); }
            if (live.Count < alive && Time.time >= nextSpawn) { nextSpawn = Time.time + 0.25f; Spawn(pp.z + Random.Range(aheadMin, aheadMax)); }

            // what can hit them: your mount's body while riding, or you (rolling / running / landing)
            Vector3 hp; float hr;
            if (rc.Mount && rc.State == RunState.Riding) { hp = rc.Mount.transform.position; hr = Mathf.Max(1.5f, rc.Mount.Length * 0.4f); }
            else { hp = pp; hr = 1.0f; }
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var b = live[i];
                var d = b.t.position - hp; float dy = d.y; d.y = 0;
                if (d.magnitude < hr + b.radius && dy < 2.5f && dy > -4f)
                {
                    Break(b);
                    live.RemoveAt(i);
                }
            }
        }

        void Spawn(float z)
        {
            var map = WorldMap.I;
            if (z > map.ReachLimitZ - 6f) return;
            int zi = Mathf.Clamp(map.ZoneIndexAt(z), 0, ZoneKinds.Length - 1);
            var kinds = ZoneKinds[zi];
            string kind = kinds[Random.Range(0, kinds.Length)];
            if (!byKind.TryGetValue(kind, out var tpl) && !byKind.TryGetValue("rock", out tpl)) return;
            float x = map.CenterX(z) + Random.Range(-map.HalfWidth + 2.5f, map.HalfWidth - 2.5f);
            var pos = WorldMap.GroundAt(new Vector3(x, 10f, z), 12f);
            var go = Instantiate(tpl, pos, Quaternion.Euler(0, Random.Range(0f, 360f), 0), transform);
            go.transform.localScale = tpl.transform.localScale * Random.Range(0.85f, 1.2f);
            go.SetActive(true);
            var r = go.GetComponent<Renderer>();
            float radius = r ? Mathf.Max(0.5f, Mathf.Max(r.bounds.extents.x, r.bounds.extents.z) * 0.8f) : 0.8f;
            live.Add(new Live { t = go.transform, radius = radius, shatter = kind != "bush" && kind != "dryplant", color = KindColor.TryGetValue(kind, out var c) ? c : Color.gray });
        }

        void Break(Live b)
        {
            var r = b.t.GetComponent<Renderer>();
            Vector3 centre = r ? r.bounds.center : b.t.position + Vector3.up;
            float size = r ? r.bounds.size.y : 1.5f;
            FxFactory.Poof(centre, b.color, b.shatter ? 18 : 24);
            if (breakClip) AudioManager.I?.PlayClip(breakClip, 0.8f, Random.Range(0.9f, 1.1f));
            CameraRig.I?.Shake(0.12f);
            if (b.shatter) StartCoroutine(Shatter(centre, size, b.color));
            Destroy(b.t.gameObject);   // bushes and dry plants just vanish in a puff
        }

        static Material chunkMat;
        /// <summary>Chunks fly out and tumble, then shrink away (no physics needed).</summary>
        IEnumerator Shatter(Vector3 centre, float size, Color color)
        {
            if (!chunkMat) chunkMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var block = new MaterialPropertyBlock(); block.SetColor("_BaseColor", color);
            int n = 9;
            var parts = new Transform[n]; var vel = new Vector3[n]; var spin = new Vector3[n]; var baseScale = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(c.GetComponent<Collider>());
                c.transform.SetParent(transform, false);
                c.transform.position = centre + Random.insideUnitSphere * size * 0.25f;
                float s = size * Random.Range(0.14f, 0.28f);
                c.transform.localScale = baseScale[i] = Vector3.one * s;
                var mr = c.GetComponent<MeshRenderer>(); mr.sharedMaterial = chunkMat; mr.SetPropertyBlock(block);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                parts[i] = c.transform;
                var dir = Random.onUnitSphere; dir.y = Mathf.Abs(dir.y) + 0.4f;
                vel[i] = dir.normalized * Random.Range(5f, 10f);
                spin[i] = Random.insideUnitSphere * 720f;
            }
            const float T = 1.1f;
            for (float t = 0; t < T; t += Time.deltaTime)
            {
                float k = t / T;
                for (int i = 0; i < n; i++)
                {
                    if (!parts[i]) continue;
                    vel[i].y -= 22f * Time.deltaTime;
                    var p = parts[i].position + vel[i] * Time.deltaTime;
                    float g = WorldMap.GroundAt(p, 3f).y + baseScale[i].y * 0.5f;
                    if (p.y < g) { p.y = g; vel[i] *= 0.45f; vel[i].y = Mathf.Abs(vel[i].y) * 0.3f; }
                    parts[i].position = p;
                    parts[i].Rotate(spin[i] * Time.deltaTime, Space.World);
                    parts[i].localScale = baseScale[i] * (k < 0.6f ? 1f : Mathf.Lerp(1f, 0f, (k - 0.6f) / 0.4f));
                }
                yield return null;
            }
            foreach (var p in parts) if (p) Destroy(p.gameObject);
        }

        void Clear()
        {
            foreach (var b in live) if (b.t) Destroy(b.t.gameObject);
            live.Clear();
        }
    }
}
