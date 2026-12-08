using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RideADino
{
    public class WorldLabel
    {
        public Transform target;
        public Vector3 offset;
        public float maxDistance;
        public bool Visible = true;
        public float Scale = 1f;
        public Text text;
        public int baseSize;
        string cached;

        public string Text
        {
            get => cached;
            set { if (cached == value) return; cached = value; if (text) text.text = value; }
        }
    }

    /// <summary>Screen-space labels that follow world objects (dino names, stations, gates).</summary>
    public class WorldLabels : MonoBehaviour
    {
        public static WorldLabels I { get; private set; }
        readonly List<WorldLabel> labels = new List<WorldLabel>();
        RectTransform root;
        Camera cam;

        void Awake() { I = this; root = (RectTransform)transform; }

        public WorldLabel Add(Transform target, Vector3 offset, string text, Color color, float maxDistance, int size)
        {
            var t = UIKit.Text(transform, "WL", text, size, color);
            t.rectTransform.sizeDelta = new Vector2(420, 120);
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var l = new WorldLabel { target = target, offset = offset, maxDistance = maxDistance, text = t, baseSize = size };
            l.Text = text;
            labels.Add(l);
            return l;
        }

        public void Remove(WorldLabel l)
        {
            if (l == null) return;
            labels.Remove(l);
            if (l.text) Destroy(l.text.gameObject);
        }

        void LateUpdate()
        {
            if (!cam) cam = Camera.main;
            if (!cam) return;
            Vector3 cp = cam.transform.position;
            for (int i = labels.Count - 1; i >= 0; i--)
            {
                var l = labels[i];
                if (!l.target) { if (l.text) Destroy(l.text.gameObject); labels.RemoveAt(i); continue; }
                Vector3 wp = l.target.position + l.offset;
                float dist = Vector3.Distance(cp, wp);
                Vector3 sp = cam.WorldToScreenPoint(wp);
                bool show = l.Visible && l.target.gameObject.activeInHierarchy && sp.z > 0 && dist < l.maxDistance;
                if (l.text.enabled != show) l.text.enabled = show;
                if (!show) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out var local);
                l.text.rectTransform.anchoredPosition = local;
                float s = Mathf.Clamp(14f / Mathf.Max(dist, 1f), 0.55f, 1.15f) * l.Scale;
                l.text.rectTransform.localScale = Vector3.one * s;
            }
        }
    }
}
