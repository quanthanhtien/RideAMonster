using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RideADino.EditorTools
{
    /// <summary>
    /// Procedurally builds the lego-style world: a wide home plaza, a START ZONE pad, and a long, gently
    /// curving canyon split into biomes. Checkerboard brick ground, stepped terrace cliffs on both sides,
    /// blocky biome props. Geometry is merged per 20 m chunk and per material for mobile performance.
    /// </summary>
    public static class MapGenerator
    {
        public const float HomeZMin = -45f, HomeZMax = 22f, HomeHalfX = 95f;
        public const float StartPadZ = 28f;
        /// <summary>The catching track sits this much lower than the ranch + START ZONE (a ledge, like the original).</summary>
        public const float TrackDrop = 3f;   // half the old distance from the pens
        public const float TrackStartZ = 36f;
        public const float ZoneLength = 500f;
        public const float HalfWidth = 32f;
        public const float ChunkLen = 20f;
        const string MeshAsset = "Assets/_Game/Generated/WorldMeshes.asset";
        const string MatDir = "Assets/_Game/Generated/Materials";

        struct Box { public Vector3 c, s; public Quaternion r; public string mat; }

        class Palette
        {
            public Color groundA, groundB, face, top;
            public string props;     // comma list of prop kinds
            public Color fog, zenith;
            public Palette(Color a, Color b, Color f, Color t, string p, Color fogC, Color zen) { groundA = a; groundB = b; face = f; top = t; props = p; fog = fogC; zenith = zen; }
        }

        static Color C(float r, float g, float b) => new Color(r, g, b);

        // ground, groundB, cliff face, lip/terrace top, props, fog/horizon, sky zenith (bright, saturated like the reference)
        static readonly Palette[] Biomes =
        {
            new Palette(C(.45f,.85f,.15f), C(.45f,.85f,.15f), C(.80f,.86f,.84f), C(.16f,.58f,.10f), "tree,blockstack,flowerpatch,rock,bush", C(.62f,.86f,.92f), C(.22f,.52f,.76f)),      // Plains (blue sky like the reference)
            new Palette(C(.42f,.82f,.24f), C(.42f,.82f,.24f), C(.74f,.79f,.72f), C(.26f,.64f,.18f), "tree,tree,bush,blockstack,rock", C(.64f,.86f,.88f), C(.26f,.56f,.74f)),      // Forest
            new Palette(C(.97f,.85f,.52f), C(.97f,.85f,.52f), C(.94f,.80f,.56f), C(.99f,.89f,.62f), "cactus,cactus,blockstack,rock,bone,dryplant", C(.98f,.93f,.82f), C(.74f,.83f,.94f)),      // Desert
            new Palette(C(.36f,.80f,.24f), C(.36f,.80f,.24f), C(.62f,.70f,.58f), C(.22f,.62f,.18f), "tree,bush,bush,flowerpatch,rock", C(.62f,.86f,.84f), C(.24f,.58f,.70f)),      // Jungle
            new Palette(C(.95f,.97f,1f), C(.95f,.97f,1f), C(.76f,.85f,.96f), C(.99f,1f,1f), "crystal,blockstack,rock", C(.91f,.95f,.99f), C(.68f,.82f,.97f)),      // Snow
            new Palette(C(.30f,.66f,.20f), C(.30f,.66f,.20f), C(.62f,.68f,.58f), C(.18f,.50f,.14f), "tree,tree,tree,bush,blockstack", C(.84f,.91f,.85f), C(.56f,.76f,.72f)),      // Giant Forest
            new Palette(C(.26f,.62f,.70f), C(.26f,.62f,.70f), C(.20f,.32f,.58f), C(.16f,.74f,.82f), "coral,coral,rock,crystal,blockstack", C(.56f,.80f,.90f), C(.16f,.44f,.80f)),      // Abyss Ocean
            new Palette(C(.38f,.31f,.30f), C(.38f,.31f,.30f), C(.30f,.25f,.26f), C(.95f,.42f,.12f), "rock,deadtree,blockstack", C(.62f,.42f,.34f), C(.42f,.24f,.22f)),      // Volcano
            new Palette(C(.52f,.46f,.42f), C(.52f,.46f,.42f), C(.38f,.33f,.32f), C(.70f,.40f,.20f), "bone,bone,deadtree,rock,dryplant", C(.80f,.70f,.62f), C(.58f,.50f,.56f)),      // Extinction
            new Palette(C(.32f,.27f,.56f), C(.32f,.27f,.56f), C(.40f,.36f,.66f), C(.58f,.46f,.90f), "crystal,rock,blockstack", C(.36f,.30f,.56f), C(.12f,.10f,.30f)),      // Cosmic
        };

        /// <summary>Fog/horizon and zenith colours for a zone (used by the runtime zone atmosphere).</summary>
        public static void ZoneSky(int zi, out Color horizon, out Color zenith)
        {
            var p = Biomes[zi % Biomes.Length];
            horizon = p.fog; zenith = p.zenith;
        }

        static readonly Dictionary<string, Color> PropColors = new Dictionary<string, Color>
        {
            {"trunk", C(.5f,.32f,.18f)}, {"leaf", C(.32f,.7f,.24f)}, {"leafDark", C(.18f,.5f,.25f)}, {"leafLight", C(.55f,.85f,.3f)},
            {"rock", C(.62f,.62f,.62f)}, {"rockDark", C(.38f,.36f,.36f)}, {"cactus", C(.3f,.62f,.3f)}, {"snow", C(.97f,.98f,1f)},
            {"ice", C(.6f,.88f,1f)}, {"lava", C(1f,.45f,.08f)}, {"obsidian", C(.13f,.1f,.14f)}, {"coralPink", C(1f,.45f,.6f)},
            {"coralOrange", C(1f,.6f,.25f)}, {"shell", C(1f,.9f,.8f)}, {"seaweed", C(.15f,.6f,.45f)}, {"bone", C(.95f,.93f,.85f)},
            {"crystal", C(.5f,.85f,1f)}, {"crystalPink", C(.9f,.5f,1f)}, {"star", C(1f,.9f,.3f)}, {"sakura", C(1f,.7f,.85f)},
            {"lantern", C(.9f,.2f,.15f)}, {"candyPink", C(1f,.5f,.75f)}, {"candyWhite", C(1f,1f,1f)}, {"candyBlue", C(.5f,.8f,1f)},
            {"flowerPink", C(1f,.6f,.85f)}, {"flowerYellow", C(1f,.9f,.3f)}, {"mushroomRed", C(.9f,.2f,.18f)}, {"sand", C(.95f,.86f,.62f)},
            {"blockA", C(.93f,.88f,.76f)}, {"blockB", C(.84f,.80f,.70f)},
            {"flagRed", C(.95f,.25f,.25f)}, {"flagYellow", C(1f,.85f,.2f)}, {"flagBlue", C(.25f,.55f,1f)}, {"flagGreen", C(.3f,.85f,.35f)}, {"flagPink", C(1f,.5f,.8f)}, {"rope", C(.25f,.2f,.18f)},
            {"wood", C(.6f,.42f,.25f)}, {"grey", C(.5f,.5f,.55f)}, {"springGrey", C(.7f,.72f,.78f)}, {"dark", C(.2f,.2f,.24f)},
        };

        static Dictionary<string, Material> mats;
        static Texture brick, brickNormal;
        static Shader shader;
        static Mesh unitCube;

        // ------------------------------------------------------------------------------------
        public static Material Mat(string key, Color c)
        {
            if (mats.TryGetValue(key, out var m)) return m;
            string path = $"{MatDir}/{key}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            if (m.HasProperty("_Albedo")) m.SetTexture("_Albedo", brick);
            if (m.HasProperty("_Tiling")) m.SetFloat("_Tiling", 1f);
            if (m.HasProperty("_NormalMap")) { m.SetTexture("_NormalMap", brickNormal); m.SetFloat("_IS_NORMAL", 1f); m.EnableKeyword("_IS_NORMAL"); }
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            // world-space two-tone checker like the reference (ground big cells, cliffs smaller)
            float cell = 0f, dark = 0f;
            if (key.EndsWith("_gA") || key.EndsWith("_gB")) { cell = 4f; dark = 0.12f; }
            else if (key.EndsWith("_face")) { cell = 3f; dark = 0.11f; }
            else if (key.EndsWith("_top")) { cell = 4f; dark = 0.07f; }
            if (m.HasProperty("_X")) m.SetFloat("_X", cell);
            if (m.HasProperty("_Y")) m.SetFloat("_Y", dark);
            m.SetColor("_BaseColor", c);
            EditorUtility.SetDirty(m);
            mats[key] = m;
            return m;
        }

        static void Init()
        {
            System.IO.Directory.CreateDirectory(MatDir);
            AssetDatabase.Refresh();
            mats = new Dictionary<string, Material>();
            shader = Shader.Find("Bounce/DotTilingWorldSpace") ?? Shader.Find("RideADino/BlockLit");
            brick = AssetDatabase.LoadAssetAtPath<Texture>(GameContentBuilder.SE + "/Texture2D/T_Brick_Albedo128.png")
                    ?? FindTexture("T_Brick_Albedo128");
            // Roblox-style stud bump: the same normal map the original lego materials (M_Base_*) use
            brickNormal = AssetDatabase.LoadAssetAtPath<Texture>(GameContentBuilder.SE + "/Texture2D/T_Brick_Normal.png") ?? FindTexture("T_Brick_Normal");
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            unitCube = tmp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(tmp);
        }

        static Texture FindTexture(string name)
        {
            foreach (var g in AssetDatabase.FindAssets(name + " t:Texture2D", new[] { GameContentBuilder.SE }))
                return AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GUIDToAssetPath(g));
            return null;
        }

        public static float CenterX(float z) => TrackCurve.CenterX(z);

        // ------------------------------------------------------------------------------------
        /// <summary>Builds everything under a new "__World" root. Returns zone segments per zone index.</summary>
        public static List<List<GameObject>> Generate(int zoneCount, out GameObject worldRoot, System.Text.StringBuilder log)
        {
            Init();
            var meshContainer = ScriptableObject.CreateInstance<MeshContainer>();
            System.IO.Directory.CreateDirectory("Assets/_Game/Generated");
            AssetDatabase.DeleteAsset(MeshAsset);
            AssetDatabase.CreateAsset(meshContainer, MeshAsset);

            worldRoot = new GameObject("__World");
            var home = new GameObject("Home"); home.transform.SetParent(worldRoot.transform, false);
            var track = new GameObject("Track"); track.transform.SetParent(worldRoot.transform, false);
            var rnd = new System.Random(1234);

            // ---------- home plaza ----------
            var hb = new List<Box>();
            var pal = Biomes[0];
            EnvProps.Load();
            env = new List<EnvProps.Placement>();
            for (float x = -HomeHalfX; x < HomeHalfX; x += 10f)
                for (float z = HomeZMin; z < HomeZMax; z += 10f)
                {
                    bool a = (((int)((x + 1000) / 10) + (int)((z + 1000) / 10)) & 1) == 0;
                    hb.Add(new Box { c = new Vector3(x + 5, -0.5f, z + 5), s = new Vector3(10, 1, 10), r = Quaternion.identity, mat = a ? "home_gA" : "home_gB" });
                }
            // the bowl around the plaza is sculpted in Blender (Tools/Blender/build_home.py): terraced white cliffs with
            // green tops, wavy edges, bumps, boulders and lego blocks, like the original's spawn area
            var bowlFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Canyon/Home_Bowl.fbx");
            if (bowlFbx)
            {
                var bowl = (GameObject)PrefabUtility.InstantiatePrefab(bowlFbx);
                bowl.name = "HomeBowl";
                bowl.transform.SetParent(home.transform, false);
                foreach (var r in bowl.GetComponentsInChildren<MeshRenderer>())
                {
                    var ms = r.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++)
                    {
                        string n = ms[i] ? ms[i].name : "";
                        ms[i] = ResolveMat(n.StartsWith("Lip") ? "home_top" : "home_face", 0, pal);
                    }
                    r.sharedMaterials = ms;
                    r.gameObject.isStatic = true;
                    var mc = r.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                }
            }
            for (int i = 0; i < 14; i++)
            {
                float x = (float)(rnd.NextDouble() * 2 - 1) * (HomeHalfX - 8);
                float z = Mathf.Lerp(HomeZMin + 4, HomeZMax - 6, (float)rnd.NextDouble());
                if (Mathf.Abs(x) < 55) continue;   // keep the pens/shops area clear
                Prop(hb, "tree", new Vector3(x, 0, z), rnd, 0);
            }
            // white chevrons along the central path, pointing at the START ZONE (like the original)
            for (float z = -18f; z <= 18.5f; z += 3.6f)
            {
                if (z > -5f && z < 15f) continue;   // the Fuse Machine and the AURAS / SELL stalls stand here
                foreach (float sgn in new[] { -1f, 1f })
                    hb.Add(new Box { c = new Vector3(sgn * 0.95f, 0.06f, z), s = new Vector3(0.7f, 0.12f, 2.6f), r = Quaternion.Euler(0, -sgn * 48f, 0), mat = "chevron" });
            }
            // start zone pad between plaza and canyon
            hb.Add(new Box { c = new Vector3(0, 0.15f, StartPadZ), s = new Vector3(56, 0.5f, 14), r = Quaternion.identity, mat = "sand" });
            hb.Add(new Box { c = new Vector3(0, 0.45f, StartPadZ - 6.4f), s = new Vector3(56, 0.2f, 0.8f), r = Quaternion.identity, mat = "startStripe" });
            hb.Add(new Box { c = new Vector3(0, 0.45f, StartPadZ + 6.4f), s = new Vector3(56, 0.2f, 0.8f), r = Quaternion.identity, mat = "startStripe" });
            // ledge: the START ZONE ends in a white cliff face down to the lower catching track
            hb.Add(new Box { c = new Vector3(0, -TrackDrop * 0.5f - 0.1f, StartPadZ + 7.6f), s = new Vector3(66f, TrackDrop + 0.4f, 1.6f), r = Quaternion.identity, mat = "home_face" });
            hb.Add(new Box { c = new Vector3(0, 0.42f, StartPadZ + 7.1f), s = new Vector3(56f, 0.16f, 0.6f), r = Quaternion.identity, mat = "startStripe" });
            Bake(home, "Home", hb, meshContainer, 0, pal);
            EnvProps.Bake(home, env, meshContainer);
            var homeCol = home.AddComponent<BoxCollider>();
            homeCol.center = new Vector3(0, -0.5f, (HomeZMin + TrackStartZ) / 2);
            homeCol.size = new Vector3(HomeHalfX * 2, 1, TrackStartZ - HomeZMin);
            AddStartText(home);

            // ---------- canyon ----------
            var segments = new List<List<GameObject>>();
            for (int zi = 0; zi < zoneCount; zi++) segments.Add(new List<GameObject>());
            float end = TrackStartZ + zoneCount * ZoneLength;
            // canyon geometry sculpted in Blender (Tools/Blender/build_canyon.py), 100 m per section
            int placed = 0;
            for (int s = 0; ; s++)
            {
                float sz = TrackStartZ + s * BlenderSectionLen;
                if (sz >= end) break;
                var fbx = BlenderSection(sz);
                if (!fbx) continue;
                int zi = Mathf.Min(zoneCount - 1, (int)((sz + 1f - TrackStartZ) / ZoneLength));
                var p = Biomes[zi % Biomes.Length];
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                inst.name = $"Canyon_{s:000}_z{zi + 1}";
                inst.transform.SetParent(track.transform, false);
                foreach (var r in inst.GetComponentsInChildren<MeshRenderer>())
                {
                    var ms = r.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++)
                    {
                        string n = ms[i] ? ms[i].name : "";
                        string key = n.StartsWith("Ground") ? $"z{zi}_gA" : (n.StartsWith("Cliff") || n.StartsWith("Block")) ? $"z{zi}_face" : $"z{zi}_top";
                        ms[i] = ResolveMat(key, zi, p);
                    }
                    r.sharedMaterials = ms;
                    r.gameObject.isStatic = true;
                    // the floor rolls and has blocks: collide with the real mesh (pets/rider follow it)
                    var mc = r.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                }
                segments[zi].Add(inst);
                placed++;
            }
            log?.AppendLine($"blender canyon sections placed: {placed}");
            Physics.SyncTransforms();

            int chunkIndex = 0;
            for (float z0 = TrackStartZ; z0 < end; z0 += ChunkLen, chunkIndex++)
            {
                int zi = Mathf.Min(zoneCount - 1, (int)((z0 - TrackStartZ) / ZoneLength));
                var p = Biomes[zi % Biomes.Length];
                float zc = z0 + ChunkLen / 2f;
                float cx = CenterX(zc);
                var boxes = new List<Box>();
                env = new List<EnvProps.Placement>();
                // swept canyon: checker ground + curved terraced cliffs with green grass lips (follows the curve)
                var sweep = new Dictionary<string, SweepMesh>();
                bool blender = BlenderSection(z0) != null;
                if (!blender) SweepCanyon(sweep, z0, z0 + ChunkLen, zi);
                // props on the canyon floor (away from the middle lane), dense like the reference
                int n = rnd.Next(1, 4);
                for (int i = 0; i < n; i++)
                {
                    float side = rnd.NextDouble() < 0.5 ? -1 : 1;
                    float off = Mathf.Lerp(HalfWidth - 11f, HalfWidth - 2f, (float)rnd.NextDouble());
                    float pz = z0 + (float)rnd.NextDouble() * ChunkLen;
                    Prop(boxes, Pick(p.props, rnd), new Vector3(CenterX(pz) + side * off, 0, pz), rnd, zi);
                }
                // grass tufts / flowers everywhere, plus small pebbles (the little white stones in the video)
                for (int i = 0; i < 5; i++)
                {
                    float pz = z0 + (float)rnd.NextDouble() * ChunkLen;
                    // ground cover that fits the biome: grass in green zones, dry shrubs in sand, none on ash/snow
                    string tuft = zi == 2 || zi == 8 ? "dryplantSmall" : (zi == 4 || zi == 6 || zi == 7 || zi == 9) ? null : "flower";
                    if (tuft == null) continue;
                    Prop(boxes, tuft, new Vector3(CenterX(pz) + (float)(rnd.NextDouble() * 2 - 1) * (HalfWidth - 1), 0, pz), rnd, zi);
                }
                for (int i = 0; i < 4; i++)
                {
                    float pz = z0 + (float)rnd.NextDouble() * ChunkLen;
                    EnvProps.Add(env, "rock", WorldMap.GroundAt(new Vector3(CenterX(pz) + (float)(rnd.NextDouble() * 2 - 1) * (HalfWidth - 1), 0, pz), 4f), rnd, 0.22f);
                }
                // every terrace gets props, and the top plateau gets a row of bigger ones
                foreach (float side in new[] { -1f, 1f })
                {
                    if (!Walled(zc, side)) continue;   // abyss on this side
                    for (int k = 0; k < Tiers; k++)
                        for (int j = 0; j < 1; j++)
                        {
                            if (rnd.NextDouble() > 0.5) continue;
                            float pz = z0 + (float)rnd.NextDouble() * ChunkLen;
                            float depth = TierU(1, pz) - TierU(0, pz);
                            float u = TierU(k, pz) + 1.5f + (float)rnd.NextDouble() * Mathf.Max(1f, depth - 3f);
                            Prop(boxes, Pick(p.props, rnd), new Vector3(CenterX(pz) + side * u, TierTop(k, pz, side), pz), rnd, zi);
                        }
                    for (int j = 0; j < 1; j++)
                    {
                        float pz = z0 + (float)rnd.NextDouble() * ChunkLen;
                        float u = TierU(Tiers - 1, pz) + 2f + (float)rnd.NextDouble() * 45f;
                        Prop(boxes, Pick(p.props, rnd), new Vector3(CenterX(pz) + side * u, TierTop(Tiers - 1, pz, side), pz), rnd, zi);
                    }
                }

                // bunting across the track every ~140 m, like the reference (poles at both edges)
                if (chunkIndex % 7 == 3) Bunting(boxes, zc);

                var chunk = new GameObject($"Chunk_{chunkIndex:000}_z{zi + 1}");
                chunk.transform.SetParent(track.transform, false);
                // distant mountains on the top plateau, like the original map backdrop
                if (chunkIndex % 3 == 0)
                    foreach (float side in new[] { -1f, 1f })
                        if (Walled(zc, side) && rnd.NextDouble() < 0.6)
                        {
                            bool green = zi == 0 || zi == 1 || zi == 3 || zi == 5;
                            float u = TierU(Tiers, zc) + 8f + (float)rnd.NextDouble() * 6f;
                            EnvProps.Add(env, green ? "mountain" : "mountainBrown", new Vector3(cx + side * u, TierTop(Tiers - 1, zc, side), zc), rnd);
                        }
                Bake(chunk, chunk.name, boxes, meshContainer, zi, p);
                foreach (var kv in sweep)
                {
                    var mesh = kv.Value.ToMesh(chunk.name + "_" + kv.Key);
                    AssetDatabase.AddObjectToAsset(mesh, meshContainer);
                    var part = new GameObject(kv.Key);
                    part.transform.SetParent(chunk.transform, false);
                    part.AddComponent<MeshFilter>().sharedMesh = mesh;
                    part.AddComponent<MeshRenderer>().sharedMaterial = ResolveMat(kv.Key, zi, p);
                    part.isStatic = true;
                }
                EnvProps.Bake(chunk, env, meshContainer);
                var col = blender ? null : chunk.AddComponent<BoxCollider>();
                if (col) col.center = new Vector3(cx, -0.5f, zc);
                if (col) col.size = new Vector3(HalfWidth * 2 + 70, 1, ChunkLen + 0.5f);
                segments[zi].Add(chunk);
            }



            env = null;
            // the whole catching track sits lower than the ranch / START ZONE (monsters run out from the foot of the ledge)
            track.transform.position = Vector3.down * TrackDrop;
            EditorUtility.SetDirty(meshContainer);
            AssetDatabase.SaveAssets();
            log?.AppendLine($"generated {chunkIndex} track chunks, track end z={end:0}");
            return segments;
        }


        // ------------------------------------------------------------------------------------
        // Swept canyon cross-section. u = distance outward from the centreline (x offset), v = height.
        const int Tiers = 3;
        const float TerraceDepth = 10f, LipOverhang = 1.2f, LipThick = 2.4f, PlateauWidth = 140f;
        static readonly float[] TierHeights = { 9f, 19f, 30f };

        [System.Serializable] class ZoneStyle { public string name; public float[] tiers; public float terrace, lean, noise, lip, over, bumps; public int blocks; public string[] sections; }
        [System.Serializable] class ZoneStyleFile { public ZoneStyle[] zones; }
        static ZoneStyle[] styles;
        static ZoneStyle[] Styles
        {
            get
            {
                if (styles == null)
                {
                    var path = System.IO.Path.Combine(Application.dataPath, "../Tools/Blender/zone_styles.json");
                    styles = System.IO.File.Exists(path) ? JsonUtility.FromJson<ZoneStyleFile>(System.IO.File.ReadAllText(path)).zones : null;
                    if (styles == null || styles.Length == 0)
                        styles = new[] { new ZoneStyle { tiers = new[] { 9f, 19f, 30f }, terrace = TerraceDepth, lean = 1.2f, noise = 1f, lip = LipThick, over = LipOverhang } };
                }
                return styles;
            }
        }

        /// <summary>Zone shape at z, blended over the first 60 m of each zone (same as build_canyon.py).</summary>
        static void StyleAt(float z, out float t0, out float t1, out float t2, out float terrace, out float lip)
        {
            var st = Styles;
            float d = Mathf.Max(0f, z - TrackStartZ);
            int zi = Mathf.Min(st.Length - 1, (int)(d / ZoneLength));
            var cur = st[zi];
            var prev = zi > 0 ? st[zi - 1] : cur;
            float b = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - zi * ZoneLength) / 60f));
            t0 = Mathf.Lerp(prev.tiers[0], cur.tiers[0], b);
            t1 = Mathf.Lerp(prev.tiers[1], cur.tiers[1], b);
            t2 = Mathf.Lerp(prev.tiers[2], cur.tiers[2], b);
            terrace = Mathf.Lerp(prev.terrace, cur.terrace, b);
            lip = Mathf.Lerp(prev.lip, cur.lip, b);
        }

        /// <summary>Is there a cliff on this side at z (vs. an open abyss)? Same rules as build_canyon.py.</summary>
        static bool Walled(float z, float side)
        {
            float d = z - TrackStartZ;
            if (d < BlenderSectionLen) return true;
            var st = Styles;
            int zi = Mathf.Min(st.Length - 1, (int)(d / ZoneLength));
            var secs = st[zi].sections;
            if (secs == null || secs.Length == 0) return true;
            string k = secs[Mathf.Min(secs.Length - 1, (int)((d - zi * ZoneLength) / BlenderSectionLen))];
            if (k == "O") return false;
            if (k == "L" && side < 0) return false;
            if (k == "R" && side > 0) return false;
            return true;
        }

        static float TierU(int k, float z) { StyleAt(z, out _, out _, out _, out var terrace, out _); return HalfWidth + k * terrace; }
        static float TierU(int k) => TierU(k, TrackStartZ);

        /// <summary>Top of the lip on tier k; varies slowly along the track so the cliffs are not uniform.</summary>
        static float TierTop(int k, float z, float side)
        {
            StyleAt(z, out var t0, out var t1, out var t2, out _, out var lip);
            float h = k == 0 ? t0 : k == 1 ? t1 : t2;
            float wob = Mathf.Sin(z / 41f + k * 1.9f + side * 0.7f) * 1.6f + Mathf.Sin(z / 113f + k * 0.6f + side * 2.1f) * 2.2f;
            return h + wob + lip;
        }

        class SweepMesh
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<int> t = new List<int>();

            /// <summary>Adds a strip between two profile edges sampled along z, wound to face 'face'.</summary>
            public void Strip(List<Vector3> a, List<Vector3> b, Vector3 face)
            {
                int start = v.Count;
                for (int i = 0; i < a.Count; i++) { v.Add(a[i]); v.Add(b[i]); }
                for (int i = 0; i < a.Count - 1; i++)
                {
                    int i0 = start + i * 2, i1 = i0 + 1, i2 = i0 + 2, i3 = i0 + 3;
                    var tn = Vector3.Cross(v[i1] - v[i0], v[i2] - v[i0]);
                    if (Vector3.Dot(tn, face) >= 0) { t.Add(i0); t.Add(i1); t.Add(i2); t.Add(i2); t.Add(i1); t.Add(i3); }
                    else { t.Add(i0); t.Add(i2); t.Add(i1); t.Add(i2); t.Add(i3); t.Add(i1); }
                }
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.SetVertices(v);
                m.SetTriangles(t, 0);
                m.RecalculateNormals();   // smooth along the curve; profile edges stay sharp (separate strips)
                m.RecalculateBounds();
                return m;
            }
        }

        static void SweepCanyon(Dictionary<string, SweepMesh> meshes, float z0, float z1, int zi)
        {
            SweepMesh Get(string k) { if (!meshes.TryGetValue(k, out var m)) meshes[k] = m = new SweepMesh(); return m; }
            const float step = 2f;
            var zs = new List<float>();
            for (float z = z0; z < z1 - 0.01f; z += step) zs.Add(z);
            zs.Add(z1 + 0.05f);
            List<Vector3> Line(float side, System.Func<float, Vector2> uv)
            {
                var l = new List<Vector3>(zs.Count);
                foreach (var z in zs) { var q = uv(z); l.Add(new Vector3(CenterX(z) + side * q.x, q.y, z)); }
                return l;
            }
            string g = $"z{zi}_gA", face = $"z{zi}_face", top = $"z{zi}_top";
            // canyon floor
            Get(g).Strip(Line(-1, z => new Vector2(HalfWidth + 0.5f, 0)), Line(1, z => new Vector2(HalfWidth + 0.5f, 0)), Vector3.up);
            foreach (float s in new[] { -1f, 1f })
            {
                for (int k = 0; k < Tiers; k++)
                {
                    int kk = k;
                    float u = TierU(k);
                    System.Func<float, float> baseV = z => kk == 0 ? 0f : TierTop(kk - 1, z, s);
                    System.Func<float, float> lipBottom = z => TierTop(kk, z, s) - LipThick;
                    System.Func<float, float> lipTop = z => TierTop(kk, z, s);
                    const float lean = 0.9f;   // cliffs lean back slightly
                    // cliff face
                    Get(face).Strip(Line(s, z => new Vector2(u, baseV(z) - 0.05f)), Line(s, z => new Vector2(u + lean, lipBottom(z))), new Vector3(-s, 0, 0));
                    // grass lip: underside, front, then the terrace floor up to the next cliff
                    Get(top).Strip(Line(s, z => new Vector2(u + lean, lipBottom(z))), Line(s, z => new Vector2(u - LipOverhang, lipBottom(z))), Vector3.down);
                    Get(top).Strip(Line(s, z => new Vector2(u - LipOverhang, lipBottom(z))), Line(s, z => new Vector2(u - LipOverhang, lipTop(z))), new Vector3(-s, 0, 0));
                    float uNext = k < Tiers - 1 ? TierU(k + 1) + 0.2f : TierU(k) + PlateauWidth;
                    Get(top).Strip(Line(s, z => new Vector2(u - LipOverhang, lipTop(z))), Line(s, z => new Vector2(uNext, lipTop(z))), Vector3.up);
                }
            }
        }

        const float BlenderSectionLen = 100f;
        static GameObject BlenderSection(float z)
        {
            int s = Mathf.FloorToInt((z + 0.01f - TrackStartZ) / BlenderSectionLen);
            return AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Art/Canyon/Canyon_{s:000}.fbx");
        }

        static readonly string[] FlagColors = { "flagRed", "flagYellow", "flagBlue", "flagGreen", "flagPink" };

        /// <summary>A sagging rope of little blocky flags strung between two poles across the canyon.</summary>
        static void Bunting(List<Box> l, float z)
        {
            float cx = CenterX(z);
            float slope = TrackCurve.Slope(z);
            var across = new Vector3(1f, 0f, -slope).normalized;      // perpendicular to the track direction
            float half = HalfWidth + 1.5f;
            float yaw = Mathf.Atan2(across.x, across.z) * Mathf.Rad2Deg;
            Vector3 a = new Vector3(cx, 0, z) - across * half, b = new Vector3(cx, 0, z) + across * half;
            a = WorldMap.GroundAt(a, 6f); b = WorldMap.GroundAt(b, 6f);
            const float poleH = 10f;
            l.Add(new Box { c = a + Vector3.up * poleH / 2, s = new Vector3(0.4f, poleH, 0.4f), r = Quaternion.identity, mat = "wood" });
            l.Add(new Box { c = b + Vector3.up * poleH / 2, s = new Vector3(0.4f, poleH, 0.4f), r = Quaternion.identity, mat = "wood" });
            Vector3 top0 = a + Vector3.up * (poleH - 0.3f), top1 = b + Vector3.up * (poleH - 0.3f);
            const int segs = 24;
            Vector3 prev = top0;
            for (int i = 1; i <= segs; i++)
            {
                float t = i / (float)segs;
                var p = Vector3.Lerp(top0, top1, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 2.4f;
                var mid = (prev + p) * 0.5f;
                var dir = p - prev;
                l.Add(new Box { c = mid, s = new Vector3(0.08f, 0.08f, dir.magnitude + 0.05f), r = Quaternion.LookRotation(dir), mat = "rope" });
                // a flag hanging under every other segment
                if (i % 1 == 0 && i < segs)
                    l.Add(new Box { c = p + Vector3.down * 0.55f, s = new Vector3(0.75f, 0.95f, 0.06f), r = Quaternion.Euler(0, yaw + 90f, 0), mat = FlagColors[i % FlagColors.Length] });
                prev = p;
            }
        }

        static string Pick(string list, System.Random r) { var a = list.Split(','); return a[r.Next(a.Length)]; }

        // ------------------------------------------------------------------------------------
        static void B(List<Box> l, Vector3 c, Vector3 s, string mat, float yaw = 0) => l.Add(new Box { c = c, s = s, r = Quaternion.Euler(0, yaw, 0), mat = mat });

        // Environment props come from the ripped games (see EnvProps); old palette kinds map onto them.
        static readonly Dictionary<string, string> KindMap = new Dictionary<string, string>
        {
            {"tree","tree"}, {"pine","tree"}, {"snowpine","crystal"}, {"palm","tree"}, {"sakura","tree"},
            {"bush","bush"}, {"fern","bush"}, {"mushroom","bush"}, {"flower","grass"}, {"snowflower","none"},
            {"rock","rock"}, {"lavarock","rock"}, {"obsidian","deadtree"}, {"ice","crystal"}, {"snowman","rock"}, {"dune","dryplant"},
            {"shell","rock"}, {"cactus","cactus"}, {"bone","bone"}, {"coral","coral"}, {"seaweed","coral"},
            {"crystal","crystal"}, {"star","crystal"}, {"lantern","bush"}, {"candy","crystal"}, {"lollipop","grass"}, {"dryplant","dryplant"}, {"dryplantSmall","dryplantSmall"}, {"deadtree","deadtree"},
        };
        static List<EnvProps.Placement> env;

        static void Prop(List<Box> l, string kind, Vector3 p, System.Random r, int zi)
        {
            if (env == null) return;
            p = WorldMap.GroundAt(p, 4f);   // follow the rolling Blender floor / terrace tops
            var pal = Biomes[zi % Biomes.Length];
            if (kind == "blockstack")
            {
                // stepped stack of lego blocks (beige/white towers seen along the video's track)
                float s0 = 1.6f + (float)r.NextDouble() * 1.6f;
                int levels = r.Next(2, 5);
                float y = 0f, yaw = (float)r.NextDouble() * 40f;
                string m0 = r.NextDouble() < 0.5 ? "blockA" : "blockB";
                for (int i = 0; i < levels; i++)
                {
                    float s = s0 * (1f - i * 0.22f);
                    var off = new Vector3((float)(r.NextDouble() - 0.5) * 0.4f * s0, 0, (float)(r.NextDouble() - 0.5) * 0.4f * s0);
                    l.Add(new Box { c = p + off + Vector3.up * (y + s * 0.45f), s = new Vector3(s, s * 0.9f, s), r = Quaternion.Euler(0, yaw + i * 12f, 0), mat = i % 2 == 0 ? m0 : (m0 == "blockA" ? "blockB" : "blockA") });
                    y += s * 0.9f;
                }
                return;
            }
            if (kind == "flowerpatch")
            {
                // flat pink/white flower patches on the grass
                int n = r.Next(3, 6);
                for (int i = 0; i < n; i++)
                    l.Add(new Box { c = p + new Vector3((float)(r.NextDouble() - 0.5) * 2.4f, 0.05f, (float)(r.NextDouble() - 0.5) * 2.4f), s = new Vector3(0.7f, 0.1f, 0.7f), r = Quaternion.Euler(0, (float)r.NextDouble() * 90f, 0), mat = r.NextDouble() < 0.7 ? "flowerPink" : "candyWhite" });
                return;
            }
            if (!KindMap.TryGetValue(kind, out var k)) k = kind;
            // Giant Forest: same flora as Forest but towering (the era's identity)
            EnvProps.Add(env, k, p, r, zi == 5 && (k == "tree" || k == "bush") ? 2.6f : 1f);
        }

        // ------------------------------------------------------------------------------------
        static void Bake(GameObject go, string name, List<Box> boxes, MeshContainer container, int zi, Palette p)
        {
            var groups = new Dictionary<string, List<Box>>();
            foreach (var b in boxes) { if (!groups.TryGetValue(b.mat, out var l)) groups[b.mat] = l = new List<Box>(); l.Add(b); }
            foreach (var kv in groups)
            {
                var mesh = BuildMesh(kv.Value);
                mesh.name = name + "_" + kv.Key;
                AssetDatabase.AddObjectToAsset(mesh, container);
                var part = new GameObject(kv.Key);
                part.transform.SetParent(go.transform, false);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = part.AddComponent<MeshRenderer>();
                mr.sharedMaterial = ResolveMat(kv.Key, zi, p);
                part.isStatic = true;
            }
        }

        static Material ResolveMat(string key, int zi, Palette p)
        {
            if (key.StartsWith("home_"))
            {
                var hp = Biomes[0];
                return key switch
                {
                    "home_gA" => Mat("home_gA", hp.groundA),
                    "home_gB" => Mat("home_gB", hp.groundA),
                    "home_face" => Mat("home_face", hp.face),
                    _ => Mat("home_top", hp.top),
                };
            }
            if (key == "startStripe") return Mat("startStripe", C(.35f, .8f, 1f));
            if (key == "chevron") return Mat("chevron", C(.97f, .98f, 1f));
            if (key.StartsWith("z"))
            {
                int us = key.IndexOf('_');
                int idx = int.Parse(key.Substring(1, us - 1));
                var bp = Biomes[idx % Biomes.Length];
                string part = key.Substring(us + 1);
                return part switch
                {
                    "gA" => Mat(key, bp.groundA),
                    "gB" => Mat(key, bp.groundB),
                    "face" => Mat(key, bp.face),
                    _ => Mat(key, bp.top),
                };
            }
            return Mat("prop_" + key, PropColors.TryGetValue(key, out var c) ? c : Color.magenta);
        }

        static Mesh BuildMesh(List<Box> boxes)
        {
            var sv = unitCube.vertices; var sn = unitCube.normals; var st = unitCube.triangles;
            var v = new List<Vector3>(boxes.Count * sv.Length);
            var n = new List<Vector3>(boxes.Count * sv.Length);
            var t = new List<int>(boxes.Count * st.Length);
            foreach (var b in boxes)
            {
                int baseIdx = v.Count;
                for (int i = 0; i < sv.Length; i++)
                {
                    v.Add(b.c + b.r * Vector3.Scale(sv[i], b.s));
                    n.Add(b.r * sn[i]);
                }
                for (int i = 0; i < st.Length; i++) t.Add(baseIdx + st[i]);
            }
            var m = new Mesh();
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        static void AddStartText(GameObject parent)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(GameContentBuilder.SE + "/Font/Simply Rounded.ttf");
            var go = new GameObject("StartZoneText");
            go.transform.SetParent(parent.transform, false);
            go.transform.position = new Vector3(0, 0.45f, StartPadZ);
            go.transform.rotation = Quaternion.Euler(90, 0, 0);
            var tm = go.AddComponent<TextMesh>();
            tm.text = "START ZONE";
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.characterSize = 0.5f;
            tm.fontSize = 120;
            tm.color = new Color(0.15f, 0.2f, 0.35f);
            if (font)
            {
                tm.font = font;
                // depth-tested text material, so the player is drawn in front of the letters
                var sh = Shader.Find("RideADino/WorldText");
                const string matPath = MatDir + "/WorldText.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (!mat && sh) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, matPath); }
                if (mat) { mat.shader = sh; mat.mainTexture = font.material.mainTexture; EditorUtility.SetDirty(mat); }
                go.GetComponent<MeshRenderer>().sharedMaterial = mat ? mat : font.material;
            }
        }

        // ------------------------------------------------------------------------------------
        /// <summary>
        /// A spring-rider dino machine (like the reference): base, spring coils, rocking pet on top.
        /// One rocking pet per tier (only the best owned tier is shown at runtime).
        /// </summary>
        public static MachineStation BuildRockingMachine(Transform parent, Vector3 pos, float yaw, GameObject[] petPrefabs, DinoMachineConfigSO[] tiers, bool npcOwned = false, int npcTier = 0, string owner = "")
        {
            if (mats == null) Init();
            var root = new GameObject(npcOwned ? "DinoMachine_" + owner : "DinoMachine_Player");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            root.transform.localScale = Vector3.one * 1.25f;   // same 1.25x as the characters
            var parts = new List<Box>
            {
                new Box { c = new Vector3(0, 0.2f, 0), s = new Vector3(3.2f, 0.4f, 3.2f), r = Quaternion.identity, mat = "dark" },
            };
            for (int i = 0; i < 4; i++) parts.Add(new Box { c = new Vector3(0, 0.55f + i * 0.28f, 0), s = new Vector3(0.9f, 0.14f, 0.9f), r = Quaternion.Euler(0, i * 22f, 0), mat = "springGrey" });
            parts.Add(new Box { c = new Vector3(0, 0.95f, 0), s = new Vector3(0.25f, 0.9f, 0.25f), r = Quaternion.identity, mat = "springGrey" });
            var container = AssetDatabase.LoadAssetAtPath<MeshContainer>(MeshAsset);
            Bake(root, root.name, parts, container, 0, Biomes[0]);

            var rocker = new GameObject("Rocker").transform;
            rocker.SetParent(root.transform, false);
            rocker.localPosition = new Vector3(0, 1.6f, 0);
            var pets = new Transform[petPrefabs.Length];
            for (int i = 0; i < petPrefabs.Length; i++)
            {
                if (!petPrefabs[i]) continue;
                if (npcOwned && i != npcTier) continue;
                var pet = (GameObject)PrefabUtility.InstantiatePrefab(petPrefabs[i]);
                pet.name = "Tier" + i + "_" + petPrefabs[i].name;
                pet.transform.SetParent(rocker, false);
                pet.transform.localPosition = Vector3.zero;
                pet.transform.localRotation = Quaternion.identity;
                pet.transform.localScale = Vector3.one;
                foreach (var a in pet.GetComponentsInChildren<Animator>()) { a.enabled = true; a.applyRootMotion = false; }   // idle anim; bind pose looks broken on some rigs
                pet.SetActive(i == (npcOwned ? npcTier : 0));
                pets[i] = pet.transform;   // exact fit + seat height are done at runtime (MachineStation.FitPets)
            }
            var seat = new GameObject("Seat").transform;
            seat.SetParent(rocker, false);
            seat.localPosition = new Vector3(0, 2f, -0.25f);

            var st = root.AddComponent<MachineStation>();
            st.tiers = tiers;
            st.tierPets = pets;
            st.npcOwned = npcOwned;
            st.npcTier = npcTier;
            st.ownerName = owner;
            st.rocker = rocker;
            st.standPoint = seat;
            st.radius = 3.5f;
            st.labelOffset = Vector3.up * 6f;
            return st;
        }
    }
}
