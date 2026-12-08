using System;
using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    public enum RunState { Home, Riding, Airborne, Down, Ended }

    /// <summary>
    /// The core run (spec v2):
    /// cross the start line -> auto-mount the starter pet -> it runs forward on its own while a countdown runs.
    /// JUMP leaves the mount and flies forward (hold to glide); land on another pet to ride it if your
    /// ⚡ Stamina >= its Required. Riding drains the green stamina ring and fills the pink capture heart;
    /// heart full = caught (IT'S YOURS!). Ring empty = bucked forward. Touching the ground = run over
    /// (free revive offer). Timer 0 = run over. Results, then back home to deposit at your pen.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public class RunController : MonoBehaviour
    {
        public static RunController I { get; private set; }

        [Header("Flight")]
        public float jumpUp = 17.5f;
        public float gravity = 27.5f;
        public float cruiseHeight = 9f;
        public float diveSpeed = 30f;
        public float flySecondsFactor = 1.5f;   // flying lasts a little longer than riding so you can pick a pet
        public float airSteer = 12.5f;
        public float jumpForwardBoost = 1.05f;
        public float assistRadius = 17.5f;

        public RunState State { get; private set; } = RunState.Home;
        public PetAgent Mount { get; private set; }
        public bool Diving { get; private set; }
        public bool OutOfStamina { get; private set; }
        public float Stamina01 { get; private set; }
        public float Capture01 { get; private set; }
        public bool Capturing => Mount && !Mount.IsStarter && !Mount.Caught;
        /// <summary>Riding a monster stronger than you: it shakes violently and your stamina drains x2 / x3.</summary>
        public bool Struggling { get; private set; }
        public float DrainMultiplier { get; private set; } = 1f;
        public float StruggleProgress => Capture01;
        /// <summary>The taming won't finish before your stamina runs out: warning phase before the buck-off.</summary>
        public bool LosingGrip { get; private set; }
        /// <summary>Tutorial run: stamina doesn't drain so the player can learn jump + land calmly.</summary>
        public bool NoDrain { get; set; }
        public float struggleSeconds = 2.2f;   // how long the "TOO STRONG!" warning lasts before you are thrown
        public float gripWarnSeconds = 1.8f;   // warning time before a failing tame throws you
        float struggleLeft, nextBuck;
        public bool Gliding { get; private set; }
        public float GlideLeft01 => 1f;
        public float Distance => PlayerController.I ? Mathf.Max(0, PlayerController.I.transform.position.z - startZ) : 0;
        public readonly List<OwnedDino> RunCatches = new List<OwnedDino>();
        public bool IsBusy => State == RunState.Riding || State == RunState.Airborne || State == RunState.Down;
        public bool ConsumedJumpThisFrame { get; private set; }

        public event Action OnRunStarted;
        public event Action<string> OnRunEnded;          // reason
        public event Action<string, Color> OnMessage;
        public event Action OnDown;                       // revive offer

        Vector3 velocity;
        float forwardSpeed;
        float glideLeft;
        float rideSeconds;
        float startZ;
        float lastPlayerZ;
        bool reviveOffered;
        ParticleSystem aura;
        string auraId;

        PlayerController P => PlayerController.I;
        GameManager G => GameManager.I;

        void Awake() { I = this; }

        void Start()
        {
            if (G) G.OnChanged += RefreshAura;
            RefreshAura();
            if (P) lastPlayerZ = P.transform.position.z;
        }

        void OnDestroy() { if (G) G.OnChanged -= RefreshAura; }

        void RefreshAura()
        {
            if (!G || !P) return;
            var a = G.EquippedAura;
            if (a == null || a.auraId == auraId) return;
            auraId = a.auraId;
            if (aura) Destroy(aura.gameObject);
            if (a.particleCount > 0) aura = FxFactory.CreateAura(P.transform, a);
        }

        void Update()
        {
            ConsumedJumpThisFrame = false;
            if (!P || !G) return;
            float dt = Time.deltaTime;
            var input = InputHub.I;

            switch (State)
            {
                case RunState.Home:
                    {
                        float z = P.transform.position.z;
                        var map = WorldMap.I;
                        if (map && P.Mode == PlayerMode.Free && lastPlayerZ < map.startLineZ && z >= map.startLineZ && Time.time >= restartBlockedUntil) StartRun();
                        lastPlayerZ = z;
                        break;
                    }
                case RunState.Riding:
                    TickRiding(input, dt);
                    break;
                case RunState.Airborne:
                    TickAir(input, dt);
                    break;
            }
        }

        // ------------------------------------------------------------------ target ring (yellow circle from the video)
        GameObject targetRing;
        Material targetRingMat;
        public PetAgent PredictedTarget { get; private set; }
        PetAgent diveLock;
        public PetAgent DiveTarget => Diving ? diveLock : null;

        void LateUpdate()
        {
            if (!P) return;
            PetAgent t = null;
            if (State == RunState.Riding && OnFoot)
            {
                float flight = 2f * jumpUp / gravity;
                t = NearestWild(P.transform.position + heading * footSpeed * 0.5f * flight, 9f);
            }
            else if (State == RunState.Riding && Mount)
            {
                float flight = 2f * jumpUp / gravity;
                var land = Mount.transform.position + heading * (Mount.Speed * jumpForwardBoost * 0.8f) * flight;
                t = NearestWild(land, 7f);
            }
            else if (State == RunState.Airborne && !OutOfStamina) t = Diving && diveLock ? diveLock : FindLandingAssist(P.transform.position);
            PredictedTarget = t;
            if (!targetRing) targetRing = DinoFactory.CreateRing(transform, 1f, out targetRingMat);
            targetRing.SetActive(t);
            if (t)
            {
                targetRing.transform.position = t.transform.position + Vector3.up * 0.2f;
                targetRing.transform.rotation = Quaternion.Euler(90, Time.time * 90f, 0);
                targetRing.transform.localScale = Vector3.one * Mathf.Max(1.2f, t.Length * 0.55f);
                bool can = G.CanRide(t.Config, t.Size);
                targetRingMat.SetColor("_BaseColor", can ? new Color(1f, 0.9f, 0.2f, 0.9f) : new Color(1f, 0.3f, 0.25f, 0.9f));
            }
        }

        PetAgent NearestWild(Vector3 pos, float radius)
        {
            PetAgent best = null; float bd = radius;
            foreach (var a in PetAgent.All)
            {
                if (a.State != PetState.Wild || Time.time < a.IgnoreUntil) continue;
                float d = Vector2.Distance(new Vector2(a.transform.position.x, a.transform.position.z), new Vector2(pos.x, pos.z)) ;
                if (d < bd) { bd = d; best = a; }
            }
            return best;
        }

        public void ReturnHome()
        {
            if (IsBusy) EndRun("RETURNED HOME");
        }

        // ------------------------------------------------------------------ start
        void StartRun()
        {
            var map = WorldMap.I;
            P.DismountHome(false);
            RunCatches.Clear();
            reviveOffered = false;
            OutOfStamina = false;
            int zi = G.StartZoneIndex;
            Vector3 pos = P.transform.position;
            if (zi > 0) pos = map.ZoneEntry(zi) + new Vector3(P.transform.position.x, 0, 0);
            startZ = pos.z;
            HerdSpawner.I?.BeginRun();

            G.Data.totalRuns++;
            AudioManager.I?.Play(SfxId.HuntStart);
            Analytics.Log("run_started", ("zone", zi), ("stamina", G.Stamina));
            OnRunStarted?.Invoke();
            if (false)
            {
                StartOnFoot(pos);
                // (the tutorial hint bar explains it: no extra text)
                return;
            }
            var (cfg, size, variant) = StarterMount();
            var mount = HerdSpawner.I.SpawnStarter(WorldMap.GroundAt(pos + Vector3.forward * 1.5f), cfg, size, variant);
            if (!mount) { StartOnFoot(pos); return; }
            MountOn(mount, false);
            // (the tutorial hint bar explains it: no extra text)
        }

        (DinosaurConfigSO, PetSize, DinoVariant) StarterMount()
        {
            var own = G.RidePet;
            if (own != null)
            {
                var c = G.database.GetDino(own.dinoId);
                if (c) return (c, own.size, own.variant);
            }
            return (G.database.starterPet ? G.database.starterPet : G.database.dinosaurs[0], PetSize.Normal, DinoVariant.Normal);
        }

        // ------------------------------------------------------------------ riding
        void MountOn(PetAgent pet, bool wild)
        {
            OnFoot = false;
            Diving = false; diveLock = null;   // landed: the dive (and its rope) is over
            Struggling = false; LosingGrip = false; DrainMultiplier = 1f;
            if (Mount && Mount != pet) ReleaseMount();
            Mount = pet;
            pet.SetRidden(true);
            State = RunState.Riding;
            Gliding = false;
            P.SetMode(PlayerMode.Riding);
            P.transform.SetParent(pet.RidingAnchor, false);
            P.transform.localPosition = Vector3.zero;
            P.transform.localRotation = Quaternion.identity;
            P.SetAirborne(false, false);
            Stamina01 = 1f;
            Capture01 = 0f;
            rideSeconds = pet.IsStarter ? G.Eco.starterRideSeconds : G.RideSeconds(pet.Config, pet.Size);
            if (pet.IsStarter && G.RidePet == null) rideSeconds = G.Eco.starterRideSeconds;
            else if (pet.IsStarter) rideSeconds = Mathf.Max(G.Eco.starterRideSeconds, G.RideSeconds(pet.Config, pet.Size));
            forwardSpeed = pet.Speed;
            heading = pet.transform.forward; heading.y = 0; if (heading.sqrMagnitude < 0.01f) heading = Vector3.forward; heading.Normalize();
            if (CameraRig.I) { CameraRig.I.OverrideTarget = pet.transform; CameraRig.I.AutoFollowBehind = false; }
            if (wild)
            {
                AudioManager.I?.Play(SfxId.Land);
                if (pet.Config.roar) AudioManager.I?.PlayClip(pet.Config.roar, 0.7f);
                Analytics.Log("dinosaur_mounted", ("dinosaur_id", pet.Config.dinosaurId));
            }
            AudioManager.I?.StopLoop();   // no running footsteps loop while riding (user)
        }

        void ReleaseMount()
        {
            if (!Mount) return;
            P.transform.SetParent(null, true);
            if (Mount.IsStarter) { FxFactory.Poof(Mount.transform.position + Vector3.up, Color.white, 14); Destroy(Mount.gameObject); }
            else Mount.Flee();
            Mount = null;
        }

        // ------------------------------------------------------------------ free movement (like the original: no forced running)
        /// <summary>Camera-relative stick direction on the ground plane (length 0..1).</summary>
        Vector3 InputDir(InputHub input)
        {
            Vector2 mv = input ? input.Move : Vector2.zero;
            var cam = CameraRig.I ? CameraRig.I.transform : (Camera.main ? Camera.main.transform : null);
            if (!cam) return new Vector3(mv.x, 0, mv.y);
            var f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            var r = Vector3.Cross(Vector3.up, f);
            return Vector3.ClampMagnitude(f * mv.y + r * mv.x, 1f);
        }

        /// <summary>Keeps a point inside the canyon floor (or the START ZONE pad before the canyon).</summary>
        public static Vector3 ClampToTrack(Vector3 p, float margin = 1f)
        {
            var map = WorldMap.I;
            if (!map) return p;
            if (p.z > map.trackStartZ) { float cx = map.CenterX(p.z); p.x = Mathf.Clamp(p.x, cx - map.HalfWidth + margin, cx + map.HalfWidth - margin); }
            else p.x = Mathf.Clamp(p.x, -26f, 26f);
            return p;
        }

        Vector3 heading = Vector3.forward;   // last horizontal move direction (jumps fly this way)
        public float floatSeconds = 2f;      // extra hang time after the top of a jump: you drift instead of dropping
        float floatLeft;

        // ------------------------------------------------------------------ on foot (no ride pet picked yet)
        public bool OnFoot { get; private set; }
        public float footSpeed = 15f;

        void StartOnFoot(Vector3 pos)
        {
            if (Mount) ReleaseMount();
            OnFoot = true;
            State = RunState.Riding;
            Gliding = false;
            Stamina01 = 1f;
            Capture01 = 0f;
            forwardSpeed = footSpeed;
            P.transform.SetParent(null, true);
            P.SetMode(PlayerMode.Leaping);
            P.SetAirborne(false, false);
            P.SetMoveSpeed(1f);
            heading = P.transform.forward; heading.y = 0;
            if (CameraRig.I) { CameraRig.I.OverrideTarget = P.transform; CameraRig.I.AutoFollowBehind = false; }
        }

        void TickFoot(InputHub input, float dt)
        {
            var map = WorldMap.I;
            var pos = P.transform.position;
            var dir = InputDir(input);
            float mag = dir.magnitude;
            if (mag > 0.05f)
            {
                heading = dir / mag;
                pos += heading * footSpeed * mag * dt;
                P.transform.rotation = Quaternion.Slerp(P.transform.rotation, Quaternion.LookRotation(heading), 12f * dt);
            }
            if (pos.z < map.startLineZ - 0.3f) { ExitToHome(); return; }
            pos = ClampToTrack(pos, 1.5f);
            pos.y = WorldMap.GroundAt(pos, 3f).y + 0.05f;
            P.transform.position = pos;
            P.SetMoveSpeed(mag);
            if (pos.z >= map.ReachLimitZ - 2f) { EndRun("END OF THE TRACK!\nYou rode through every zone"); return; }
            if (input && input.JumpPressed) { ConsumedJumpThisFrame = true; Launch(true); return; }
            // running on foot tires you out too: when stamina is gone you collapse (revive offer / run over)
            if (!NoDrain) Stamina01 -= dt / Mathf.Max(1f, G.Eco.starterRideSeconds);
            if (Stamina01 <= 0f)
            {
                Stamina01 = 0f;
                OutOfStamina = true;
                Message("Out of stamina!", new Color(1f, 0.45f, 0.3f));
                P.SetMoveSpeed(0f);
                GoDown();
            }
        }

        void TickRiding(InputHub input, float dt)
        {
            if (OnFoot) { TickFoot(input, dt); return; }
            if (!Mount) { Launch(false); return; }
            var map = WorldMap.I;
            var rideDir = InputDir(input);
            Mount.DriveFree(rideDir, dt);
            if (rideDir.sqrMagnitude > 0.0025f) heading = rideDir.normalized;
            if (Mount.transform.position.z < map.startLineZ - 0.3f) { ExitToHome(); return; }
            if (Mount.transform.position.z >= map.ReachLimitZ - 2f)
            {
                EndRun("END OF THE TRACK!\nYou rode through every zone");
                return;
            }

            // stronger than you: violent shaking and the stamina ring drains 2-3x faster (you can still win the race)
            if (Struggling) Buck(0.22f);
            if (!NoDrain) Stamina01 -= dt * DrainMultiplier / Mathf.Max(0.5f, rideSeconds);
            if (Capturing)
            {
                Capture01 += dt * (Struggling ? 1f : 1.8f) / Mathf.Max(0.5f, Mount.CaptureTimeOverride > 0f ? Mount.CaptureTimeOverride : Mount.Config.captureTime);   // catchable ones tame 1.8x faster
                if (Capture01 >= 1f) { LosingGrip = false; Catch(Mount); }
                // the heart won't fill before stamina is gone: warn first (red flashing ring, bucking), stomp at the end
                float staminaLeft = Stamina01 * rideSeconds, heartLeft = (1f - Capture01) * Mount.Config.captureTime;
                bool failing = !Mount.Caught && staminaLeft < heartLeft && staminaLeft < gripWarnSeconds;
                if (failing && !LosingGrip) { LosingGrip = true; Message("LOSING GRIP! Jump off or get stomped!", new Color(1f, 0.35f, 0.25f)); AudioManager.I?.Play(SfxId.Fail); }
                if (LosingGrip) Buck(0.4f);
            }

            if (input && input.JumpPressed)
            {
                ConsumedJumpThisFrame = true;
                LosingGrip = false; Launch(true); return;   // jumping off early is safe (user): stomped only when stamina reaches 0
            }
            if (Stamina01 <= 0f)
            {
                // couldn't tame it in time: the wild pet bucks you off and stomps on you
                if (Capturing) { LosingGrip = false; StartCoroutine(TameFailStomp(Mount)); return; }
                // out of stamina on your own / a tamed monster: it bucks you up into the air, catch another one (user)
                Message("Out of stamina! Jump onto another monster!", new Color(1f, 0.45f, 0.3f));
                CameraRig.I?.Shake(0.5f);
                Mount.Hop();
                Launch(true);
            }
        }

        /// <summary>The monster rears and shakes under you (warning phase).</summary>
        void Buck(float every)
        {
            if (Time.time < nextBuck || !Mount) return;
            nextBuck = Time.time + every;
            Mount.Hop();
            CameraRig.I?.Shake(0.18f);
            if (Mount.Config.roar && UnityEngine.Random.value < 0.3f) AudioManager.I?.PlayClip(Mount.Config.roar, 0.6f);
        }

        /// <summary>Taming failed: thrown off in front of the pet, it rears up and stomps you flat, then you're down.</summary>
        System.Collections.IEnumerator TameFailStomp(PetAgent pet)
        {
            State = RunState.Down;          // freezes input/HUD flow while the stomp plays
            Capture01 = 0f;
            Gliding = false;
            AudioManager.I?.StopLoop();
            Message("TAMING FAILED!", new Color(1f, 0.3f, 0.25f));
            P.transform.SetParent(null, true);
            P.SetMode(PlayerMode.Leaping);
            P.SetAirborne(true, false);
            if (CameraRig.I) { CameraRig.I.OverrideTarget = P.transform; CameraRig.I.AutoFollowBehind = false; }

            // 1) bucked off: arc forward and land a few metres ahead of the pet
            var fwd = pet.transform.forward; fwd.y = 0; fwd.Normalize();
            Vector3 from = P.transform.position;
            Vector3 to = WorldMap.GroundAt(pet.transform.position + fwd * (pet.Length * 0.9f + 2.5f)) + Vector3.up * 0.05f;
            pet.Hop();
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.5f)
            {
                var pos = Vector3.Lerp(from, to, t);
                pos.y += Mathf.Sin(t * Mathf.PI) * 3f;
                P.transform.position = pos;
                P.transform.Rotate(Vector3.right, 720f * Time.deltaTime, Space.Self);
                yield return null;
            }
            P.transform.position = to;
            P.transform.rotation = Quaternion.LookRotation(-fwd);
            // frame the stomp: camera behind the player, looking at the monster charging in
            var side = Vector3.Cross(Vector3.up, fwd);
            float back = pet.Length + 7f;
            CameraRig.I?.Cinematic(to + side * back * 0.85f + fwd * 2.5f + Vector3.up * (pet.Height * 0.5f + 2.5f),
                                   to + Vector3.up * (pet.Height * 0.45f) - fwd * pet.Length * 0.25f, 2.4f);
            P.SetAirborne(false, false);
            P.Play("Ground");
            AudioManager.I?.Play(SfxId.Land);
            yield return new WaitForSeconds(0.25f);

            // 2) the pet charges onto you and stomps
            Vector3 petFrom = pet.transform.position;
            Vector3 petTo = to - fwd * (pet.Length * 0.15f);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.45f)
            {
                var pp = Vector3.Lerp(petFrom, petTo, t);
                pp.y = WorldMap.GroundAt(pp).y + Mathf.Sin(t * Mathf.PI) * pet.Height * 0.6f;   // rear up and come down
                pet.transform.position = pp;
                pet.transform.rotation = Quaternion.Slerp(pet.transform.rotation, Quaternion.LookRotation(fwd), 10f * Time.deltaTime);
                yield return null;
            }
            // squash!
            Vector3 baseScale = P.model ? P.model.localScale : Vector3.one;
            if (P.model) P.model.localScale = new Vector3(baseScale.x * 1.35f, baseScale.y * 0.18f, baseScale.z * 1.35f);
            CameraRig.I?.Shake(0.8f);
            AudioManager.I?.Play(SfxId.Impact);
            if (pet.Config.roar) AudioManager.I?.PlayClip(pet.Config.roar, 0.9f);
            FxFactory.Poof(to + Vector3.up * 0.3f, new Color(0.85f, 0.75f, 0.6f), 22);
            Message("STOMPED!", new Color(1f, 0.3f, 0.25f));
            yield return new WaitForSeconds(1.1f);

            // 3) the pet runs off, you pop back up and the down/revive flow continues
            pet.IgnoreUntil = Time.time + 3f;
            if (Mount == pet) { Mount = null; pet.Flee(); }
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.25f)
            {
                if (P.model) P.model.localScale = Vector3.Lerp(P.model.localScale, baseScale, t);
                yield return null;
            }
            if (P.model) P.model.localScale = baseScale;
            OutOfStamina = true;
            GoDown();
        }

        /// <summary>Hit the ground: a forward roll (one full turn, sliding on), then the revive offer / home.</summary>
        System.Collections.IEnumerator RollThenDown(Vector3 flatVel)
        {
            var dir = flatVel.sqrMagnitude > 0.01f ? flatVel.normalized : P.transform.forward;
            dir.y = 0; dir.Normalize();
            P.transform.rotation = Quaternion.LookRotation(dir);
            var model = P.model;
            Vector3 lp = model ? model.localPosition : Vector3.zero; Quaternion lr = model ? model.localRotation : Quaternion.identity;
            float speed = Mathf.Clamp(flatVel.magnitude * 0.35f, 3f, 9f);
            const float T = 0.65f;
            float turned = 0f;
            for (float t = 0; t < T; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / T);
                var pos = P.transform.position + dir * speed * (1f - k) * Time.deltaTime;
                pos = ClampToTrack(pos, 0.5f);
                pos.y = WorldMap.GroundAt(pos, 3f).y + 0.05f;
                P.transform.position = pos;
                if (model)
                {
                    float want = 360f * Mathf.SmoothStep(0f, 1f, k);
                    model.RotateAround(P.transform.position + Vector3.up * 1.1f, P.transform.right, want - turned);   // tuck and roll around the body centre
                    turned = want;
                }
                yield return null;
            }
            if (model) { model.localPosition = lp; model.localRotation = lr; }
            GoDown();
        }

        void Catch(PetAgent pet)
        {
            pet.Caught = true;
            Capture01 = 1f;
            var owned = G.RegisterCatch(pet.Config, pet.Variant, pet.Size);
            RunCatches.Add(owned);
            AudioManager.I?.Play(SfxId.TameSuccess);
            GameUI.I?.ShowTamed(pet.Config, pet.Variant, pet.Size);
            FxFactory.Poof(pet.transform.position + Vector3.up * pet.Height, RarityInfo.Color(pet.Config.rarity), 20);
        }

        // ------------------------------------------------------------------ jump (like the video)
        // A short arc jump. While airborne:
        //  - press JUMP again (the down arrow) to slam straight down onto the ringed pet;
        //  - otherwise, while falling, you automatically leap onto a nearby pet;
        //  - if there's no pet to land on you hit the ground and the run is over (back home).
        public float autoSnapRadius = 13.75f;

        /// <summary>Leave the mount: a player jump, or an out-of-stamina buck (falls).</summary>
        void Launch(bool playerJump)
        {
            float spd = Mount ? Mount.Speed : forwardSpeed;
            OnFoot = false;
            ReleaseMount();
            P.SetMode(PlayerMode.Leaping);
            State = RunState.Airborne;
            Diving = false;
            diveLock = null;
            OutOfStamina = !playerJump;
            forwardSpeed = spd * jumpForwardBoost + 1f;
            floatLeft = playerJump ? floatSeconds : 0f;
            velocity = heading * forwardSpeed + Vector3.up * (playerJump ? jumpUp : jumpUp * 0.4f);
            P.SetAirborne(true, false);
            if (CameraRig.I) { CameraRig.I.OverrideTarget = P.transform; CameraRig.I.AutoFollowBehind = false; }
            AudioManager.I?.StopLoop();
            if (playerJump) AudioManager.I?.Play(SfxId.Jump);
        }

        void TickAir(InputHub input, float dt)
        {
            var map = WorldMap.I;
            var pos = P.transform.position;

            // slam: press again to drop onto the ringed pet
            if (!OutOfStamina && input && input.JumpPressed && !Diving)
            {
                ConsumedJumpThisFrame = true;
                Diving = true;
                velocity.y = Mathf.Min(velocity.y, -diveSpeed);
                diveLock = FindLandingAssist(pos);
            }
            // no auto-leap: you only dive onto a monster when you press JUMP again
            if (diveLock && (diveLock.State != PetState.Wild || Time.time < diveLock.IgnoreUntil)) diveLock = null;

            var steerDir = InputDir(input);
            if (Diving && diveLock)
            {
                // home onto the target's back so we arrive exactly on it
                var tp = diveLock.RidingAnchor.position;
                float petVz = diveLock.Speed * 0.6f;
                float drop = Mathf.Max(0.1f, pos.y - tp.y);
                float relZ = Mathf.Max(0f, tp.z - pos.z);
                float t = Mathf.Max(0.12f, drop / diveSpeed, relZ / Mathf.Max(6f, 26f - petVz), Mathf.Abs(tp.x - pos.x) / 26f);
                var aim = tp + Vector3.forward * petVz * t;
                velocity.x = Mathf.Clamp((aim.x - pos.x) / t, -30f, 30f);
                velocity.z = Mathf.Clamp((aim.z - pos.z) / t, -45f, 45f);
                velocity.y = -drop / t;
            }
            else
            {
                if (Diving) velocity.y = Mathf.Min(velocity.y, -diveSpeed);
                else if (velocity.y < 0f && floatLeft > 0f)
                {
                    // hang time: after the top of the jump you drift slowly for a couple of seconds
                    floatLeft -= dt;
                    velocity.y = Mathf.Max(velocity.y - gravity * 0.15f * dt, -2.75f);
                }
                else velocity.y -= gravity * dt;                       // plain ballistic arc
                // keep the jump's momentum, steer with the stick (camera-relative)
                var hv = new Vector3(velocity.x, 0, velocity.z);
                var want = heading * forwardSpeed * 0.8f + steerDir * airSteer;
                hv = Vector3.MoveTowards(hv, want, 20f * dt);
                velocity.x = hv.x; velocity.z = hv.z;
                if (steerDir.sqrMagnitude > 0.04f) heading = Vector3.Slerp(heading, steerDir.normalized, 2f * dt).normalized;
            }
            P.SetAirborne(true, false);

            pos += velocity * dt;
            pos = ClampToTrack(pos, 0.5f);
            if (pos.z >= map.ReachLimitZ - 1f) { EndRun("END OF THE TRACK!\nYou rode through every zone"); return; }
            P.transform.position = pos;
            var flat = new Vector3(velocity.x, 0, velocity.z);
            if (flat.sqrMagnitude > 0.25f) P.transform.rotation = Quaternion.Slerp(P.transform.rotation, Quaternion.LookRotation(flat), 10f * dt);

            // landing on a pet
            if (velocity.y <= 0 && !OutOfStamina)
            {
                foreach (var a in PetAgent.All)
                {
                    if (a.State != PetState.Wild || Time.time < a.IgnoreUntil) continue;
                    var anchor = a.RidingAnchor.position;
                    float horiz = new Vector2(anchor.x - pos.x, anchor.z - pos.z).magnitude;
                    if (horiz > Mathf.Max(2.6f, a.Length * 0.6f)) continue;
                    if (pos.y > anchor.y + 1.5f || pos.y < anchor.y - a.Height - 0.5f) continue;
                    if (Diving) { CameraRig.I?.Shake(0.25f); GameUI.I?.FloatText(anchor + Vector3.up * 1.5f, "SLAM!", new Color(1f, 0.9f, 0.2f)); }
                    TryMount(a);
                    return;
                }
            }

            // hit the ground with no pet under you: the run is over, back home
            var ground = WorldMap.GroundAt(pos, 3f);
            if (velocity.y < 0 && pos.y <= ground.y + 0.05f)
            {
                P.transform.position = new Vector3(pos.x, ground.y + 0.05f, pos.z);
                Diving = false; diveLock = null;
                AudioManager.I?.Play(SfxId.Land);
                P.SetAirborne(false, false);
                State = RunState.Down;   // input frozen while you tumble
                StartCoroutine(RollThenDown(new Vector3(velocity.x, 0, velocity.z)));
            }
        }

        PetAgent FindLandingAssist(Vector3 pos)
        {
            // pets below / ahead of the flyer; prefer ones ~8 m ahead (reachable by a dive) and ridable ones
            PetAgent best = null; float bd = 26f;
            foreach (var a in PetAgent.All)
            {
                if (a.State != PetState.Wild || Time.time < a.IgnoreUntil) continue;
                var d = a.transform.position - pos; d.y = 0;
                float fwd = Vector3.Dot(d, heading), side = Mathf.Abs(Vector3.Dot(d, Vector3.Cross(Vector3.up, heading)));
                if (fwd < -5f || fwd > 40f || side > 22f) continue;
                float h = side * 1.2f + Mathf.Abs(fwd - 8f) * 0.5f ;
                if (h < bd) { bd = h; best = a; }
            }
            return best;
        }

        void TryMount(PetAgent a)
        {
            if (G.CanRide(a.Config, a.Size))
            {
                MountOn(a, true);
                // (hint bar shows "Stay on the X to catch it!")
                return;
            }
            // stronger than you: you can still ride it, but it shakes violently and drains your stamina x2
            // (up to 2x your stamina needed) or x3 (more than that). If the ring empties first you get stomped.
            Diving = false;
            MountOn(a, true);
            float ratio = a.Required / Mathf.Max(1f, (float)G.Stamina);
            Struggling = true;
            DrainMultiplier = ratio <= 2f ? 2f : 3f;
            nextBuck = 0f;
            Message($"TOO STRONG! Stamina drains x{DrainMultiplier:0}  -  hold on!", new Color(1f, 0.35f, 0.3f));
            CameraRig.I?.Shake(0.35f);
            Analytics.Log("dinosaur_jump_attempt", ("dinosaur_id", a.Config.dinosaurId), ("result", "insufficient_stamina"));
        }

        // ------------------------------------------------------------------ fail / revive / end
        void GoDown()
        {
            State = RunState.Down;
            Gliding = false;
            P.SetAirborne(false, false);
            P.Play("Ground");
            AudioManager.I?.Play(SfxId.Impact);
            CameraRig.I?.Shake(0.4f);
            if (NoDrain) return;   // tutorial: no revive popup, the tutorial puts you straight back on a monster
            if (!reviveOffered)
            {
                reviveOffered = true;
                OnDown?.Invoke();
            }
            else EndRun("OUT OF STAMINA!");
        }

        public void Revive()
        {
            if (State != RunState.Down) return;
            if (G.Data.freeRevives > 0 && !NoDrain) G.UseRevive();   // free ones first, then rewarded ads (tutorial: free)
            if (false)
            {
                OutOfStamina = false;
                StartOnFoot(P.transform.position);
                Message("Revived!", new Color(0.5f, 1f, 0.6f));
                return;
            }
            var (cfg, size, variant) = StarterMount();
            var mount = HerdSpawner.I.SpawnStarter(WorldMap.GroundAt(P.transform.position), cfg, size, variant);
            Analytics.Log("revive_used", ("left", G.Data.freeRevives));
            OutOfStamina = false;
            MountOn(mount, false);
            HerdSpawner.I?.SpawnAround(P.transform.position.z);
            Message("Revived!", new Color(0.5f, 1f, 0.6f));
        }

        public void DeclineRevive() { if (State == RunState.Down) EndRun("OUT OF STAMINA!"); }

        public void EndRun(string reason)
        {
            if (State == RunState.Home || State == RunState.Ended) return;
            OnFoot = false;
            AudioManager.I?.StopLoop();
            if (Mount) ReleaseMount();
            P.transform.SetParent(null, true);
            P.SetAirborne(false, false);
            P.SetMode(PlayerMode.Frozen);
            if (CameraRig.I) { CameraRig.I.OverrideTarget = null; CameraRig.I.AutoFollowBehind = false; }
            State = RunState.Ended;
            if (RunCatches.Count > G.Data.bestRunCatches) G.Data.bestRunCatches = RunCatches.Count;
            G.SaveNow();
            Analytics.Log("run_ended", ("reason", reason), ("catches", RunCatches.Count), ("distance", Mathf.RoundToInt(Distance)));
            AudioManager.I?.Play(SfxId.Confirm);
            OnRunEnded?.Invoke(reason);
        }

        /// <summary>Called by the results screen.</summary>
        public void GoHome()
        {
            HerdSpawner.I?.EndRun();
            State = RunState.Home;
            P.SetMode(PlayerMode.Free);
            WorldMap.I?.TeleportHome();
            lastPlayerZ = P.transform.position.z;
        }

        /// <summary>
        /// Rode/walked back over the START line: the run quietly stops, the pet is put away and you walk again.
        /// Pets tamed this run are already in your inventory (hotbar).
        /// </summary>
        void ExitToHome()
        {
            OnFoot = false;
            Diving = false; Gliding = false;
            AudioManager.I?.StopLoop();
            if (Mount) ReleaseMount();
            P.transform.SetParent(null, true);
            var map = WorldMap.I;
            var pos = P.transform.position;
            pos.z = Mathf.Min(pos.z, map.startLineZ - 1f);
            P.SetAirborne(false, false);
            P.SetMode(PlayerMode.Free);
            float camYaw = CameraRig.I ? CameraRig.I.Yaw : 0f;
            P.Teleport(WorldMap.GroundAt(pos) + Vector3.up * 0.1f, P.transform.eulerAngles.y);
            CameraRig.I?.SnapBehind(camYaw);        // keep the view: the stick still means what it did (no flip back over the line)
            restartBlockedUntil = Time.time + 1.2f;   // and a moment before crossing the line starts a new run
            FxFactory.Poof(P.transform.position + Vector3.up, Color.white, 12);
            if (CameraRig.I) { CameraRig.I.OverrideTarget = null; CameraRig.I.AutoFollowBehind = false; }
            State = RunState.Home;
            HerdSpawner.I?.EndRun();
            lastPlayerZ = P.transform.position.z;
            if (RunCatches.Count > G.Data.bestRunCatches) G.Data.bestRunCatches = RunCatches.Count;
            G.SaveNow();
            Analytics.Log("run_ended", ("reason", "back_home"), ("catches", RunCatches.Count), ("distance", Mathf.RoundToInt(Distance)));
            if (RunCatches.Count > 0) G.Toast($"{RunCatches.Count} pet{(RunCatches.Count > 1 ? "s" : "")} in your hotbar: put them in your pen!");
        }

        /// <summary>Tutorial: end the run and go straight home with your catches (no results popup).</summary>
        public void FinishToHome()
        {
            if (State == RunState.Home) return;
            StopAllCoroutines();
            OnFoot = false; Struggling = false; LosingGrip = false; Diving = false;
            AudioManager.I?.StopLoop();
            if (Mount) ReleaseMount();
            P.transform.SetParent(null, true);
            P.SetAirborne(false, false);
            if (CameraRig.I) { CameraRig.I.OverrideTarget = null; CameraRig.I.AutoFollowBehind = false; }
            if (RunCatches.Count > G.Data.bestRunCatches) G.Data.bestRunCatches = RunCatches.Count;
            G.SaveNow();
            State = RunState.Ended;
            GoHome();
        }

        /// <summary>Tutorial: put the player on the START line and begin the run right away (riding).</summary>
        public void BeginRunNow()
        {
            if (State != RunState.Home || !WorldMap.I) return;
            P.SetMode(PlayerMode.Free);
            P.Teleport(new Vector3(0, 0.3f, WorldMap.I.startLineZ + 0.5f), 0f);
            lastPlayerZ = P.transform.position.z;
            StartRun();
        }

        float restartBlockedUntil;

        public void ForceEnd() { if (IsBusy) EndRun("RUN ENDED"); }

        void Message(string text, Color c) => OnMessage?.Invoke(text, c);
    }
}
