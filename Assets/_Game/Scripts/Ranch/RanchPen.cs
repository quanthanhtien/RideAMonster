using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    /// <summary>Shows the active dinosaurs wandering inside the player's pen with an income tag.</summary>
    public class RanchPen : MonoBehaviour
    {
        public Vector2 halfSize = new Vector2(6f, 6f);
        public float modelScale = 1f;
        public float maxPetLength = 11f;   // keep the biggest ones inside the fence
        [Header("NPC house (showcase, not the player's pets)")]
        public bool npcPen;
        public int npcMinEra = 2, npcMaxEra = 6, npcCount = 12, npcSeed = 1;

        readonly Dictionary<string, GameObject> shown = new Dictionary<string, GameObject>();

        void Start()
        {
            if (npcPen) { BuildShowcase(); return; }
            if (GameManager.I) GameManager.I.OnCollectionChanged += Rebuild;
            Rebuild();
        }

        /// <summary>Other players' pens are full of strong pets (higher eras, big sizes, some mutations).</summary>
        void BuildShowcase()
        {
            var g = GameManager.I;
            if (!g) return;
            var pool = g.database.dinosaurs.FindAll(d => !d.isEvent && d.prefab && d.zoneIndex >= npcMinEra && d.zoneIndex <= npcMaxEra);
            if (pool.Count == 0) return;
            var rnd = new System.Random(npcSeed);
            PetSize[] sizes = { PetSize.Big, PetSize.Giant, PetSize.Giant, PetSize.Huge, PetSize.Colossal };
            DinoVariant[] vars = { DinoVariant.Normal, DinoVariant.Normal, DinoVariant.Normal, DinoVariant.Silver, DinoVariant.Golden, DinoVariant.Rainbow };
            for (int i = 0; i < npcCount; i++)
            {
                // bias towards the strongest pets of the range
                var cfg = pool[Mathf.Min(pool.Count - 1, (int)(System.Math.Sqrt(rnd.NextDouble()) * pool.Count))];
                var size = sizes[rnd.Next(sizes.Length)];
                var v = vars[rnd.Next(vars.Length)];
                var root = new GameObject("NpcPen_" + cfg.displayName);
                root.transform.SetParent(transform, false);
                Vector3 p = transform.position + new Vector3(((float)rnd.NextDouble() * 2 - 1) * halfSize.x * 0.8f, 0, ((float)rnd.NextDouble() * 2 - 1) * halfSize.y * 0.8f);
                root.transform.position = WorldMap.GroundAt(p + Vector3.up * 3);
                root.transform.rotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
                var model = DinoFactory.CreateModel(cfg, v, root.transform, Mathf.Min(modelScale * SizeInfo.Scale(size), maxPetLength / Mathf.Max(0.1f, cfg.modelLength)));
                root.AddComponent<PenWander>().Init(this, model, cfg, cfg.baseIncomePerSecond * PetValue.Multiplier(size, v));
            }
        }

        void OnDestroy() { if (GameManager.I) GameManager.I.OnCollectionChanged -= Rebuild; }

        public void Rebuild()
        {
            var g = GameManager.I;
            if (!g) return;
            var wanted = new HashSet<string>();
            foreach (var d in g.Data.dinosaurs) if (d.active) wanted.Add(d.instanceId);
            var remove = new List<string>();
            foreach (var kv in shown) if (!wanted.Contains(kv.Key)) remove.Add(kv.Key);
            foreach (var k in remove) { if (shown[k]) Destroy(shown[k]); shown.Remove(k); }

            foreach (var d in g.Data.dinosaurs)
            {
                if (!d.active || shown.ContainsKey(d.instanceId)) continue;
                var cfg = g.database.GetDino(d.dinoId);
                if (!cfg || !cfg.prefab) continue;
                var root = new GameObject("Pen_" + cfg.displayName);
                root.transform.SetParent(transform, false);
                Vector3 p = transform.position + new Vector3(Random.Range(-halfSize.x, halfSize.x) * 0.8f, 0, Random.Range(-halfSize.y, halfSize.y) * 0.8f);
                root.transform.position = WorldMap.GroundAt(p + Vector3.up * 3);
                var model = DinoFactory.CreateModel(cfg, d.variant, root.transform, Mathf.Min(modelScale * SizeInfo.Scale(d.size), maxPetLength / Mathf.Max(0.1f, cfg.modelLength)));
                var w = root.AddComponent<PenWander>();
                w.Init(this, model, cfg, g.DinoIncome(d));
                var ride = root.AddComponent<PenPetRide>();
                ride.instanceId = d.instanceId; ride.petName = cfg.displayName; ride.radius = 2.8f;
                shown[d.instanceId] = root;
            }
        }
    }

    public class PenWander : MonoBehaviour
    {
        RanchPen pen;
        Animator anim;
        Vector3 target;
        float wait;
        WorldLabel label;
        float speed = 2.2f;

        public void Init(RanchPen p, Transform model, DinosaurConfigSO cfg, double income)
        {
            pen = p;
            anim = model.GetComponentInChildren<Animator>();
            if (anim) anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var h = model.gameObject.RendererBounds().max.y - transform.position.y;
            if (WorldLabels.I) label = WorldLabels.I.Add(transform, Vector3.up * (h + 0.6f), $"<color=#{RarityInfo.Hex(cfg.rarity)}>{cfg.displayName}</color>\n<color=#7CFC8A>{Fmt.Cash(income)}/s</color>", Color.white, 28f, 20);
            PickTarget();
        }

        void OnDestroy() { if (label != null) WorldLabels.I?.Remove(label); }

        void PickTarget()
        {
            var c = pen.transform.position;
            target = c + new Vector3(Random.Range(-pen.halfSize.x, pen.halfSize.x) * 0.85f, 0, Random.Range(-pen.halfSize.y, pen.halfSize.y) * 0.85f);
            wait = Random.Range(1f, 4f);
        }

        void Play(string s)
        {
            int h = Animator.StringToHash(s);
            if (anim && anim.HasState(0, h) && !anim.GetCurrentAnimatorStateInfo(0).IsName(s)) anim.CrossFadeInFixedTime(h, 0.2f);
        }

        void Update()
        {
            var to = target - transform.position; to.y = 0;
            if (to.magnitude < 0.3f)
            {
                PetAnim.SetMoving(anim, false);
                wait -= Time.deltaTime;
                if (wait <= 0) PickTarget();
                return;
            }
            PetAnim.SetMoving(anim, true);
            if (anim) anim.speed = 0.6f;
            var step = to.normalized * speed * Time.deltaTime;
            var p = transform.position + step;
            p.y = WorldMap.GroundAt(p, 3f).y;
            transform.position = p;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to.normalized), 5f * Time.deltaTime);
        }
    }
}
