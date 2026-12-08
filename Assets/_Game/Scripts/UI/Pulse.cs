using UnityEngine;

namespace RideADino
{
    /// <summary>Gentle scale pulse to make a button stand out (Revive).</summary>
    public class Pulse : MonoBehaviour
    {
        public float amount = 0.07f, speed = 5f;
        Vector3 baseScale;
        void Awake() { baseScale = transform.localScale; }
        void Update() { transform.localScale = baseScale * (1f + Mathf.Sin(Time.unscaledTime * speed) * amount); }
    }
}
