using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RideADino
{
    /// <summary>Small factory for building the uGUI hierarchy from code with the ripped UI skin.</summary>
    public static class UIKit
    {
        public static UISkinSO Skin;
        /// <summary>All UI text is drawn a bit bigger (user: "cho text to lên").</summary>
        public static float TextScale = 1.15f;

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Anchor(this RectTransform rt, float minX, float minY, float maxX, float maxY, Vector2 pivot)
        {
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(maxX, maxY);
            rt.pivot = pivot;
            return rt;
        }

        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        public static Image Image(Transform parent, string name, Sprite sprite, Color color, bool raycast = false)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite ? sprite : Skin ? Skin.white : null;
            img.color = color;
            img.raycastTarget = raycast;
            if (sprite && sprite.border.sqrMagnitude > 0)
            {
                img.type = UnityEngine.UI.Image.Type.Sliced;
                // large-border art (e.g. the popup frame) gets its corners scaled down so small widgets don't warp
                float maxB = Mathf.Max(sprite.border.x + sprite.border.z, sprite.border.y + sprite.border.w);
                if (maxB > 120f) img.pixelsPerUnitMultiplier = maxB / 120f;
            }
            return img;
        }

        public static Image Panel(Transform parent, string name, Color? color = null)
        {
            var img = Image(parent, name, Skin ? Skin.panel : null, color ?? Color.white, true);
            return img;
        }

        public static Text Text(Transform parent, string name, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool outline = true)
        {
            var rt = Rect(parent, name);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Skin && Skin.font ? Skin.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = text;
            t.fontSize = Mathf.RoundToInt(size * TextScale);
            t.color = color;
            t.alignment = align;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (outline)
            {
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0, 0, 0, 0.75f);
                o.effectDistance = new Vector2(2, -2);
            }
            return t;
        }

        public static Button Button(Transform parent, string name, Sprite sprite, string label, int fontSize, UnityAction onClick, Color? tint = null)
        {
            var img = Image(parent, name, sprite ? sprite : Skin ? Skin.buttonGreen : null, tint ?? Color.white, true);
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.9f);
            b.colors = colors;
            if (onClick != null) b.onClick.AddListener(() => { AudioManager.I?.Play(SfxId.Click); onClick(); });
            if (label != null)
            {
                var t = Text(img.transform, "Label", label, fontSize, Color.white);
                t.rectTransform.Stretch(8, 4, 8, 4);
            }
            img.gameObject.AddComponent<ButtonPop>();
            return b;
        }

        public static Text Label(this Button b) => b.GetComponentInChildren<Text>();

        public static Image IconButton(Transform parent, string name, Sprite icon, string caption, UnityAction onClick, Vector2 size)
        {
            var b = Button(parent, name, Skin ? Skin.frameMoney : null, null, 0, onClick, new Color(0.1f, 0.12f, 0.2f, 0.55f));
            var rt = (RectTransform)b.transform;
            rt.sizeDelta = size;
            var ic = Image(b.transform, "Icon", icon, Color.white);
            ic.preserveAspect = true;
            ic.rectTransform.Stretch(size.x * 0.12f, size.y * 0.24f, size.x * 0.12f, size.y * 0.04f);
            if (!string.IsNullOrEmpty(caption))
            {
                var t = Text(b.transform, "Caption", caption, 20, Color.white);
                t.rectTransform.Anchor(0, 0, 1, 0, new Vector2(0.5f, 0)); t.rectTransform.sizeDelta = new Vector2(0, 28); t.rectTransform.anchoredPosition = new Vector2(0, 2);
            }
            return b.GetComponent<Image>();
        }

        public static (Image bg, Image fill) Bar(Transform parent, string name, Color fillColor)
        {
            var bg = Image(parent, name, Skin ? Skin.rounded : null, new Color(0.05f, 0.06f, 0.12f, 0.7f));
            var fill = Image(bg.transform, "Fill", Skin ? Skin.white : null, fillColor);
            fill.type = UnityEngine.UI.Image.Type.Filled;
            fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fill.fillAmount = 1;
            fill.rectTransform.Stretch(4, 4, 4, 4);
            return (bg, fill);
        }

        public static ScrollRect ScrollList(Transform parent, string name, bool grid, Vector2 cell, out RectTransform content)
        {
            var root = Rect(parent, name);
            var sr = root.gameObject.AddComponent<ScrollRect>();
            var vp = Rect(root, "Viewport").Stretch();
            vp.gameObject.AddComponent<RectMask2D>();
            var vimg = vp.gameObject.AddComponent<Image>(); vimg.color = new Color(0, 0, 0, 0.001f);
            content = Rect(vp, "Content");
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            if (grid)
            {
                var g = content.gameObject.AddComponent<GridLayoutGroup>();
                g.cellSize = cell; g.spacing = new Vector2(14, 14); g.padding = new RectOffset(12, 12, 12, 12);
                g.childAlignment = TextAnchor.UpperCenter;
            }
            else
            {
                var v = content.gameObject.AddComponent<VerticalLayoutGroup>();
                v.spacing = 12; v.padding = new RectOffset(12, 12, 12, 12);
                v.childForceExpandHeight = false; v.childControlHeight = false; v.childControlWidth = true; v.childForceExpandWidth = true;
            }
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = vp; sr.content = content; sr.horizontal = false; sr.scrollSensitivity = 30; sr.movementType = ScrollRect.MovementType.Clamped;
            return sr;
        }

        public static InputField Input(Transform parent, string name, string placeholder, UnityAction<string> onChange)
        {
            var bg = Image(parent, name, Skin ? Skin.rounded : null, new Color(1, 1, 1, 0.92f), true);
            var f = bg.gameObject.AddComponent<InputField>();
            var t = Text(bg.transform, "Text", "", 24, Color.black, TextAnchor.MiddleLeft, false);
            t.rectTransform.Stretch(14, 2, 14, 2);
            t.supportRichText = false;
            var ph = Text(bg.transform, "Placeholder", placeholder, 24, new Color(0, 0, 0, 0.45f), TextAnchor.MiddleLeft, false);
            ph.rectTransform.Stretch(14, 2, 14, 2);
            f.textComponent = t; f.placeholder = ph;
            if (onChange != null) f.onValueChanged.AddListener(onChange);
            return f;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        public static LayoutElement Layout(this Component c, float prefH, float prefW = -1)
        {
            var le = c.gameObject.GetComponent<LayoutElement>(); if (!le) le = c.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = prefH;
            if (prefW > 0) le.preferredWidth = prefW;
            return le;
        }
    }

    /// <summary>Tiny press feedback for buttons.</summary>
    public class ButtonPop : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler
    {
        Vector3 baseScale = Vector3.one;
        void Awake() { baseScale = transform.localScale; }
        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { transform.localScale = baseScale * 0.93f; }
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { transform.localScale = baseScale; }
    }
}
