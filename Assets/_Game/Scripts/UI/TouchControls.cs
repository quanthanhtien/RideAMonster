using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RideADino
{
    /// <summary>Floating joystick: appears where the left thumb touches.</summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform baseRect;
        public RectTransform knob;
        public float radius = 110f;
        Vector2 home;
        int pointerId = int.MinValue;

        void Start() { if (baseRect) home = baseRect.anchoredPosition; }

        public void OnPointerDown(PointerEventData e)
        {
            if (pointerId != int.MinValue) return;
            pointerId = e.pointerId;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)baseRect.parent, e.position, e.pressEventCamera, out var p);
            baseRect.anchoredPosition = p;
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointerId) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(baseRect, e.position, e.pressEventCamera, out var local);
            var v = Vector2.ClampMagnitude(local, radius);
            knob.anchoredPosition = v;
            if (InputHub.I) InputHub.I.JoystickMove = v / radius;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointerId) return;
            pointerId = int.MinValue;
            knob.anchoredPosition = Vector2.zero;
            baseRect.anchoredPosition = home;
            if (InputHub.I) InputHub.I.JoystickMove = Vector2.zero;
        }

        void OnDisable()
        {
            pointerId = int.MinValue;
            if (InputHub.I) InputHub.I.JoystickMove = Vector2.zero;
        }
    }

    /// <summary>Right-side swipe area that rotates the camera.</summary>
    public class TouchLookZone : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
    {
        public float sensitivity = 1f;
        int pointerId = int.MinValue;

        public void OnPointerDown(PointerEventData e) { if (pointerId == int.MinValue) pointerId = e.pointerId; }
        public void OnPointerUp(PointerEventData e) { if (e.pointerId == pointerId) pointerId = int.MinValue; }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointerId || !InputHub.I) return;
            float scale = 1080f / Mathf.Max(1, Screen.height);
            InputHub.I.TouchLookDelta += e.delta * scale * sensitivity;
        }
    }

    /// <summary>Button that reports press + hold to the InputHub (Jump / Balance).</summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public System.Action onDown;
        public System.Action<bool> onHold;
        Vector3 baseScale = Vector3.one;

        void Awake() { baseScale = transform.localScale; }

        public void OnPointerDown(PointerEventData e)
        {
            transform.localScale = baseScale * 0.92f;
            onDown?.Invoke();
            onHold?.Invoke(true);
        }

        public void OnPointerUp(PointerEventData e)
        {
            transform.localScale = baseScale;
            onHold?.Invoke(false);
        }
    }

    /// <summary>Keeps UI inside the device safe area (notches).</summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        Rect last;
        void Update()
        {
            var sa = Screen.safeArea;
            if (sa == last || Screen.width <= 0) return;
            last = sa;
            var rt = (RectTransform)transform;
            var min = sa.position; var max = sa.position + sa.size;
            min.x /= Screen.width; min.y /= Screen.height; max.x /= Screen.width; max.y /= Screen.height;
            rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
