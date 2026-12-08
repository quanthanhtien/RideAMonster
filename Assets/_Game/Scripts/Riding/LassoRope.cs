using UnityEngine;

namespace RideADino
{
    /// <summary>
    /// The catching rope: while diving onto a pet the lasso flies from the player's hand to the pet's neck
    /// (loop tightening around it); while taming a wild pet the rope stays taut to its neck like reins.
    /// </summary>
    [DefaultExecutionOrder(500)]   // after every pose (sitting, jump/throw clips): the rope starts at the FINAL hand position
    public class LassoRope : MonoBehaviour
    {
        public Color ropeColor = new Color(0.72f, 0.52f, 0.28f);
        public float width = 0.13f;
        const int RopePts = 14, LoopPts = 18;

        LineRenderer rope, loop;
        Transform hand, fingers;
        /// <summary>Grip point in the palm (between the wrist and the finger knuckles).</summary>
        Vector3 Grip => fingers ? Vector3.Lerp(hand.position, fingers.position, 0.6f) : hand.position;
        float throwT;          // 0..1 how far the lasso has flown during a dive
        PetAgent lastTarget;

        void Start()
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default"));
            mat.SetColor("_BaseColor", ropeColor);
            mat.color = ropeColor;
            rope = MakeLine("LassoRope", mat, RopePts, false);
            loop = MakeLine("LassoLoop", mat, LoopPts, true);
        }

        LineRenderer MakeLine(string name, Material mat, int n, bool closed)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat;
            lr.positionCount = n;
            lr.loop = closed;
            lr.widthMultiplier = width;
            lr.numCapVertices = 2;
            lr.numCornerVertices = 2;   // round joints: no gaps where the rope bends
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.enabled = false;
            return lr;
        }

        Transform Hand()
        {
            if (hand) return hand;
            var p = PlayerController.I;
            if (!p) return null;
            var root = p.model ? p.model : p.transform;   // only the player's own rig (not a carried / home-ridden pet)
            foreach (var t in root.GetComponentsInChildren<Transform>())
            {
                if (t.name == "RightHand") hand = t;
                if (t.name == "RightHandMiddle1") fingers = t;
            }
            return hand ? hand : p.transform;
        }

        static Vector3 Neck(PetAgent a)
        {
            // a bit ahead of the saddle and slightly above it, where the head/neck usually is
            var anchor = a.RidingAnchor.position;
            return anchor + a.transform.forward * (a.Length * 0.32f) + Vector3.up * 0.15f;
        }

        void LateUpdate()
        {
            var rc = RunController.I;
            // stomped / down: no rope at all (user)
            if (rc && rc.State == RunState.Down) { rope.enabled = loop.enabled = false; throwT = 0; lastTarget = null; return; }
            PetAgent target = null;
            bool taming = false;
            if (rc)
            {
                if (rc.DiveTarget) target = rc.DiveTarget;
                else if (rc.State == RunState.Riding && rc.Capturing && rc.Mount) { target = rc.Mount; taming = true; }
            }
            if (!target || !Hand())
            {
                throwT = 0; lastTarget = null;
                // during a run the lasso is always swung over the head (video): tilted spinning loop above the hand
                bool swing = rc && rc.IsBusy && rc.State != RunState.Down && Hand();
                rope.enabled = loop.enabled = swing;
                if (!swing) return;
                Vector3 h = Grip;
                float spin = Time.time * 9f;
                // tilted loop spinning above the hand; the rope runs from the hand to the loop's knot (point 0)
                Vector3 centre = h + Vector3.up * 1.25f;
                var tilt = Quaternion.AngleAxis(25f, new Vector3(Mathf.Cos(spin * 0.5f), 0, Mathf.Sin(spin * 0.5f)));
                for (int i = 0; i < LoopPts; i++)
                {
                    float ang0 = i / (float)LoopPts * Mathf.PI * 2f + spin;
                    loop.SetPosition(i, centre + tilt * new Vector3(Mathf.Cos(ang0), 0, Mathf.Sin(ang0)) * 0.95f);
                }
                Vector3 knot = loop.GetPosition(0);
                for (int i = 0; i < RopePts; i++)
                {
                    float t = i / (float)(RopePts - 1);
                    var p = Vector3.Lerp(h, knot, t);
                    p += Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.12f;   // slight bow, still ends exactly on the loop
                    rope.SetPosition(i, p);
                }
                return;
            }
            if (target != lastTarget) { lastTarget = target; throwT = taming ? 1f : 0f; }
            throwT = Mathf.MoveTowards(throwT, 1f, Time.deltaTime * 4f);

            Vector3 a = Grip, neck = Neck(target);
            Vector3 b = Vector3.Lerp(a, neck, throwT);
            // the loop: big and open while thrown, then tight around the neck (ring perpendicular to the body)
            float petR = Mathf.Max(0.45f, target.Length * 0.16f);
            float r = Mathf.Lerp(petR * 3.2f, petR, throwT);
            var fwd = target.transform.forward;
            var right = Vector3.Cross(Vector3.up, fwd).normalized;
            if (right.sqrMagnitude < 1e-4f) right = Vector3.right;
            // knot = the ring point closest to the hand, so the rope always meets the loop
            var toHand = Vector3.ProjectOnPlane(a - b, fwd);
            float knotAng = toHand.sqrMagnitude > 1e-4f ? Mathf.Atan2(Vector3.Dot(toHand, Vector3.up), Vector3.Dot(toHand, right)) : Mathf.PI * 0.5f;
            float spinA = taming ? 0f : Time.time * 6f;
            loop.enabled = true;
            for (int i = 0; i < LoopPts; i++)
            {
                float ang = knotAng + i / (float)LoopPts * Mathf.PI * 2f + spinA;
                loop.SetPosition(i, b + (right * Mathf.Cos(ang) + Vector3.up * Mathf.Sin(ang)) * r);
            }
            Vector3 knotPt = loop.GetPosition(0);

            float dist = Vector3.Distance(a, knotPt);
            // slack while flying out, taut once it has caught the neck
            float sag = taming ? dist * 0.04f : dist * 0.18f * (1f - throwT * 0.6f);
            rope.enabled = true;
            var side = Vector3.Cross(knotPt - a, Vector3.up).normalized;
            for (int i = 0; i < RopePts; i++)
            {
                float t = i / (float)(RopePts - 1);
                var p = Vector3.Lerp(a, knotPt, t);
                float env = Mathf.Sin(t * Mathf.PI);   // zero at both ends: the rope stays attached to hand and loop
                p.y -= env * sag;
                p += side * Mathf.Sin(t * Mathf.PI * 2f + Time.time * 9f) * 0.08f * env * (1f - throwT);
                rope.SetPosition(i, p);
            }
        }
    }
}
