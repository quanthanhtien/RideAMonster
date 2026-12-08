using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    /// <summary>
    /// Keeps a few NPC riders around the player while a run is going, so the canyon feels shared
    /// with other players. Riders are recycled when they fall far behind or run far ahead.
    /// </summary>
    public class NpcManager : MonoBehaviour
    {
        public static NpcManager I { get; private set; }

        public GameObject[] skins;            // Steal-Escape character skins
        public int ridersDuringRun = 5;
        public float behindRecycle = 45f;
        public float aheadRecycle = 140f;

        public static readonly string[] Names =
        {
            "DinoKid_21", "RexRider", "xXRaptorXx", "Bao_2012", "MinhPro99", "LilTrike", "SkyJumper", "PetHunter7",
            "NoobMaster", "Ankylo_Lan", "TuanGamer", "JurassicJen", "SpeedyDodo", "KhoaVN", "MegaStomp", "CloudHopper",
        };

        readonly List<NpcRider> riders = new List<NpcRider>();
        bool running;

        void Awake() { I = this; }

        void Start()
        {
            if (RunController.I)
            {
                RunController.I.OnRunStarted += () => running = true;
                RunController.I.OnRunEnded += _ => { running = false; Clear(); };
            }
        }

        void Clear()
        {
            foreach (var r in riders) if (r) Destroy(r.gameObject);
            riders.Clear();
        }

        void Update()
        {
            if (!running || !PlayerController.I || skins == null || skins.Length == 0) return;
            float pz = PlayerController.I.transform.position.z;
            for (int i = riders.Count - 1; i >= 0; i--)
            {
                var r = riders[i];
                if (!r) { riders.RemoveAt(i); continue; }
                float dz = r.transform.position.z - pz;
                if (dz < -behindRecycle || dz > aheadRecycle) { Destroy(r.gameObject); riders.RemoveAt(i); }
            }
            if (riders.Count < ridersDuringRun) Spawn(pz + Random.Range(-15f, 70f));
        }

        void Spawn(float z)
        {
            var map = WorldMap.I;
            if (!map) return;
            z = Mathf.Min(z, map.ReachLimitZ - 10f);
            if (z < map.trackStartZ) z = map.trackStartZ + Random.Range(5f, 40f);
            var root = new GameObject("NpcRider");
            root.layer = Layers.IgnoreRaycast;
            var rider = new GameObject("Rider").transform;
            rider.SetParent(root.transform, false);
            var model = BuildCharacter(skins[Random.Range(0, skins.Length)], rider);
            var r = root.AddComponent<NpcRider>();
            r.rider = rider;
            r.riderModel = model;
            float x = map.CenterX(z) + Random.Range(-map.HalfWidth + 4f, map.HalfWidth - 4f);
            var pp = PlayerController.I.transform.position;
            if (Mathf.Abs(z - pp.z) < 12f && Mathf.Abs(x - pp.x) < 10f) x = pp.x + (x > pp.x ? 12f : -12f);
            r.Init(Names[Random.Range(0, Names.Length)], WorldMap.GroundAt(new Vector3(x, 5f, z)));
            riders.Add(r);
        }

        /// <summary>Instantiates a character skin scaled to 1.8 m with feet at the parent's origin.</summary>
        public static Transform BuildCharacter(GameObject skin, Transform parent)
        {
            var m = Instantiate(skin, parent);
            m.name = "Model";
            foreach (var c in m.GetComponentsInChildren<Collider>(true)) Destroy(c);
            m.transform.localPosition = Vector3.zero;
            m.transform.localRotation = Quaternion.identity;
            m.transform.localScale = Vector3.one;
            var b = m.RendererBounds();
            float s = 1.8f / Mathf.Max(0.1f, b.size.y);
            m.transform.localScale = Vector3.one * s;
            b = m.RendererBounds();
            m.transform.position += new Vector3(0, parent.position.y - b.min.y, 0);
            m.SetLayerRecursive(Layers.IgnoreRaycast);
            return m.transform;
        }
    }
}
