using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    public enum PetState { Wild, Ridden, Fleeing }

    /// <summary>A pet (monster) on the run track: wild herd member or the player's current mount.</summary>
    public class PetAgent : MonoBehaviour
    {
        public static readonly List<PetAgent> All = new List<PetAgent>();

        public DinosaurConfigSO Config { get; private set; }
        public PetSize Size { get; private set; }
        public DinoVariant Variant { get; private set; }
        public bool IsStarter { get; private set; }
        public bool Caught { get; set; }
        public PetState State { get; private set; }
        public Transform RidingAnchor { get; private set; }
        public float Height { get; private set; }
        public float Length { get; private set; }
        public float Speed { get; private set; }
        public int Required => Config ? Config.RequiredFor(Size) : 0;
        public float IgnoreUntil { get; set; }

        Animator animator;
        WorldLabel label;
        float laneTarget;
        float laneTimer;
        float fleeTimer;
        float hopT;
        float halfWidth = 18f;
        static readonly int RunHash = Animator.StringToHash("Run");
        /// <summary>Monsters whose body is one blob with tiny legs: ride on top of it.</summary>
        static readonly HashSet<string> RideOnTop = new HashSet<string> { "La Vacca Saturno" };

        public void Init(DinosaurConfigSO cfg, PetSize size, DinoVariant variant, bool starter, Transform model, float halfW)
        {
            Config = cfg; Size = size; Variant = variant; IsStarter = starter; halfWidth = halfW;
            animator = model.GetComponentInChildren<Animator>();
            if (animator)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                PetAnim.SetMoving(animator, true);
            }
            var b = model.gameObject.RendererBounds();
            Height = Mathf.Max(0.6f, b.max.y - transform.position.y);
            Length = Mathf.Max(b.size.x, b.size.z);
            RidingAnchor = new GameObject("RidingAnchor").transform;
            RidingAnchor.SetParent(transform, false);
            RidingAnchor.position = LiftOutOfBody(model, BackPoint(model, b));
            Speed = cfg.runSpeed * Random.Range(0.92f, 1.08f);
            laneTarget = transform.position.x - (WorldMap.I ? WorldMap.I.CenterX(transform.position.z) : 0f);
            if (!starter && WorldLabels.I) label = WorldLabels.I.Add(transform, Vector3.up * (Height + 1f), "", Color.white, 45f, 24);
            RefreshLabel();
            FxFactory.AttachDust(transform, Length, Mathf.Min(b.size.x, b.size.z));   // dust puffs while running
            All.Add(this);
        }

        /// <summary>
        /// Saddle point: the top of the torso. The torso centre is the vertex centroid (heads, necks and tails are
        /// thin, so the centroid sits on the body); the height is a high percentile of the vertices in a column
        /// there, which ignores thin spikes and fins sticking up from the back.
        /// </summary>
        Vector3 BackPoint(Transform model, Bounds b)
        {
            var all = new List<Vector3>();
            var verts = new List<Vector3>();
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                verts.Clear();
                Matrix4x4 m;
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh && smr.sharedMesh.isReadable)
                {
                    var baked = new Mesh();
                    smr.BakeMesh(baked, true);
                    baked.GetVertices(verts);
                    m = smr.transform.localToWorldMatrix;   // BakeMesh(useScale) output is in the renderer's local space
                    Destroy(baked);
                }
                else if (r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh && mf.sharedMesh.isReadable)
                {
                    mf.sharedMesh.GetVertices(verts);
                    m = r.transform.localToWorldMatrix;
                }
                else continue;
                for (int i = 0; i < verts.Count; i++) all.Add(m.MultiplyPoint3x4(verts[i]));
            }
            if (all.Count < 8) return new Vector3(b.center.x, b.min.y + Height * 0.75f, b.center.z);
            if (Config && RideOnTop.Contains(Config.displayName))
            {
                // the whole body is one blob (e.g. a planet): sit on the very top of it
                Vector3 c0 = Vector3.zero; foreach (var w in all) c0 += w; c0 /= all.Count;
                float r0 = Mathf.Max(b.size.x, b.size.z) * 0.15f, t0 = float.MinValue;
                foreach (var w in all) { float dx = w.x - c0.x, dz = w.z - c0.z; if (dx * dx + dz * dz <= r0 * r0 && w.y > t0) t0 = w.y; }
                return new Vector3(c0.x, t0 + 0.02f, c0.z);
            }
            if (BoneSeat(model, all, out var boneSeat)) return boneSeat;

            // centroid of the lower 80% (keeps tall spikes / raised heads from pulling it up or forward)
            float cutY = b.min.y + Height * 0.8f;
            Vector3 cen = Vector3.zero; int n = 0;
            foreach (var w in all) if (w.y <= cutY) { cen += w; n++; }
            cen = n > 0 ? cen / n : b.center;

            // walk down from the top of a column around the centroid: the back is the first height band that is
            // wide in BOTH horizontal directions (fins/spikes/ears are thin in at least one of them)
            float rad = Mathf.Max(0.25f, Mathf.Min(b.size.x, b.size.z) * 0.3f);
            var col = new List<Vector3>();
            foreach (var w in all)
            {
                float dx = w.x - cen.x, dz = w.z - cen.z;
                if (dx * dx + dz * dz <= rad * rad) col.Add(w);
            }
            if (col.Count < 4) return new Vector3(cen.x, b.min.y + Height * 0.75f, cen.z);
            float colTop = float.MinValue; foreach (var w in col) colTop = Mathf.Max(colTop, w.y);
            float band = Mathf.Max(0.05f, Height * 0.06f), need = rad * 0.75f;
            Vector3 rgt = transform.right, fwd = transform.forward;
            float y = colTop;
            for (float cand = colTop; cand > b.min.y + Height * 0.3f; cand -= band * 0.5f)
            {
                float minR = float.MaxValue, maxR = float.MinValue, minF = float.MaxValue, maxF = float.MinValue; int cnt = 0;
                foreach (var w in col)
                {
                    if (w.y > cand || w.y < cand - band) continue;
                    var d = w - cen;
                    float r = Vector3.Dot(d, rgt), f = Vector3.Dot(d, fwd);
                    minR = Mathf.Min(minR, r); maxR = Mathf.Max(maxR, r); minF = Mathf.Min(minF, f); maxF = Mathf.Max(maxF, f); cnt++;
                }
                if (cnt >= 3 && (maxR - minR) >= need && (maxF - minF) >= need) { y = cand; break; }
            }
            return new Vector3(cen.x, y + 0.02f, cen.z);
        }

        /// <summary>
        /// Final check against the real mesh: if the body is right above the seat (a hump, a big head, feathers),
        /// the rider would sit inside the monster, so move the seat up onto that surface. Uses temporary mesh
        /// colliders built from the posed model and a short ray straight down onto the seat.
        /// </summary>
        Vector3 LiftOutOfBody(Transform model, Vector3 seat)
        {
            const int Layer = 30;
            var temp = new List<GameObject>();
            try
            {
                foreach (var r in model.GetComponentsInChildren<Renderer>())
                {
                    Mesh mesh = null; Transform t = r.transform; bool baked = false;
                    if (r is SkinnedMeshRenderer smr && smr.sharedMesh && smr.sharedMesh.isReadable) { mesh = new Mesh(); smr.BakeMesh(mesh, true); baked = true; }
                    else if (r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh && mf.sharedMesh.isReadable) mesh = mf.sharedMesh;
                    if (!mesh) continue;
                    var go = new GameObject("_SeatProbe") { layer = Layer };
                    go.transform.SetPositionAndRotation(t.position, t.rotation);
                    go.transform.localScale = t.lossyScale;   // same space as BackPoint: baked verts are renderer-local, the transform scale still applies
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
                    temp.Add(go);
                }
                if (temp.Count == 0) return seat;
                Physics.SyncTransforms();
                // Settle the rider ON the body surface: 5 rays (centre + 4 around) cast down from above the seat and
                // reaching well below it. The median hit is the back surface: it lifts the rider out of humps/heads
                // and pulls a floating rider down onto the back, while a single spike or wing edge can't win.
                float reach = Mathf.Clamp(Height * 0.3f, 1.2f, 2.6f);   // about a rider's height above the saddle
                float rr = Mathf.Clamp(Mathf.Min(Length, Height) * 0.1f, 0.2f, 0.5f);
                var f = transform.forward; f.y = 0; f = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward;
                var rt = Vector3.Cross(Vector3.up, f);
                var offs = new[] { Vector3.zero, f * rr, -f * rr, rt * rr, -rt * rr };
                var hits = new List<float>();
                foreach (var o in offs)
                    if (Physics.Raycast(seat + o + Vector3.up * reach, Vector3.down, out var hit, reach + Height * 0.6f, 1 << Layer, QueryTriggerInteraction.Ignore))
                        hits.Add(hit.point.y);
                if (hits.Count >= 3)
                {
                    hits.Sort();
                    seat.y = hits[hits.Count / 2] + 0.01f;
                }
                else if (hits.Count > 0) seat.y = Mathf.Min(hits.ToArray()) + 0.01f;
            }
            finally
            {
                foreach (var go in temp)
                {
                    var mc = go.GetComponent<MeshCollider>();
                    if (mc && mc.sharedMesh && mc.sharedMesh.name == "") Destroy(mc.sharedMesh);
                    Destroy(go);
                }
            }
            return seat;
        }

        /// <summary>
        /// Seat from the rig: upright monsters (neck far above the hips) carry you on their shoulders behind the head;
        /// four-legged ones on the back surface right above the spine, ignoring anything that rises well above the
        /// spine (wings, spikes, hats), which is what made riders float before.
        /// </summary>
        bool BoneSeat(Transform model, List<Vector3> all, out Vector3 seat)
        {
            seat = default;
            Transform hips = null, neck = null;
            var spines = new List<Transform>();
            foreach (var sm in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                foreach (var bone in sm.bones)
                {
                    if (!bone) continue;
                    string n = bone.name.ToLowerInvariant();
                    int colon = n.LastIndexOf(':'); if (colon >= 0) n = n.Substring(colon + 1);
                    if (n == "hips" || n == "pelvis") hips = bone;
                    else if ((n == "neck" || n == "neck_01" || n == "neck01") && !neck) neck = bone;
                    else if (n.StartsWith("spine") || n == "body" || n == "chest") spines.Add(bone);
                }
            Vector3 fwd = transform.forward;

            // upright (bipeds): shoulders, a little behind the neck
            if (hips && neck && neck.position.y - hips.position.y > Height * 0.3f)
            {
                var np = neck.position;
                float depth = 0f; int cnt = 0;   // body depth around the neck height
                foreach (var w in all) if (Mathf.Abs(w.y - np.y) < Height * 0.08f) { depth += Mathf.Abs(Vector3.Dot(w - np, fwd)); cnt++; }
                depth = cnt > 0 ? depth / cnt : 0.2f;
                seat = np - fwd * depth * 0.6f;
                // sit ON the shoulders: top surface around that spot, but not up on the head
                float sr = Mathf.Max(0.2f, depth * 0.5f), sTop = float.MinValue;
                foreach (var w in all)
                {
                    float dx = w.x - seat.x, dz = w.z - seat.z;
                    if (dx * dx + dz * dz > sr * sr || w.y > np.y + Height * 0.1f) continue;
                    if (w.y > sTop) sTop = w.y;
                }
                seat.y = Mathf.Max(np.y, sTop > float.MinValue ? sTop : np.y) + 0.02f;
                // big-headed rigs (the head swallows the shoulders): ride on top of the head so you stay visible
                float colTop = float.MinValue;
                foreach (var w in all)
                {
                    float dx = w.x - seat.x, dz = w.z - seat.z;
                    if (dx * dx + dz * dz <= sr * sr && w.y > colTop) colTop = w.y;
                }
                if (colTop > seat.y + Height * 0.12f) seat.y = colTop + 0.02f;
                return true;
            }

            if (spines.Count == 0) return false;
            // four-legged: the spine bone closest to the body centre
            Vector3 cen = Vector3.zero; foreach (var w in all) cen += w; cen /= all.Count;
            // mid-back: the average of the spine bones (the front spine bone sits under the mane/withers)
            Vector3 sp = Vector3.zero;
            foreach (var s in spines) sp += s.position;
            sp /= spines.Count;
            float minExt = Mathf.Max(0.3f, Mathf.Min(Length, Height));
            float ground = transform.position.y;
            float rad = minExt * 0.14f, cap = sp.y + Mathf.Min(Height * 0.38f, Mathf.Max(0.3f, (sp.y - ground) * 0.6f));   // manes/spikes/wings stay below the seat
            float top = float.MinValue;
            foreach (var w in all)
            {
                float dx = w.x - sp.x, dz = w.z - sp.z;
                if (dx * dx + dz * dz > rad * rad || w.y < sp.y || w.y > cap) continue;
                if (w.y > top) top = w.y;
            }
            seat = new Vector3(sp.x, (top > float.MinValue ? top : sp.y + Height * 0.12f) + 0.02f, sp.z);
            return true;
        }

        void OnDestroy()
        {
            All.Remove(this);
            if (label != null) WorldLabels.I?.Remove(label);
        }

        public void RefreshLabel()
        {
            if (label == null) return;
            var g = GameManager.I;
            bool can = g && g.Stamina >= Required;
            string v = Variant != DinoVariant.Normal ? $"<color=#{ColorUtility.ToHtmlStringRGB(VariantInfo.Tint(Variant))}>{Variant.ToString().ToUpper()}</color> " : "";
            label.Text = $"<size=36><b><color=#{RarityInfo.Hex(Config.rarity)}>{Config.rarity}</color></b></size>\n<b>{v}{SizeInfo.Label(Size)}{Config.displayName}</b>\n<size=24>Required: <color={(can ? "#FFE15A" : "#FF5A4A")}>⚡{Fmt.Num(Required)}</color></size>";
        }

        public void SetRidden(bool ridden)
        {
            State = ridden ? PetState.Ridden : PetState.Wild;
            if (label != null) label.Visible = !ridden;
        }

        /// <summary>Released after a ride/buck: sprints forward and disappears.</summary>
        public void Flee()
        {
            State = PetState.Fleeing;
            fleeTimer = 2.5f;
            if (label != null) label.Visible = false;
            IgnoreUntil = float.MaxValue;
        }

        public void Hop() { hopT = 0.35f; }
        public void ScaleSpeed(float m) { Speed *= m; }
        /// <summary>Tutorial monsters are caught quickly (seconds); 0 = use the species' capture time.</summary>
        public float CaptureTimeOverride { get; set; }

        /// <summary>Move used while ridden: forward + steer. Returns new position.</summary>
        public void DriveRidden(float steer, float dt, float throttle = 1f)
        {
            // pull the stick back to turn around and ride back towards home (like the original)
            float v = throttle < -0.35f ? -Speed * 0.75f : Speed;
            float sgn = v >= 0 ? 1f : -1f;
            var p = transform.position;
            float z = p.z + v * dt;
            float cx = WorldMap.I ? WorldMap.I.CenterX(z) : 0f;
            float x = Mathf.Clamp(p.x + sgn * steer * 9f * dt + (cx - (WorldMap.I ? WorldMap.I.CenterX(p.z) : 0f)), cx - halfWidth, cx + halfWidth);
            var ground = WorldMap.GroundAt(new Vector3(x, p.y, z), 6f);
            float hop = hopT > 0 ? Mathf.Sin((0.35f - hopT) / 0.35f * Mathf.PI) * 0.8f : 0f;
            transform.position = new Vector3(x, Mathf.Lerp(p.y, ground.y, 1f - Mathf.Exp(-12f * dt)) + hop * dt * 8f, z);
            var dir = new Vector3(steer * 0.35f * sgn, 0, sgn);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), (sgn > 0 ? 10f : 6f) * dt);
            if (hopT > 0) hopT -= dt;
        }

        /// <summary>
        /// Free riding (like the original): the mount goes exactly where the stick points (camera-relative),
        /// turns to face it and stops when you let go. Moving along the input itself means no sideways drift.
        /// </summary>
        public void DriveFree(Vector3 dir, float dt)
        {
            var p = transform.position;
            float m = Mathf.Clamp01(dir.magnitude);
            if (m <= 0.05f)
            {
                // no input: the mount keeps running forward along the canyon on its own
                float cz = p.z, cx0 = WorldMap.I ? WorldMap.I.CenterX(cz) : 0f, cx1 = WorldMap.I ? WorldMap.I.CenterX(cz + 2f) : 0f;
                dir = new Vector3(cx1 - cx0, 0, 2f).normalized;
                m = 1f;
            }
            bool moving = m > 0.05f;
            if (moving)
            {
                var d = dir / Mathf.Max(0.0001f, dir.magnitude);
                p += d * Speed * m * dt;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 12f * dt);
            }
            p = RunController.ClampToTrack(p, 1f);
            var ground = WorldMap.GroundAt(new Vector3(p.x, p.y, p.z), 6f);
            float hop = hopT > 0 ? Mathf.Sin((0.35f - hopT) / 0.35f * Mathf.PI) * 0.8f : 0f;
            p.y = Mathf.Lerp(p.y, ground.y, 1f - Mathf.Exp(-12f * dt)) + hop * dt * 8f;
            transform.position = p;
            if (moving != wasMoving) { wasMoving = moving; SetRunAnim(moving); }
            if (hopT > 0) hopT -= dt;
        }
        bool wasMoving = true;

        /// <summary>Run/idle animation for a pet that something else moves (home ride).</summary>
        public void SetRunAnim(bool run) { PetAnim.SetMoving(animator, run); }

        void Update()
        {
            if (State == PetState.Ridden) return;
            if ((Time.frameCount + GetInstanceID()) % 30 == 0) PetAnim.SetMoving(animator, true);   // boss rigs: keep the Walk state playing
            float dt = Time.deltaTime;
            var p = transform.position;
            float spd = Speed * 0.6f;   // the herd runs slower than mounts so riders can catch up
            if (State == PetState.Fleeing)
            {
                spd *= 1.4f;
                fleeTimer -= dt;
                if (fleeTimer <= 0) { FxFactory.Poof(p + Vector3.up * Height * 0.5f, Color.white, 12); Destroy(gameObject); return; }
            }
            else
            {
                laneTimer -= dt;
                if (laneTimer <= 0) { laneTimer = Random.Range(1.5f, 4f); laneTarget = Mathf.Clamp(laneTarget + Random.Range(-8f, 8f), -halfWidth, halfWidth); }
            }
            float z = p.z + spd * dt;
            float cxw = WorldMap.I ? WorldMap.I.CenterX(z) : 0f;
            float x = Mathf.MoveTowards(p.x, cxw + laneTarget, 3f * dt + Mathf.Abs(cxw - (WorldMap.I ? WorldMap.I.CenterX(p.z) : 0f)));
            var ground = WorldMap.GroundAt(new Vector3(x, p.y, z), 6f);
            transform.position = new Vector3(x, Mathf.Lerp(p.y, ground.y, 1f - Mathf.Exp(-12f * dt)), z);
            var dir = new Vector3((x - p.x) / Mathf.Max(dt, 1e-4f) * 0.3f, 0, spd);
            if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 8f * dt);
        }
    }
}
