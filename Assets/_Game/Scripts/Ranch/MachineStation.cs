using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    /// <summary>
    /// Dino Machine: a dino on a spring standing in a house's pen. Each house has its own.
    /// The player's machine has tiers (Dodo → Triceratops → Ankylosaurus → T-Rex): the first tier is bought
    /// here, later tiers at the Machine board; the rocking pet shows the best tier owned.
    /// Sit on it and it rocks back and forth, training ⚡ Stamina every second.
    /// NPC houses' machines are only used by their NPC owner.
    /// </summary>
    public class MachineStation : Interactable
    {
        public static MachineStation PlayerMachine { get; private set; }

        public DinoMachineConfigSO[] tiers;
        public Transform[] tierPets;      // one rocking pet per tier (children of the rocker)
        public bool npcOwned;
        public int npcTier;
        public string ownerName;
        public Transform standPoint;      // seat on the rocking dino's back
        public Transform rocker;          // the part that rocks (dino + spring top)
        float tick;
        float accum;
        bool training;
        int shownTier = -1;
        readonly float[] seatHeights = new float[8];

        public bool Training => training;
        public bool NpcRiding { get; set; }
        public override bool Available => !npcOwned;

        /// <summary>Highest tier the player owns (or the NPC's fixed tier); -1 if none.</summary>
        public int OwnedTier
        {
            get
            {
                if (npcOwned) return Mathf.Clamp(npcTier, 0, tiers.Length - 1);
                var g = GameManager.I;
                if (!g || tiers == null) return -1;
                for (int i = tiers.Length - 1; i >= 0; i--) if (tiers[i] && g.HasMachine(tiers[i].machineId)) return i;
                return -1;
            }
        }

        /// <summary>Next tier the player can buy, or null when all are owned.</summary>
        public DinoMachineConfigSO NextTier
        {
            get
            {
                if (npcOwned || tiers == null) return null;
                int t = OwnedTier + 1;
                return t < tiers.Length ? tiers[t] : null;
            }
        }

        public DinoMachineConfigSO config => tiers != null && tiers.Length > 0 ? tiers[Mathf.Max(0, OwnedTier)] : null;
        bool Owned => OwnedTier >= 0;
        float Rate => config ? config.staminaPerSecond * (GameManager.I ? GameManager.I.MachineMultiplier : 1f) : 0f;

        public override string Prompt => !Owned ? $"Buy {Fmt.Cash(config.unlockCost)}" : training ? "Stop" : "Ride";

        public override string LabelText
        {
            get
            {
                if (!config) return "";
                if (npcOwned) return $"<b>{ownerName}'s Machine</b>\n<size=20>{config.displayName}</size>";
                return Owned
                    ? $"<b>{config.displayName}</b>\n<color=#7CFC8A>+{Rate:0.##} ⚡/s</color>"
                    : $"<b>{config.displayName}</b>\n<color=#FFD54A>{Fmt.Cash(config.unlockCost)}</color>  <size=20>+{Rate:0.##} ⚡/s</size>";
            }
        }

        protected override void Start()
        {
            if (!npcOwned) PlayerMachine = this;
            FitPets();
            ShowTier();
            base.Start();
        }

        // Ripped skinned meshes report stale bounds in edit mode, so the builder's placement can be off:
        // re-centre every tier's pet on the spring at runtime and remember its seat height.
        void FitPets()
        {
            if (tierPets != null) foreach (var tp in tierPets) if (tp) DinoFactory.ApplyMonsterLook(tp.gameObject);
            if (!rocker || tierPets == null) return;
            for (int i = 0; i < tierPets.Length; i++)
            {
                var pet = tierPets[i];
                if (!pet) continue;
                bool was = pet.gameObject.activeSelf;
                pet.gameObject.SetActive(true);
                var b = pet.gameObject.MeshBounds();
                if (b.size.sqrMagnitude > 0.001f)
                {
                    // every tier is bigger than the last (tier 1 ~3.6 m, tier 8 ~7.8 m by its largest extent)
                    float target = 4.5f * (1f + 0.35f * i);   // +35% per tier: tier 1 ~4.5 m ... tier 8 ~15.5 m
                    // size by bulk (geometric mean of the 3 extents), so long snakes / wide wings don't end up tiny
                    float bulk = Mathf.Pow(Mathf.Max(0.05f, b.size.x) * Mathf.Max(0.05f, b.size.y) * Mathf.Max(0.05f, b.size.z), 1f / 3f) * 1.35f;
                    float s = target / Mathf.Max(0.01f, bulk);
                    pet.localScale *= s;
                    b = pet.gameObject.MeshBounds();
                    Vector3 rp = rocker.position;
                    pet.position += new Vector3(rp.x - b.center.x, rp.y - b.min.y, rp.z - b.center.z);
                    seatHeights[i] = b.size.y;
                }
                pet.gameObject.SetActive(was);
            }
        }

        /// <summary>Back surface of the rocking pet: rays cast down around its body centre onto temporary mesh colliders (median hit).</summary>
        static bool SeatOnPet(Transform pet, out Vector3 seat)
        {
            seat = default;
            const int Layer = 30;
            var temp = new System.Collections.Generic.List<GameObject>();
            try
            {
                var b = pet.gameObject.MeshBounds();
                foreach (var r in pet.GetComponentsInChildren<Renderer>())
                {
                    Mesh mesh = null;
                    if (r is SkinnedMeshRenderer smr && smr.sharedMesh && smr.sharedMesh.isReadable) { mesh = new Mesh(); smr.BakeMesh(mesh, true); }
                    else if (r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh && mf.sharedMesh.isReadable) mesh = mf.sharedMesh;
                    if (!mesh) continue;
                    var go = new GameObject("_SeatProbe") { layer = Layer };
                    go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                    go.transform.localScale = r.transform.lossyScale;
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
                    temp.Add(go);
                }
                if (temp.Count == 0) return false;
                Physics.SyncTransforms();
                var centre = new Vector3(b.center.x, b.max.y + 1f, b.center.z);
                float rr = Mathf.Min(b.size.x, b.size.z) * 0.08f;
                var hits = new System.Collections.Generic.List<float>();
                foreach (var o in new[] { Vector3.zero, Vector3.right * rr, Vector3.left * rr, Vector3.forward * rr, Vector3.back * rr })
                    if (Physics.Raycast(centre + o, Vector3.down, out var hit, b.size.y + 2f, 1 << Layer, QueryTriggerInteraction.Ignore)) hits.Add(hit.point.y);
                if (hits.Count == 0) return false;
                hits.Sort();
                seat = new Vector3(b.center.x, hits[hits.Count / 2] + 0.02f, b.center.z);
                return true;
            }
            finally { foreach (var go in temp) Object.Destroy(go); }
        }

        void ShowTier()
        {
            int t = Mathf.Max(0, OwnedTier);
            if (t == shownTier || tierPets == null) return;
            shownTier = t;
            for (int i = 0; i < tierPets.Length; i++) if (tierPets[i]) tierPets[i].gameObject.SetActive(i == t);
            float h = seatHeights[Mathf.Min(t, seatHeights.Length - 1)];
            if (h <= 0) h = 2f;
            if (standPoint && rocker)
            {
                // sit right on the back of the rocking monster: probe its real surface (the machine is scaled, so work in world space)
                var pet = tierPets[Mathf.Min(t, tierPets.Length - 1)];
                if (pet && SeatOnPet(pet, out var seat)) standPoint.position = seat;
                else standPoint.position = rocker.position + Vector3.up * h * 0.6f;
            }
            labelOffset = Vector3.up * (h + 4.6f);
            if (label != null) label.offset = labelOffset;
            RefreshLabel();
        }

        public override void Interact()
        {
            if (npcOwned) return;
            if (!Owned)
            {
                GameUI.I?.Confirm($"Buy {config.displayName}?", $"Sit on it to train automatically: +{Rate:0.##} Stamina per second (x your Aura).", Fmt.Cash(config.unlockCost),
                    () => GameManager.I.BuyMachine(config));
                return;
            }
            if (training) StopTraining(); else StartTraining();
        }

        void StartTraining()
        {
            var p = PlayerController.I;
            if (!p || (RunController.I && RunController.I.IsBusy)) return;
            training = true;
            var sp = standPoint ? standPoint : transform;
            p.SetMode(PlayerMode.Training);
            // keep the player's own scale: the machine is scaled up, so parent with worldPositionStays
            p.transform.SetParent(sp, true);
            p.transform.SetPositionAndRotation(sp.position, sp.rotation);
            tick = 1f; accum = 0;
            GameUI.I?.SetTrainingStation(this);
        }

        public void StopTraining()
        {
            if (!training) return;
            training = false;
            var p = PlayerController.I;
            if (p)
            {
                p.transform.SetParent(null, true);
                p.transform.localScale = Vector3.one;   // never inherit the machine's scale (player grew after every ride)
                var off = transform.position + transform.right * 2.5f;
                p.SetMode(PlayerMode.Free);
                p.Teleport(WorldMap.GroundAt(off) + Vector3.up * 0.1f, transform.eulerAngles.y);
            }
            GameUI.I?.SetTrainingStation(null);
            RefreshLabel();
        }

        void Update()
        {
            ShowTier();
            float t = Time.time;
            if (rocker)
            {
                // idle: tiny sway; ridden: big bouncy rock like a spring rider
                bool ridden = training || NpcRiding;
                float amp = ridden ? 16f : 2.5f;
                float speed = ridden ? 7f : 1.5f;
                float phase = transform.position.x * 0.37f;
                rocker.localRotation = Quaternion.Euler(Mathf.Sin(t * speed + phase) * amp, 0, Mathf.Sin((t * speed + phase) * 0.5f) * amp * 0.25f);
                rocker.localPosition = new Vector3(0, rocker.localPosition.y, 0);
            }
            if (!training) return;
            var input = InputHub.I;
            if (input && input.Move.sqrMagnitude > 0.3f) { StopTraining(); return; }
            float dt = Time.deltaTime;
            accum += Rate * dt;
            tick -= dt;
            if (tick <= 0)
            {
                tick = 1f;
                var g = GameManager.I;
                g.AddTrainedStamina(accum);
                AudioManager.I?.Play(SfxId.Train);
                GameUI.I?.FloatStamina(PlayerController.I.transform.position + Vector3.up * 2.8f, (float)(accum * g.EquippedAura.staminaMultiplier));
                accum = 0;
            }
        }
    }
}
