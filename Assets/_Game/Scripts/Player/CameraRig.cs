using UnityEngine;

namespace RideADino
{
    /// <summary>Third-person orbit camera: swipe/right-drag to rotate, auto-follow while riding.</summary>
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig I { get; private set; }

        public Transform target;
        public float distance = 11.25f;
        public float rideDistance = 15f;
        public float height = 2.75f;
        public float pitch = 22f;
        public float minPitch = 5f, maxPitch = 65f;
        public float lookSensitivity = 0.18f;
        public float followLerp = 12f;
        [Header("Zoom (mouse wheel / pinch)")]
        public float minZoom = 0.45f, maxZoom = 2.2f;
        public float wheelSpeed = 0.0015f, pinchSpeed = 0.004f;
        float zoom = 1f;
        float lastPinch = -1f;

        public Transform OverrideTarget { get; set; }
        public bool AutoFollowBehind { get; set; }

        float yaw;
        float lastManualLook;
        float currentUp;
        float shake;
        float currentDistance;

        void Awake()
        {
            I = this;
            currentDistance = distance;
        }

        public float Yaw => yaw;

        public void SnapBehind(float targetYaw)
        {
            yaw = targetYaw;
            LateUpdate();
        }

        Vector3 cinePos, cineLook; float cineUntil;
        /// <summary>Short scripted shot (stomp): camera flies to a position and looks at a point, then normal follow resumes.</summary>
        public void Cinematic(Vector3 pos, Vector3 look, float seconds) { cinePos = pos; cineLook = look; cineUntil = Time.time + seconds; }

        public void Shake(float amount) { shake = Mathf.Max(shake, amount); }

        /// <summary>Mouse wheel on desktop, two-finger pinch on touch screens.</summary>
        void ReadZoom()
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null)
            {
                float w = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(w) > 0.01f) zoom = Mathf.Clamp(zoom - w * wheelSpeed, minZoom, maxZoom);
            }
            var ts = UnityEngine.InputSystem.Touchscreen.current;
            if (ts != null)
            {
                int n = 0; Vector2 a = default, b = default;
                foreach (var t in ts.touches)
                {
                    if (!t.press.isPressed) continue;
                    if (n == 0) a = t.position.ReadValue(); else if (n == 1) b = t.position.ReadValue();
                    n++;
                }
                if (n >= 2)
                {
                    float d = Vector2.Distance(a, b);
                    if (lastPinch > 0f) zoom = Mathf.Clamp(zoom - (d - lastPinch) * pinchSpeed, minZoom, maxZoom);
                    lastPinch = d;
                }
                else lastPinch = -1f;
            }
        }

        void LateUpdate()
        {
            var t = OverrideTarget ? OverrideTarget : target;
            if (!t) return;
            if (Time.time < cineUntil)
            {
                transform.position = Vector3.Lerp(transform.position, cinePos, 1f - Mathf.Exp(-6f * Time.deltaTime));
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(cineLook - transform.position, Vector3.up), 1f - Mathf.Exp(-8f * Time.deltaTime));
                if (shake > 0) { transform.position += Random.insideUnitSphere * shake * 0.25f; shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * 2.5f); }
                return;
            }

            var input = InputHub.I;
            if (input && input.Look.sqrMagnitude > 0.0001f)
            {
                yaw += input.Look.x * lookSensitivity;
                pitch = Mathf.Clamp(pitch - input.Look.y * lookSensitivity * 0.6f, minPitch, maxPitch);
                lastManualLook = Time.time;
            }

            if (AutoFollowBehind && Time.time - lastManualLook > 1.2f)
            {
                float desired = t.eulerAngles.y;
                yaw = Mathf.LerpAngle(yaw, desired, 2.5f * Time.deltaTime);
            }

            ReadZoom();
            // riding: pull back and up with the size of the mount so big monsters don't fill the screen
            float mountDist = 0f, mountUp = 0f;
            var pet = OverrideTarget ? OverrideTarget.GetComponentInParent<PetAgent>() : null;
            if (!pet && PlayerController.I && PlayerController.I.HomeMount && t == PlayerController.I.transform) pet = PlayerController.I.HomeMount;
            if (pet) { mountDist = Mathf.Max(pet.Length, pet.Height) * 1.15f; mountUp = pet.Height * 0.55f; }
            float wantDist = Mathf.Max(OverrideTarget ? rideDistance : distance, mountDist) * zoom;
            currentDistance = Mathf.Lerp(currentDistance, wantDist, 4f * Time.deltaTime);
            currentUp = Mathf.Lerp(currentUp, mountUp, 4f * Time.deltaTime);

            Vector3 pivot = t.position + Vector3.up * (height + currentUp);
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
            Vector3 desiredPos = pivot - rot * Vector3.forward * currentDistance;

            // never look through a locked zone gate: keep the camera inside the current band
            var map = WorldMap.I;
            if (map && map.Current != null)
            {
                var z = map.Current;
                int idx = map.CurrentZoneIndex;
                bool nextLocked = idx + 1 < map.zones.Count && map.zones[idx + 1].gate && map.zones[idx + 1].gate.activeSelf;
                bool thisLocked = idx > 0 && z.gate && z.gate.activeSelf;   // the first zone opens onto home: no wall behind it
                float minZ = thisLocked ? z.zMin + 0.8f : float.MinValue;
                float maxZ = nextLocked ? z.zMax - 0.8f : float.MaxValue;
                desiredPos.z = Mathf.Clamp(desiredPos.z, minZ, maxZ);
            }

            // keep camera out of walls
            Vector3 dir = desiredPos - pivot;
            if (Physics.SphereCast(pivot, 0.3f, dir.normalized, out var hit, dir.magnitude, Layers.GroundMask, QueryTriggerInteraction.Ignore))
                desiredPos = pivot + dir.normalized * Mathf.Max(1.5f, hit.distance - 0.2f);

            transform.position = Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-followLerp * Time.deltaTime));
            transform.rotation = Quaternion.LookRotation(pivot - transform.position, Vector3.up);

            if (shake > 0)
            {
                transform.position += Random.insideUnitSphere * shake * 0.25f;
                shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * 2.5f);
            }
        }
    }
}
