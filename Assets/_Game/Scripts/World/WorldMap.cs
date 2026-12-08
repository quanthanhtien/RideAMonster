using System;
using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    [Serializable]
    public class ZoneArea
    {
        public ZoneConfigSO config;
        public float zMin;
        public float zMax;
        public GameObject gate;
        public List<GameObject> segments = new List<GameObject>();

        public float Length => zMax - zMin;
        public float CenterZ => (zMin + zMax) * 0.5f;
    }

    /// <summary>Layout of the (stretched) Steal-Escape track: home + start line + zone bands along +Z.</summary>
    public class WorldMap : MonoBehaviour
    {
        public static WorldMap I { get; private set; }

        public List<ZoneArea> zones = new List<ZoneArea>();
        public Transform spawnPoint;
        public Transform penCenter;
        public Vector2 penHalfSize = new Vector2(8f, 9f);
        public float startLineZ = 25.4f;
        public float halfWidth = 30f;
        [Header("Track curve")]
        public float trackStartZ = 62f;
        public float curveAmplitude = 28f;
        public float curveWavelength = 700f;
        public float segmentCullDistance = 260f;

        public float HalfWidth => halfWidth;

        /// <summary>X of the track centreline at a given Z (the canyon gently snakes left/right).</summary>
        public float CenterX(float z) => TrackCurve.CenterX(z);
        public Vector3 SpawnPoint => spawnPoint ? spawnPoint.position : new Vector3(0, 1, 15);
        public int CurrentZoneIndex { get; private set; } = -1;
        public event Action<int> OnZoneChanged;

        readonly Dictionary<GameObject, WorldLabel> gateLabels = new Dictionary<GameObject, WorldLabel>();
        readonly Dictionary<GameObject, float> segmentZ = new Dictionary<GameObject, float>();

        float SegmentZ(GameObject s)
        {
            if (segmentZ.TryGetValue(s, out var z)) return z;
            var rs = s.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) z = s.transform.position.z;
            else { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); z = b.center.z; }
            segmentZ[s] = z;
            return z;
        }
        float cullTimer;

        void Awake() { I = this; }

        void Start()
        {
            foreach (var z in zones)
                if (z.gate && WorldLabels.I) gateLabels[z.gate] = WorldLabels.I.Add(z.gate.transform, Vector3.up * 6f, "", Color.white, 90f, 30);
            if (GameManager.I) GameManager.I.OnChanged += RefreshGates;
            RefreshGates();
        }

        void OnDestroy() { if (GameManager.I) GameManager.I.OnChanged -= RefreshGates; }

        /// <summary>Furthest Z the player may reach: end of the last contiguous unlocked zone.</summary>
        /// <summary>Every zone can be ridden into (Jurassic Airlines only lets you START further along); the run stops at the end of the track.</summary>
        public float ReachLimitZ => zones.Count > 0 ? zones[zones.Count - 1].zMax : 100f;

        public void RefreshGates()
        {
            var gm = GameManager.I;
            if (!gm) return;
            foreach (var z in zones)
            {
                if (!z.gate) continue;
                bool unlocked = true;   // every zone is open to ride into (Jurassic Airlines only picks the start zone)
                if (z.gate.activeSelf == unlocked) z.gate.SetActive(!unlocked);
                if (!unlocked && gateLabels.TryGetValue(z.gate, out var lbl))
                    lbl.Text = $"<b>{z.config.displayName}</b>\nLOCKED\n<size=22>Jurassic Airlines: ⚡{Fmt.Num(z.config.minimumStamina)} + {Fmt.Cash(z.config.cashCost)}</size>";
            }
        }

        void Update()
        {
            var p = PlayerController.I;
            if (!p) return;
            float pz = p.transform.position.z;
            int idx = ZoneIndexAt(pz);
            if (idx != CurrentZoneIndex)
            {
                CurrentZoneIndex = idx;
                OnZoneChanged?.Invoke(idx);
                var lib = GameManager.I ? GameManager.I.audioLibrary : null;
                if (AudioManager.I && lib)
                    AudioManager.I.PlayMusic(idx < 0 || !zones[idx].config.music ? lib.musicRanch : zones[idx].config.music);
            }
            // distance culling of track segments (keeps draw calls low on mobile)
            cullTimer -= Time.deltaTime;
            if (cullTimer <= 0)
            {
                cullTimer = 0.25f;
                foreach (var z in zones)
                    foreach (var s in z.segments)
                    {
                        if (!s) continue;
                        float sz = SegmentZ(s);
                        bool on = sz > pz - 120f && sz < pz + segmentCullDistance;
                        if (s.activeSelf != on) s.SetActive(on);
                    }
            }
        }

        public int ZoneIndexAt(float z)
        {
            for (int i = 0; i < zones.Count; i++) if (z >= zones[i].zMin && z < zones[i].zMax) return i;
            return zones.Count > 0 && z >= zones[zones.Count - 1].zMax ? zones.Count - 1 : -1;
        }

        public ZoneArea Current => CurrentZoneIndex >= 0 ? zones[CurrentZoneIndex] : null;

        public Vector3 ZoneEntry(int index)
        {
            var z = zones[index];
            float zz = z.zMin + 4f;
            return GroundAt(new Vector3(CenterX(zz), 0, zz)) + Vector3.up * 0.2f;
        }

        public static Vector3 GroundAt(Vector3 p, float probeHeight = 60f)
        {
            var origin = new Vector3(p.x, p.y + probeHeight, p.z);
            if (Physics.Raycast(origin, Vector3.down, out var hit, probeHeight * 2f + 60f, Layers.GroundMask, QueryTriggerInteraction.Ignore))
                return hit.point;
            return p;
        }

        public void TeleportHome()
        {
            var p = PlayerController.I;
            if (!p) return;
            p.Teleport(SpawnPoint, 180f);
        }
    }
}
