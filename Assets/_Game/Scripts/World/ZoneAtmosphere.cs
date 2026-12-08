using UnityEngine;

namespace RideADino
{
    /// <summary>
    /// Fades fog and the gradient sky to each zone's colours as the player moves along the canyon
    /// (pale haze in Green Hill, warm sand haze in the dunes, red smoke at Lava Ridge, night at Starry Night...).
    /// </summary>
    public class ZoneAtmosphere : MonoBehaviour
    {
        public Color[] horizon;      // per zone: fog colour and sky horizon
        public Color[] zenith;       // per zone: sky top colour
        public Color homeHorizon = new Color(0.56f, 0.86f, 0.94f);
        public Color homeZenith = new Color(0.22f, 0.52f, 0.76f);
        public float fadeSpeed = 0.6f;

        Material sky;
        Color curH, curZ;
        static readonly int HorizonId = Shader.PropertyToID("_Horizon");
        static readonly int ZenithId = Shader.PropertyToID("_Zenith");
        static readonly int GroundId = Shader.PropertyToID("_Ground");

        void Start()
        {
            // work on a runtime copy so the sky asset isn't modified in the editor
            if (RenderSettings.skybox && RenderSettings.skybox.HasProperty(HorizonId))
            {
                sky = new Material(RenderSettings.skybox);
                RenderSettings.skybox = sky;
            }
            curH = homeHorizon; curZ = homeZenith;
            Apply();
        }

        void Update()
        {
            var map = WorldMap.I;
            var p = PlayerController.I;
            if (!map || !p || horizon == null || horizon.Length == 0) return;
            float z = p.transform.position.z;
            Color th = homeHorizon, tz = homeZenith;
            if (z > map.trackStartZ)
            {
                int zi = Mathf.Clamp(map.ZoneIndexAt(z), 0, horizon.Length - 1);
                th = horizon[zi]; tz = zenith[Mathf.Min(zi, zenith.Length - 1)];
            }
            float k = 1f - Mathf.Exp(-fadeSpeed * Time.deltaTime);
            // no fog around the ranch (only the camera's far clip limits the view); fog only on the catching track
            bool home = z < map.startLineZ + 2f;
            float fs = home ? 400f : 35f, fe = home ? 500f : 175f;   // longer view (user)
            var cam = Camera.main;
            if (cam) cam.farClipPlane = home ? 450f : 200f;           // the whole ranch bowl stays visible at home
            float kf = home ? 1f : 1f - Mathf.Exp(-4f * Time.deltaTime);   // fog rolls in within ~1 s on the track
            RenderSettings.fogStartDistance = Mathf.Lerp(RenderSettings.fogStartDistance, fs, kf);
            RenderSettings.fogEndDistance = Mathf.Lerp(RenderSettings.fogEndDistance, fe, kf);
            curH = Color.Lerp(curH, th, k);
            curZ = Color.Lerp(curZ, tz, k);
            Apply();
        }

        void Apply()
        {
            RenderSettings.fogColor = curH;
            if (sky)
            {
                sky.SetColor(HorizonId, curH);
                sky.SetColor(ZenithId, curZ);
                sky.SetColor(GroundId, curH * 0.97f);
            }
        }
    }
}
