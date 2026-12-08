using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace RideADino.EditorTools
{
    /// <summary>
    /// The ripped map paints thousands of SM_Cube blocks at runtime through a script whose code was lost.
    /// Its serialized data (solidColor, lego detail texture, transparency) survived in the scene YAML,
    /// so we read it back and bake real materials onto the renderers.
    /// </summary>
    public static class ProbloxMaterialRestorer
    {
        const string PartScriptGuid = "91ce8a9c682a3f8bb6ca2a6d1df21278";
        const string MatFolder = "Assets/_Game/Materials/Blocks";

        struct PartData
        {
            public Color color;
            public bool transparent;
            public string legoGuid;
            public bool lego;
            public float legoTiling;
        }

        public static string Restore(string sceneAssetPath, UnityEngine.SceneManagement.Scene scene)
        {
            var text = File.ReadAllText(sceneAssetPath);
            var parts = new Dictionary<ulong, PartData>();
            var docRe = new Regex(@"--- !u!114 &(-?\d+)\nMonoBehaviour:\n(.*?)(?=\n--- !u!|\z)", RegexOptions.Singleline);
            foreach (Match m in docRe.Matches(text))
            {
                var body = m.Groups[2].Value;
                if (!body.Contains(PartScriptGuid)) continue;
                var go = Regex.Match(body, @"m_GameObject: \{fileID: (-?\d+)\}");
                var col = Regex.Match(body, @"solidColor: \{r: ([^,]+), g: ([^,]+), b: ([^,]+), a: ([^}]+)\}");
                if (!go.Success || !col.Success) continue;
                var p = new PartData
                {
                    color = new Color(F(col.Groups[1].Value), F(col.Groups[2].Value), F(col.Groups[3].Value), F(col.Groups[4].Value)),
                    transparent = Regex.IsMatch(body, @"isTransparent: 1"),
                    lego = Regex.IsMatch(body, @"isLegoDetail: 1"),
                    legoTiling = 1f
                };
                var lt = Regex.Match(body, @"legoTiling: ([0-9.]+)");
                if (lt.Success) p.legoTiling = F(lt.Groups[1].Value);
                var lg = Regex.Match(body, @"legoDetailTexture: \{fileID: \d+, guid: (\w{32})");
                if (lg.Success) p.legoGuid = lg.Groups[1].Value;
                parts[(ulong)long.Parse(go.Groups[1].Value)] = p;
            }

            Directory.CreateDirectory(MatFolder);
            var cache = new Dictionary<string, Material>();
            var opaque = Shader.Find("RideADino/BlockLit");
            var transparentShader = Shader.Find("RideADino/BlockLitTransparent");
            int fixedCount = 0, fallback = 0;
            Material grey = GetMat(cache, "fallback_grey", opaque, new Color(0.72f, 0.72f, 0.72f, 1), null, 1);

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer) continue;
                    var mats = r.sharedMaterials;
                    bool hasNull = mats.Length == 0;
                    for (int i = 0; i < mats.Length; i++) if (mats[i] == null) hasNull = true;
                    if (!hasNull) continue;

                    var id = GlobalObjectId.GetGlobalObjectIdSlow(r.gameObject).targetObjectId;
                    Material mat;
                    if (parts.TryGetValue(id, out var pd))
                    {
                        Texture lego = null;
                        if (pd.lego && !string.IsNullOrEmpty(pd.legoGuid))
                            lego = AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GUIDToAssetPath(pd.legoGuid));
                        var key = ColorUtility.ToHtmlStringRGBA(pd.color) + (pd.transparent ? "_T" : "") + (lego ? "_L" : "");
                        mat = GetMat(cache, key, pd.transparent ? transparentShader : opaque, pd.color, lego, pd.legoTiling);
                        fixedCount++;
                    }
                    else
                    {
                        mat = grey;
                        fallback++;
                    }
                    if (mats.Length == 0) mats = new Material[1];
                    for (int i = 0; i < mats.Length; i++) if (mats[i] == null) mats[i] = mat;
                    r.sharedMaterials = mats;
                }
            }
            AssetDatabase.SaveAssets();
            return $"parts={parts.Count} fixed={fixedCount} fallback={fallback} materials={cache.Count}";
        }

        static Material GetMat(Dictionary<string, Material> cache, string key, Shader shader, Color c, Texture lego, float tiling)
        {
            if (cache.TryGetValue(key, out var m)) return m;
            var path = $"{MatFolder}/Block_{key}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            m.SetColor("_BaseColor", c);
            m.SetTexture("_BaseMap", lego);
            m.SetTextureScale("_BaseMap", Vector2.one * Mathf.Max(0.01f, tiling));
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            cache[key] = m;
            return m;
        }

        static float F(string s) => float.Parse(s.Trim(), CultureInfo.InvariantCulture);
    }
}
