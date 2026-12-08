using System.IO;
using UnityEditor;
using UnityEngine;

namespace RideADino.EditorTools
{
    /// <summary>Renders a quick preview PNG from an arbitrary viewpoint (used while building levels).</summary>
    public static class DevShots
    {
        public static string Shot(Vector3 pos, Vector3 lookAt, string fileName, int w = 960, int h = 540, float fov = 60f)
        {
            var go = new GameObject("__DevShotCam");
            try
            {
                var cam = go.AddComponent<Camera>();
                cam.transform.position = pos;
                cam.transform.LookAt(lookAt);
                cam.fieldOfView = fov;
                cam.farClipPlane = 3000f;
                cam.clearFlags = CameraClearFlags.Skybox;
                var rt = new RenderTexture(w, h, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                Object.DestroyImmediate(rt);
                var dir = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "DevShots");
                Directory.CreateDirectory(dir);
                var path = Path.Combine(dir, fileName);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                return path;
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
