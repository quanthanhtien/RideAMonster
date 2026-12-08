using System.IO;
using UnityEngine;

namespace RideADino.EditorTools
{
    /// <summary>Captures the game camera + overlay UI to a PNG even when the editor window is unfocused.</summary>
    public static class PlayCapture
    {
        public static string Capture(string fileName, int w = 1280, int h = 720)
        {
            var cam = Camera.main;
            if (!cam) return "no camera";
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            var modes = new RenderMode[canvases.Length];
            for (int i = 0; i < canvases.Length; i++)
            {
                modes[i] = canvases[i].renderMode;
                if (canvases[i].isRootCanvas && modes[i] == RenderMode.ScreenSpaceOverlay)
                {
                    canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                    canvases[i].worldCamera = cam;
                    canvases[i].planeDistance = 1f;
                }
            }
            var rt = new RenderTexture(w, h, 24);
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = prev;
            for (int i = 0; i < canvases.Length; i++) if (canvases[i].isRootCanvas) canvases[i].renderMode = modes[i];
            Object.DestroyImmediate(rt);
            var dir = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "DevShots");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, fileName);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return path;
        }
    }
}
