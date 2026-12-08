using UnityEngine;

namespace RideADino
{
    /// <summary>
    /// The canyon centreline, shared by the map generator (geometry) and gameplay (pets, rider, herd).
    /// Two overlapping sine waves give long sweeping bends plus tighter wiggles, like the reference video.
    /// </summary>
    public static class TrackCurve
    {
        public const float StartZ = 36f;   // = MapGenerator.TrackStartZ
        public const float A1 = 46f, L1 = 560f;
        public const float A2 = 15f, L2 = 250f, P2 = 1.3f;

        public static float CenterX(float z)
        {
            if (z <= StartZ) return 0f;
            float d = z - StartZ;
            float ramp = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(d / 160f));
            return ramp * (A1 * Mathf.Sin(d / L1 * Mathf.PI * 2f) + A2 * (Mathf.Sin(d / L2 * Mathf.PI * 2f + P2) - Mathf.Sin(P2)));
        }

        /// <summary>dX/dZ of the centreline (for tangents).</summary>
        public static float Slope(float z) => (CenterX(z + 0.5f) - CenterX(z - 0.5f));
    }
}
