using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    /// <summary>Base for anything the player can approach and interact with (machine, pen, shop, travel).</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();

        public float radius = 4f;
        public Vector3 labelOffset = new Vector3(0, 4.5f, 0);
        protected WorldLabel label;

        public abstract string Prompt { get; }
        public virtual string LabelText => "";
        /// <summary>Font size of the floating label above the station.</summary>
        protected virtual int LabelSize => 26;
        public virtual bool Available => true;
        public abstract void Interact();

        protected virtual void OnEnable() { All.Add(this); }
        protected virtual void OnDisable() { All.Remove(this); }

        protected virtual void Start()
        {
            if (WorldLabels.I) label = WorldLabels.I.Add(transform, labelOffset, LabelText, Color.white, 45f, LabelSize);
            if (GameManager.I) GameManager.I.OnChanged += RefreshLabel;
            RefreshLabel();
        }

        protected virtual void OnDestroy() { if (GameManager.I) GameManager.I.OnChanged -= RefreshLabel; }

        public void RefreshLabel() { if (label != null) label.Text = LabelText; }

        public static Interactable Nearest(Vector3 pos)
        {
            Interactable best = null;
            float bd = float.MaxValue;
            foreach (var i in All)
            {
                if (!i.Available) continue;
                var d = i.transform.position - pos; d.y *= 0.3f;
                float m = d.magnitude;
                if (m < i.radius && m < bd) { bd = m; best = i; }
            }
            return best;
        }
    }
}
