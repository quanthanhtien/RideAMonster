using UnityEngine;

namespace RideADino
{
    /// <summary>
    /// Shows the pet the player is holding (selected in the inventory hotbar) lifted over their head
    /// at home, using the character's two-handed Carry animation. Walk into your pen to place it.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PetCarry : MonoBehaviour
    {
        public float holdHeight = 2.55f;    // lifted over the head with both arms, like the video
        public float holdForward = 0.05f;
        public float holdLength = 1.45f;    // carried model length in metres

        PlayerController p;
        Transform holder, model;
        string shownId;
        float bob;
        static readonly int Carry2 = Animator.StringToHash("Carry2");
        bool hasCarry;
        Transform lArm, rArm, lFore, rFore;
        float armBlend;
        int fitFrames;

        void Start()
        {
            p = GetComponent<PlayerController>();
            holder = new GameObject("CarryHolder").transform;
            holder.SetParent(transform, false);
            holder.localPosition = new Vector3(0, holdHeight, holdForward);
            holder.localRotation = Quaternion.Euler(0, 90f, 0);   // carried sideways across the arms
            foreach (var t in p.model.GetComponentsInChildren<Transform>())
            {
                if (t.name == "LeftArm") lArm = t;
                else if (t.name == "RightArm") rArm = t;
                else if (t.name == "LeftForeArm") lFore = t;
                else if (t.name == "RightForeArm") rFore = t;
            }
            if (p.animator) foreach (var prm in p.animator.parameters) if (prm.nameHash == Carry2) hasCarry = true;
        }

        void LateUpdate()
        {
            var g = GameManager.I;
            if (!g || !p) return;
            bool home = !RunController.I || RunController.I.State == RunState.Home;
            var held = home && p.Mode == PlayerMode.Free ? g.Held : null;
            // auto-pick the first carried pet when you get home with catches
            if (home && held == null && !g.HandsPutAway && g.Data.securedCatches.Count > 0 && string.IsNullOrEmpty(g.HeldInstanceId) && p.Mode == PlayerMode.Free)
            {
                g.Hold(g.Data.securedCatches[0]);
                held = g.Held;
            }
            string id = held != null ? held.instanceId : null;
            if (id != shownId)
            {
                shownId = id;
                if (model) Destroy(model.gameObject);
                model = null;
                if (held != null)
                {
                    var cfg = g.database.GetDino(held.dinoId);
                    if (cfg && cfg.prefab)
                    {
                        model = DinoFactory.CreateModel(cfg, held.variant, holder, holdLength / Mathf.Max(0.1f, cfg.modelLength));
                        foreach (var a in model.GetComponentsInChildren<Animator>()) a.applyRootMotion = false;
                        foreach (var sm in model.GetComponentsInChildren<SkinnedMeshRenderer>()) sm.updateWhenOffscreen = true;   // exact skinned bounds
                        fitFrames = 3;   // re-centre once the idle anim has posed it (flying idles lift the body)
                    }
                }
                // the ripped Carry2 clip doesn't pose this rig, so arms are posed procedurally instead
            }
            if (model && fitFrames > 0 && --fitFrames == 0)
            {
                var b = model.gameObject.RendererBounds();
                var hp = holder.position;
                model.position += new Vector3(hp.x - b.center.x, hp.y - b.min.y, hp.z - b.center.z);
            }
            if (model)
            {
                bob += Time.deltaTime * 6f;
                holder.localPosition = new Vector3(0, holdHeight + Mathf.Sin(bob) * 0.03f, holdForward);
            }
            armBlend = Mathf.MoveTowards(armBlend, model ? 1f : 0f, Time.deltaTime * 6f);
            // both arms raised straight up holding the pet over the head
            if (armBlend > 0f)
            {
                RaiseArm(lArm, lFore, -1f);
                RaiseArm(rArm, rFore, 1f);
            }
        }

        void RaiseArm(Transform upper, Transform fore, float side)
        {
            if (!upper) return;
            // aim the upper arm up and slightly outward, then keep the forearm straight
            Vector3 dir = (Vector3.up * 1f + transform.right * side * 0.18f).normalized;
            Transform child = fore ? fore : (upper.childCount > 0 ? upper.GetChild(0) : null);
            if (child)
            {
                Vector3 cur = (child.position - upper.position).normalized;
                var full = Quaternion.FromToRotation(cur, dir) * upper.rotation;
                upper.rotation = Quaternion.Slerp(upper.rotation, full, armBlend);
                if (fore && fore.childCount > 0)
                {
                    Vector3 cur2 = (fore.GetChild(0).position - fore.position).normalized;
                    fore.rotation = Quaternion.Slerp(fore.rotation, Quaternion.FromToRotation(cur2, dir) * fore.rotation, armBlend);
                }
            }
        }
    }
}
