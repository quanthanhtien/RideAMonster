using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    /// <summary>
    /// Plays the two Mixamo clips from Assets/_Game/Anim on the player's (generic, prefix-less) rig:
    ///  - "Nhảy Khỏi Monster": full body, looped while you're in the air after jumping off a monster;
    ///  - "Ném dây": upper body only (spine and up), played once when you dive / throw the lasso at a monster.
    /// The clips are sampled on hidden copies of their own skeleton and the local rotations are copied by bone name
    /// ("mixamorig:LeftArm" -> "LeftArm"), blended in and out over the Animator pose.
    /// </summary>
    [DefaultExecutionOrder(200)]   // after PlayerController's sitting pose
    public class PlayerClipAnim : MonoBehaviour
    {
        public GameObject jumpRig, throwRig;
        public AnimationClip jumpClip, throwClip;
        public float throwSpeed = 1.6f;

        class Track
        {
            public GameObject rig; public AnimationClip clip;
            public readonly List<(Transform src, Transform dst)> pairs = new List<(Transform, Transform)>();
        }
        Track jump, thrw, swing;
        float jumpW, jumpT, throwT = -1f, swingW;
        public float swingPoseTime = 0.7f;   // frame of the throw clip with the hand up over the head
        bool wasDiving;
        PlayerController P;

        void Start()
        {
            P = GetComponent<PlayerController>();
            if (!P || !P.model) { enabled = false; return; }
            var dst = new Dictionary<string, Transform>();
            Transform spine = null, rShoulder = null;
            foreach (var t in P.model.GetComponentsInChildren<Transform>(true)) { dst[t.name] = t; if (t.name == "Spine") spine = t; if (t.name == "RightShoulder") rShoulder = t; }
            jump = Make(jumpRig, jumpClip, dst, null);
            thrw = Make(throwRig, throwClip, dst, spine);   // upper body only
            if (rShoulder) swing = Make(throwRig, throwClip, dst, rShoulder);   // right arm only: holds the lasso up while it swings
        }

        Track Make(GameObject prefab, AnimationClip clip, Dictionary<string, Transform> dst, Transform onlyUnder)
        {
            if (!prefab || !clip) return null;
            var tr = new Track { clip = clip, rig = Instantiate(prefab) };
            tr.rig.name = "_ClipRig_" + clip.name;
            tr.rig.transform.position = new Vector3(0, -500, 0);
            foreach (var r in tr.rig.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            foreach (var a in tr.rig.GetComponentsInChildren<Animator>(true)) a.enabled = false;
            foreach (var s in tr.rig.GetComponentsInChildren<Transform>(true))
            {
                string n = s.name; int c = n.LastIndexOf(':'); if (c >= 0) n = n.Substring(c + 1);
                if (!dst.TryGetValue(n, out var d) || n == "Hips" && onlyUnder) continue;
                if (onlyUnder && !(d == onlyUnder || d.IsChildOf(onlyUnder))) continue;
                tr.pairs.Add((s, d));
            }
            return tr;
        }

        static void Apply(Track tr, float time, float w)
        {
            if (tr == null || w <= 0.001f) return;
            tr.clip.SampleAnimation(tr.rig, time);
            foreach (var (s, d) in tr.pairs) d.localRotation = Quaternion.Slerp(d.localRotation, s.localRotation, w);
        }

        void LateUpdate()
        {
            var rc = RunController.I;
            float dt = Time.deltaTime;
            bool air = rc && rc.State == RunState.Airborne;
            bool diving = rc && rc.Diving;

            // jump off a monster: looping air pose while flying (not during the slam dive)
            jumpW = Mathf.MoveTowards(jumpW, air && !diving ? 1f : 0f, dt * 6f);
            if (jumpW > 0f && jump != null)
            {
                jumpT = Mathf.Repeat(jumpT + dt, jump.clip.length);
                Apply(jump, jumpT, jumpW);
            }
            else jumpT = 0f;

            // swinging the lasso over your head during a run: right arm raised (not while taming, diving or throwing)
            bool swingOn = rc && rc.IsBusy && rc.State != RunState.Down && !rc.Capturing && !diving && throwT < 0f;
            swingW = Mathf.MoveTowards(swingW, swingOn ? 1f : 0f, dt * 5f);
            if (swing != null) Apply(swing, swingPoseTime, swingW);

            // lasso throw: once, on the upper body, when the dive at a monster starts
            if (diving && !wasDiving) throwT = 0f;
            wasDiving = diving;
            if (throwT >= 0f && thrw != null)
            {
                throwT += dt * throwSpeed;
                float len = thrw.clip.length;
                if (throwT >= len) throwT = -1f;
                else
                {
                    float w = Mathf.Clamp01(throwT / 0.1f) * Mathf.Clamp01((len - throwT) / 0.25f);
                    Apply(thrw, throwT, w);
                }
            }
        }

        void OnDestroy()
        {
            if (jump != null && jump.rig) Destroy(jump.rig);
            if (thrw != null && thrw.rig) Destroy(thrw.rig);
            if (swing != null && swing.rig) Destroy(swing.rig);
        }
    }
}
