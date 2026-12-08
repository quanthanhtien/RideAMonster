using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RideADino.EditorTools
{
    /// <summary>
    /// Environment props taken from the ripped games (Steal-Escape, Steal-Eggs, Ride-Dinos) instead of
    /// hand-made blocks. Each kind maps to real meshes + their original Roblox-style lego materials.
    /// Placements are merged per chunk per material by <see cref="Bake"/>.
    /// </summary>
    public static class EnvProps
    {
        const string SE = "Assets/_Game/Ripped/StealEscape";
        const string SEM = "Assets/_Game/Ripped/StealEggs";
        const string RD = "Assets/_Game/Ripped/RideDinos";

        public class Def
        {
            public string mesh; public string[] mats; public float height; public float pitch;
            public Mesh Mesh; public Material[] Mats; public float scale;
        }

        static readonly Dictionary<string, Def[]> Kinds = new Dictionary<string, Def[]>
        {
            { "tree", new[] { D(SE + "/Mesh/SM_Map1Tree_1.asset", 7.5f, SE + "/Material/M_Texture.mat"), D(SE + "/Mesh/SM_Map1Tree_3.asset", 8.5f, SE + "/Material/M_Texture.mat") } },
            { "grass", new[] { D(SE + "/Mesh/SM_Map1Grass.asset", 1.1f, SE + "/Material/M_Texture.mat"), D(SE + "/Mesh/SM_Map1Grass_1.asset", 1.0f, SE + "/Material/M_Texture.mat"),
                               D(SE + "/Mesh/SM_Grass_1.asset", 0.9f, SE + "/Material/M_Texture.mat"), D(SE + "/Mesh/SM_Grass_2.asset", 0.8f, SE + "/Material/M_Texture.mat") } },
            { "bush", new[] { D(RD + "/Mesh/Bush_06.asset", 2.2f, RD + "/Material/LeafGreen_07.mat", RD + "/Material/LeafGreen_08.mat", RD + "/Material/LeafGreen_09.mat"),
                              D(SE + "/Mesh/SM_Map1Grass.asset", 1.6f, SE + "/Material/M_Texture.mat") } },
            { "rock", new[] { D(SEM + "/Mesh/M2_Rock_Mesh_01.asset", 1.8f, SEM + "/Material/M_VertexColor.mat"), D(SEM + "/Mesh/M2_Rock_Mesh_02.asset", 2.0f, SEM + "/Material/M_VertexColor.mat"),
                              D(SEM + "/Mesh/M2_Rock_Mesh_03.asset", 2.4f, SEM + "/Material/M_VertexColor.mat"), D(SEM + "/Mesh/M2_Rock_Mesh_05.asset", 1.6f, SEM + "/Material/M_VertexColor.mat") } },
            { "cactus", new[] { D(SEM + "/Mesh/M2_Cactus_Mesh_01.asset", 5f, SEM + "/Material/M_VertexColor.mat"), D(SEM + "/Mesh/M2_Cactus_Mesh_02.asset", 4.5f, SEM + "/Material/M_VertexColor.mat"),
                                D(SEM + "/Mesh/M2_Cactus_Mesh_04.asset", 5.5f, SEM + "/Material/M_VertexColor.mat") } },
            { "bone", new[] { D(SEM + "/Mesh/M2_Bones_Mesh_01.asset", 2.6f, SEM + "/Material/M_VertexColor.mat"), D(SEM + "/Mesh/M2_Bones_Mesh_02.asset", 1.8f, SEM + "/Material/M_VertexColor.mat"),
                              D(SEM + "/Mesh/M2_Bones_Mesh_04.asset", 2.6f, SEM + "/Material/M_VertexColor.mat") } },
            { "dryplant", new[] { D(SEM + "/Mesh/M2_DryPlant_Mesh_01.asset", 3.5f, SEM + "/Material/M_VertexColor.mat"), D(SEM + "/Mesh/M2_DryPlant_Mesh_04.asset", 2.5f, SEM + "/Material/M_VertexColor.mat") } },
            { "dryplantSmall", new[] { D(SEM + "/Mesh/M2_DryPlant_Mesh_01.asset", 1.1f, SEM + "/Material/M_VertexColor.mat"), D(SEM + "/Mesh/M2_DryPlant_Mesh_04.asset", 0.8f, SEM + "/Material/M_VertexColor.mat") } },
            { "deadtree", new[] { D(SE + "/Mesh/SM_TreeDry.asset", 7f, SE + "/Material/M_Base_5 6.mat") } },
            { "coral", new[] { D(SEM + "/Mesh/Coral_1.asset", 4f, SEM + "/Material/M_VertexColor.mat") } },
            { "crystal", new[] { D(SEM + "/Mesh/Crystal.asset", 3.5f, SEM + "/Material/M_VertexColor.mat") } },
            { "mountain", new[] { D(SE + "/Mesh/SM_Mountain_1.asset", 16f, SE + "/Material/M_Green_2 2.mat") } },
            { "mountainBrown", new[] { D(SE + "/Mesh/SM_Mountain_1.017.asset", 15f, SE + "/Material/M_Brown_1 2_0.mat") } },
            { "cloud", new[] { D(SE + "/Mesh/SM_Cloud.asset", 6f, SE + "/Material/No Name.mat") } },
        };

        static Def D(string mesh, float h, params string[] mats) => new Def { mesh = mesh, height = h, mats = mats };

        static bool loaded;
        public static void Load()
        {
            foreach (var kv in Kinds)
                foreach (var d in kv.Value)
                {
                    d.Mesh = AssetDatabase.LoadAssetAtPath<Mesh>(d.mesh);
                    d.Mats = new Material[d.mats.Length];
                    for (int i = 0; i < d.mats.Length; i++) d.Mats[i] = AssetDatabase.LoadAssetAtPath<Material>(d.mats[i]);
                    if (d.Mesh) d.scale = d.height / Mathf.Max(0.01f, d.Mesh.bounds.size.y);
                    if (!d.Mesh) Debug.LogWarning("EnvProps: missing mesh " + d.mesh);
                }
            loaded = true;
        }

        public static bool Has(string kind) => Kinds.ContainsKey(kind);

        /// <summary>An inactive GameObject of that prop kind (first mesh), about <paramref name="height"/> m tall, for runtime cloning.</summary>
        public static GameObject MakeTemplate(string kind, Transform parent, float height)
        {
            if (!loaded) Load();
            if (!Kinds.TryGetValue(kind, out var defs) || defs.Length == 0 || !defs[0].Mesh) return null;
            var d = defs[0];
            var go = new GameObject(kind);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = d.Mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = d.Mats;
            go.transform.localScale = Vector3.one * d.scale * (height / Mathf.Max(0.01f, d.height));
            go.SetActive(false);
            return go;
        }

        public struct Placement { public Def def; public Matrix4x4 m; }

        /// <summary>Adds one prop of the given kind standing on <paramref name="ground"/>.</summary>
        public static bool Add(List<Placement> list, string kind, Vector3 ground, System.Random r, float sizeMul = 1f)
        {
            if (!loaded) Load();
            if (!Kinds.TryGetValue(kind, out var defs)) return false;
            var d = defs[r.Next(defs.Length)];
            if (!d.Mesh) return false;
            float s = d.scale * sizeMul * (0.8f + (float)r.NextDouble() * 0.45f);
            var rot = Quaternion.Euler(0, (float)r.NextDouble() * 360f, 0);
            // sit the mesh's lowest point on the ground
            var b = d.Mesh.bounds;
            var pivotOff = rot * new Vector3(-b.center.x, -b.min.y, -b.center.z) * s;
            list.Add(new Placement { def = d, m = Matrix4x4.TRS(ground + pivotOff, rot, Vector3.one * s) });
            return true;
        }

        /// <summary>Merges placements under <paramref name="parent"/> into one renderer per material.</summary>
        public static void Bake(GameObject parent, List<Placement> list, MeshContainer container, bool castShadows = true)
        {
            if (list.Count == 0) return;
            var groups = new Dictionary<string, (Material mat, List<CombineInstance> ci)>();
            Matrix4x4 toLocal = parent.transform.worldToLocalMatrix;
            foreach (var p in list)
            {
                var mesh = p.def.Mesh;
                for (int sm = 0; sm < mesh.subMeshCount; sm++)
                {
                    var mat = p.def.Mats[Mathf.Min(sm, p.def.Mats.Length - 1)];
                    if (!mat) continue;
                    // group by material and vertex layout so CombineMeshes keeps colors/uvs intact
                    string key = mat.GetInstanceID() + "_" + (mesh.uv.Length > 0) + (mesh.colors32.Length > 0);
                    if (!groups.TryGetValue(key, out var g)) { g = (mat, new List<CombineInstance>()); groups[key] = g; }
                    g.ci.Add(new CombineInstance { mesh = mesh, subMeshIndex = sm, transform = toLocal * p.m });
                }
            }
            int idx = 0;
            foreach (var kv in groups)
            {
                var combined = new Mesh { name = parent.name + "_env" + idx++, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                combined.CombineMeshes(kv.Value.ci.ToArray(), true, true);
                combined.RecalculateBounds();
                if (container) AssetDatabase.AddObjectToAsset(combined, container);
                var go = new GameObject(combined.name);
                go.transform.SetParent(parent.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = combined;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = kv.Value.mat;
                mr.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                go.isStatic = true;
            }
        }

        /// <summary>Lays every prop kind out in a row for a screenshot check.</summary>
        public static GameObject Preview(Vector3 origin)
        {
            Load();
            var root = new GameObject("__EnvPreview");
            root.transform.position = origin;
            float x = 0;
            var r = new System.Random(3);
            foreach (var kv in Kinds)
            {
                if (kv.Key.StartsWith("mountain") || kv.Key == "cloud") continue;
                foreach (var d in kv.Value)
                {
                    var l = new List<Placement>();
                    var tmp = new Dictionary<string, Def[]>();
                    float s = d.scale;
                    var b = d.Mesh ? d.Mesh.bounds : new Bounds();
                    l.Add(new Placement { def = d, m = Matrix4x4.TRS(origin + new Vector3(x, 0, 0) + new Vector3(-b.center.x, -b.min.y, -b.center.z) * s, Quaternion.identity, Vector3.one * s) });
                    var g = new GameObject(kv.Key); g.transform.SetParent(root.transform, false);
                    if (d.Mesh) Bake(g, l, null);
                    x += Mathf.Max(3f, d.Mesh ? b.size.x * s + 1.5f : 3f);
                }
            }
            return root;
        }
    }
}
