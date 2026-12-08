using System.IO;
using UnityEditor;
using UnityEngine;

namespace RideADino.EditorTools
{
    /// <summary>
    /// Renders a 3/4 portrait of a monster prefab into a transparent PNG sprite (for monsters the rip has no icon for).
    /// </summary>
    public static class MonsterIconRenderer
    {
        const string Dir = "Assets/_Game/Art/Icons/Monsters";

        public static Sprite Render(GameObject prefab, string name, int size = 256)
        {
            if (!prefab) return null;
            if (!Directory.Exists(Dir)) Directory.CreateDirectory(Dir);
            string path = $"{Dir}/{name}.png";

            var root = new GameObject("__IconRig");
            root.transform.position = new Vector3(0, -2000, 0);
            var inst = (GameObject)Object.Instantiate(prefab, root.transform);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.Euler(0, 145f, 0);   // 3/4 view facing the camera
            var b = new Bounds(inst.transform.position, Vector3.zero); bool any = false;
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                Bounds rb;
                if (r is SkinnedMeshRenderer sm && sm.sharedMesh) { var m = new Mesh(); sm.BakeMesh(m, true); rb = TransformBounds(sm.transform.localToWorldMatrix, m.bounds); Object.DestroyImmediate(m); }
                else rb = r.bounds;
                if (!any) { b = rb; any = true; } else b.Encapsulate(rb);
            }

            var camGo = new GameObject("IconCam");
            camGo.transform.SetParent(root.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0, 0, 0, 0);
            cam.orthographic = true;
            float ext = Mathf.Max(b.extents.x, b.extents.y, b.extents.z);
            cam.orthographicSize = Mathf.Max(b.extents.y, Mathf.Max(b.extents.x, b.extents.z) * 0.8f) * 1.08f;
            cam.transform.position = b.center + new Vector3(0, ext * 0.25f, -ext * 4f);
            cam.transform.LookAt(b.center);
            cam.nearClipPlane = 0.01f; cam.farClipPlane = ext * 10f;
            var lightGo = new GameObject("IconLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.rotation = Quaternion.Euler(40, -30, 0);
            var l = lightGo.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.3f;

            var rt = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, size, size), 0, 0); tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(root);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.alphaIsTransparency = true; ti.mipmapEnabled = false;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Bounds TransformBounds(Matrix4x4 m, Bounds lb)
        {
            var c = m.MultiplyPoint3x4(lb.center);
            var e = lb.extents;
            var ax = m.MultiplyVector(new Vector3(e.x, 0, 0)); var ay = m.MultiplyVector(new Vector3(0, e.y, 0)); var az = m.MultiplyVector(new Vector3(0, 0, e.z));
            var ext = new Vector3(Mathf.Abs(ax.x) + Mathf.Abs(ay.x) + Mathf.Abs(az.x), Mathf.Abs(ax.y) + Mathf.Abs(ay.y) + Mathf.Abs(az.y), Mathf.Abs(ax.z) + Mathf.Abs(ay.z) + Mathf.Abs(az.z));
            return new Bounds(c, ext * 2f);
        }
    }
}
