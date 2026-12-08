using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    /// <summary>
    /// Keeps a herd of wild pets running ahead of the player during a run, chosen by weighted spawn chance
    /// from the zone they appear in. Event/secret pets spawn rarely with a server-style announcement.
    /// Also performs the periodic "ALL HERDS RESET!".
    /// </summary>
    public class HerdSpawner : MonoBehaviour
    {
        public static HerdSpawner I { get; private set; }

        public int herdSize = 7;   // about 2/5 of the old crowd: fewer, clearer targets
        public float aheadMin = 14f;
        public float aheadMax = 140f;
        public float behindDespawn = 25f;
        public float eventChance = 0.006f;
        public float resetInterval = 300f;

        readonly List<PetAgent> herd = new List<PetAgent>();
        readonly Dictionary<int, List<DinosaurConfigSO>> pools = new Dictionary<int, List<DinosaurConfigSO>>();
        readonly List<DinosaurConfigSO> events = new List<DinosaurConfigSO>();
        bool running;
        float resetTimer;
        /// <summary>Seconds until the next "ALL HERDS RESET!" (shown by the moon timer, like the original HUD).</summary>
        public float ResetIn => Mathf.Max(0f, resetTimer);

        // Meteor Shower (original event "METEOR STORM"): more Magma mutations while it runs. Our schedule (VERIFY):
        // every 25 minutes, lasting 3 minutes.
        public float meteorInterval = 1500f, meteorDuration = 180f;
        float meteorTimer = 1500f;
        public bool MeteorActive { get; private set; }
        public float MeteorIn => Mathf.Max(0f, meteorTimer);

        void Awake() { I = this; }

        void Start()
        {
            foreach (var d in GameManager.I.database.dinosaurs)
            {
                if (d.isEvent) { events.Add(d); continue; }
                if (!pools.TryGetValue(d.zoneIndex, out var l)) pools[d.zoneIndex] = l = new List<DinosaurConfigSO>();
                l.Add(d);
            }
            resetTimer = resetInterval;
        }

        public void BeginRun()
        {
            running = true;
            nextSprinter = 0f;
            herd.RemoveAll(a => a == null);
            var p = PlayerController.I.transform.position;
            int wild = 0; foreach (var a in herd) if (a.State == PetState.Wild) wild++;
            for (int i = wild; i < herdSize; i++) Spawn(p.z + Mathf.Lerp(8f, aheadMax, i / (float)herdSize), i == 0);
        }

        public void EndRun()
        {
            running = false;
            Clear();
            seeded = false;
        }

        void Clear()
        {
            foreach (var a in herd) if (a && a.State != PetState.Ridden) Destroy(a.gameObject);
            herd.Clear();
        }

        bool seeded;

        /// <summary>Wild pets roam the first stretch of the canyon even before you start a run (like the original).</summary>
        void SeedIdleHerd()
        {
            seeded = true;
            var map = WorldMap.I;
            if (!map) return;
            float z0 = map.trackStartZ;
            for (int i = 0; i < herdSize; i++) Spawn(z0 + Mathf.Lerp(6f, aheadMax, i / (float)herdSize), i < 2);
        }

        void Update()
        {
            if (!seeded && WorldMap.I && PlayerController.I && GameManager.I) SeedIdleHerd();
            resetTimer -= Time.deltaTime;
            meteorTimer -= Time.deltaTime;
            if (meteorTimer <= 0)
            {
                MeteorActive = !MeteorActive;
                meteorTimer = MeteorActive ? meteorDuration : meteorInterval;
                if (MeteorActive) GameUI.I?.TopNotice("<color=#FF8A3D>Meteor shower!</color> Magma monsters are more common for 3 minutes");
            }
            if (resetTimer <= 0)
            {
                resetTimer = resetInterval;
                if (running) { Clear(); var pz = PlayerController.I.transform.position.z; for (int i = 0; i < herdSize; i++) Spawn(pz + Mathf.Lerp(aheadMin, aheadMax, i / (float)herdSize), false); }
                GameUI.I?.TopNotice("<color=#6FC3FF>Herds reset!</color> Fresh monsters are on the track");
            }
            if (!running) { TickIdleHerd(); return; }
            var player = PlayerController.I.transform.position;
            herd.RemoveAll(a => a == null);
            for (int i = herd.Count - 1; i >= 0; i--)
            {
                var a = herd[i];
                // recycle the ones left behind and the ones that ran far ahead (out of sight)
                if (a.State == PetState.Wild && (a.transform.position.z < player.z - behindDespawn || a.transform.position.z > player.z + aheadMax + 40f)) { Destroy(a.gameObject); herd.RemoveAt(i); }
            }
            int wild = 0, near = 0;
            foreach (var a in herd)
            {
                if (a.State != PetState.Wild) continue;
                wild++;
                float dz = a.transform.position.z - player.z;
                if (dz > -5f && dz < 55f) near++;
            }
            TickSprinters(player);
            // there must always be monsters around you (user): keep at least 3 within ~55 m ahead
            if (near < 3 && Time.time >= nextNearSpawn) { Spawn(player.z + Random.Range(14f, 45f), false); nextNearSpawn = Time.time + 0.25f; }
            else if (wild < herdSize) Spawn(player.z + Random.Range(aheadMax * 0.4f, aheadMax), false);
        }

        float nextIdleSpawn, nextNearSpawn, nextSprinter;
        DinosaurConfigSO lastSprinter;

        /// <summary>Rarer monsters run faster (Common x1 .. +7% per rarity step).</summary>
        static float RaritySpeed(Rarity r) => 1f + 0.07f * (int)r;

        /// <summary>
        /// Every 25-45 s of a run: one or two high-rarity monsters from your zone burst in from behind and sprint past you
        /// (about twice your speed), a chance to try a daring catch.
        /// </summary>
        void TickSprinters(Vector3 player)
        {
            if (Time.time < nextSprinter) return;
            bool first = nextSprinter == 0f;
            nextSprinter = Time.time + Random.Range(25f, 45f);
            if (first) return;   // not right at the start
            var map = WorldMap.I;
            int zi = Mathf.Max(0, map.ZoneIndexAt(player.z));
            if (!pools.TryGetValue(zi, out var pool) || pool.Count == 0) return;
            var rare = new List<DinosaurConfigSO>(pool); rare.Sort((x, y) => y.rarity.CompareTo(x.rarity));
            int n = Random.value < 0.35f ? 2 : 1;
            for (int k = 0; k < n; k++)
            {
                var cfg = rare[Random.Range(0, Mathf.Min(3, rare.Count))];   // one of the zone's top 3 rarities
                lastSprinter = cfg;
                float z = player.z - Random.Range(12f, 18f) - k * 6f;
                float x = map.CenterX(z) + Random.Range(-map.HalfWidth + 3f, map.HalfWidth - 3f);
                var a = Create(cfg, SizeInfo.Roll(), VariantInfo.Roll(zi == 7 || zi == 8, GameManager.I ? GameManager.I.LuckMultiplier : 1f, MeteorActive), WorldMap.GroundAt(new Vector3(x, 10f, z)), false);
                if (!a) continue;
                float want = (RunController.I && RunController.I.Mount ? RunController.I.Mount.Speed : 20f) * 2.1f;
                a.ScaleSpeed(Mathf.Max(1.5f, want / Mathf.Max(1f, a.Speed)));
                herd.Add(a);
            }
            GameUI.I?.TopNotice($"<color=#{RarityInfo.Hex(lastSprinter.rarity)}>{("AEIOU".IndexOf(lastSprinter.rarity.ToString()[0]) >= 0 ? "An" : "A")} {lastSprinter.rarity} {lastSprinter.displayName}</color> is sprinting past!");
        }

        /// <summary>After a revive: fresh monsters right around you.</summary>
        public void SpawnAround(float z, int n = 4)
        {
            for (int i = 0; i < n; i++) Spawn(z + Mathf.Lerp(10f, 45f, i / Mathf.Max(1f, n - 1f)), false);
        }

        /// <summary>
        /// Before a run the herd keeps streaming out of the START ZONE into the canyon (like the original): pets that ran
        /// far ahead are recycled and new ones keep appearing right past the start line, so there are always monsters to see.
        /// </summary>
        void TickIdleHerd()
        {
            var map = WorldMap.I;
            if (!map || !seeded) return;
            float z0 = map.trackStartZ;
            herd.RemoveAll(a => a == null);
            for (int i = herd.Count - 1; i >= 0; i--)
            {
                var a = herd[i];
                if (a.State == PetState.Wild && a.transform.position.z > z0 + aheadMax) { Destroy(a.gameObject); herd.RemoveAt(i); }
            }
            int wild = 0;
            foreach (var a in herd) if (a.State == PetState.Wild) wild++;
            if (wild < herdSize && Time.time >= nextIdleSpawn)
            {
                Spawn(z0 + Random.Range(1f, 12f), false);
                nextIdleSpawn = Time.time + 0.5f;
            }
        }

        /// <summary>Tutorial: an easy monster right in front of you that runs slowly and is caught in about a second.</summary>
        public PetAgent SpawnTutorial(Vector3 pos)
        {
            DinosaurConfigSO cfg = null;
            if (pools.TryGetValue(0, out var pool) && pool.Count > 0) cfg = pool[0];
            if (!cfg) return null;
            var a = Create(cfg, PetSize.Normal, DinoVariant.Normal, WorldMap.GroundAt(pos + Vector3.up * 8f), false);
            if (!a) return null;
            herd.Add(a);
            a.ScaleSpeed(0.35f);
            a.CaptureTimeOverride = 1.1f;
            return a;
        }

        public PetAgent SpawnStarter(Vector3 pos, DinosaurConfigSO cfg, PetSize size, DinoVariant variant)
        {
            var a = Create(cfg, size, variant, pos, true);
            return a;
        }

        void Spawn(float z, bool easy)
        {
            var map = WorldMap.I;
            if (!map) return;
            float limit = map.ReachLimitZ;
            if (z > limit - 3f) z = Mathf.Max(PlayerController.I.transform.position.z + 6f, limit - Random.Range(5f, 25f));
            int zi = Mathf.Max(0, map.ZoneIndexAt(z));
            DinosaurConfigSO cfg;
            bool isEvent = false;
            if (events.Count > 0 && Random.value < eventChance) { cfg = events[Random.Range(0, events.Count)]; isEvent = true; }
            else
            {
                if (!pools.TryGetValue(zi, out var pool) || pool.Count == 0) return;
                cfg = easy ? pool[0] : Weighted.Pick(pool, d => d.spawnWeight);
            }
            var size = easy ? PetSize.Normal : SizeInfo.Roll();
            bool magmaBiome = zi == 7 || zi == 8;   // Volcano, Extinction
            var variant = easy ? DinoVariant.Normal : VariantInfo.Roll(magmaBiome, GameManager.I ? GameManager.I.LuckMultiplier : 1f, MeteorActive);
            float x = map.CenterX(z) + Random.Range(-map.HalfWidth + 2f, map.HalfWidth - 2f);
            var a = Create(cfg, size, variant, WorldMap.GroundAt(new Vector3(x, 10f, z)), false);
            if (!a) return;
            // monsters get faster with every zone you've ridden through (from your start zone)
            int passed = Mathf.Max(0, zi - (GameManager.I ? GameManager.I.StartZoneIndex : 0));
            a.ScaleSpeed((1f + 0.12f * passed) * RaritySpeed(cfg.rarity));
            herd.Add(a);
            if (isEvent || cfg.rarity >= Rarity.Eternal)
            {
                string zoneName = map.zones[zi].config.displayName;
                GameUI.I?.TopNotice($"<color=#{RarityInfo.Hex(cfg.rarity)}>{cfg.rarity} {SizeInfo.Label(size)}{cfg.displayName}</color> spawned in {zoneName}!");
                AudioManager.I?.Play(SfxId.SecretAlert);
                Analytics.Log("secret_spawned", ("dinosaur_id", cfg.dinosaurId));
            }
        }

        PetAgent Create(DinosaurConfigSO cfg, PetSize size, DinoVariant variant, Vector3 pos, bool starter)
        {
            if (!cfg || !cfg.prefab) return null;
            var root = new GameObject((starter ? "Mount_" : "Wild_") + cfg.displayName);
            root.layer = Layers.IgnoreRaycast;
            root.transform.SetParent(transform, false);
            root.transform.position = pos;
            var model = DinoFactory.CreateModel(cfg, variant, root.transform, SizeInfo.Scale(size));
            var a = root.AddComponent<PetAgent>();
            a.Init(cfg, size, variant, starter, model, WorldMap.I ? WorldMap.I.HalfWidth : 18f);
            return a;
        }

        public void RefreshLabels() { foreach (var a in herd) if (a) a.RefreshLabel(); }
    }
}
