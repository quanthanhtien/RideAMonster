using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    public enum PlayerMode { Free, Leaping, Riding, Training, Frozen }

    /// <summary>Camera-relative third-person movement at home; driven by RunController during runs.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController I { get; private set; }

        public float runSpeed = 11.25f;
        public float rotateSpeed = 14f;
        public float gravity = -37.5f;
        public Transform model;
        public Animator animator;

        public PlayerMode Mode { get; private set; } = PlayerMode.Free;
        public CharacterController Controller { get; private set; }
        public bool Grounded { get; private set; }

        Vector3 velocity;
        Vector3 modelBaseLocal;
        public float seatDrop = 0.75f;   // lower the body so the hips sit on the mount's back (auto from the rig)
        public float sitThigh = 78f, sitSpread = 28f, sitKnee = 70f;
        Transform hips, lUp, rUp, lLeg, rLeg;
        public bool useClipRidePose = true;   // Ride-a-Dino "Sitting_Player" pose; false = procedural straddle
        readonly List<(Transform bone, Quaternion rot)> ridePose = new List<(Transform, Quaternion)>();
        float sitBlend;
        bool Sitting => Mode == PlayerMode.Riding || Mode == PlayerMode.Training || HomeMount;
        static readonly int MoveSpeedId = Animator.StringToHash("MoveSpeed");
        static readonly int GroundId = Animator.StringToHash("Ground");
        static readonly int AirId = Animator.StringToHash("Air");
        static readonly int FlyId = Animator.StringToHash("Fly");
        bool hasMove, hasGround, hasAir, hasFly;

        void Awake()
        {
            I = this;
            Controller = GetComponent<CharacterController>();
            if (model) modelBaseLocal = model.localPosition;
            if (model)
            {
                foreach (var t in model.GetComponentsInChildren<Transform>(true))
                {
                    switch (t.name)
                    {
                        case "Hips": hips = t; break;
                        case "LeftUpLeg": lUp = t; break;
                        case "RightUpLeg": rUp = t; break;
                        case "LeftLeg": lLeg = t; break;
                        case "RightLeg": rLeg = t; break;
                    }
                    if (RidePose.LocalEuler.TryGetValue(t.name, out var e)) ridePose.Add((t, Quaternion.Euler(e)));
                }
                // sitting: the hips (not the feet) rest on the saddle
                if (hips) seatDrop = Mathf.Max(0.3f, hips.position.y - transform.position.y - 0.02f);   // hips right on the back (sit close, no gap)
            }
            if (animator)
            {
                foreach (var p in animator.parameters)
                {
                    if (p.nameHash == MoveSpeedId) hasMove = true;
                    if (p.nameHash == GroundId) hasGround = true;
                    if (p.nameHash == AirId) hasAir = true;
                    if (p.nameHash == FlyId) hasFly = true;
                }
            }
        }

        public void SetMode(PlayerMode m)
        {
            if (m != PlayerMode.Free && HomeMount) DismountHome(false);
            Mode = m;
            Controller.enabled = m == PlayerMode.Free || m == PlayerMode.Training;
            if (m != PlayerMode.Free) velocity = Vector3.zero;
            if (m == PlayerMode.Riding || m == PlayerMode.Frozen) SetMoveSpeed(0f);
            if (model && !HomeMount) model.localPosition = modelBaseLocal + (m == PlayerMode.Riding || m == PlayerMode.Training ? Vector3.down * seatDrop : Vector3.zero);
        }

        public void Teleport(Vector3 pos, float yaw)
        {
            bool was = Controller.enabled;
            Controller.enabled = false;
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            velocity = Vector3.zero;
            Controller.enabled = was;
            CameraRig.I?.SnapBehind(yaw);
        }

        // Riding pose on top of the animator (the Steal-Escape rig has no sit clip): either the
        // Ride-a-Dino sitting pose, or a procedural straddle (thighs forward/apart, knees down).
        void LateUpdate()
        {
            sitBlend = Mathf.MoveTowards(sitBlend, Sitting ? 1f : 0f, Time.deltaTime * 6f);
            if (sitBlend <= 0f) return;
            if (useClipRidePose && ridePose.Count >= 10)
            {
                foreach (var (bone, rot) in ridePose)
                    bone.localRotation = Quaternion.Slerp(bone.localRotation, rot, sitBlend);
                return;
            }
            if (!lUp || !rUp) return;
            Vector3 right = transform.right, fwd = transform.forward;
            float k = sitBlend;
            lUp.rotation = Quaternion.AngleAxis(-sitThigh * k, right) * Quaternion.AngleAxis(sitSpread * k, fwd) * lUp.rotation;
            rUp.rotation = Quaternion.AngleAxis(-sitThigh * k, right) * Quaternion.AngleAxis(-sitSpread * k, fwd) * rUp.rotation;
            if (lLeg) lLeg.rotation = Quaternion.AngleAxis(sitKnee * k, right) * lLeg.rotation;
            if (rLeg) rLeg.rotation = Quaternion.AngleAxis(sitKnee * k, right) * rLeg.rotation;
        }

        public void SetMoveSpeed(float v) { if (animator && hasMove) animator.SetFloat(MoveSpeedId, v); }

        public void SetAirborne(bool air, bool fly)
        {
            if (!animator) return;
            if (hasGround) animator.SetBool(GroundId, !air);
            if (hasAir) animator.SetBool(AirId, air && !fly);
            if (hasFly) animator.SetBool(FlyId, fly);
        }

        /// <summary>Compatibility helper for simple state requests.</summary>
        public void Play(string state)
        {
            if (state == "Run") { SetAirborne(false, false); SetMoveSpeed(1f); }
            else if (state == "Ground" || state == "Idle") { SetAirborne(false, false); SetMoveSpeed(0f); }
        }

        void Update()
        {
            if (Mode == PlayerMode.Free) TickFree();
            else if (Mode == PlayerMode.Training) { SetAirborne(false, false); SetMoveSpeed(0f); }
        }

        void TickFree()
        {
            var input = InputHub.I;
            Vector2 mv = input ? input.Move : Vector2.zero;
            var cam = CameraRig.I ? CameraRig.I.transform : Camera.main.transform;
            Vector3 fwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 dir = fwd * mv.y + right * mv.x;

            Grounded = Controller.isGrounded;
            if (Grounded && velocity.y < 0) velocity.y = -2f;
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), rotateSpeed * Time.deltaTime);

            if (input && input.JumpPressed && Grounded && (RunController.I == null || !RunController.I.ConsumedJumpThisFrame))
            {
                velocity.y = Mathf.Sqrt(2f * -2f * gravity);
                AudioManager.I?.Play(SfxId.Jump);
            }
            velocity.y += gravity * Time.deltaTime;
            float spd = HomeMount ? Mathf.Max(runSpeed * 1.5f, HomeMount.Speed * 0.9f) : runSpeed;
            Controller.Move((dir * spd + Vector3.up * velocity.y) * Time.deltaTime);
            if (HomeMount) HomeMount.SetRunAnim(dir.sqrMagnitude > 0.01f);
            if (transform.position.y < -60f) Teleport(WorldMap.I ? WorldMap.I.SpawnPoint : Vector3.up * 2, 0);

            SetAirborne(!Grounded && velocity.y > 1f, false);
            SetMoveSpeed(HomeMount ? 0f : Mathf.Clamp01(dir.magnitude));
        }

        // ------------------------------------------------------------------ home ride (Q slot)
        /// <summary>Your best pet, ridden around the ranch (hotbar slot 1 / Q). Crossing the START line keeps riding it.</summary>
        public PetAgent HomeMount { get; private set; }

        public void MountHome(DinosaurConfigSO cfg, PetSize size, DinoVariant variant)
        {
            DismountHome(false);
            if (!cfg || HerdSpawner.I == null || Mode != PlayerMode.Free) return;
            var pet = HerdSpawner.I.SpawnStarter(transform.position, cfg, size, variant);
            if (!pet) return;
            pet.SetRidden(true);
            pet.transform.SetParent(transform, true);
            pet.transform.localPosition = Vector3.zero;
            pet.transform.localRotation = Quaternion.identity;
            pet.SetRunAnim(false);
            HomeMount = pet;
            // sit on the saddle: lift the body from the ground to the pet's back
            if (model)
            {
                var seat = transform.InverseTransformPoint(pet.RidingAnchor.position);
                model.localPosition = modelBaseLocal + seat - Vector3.up * seatDrop;
            }
            FxFactory.Poof(transform.position + Vector3.up, new Color(1f, 0.9f, 0.3f), 14);
            AudioManager.I?.Play(SfxId.Land);
        }

        public void DismountHome(bool fx = true)
        {
            if (!HomeMount) return;
            if (fx) FxFactory.Poof(HomeMount.transform.position + Vector3.up, Color.white, 12);
            Destroy(HomeMount.gameObject);
            HomeMount = null;
            if (model) model.localPosition = modelBaseLocal + (Mode == PlayerMode.Riding || Mode == PlayerMode.Training ? Vector3.down * seatDrop : Vector3.zero);
        }
    }
}
