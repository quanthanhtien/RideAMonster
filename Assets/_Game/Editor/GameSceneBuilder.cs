using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RideADino.EditorTools
{
    /// <summary>
    /// Builds the playable scene from the ripped Steal-Escape map: keeps home/base/start line, stretches
    /// every zone band (repeats its segment) so runs have enough track, converts base props into stations,
    /// adds player (Steal-Escape character), camera and all runtime systems.
    /// </summary>
    public static class GameSceneBuilder
    {
        const string SourceScene = GameContentBuilder.SE + "/_ROOT/Scenes/Game.unity";
        const string ScenePath = "Assets/_Game/Scenes/Game.unity";
        public const int StretchFactor = 3;
        public const float MinZoneLength = 450f;

        [MenuItem("Ride A Dino/Rebuild Game Scene")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            var log = new System.Text.StringBuilder();
            var db = GameContentBuilder.BuildAll();
            var scene = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);

            // ---- strip old game: original track, Halloween dressing, treadmills, signs ----
            foreach (var n in new[] { "Manager", "MainCamera", "TUTORIAL", "Player", "Canvas" })
                foreach (var r in scene.GetRootGameObjects()) if (r.name == n) Object.DestroyImmediate(r);
            foreach (var path in new[] { "ENVIRONMENT/Plane", "ENVIRONMENT/World 1 ", "ENVIRONMENT/MapHome Hallowee", "ENVIRONMENT/ArrowEgg", "ENVIRONMENT/Board ", "ENVIRONMENT/Line",
                         "ENVIRONMENT/SAFE_ZONE/WallSafeZone", "ENVIRONMENT/SAFE_ZONE/SHOP/StarterPack", "ENVIRONMENT/SAFE_ZONE/SHOP/Event3D", "ENVIRONMENT/SAFE_ZONE/BASE/IconHome",
                         "ENVIRONMENT/SAFE_ZONE/TextSafe", "ENVIRONMENT/SAFE_ZONE/TREADMILL_IAP", "ENVIRONMENT/SAFE_ZONE/BASE/Treadmill", "ENVIRONMENT/SAFE_ZONE/ITEM" })
            {
                var go = Find(path);
                if (go) Object.DestroyImmediate(go);
            }
            // leftover treadmills ("running machines") from the source game: training is the spring rider here
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!t) continue;
                    string nm = t.name.ToLowerInvariant();
                    if (nm.Contains("treadmill") || nm.Contains("runningmachine") || nm.Contains("running_machine"))
                        Object.DestroyImmediate(t.gameObject);
                }
            // any remaining Halloween props by name
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!t) continue;
                    string nm = t.name.ToLowerInvariant();
                    if (nm.Contains("hallow") || nm.Contains("pumpkin") || nm.Contains("ghost") || nm.Contains("spider") || nm.Contains("grave") || nm.Contains("coffin") || nm.Contains("witch") || nm.Contains("bat_") || nm.Contains("tomb"))
                        Object.DestroyImmediate(t.gameObject);
                }
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t) GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            int labels = 0;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r) continue;
                    bool bad = r.sharedMaterials.Any(m => m == null || m.shader == null || m.name.Contains("SDF") || m.name.Contains("Sprite-Unlit") || !m.shader.isSupported);
                    if (bad && !(r is ParticleSystemRenderer)) { Object.DestroyImmediate(r.gameObject); labels++; }
                }
                foreach (var c in root.GetComponentsInChildren<Canvas>(true)) if (c) Object.DestroyImmediate(c.gameObject);
                foreach (var oldCam in root.GetComponentsInChildren<Camera>(true)) if (oldCam) Object.DestroyImmediate(oldCam.gameObject);
                foreach (var al in root.GetComponentsInChildren<AudioListener>(true)) if (al) Object.DestroyImmediate(al);
            }
            log.AppendLine("removed broken/text renderers: " + labels);

            // ---- systems ----
            var systems = new GameObject("__Systems");
            var gm = systems.AddComponent<GameManager>();
            gm.database = db;
            gm.uiSkin = AssetDatabase.LoadAssetAtPath<UISkinSO>("Assets/_Game/Data/UISkin.asset");
            gm.audioLibrary = AssetDatabase.LoadAssetAtPath<AudioLibrarySO>("Assets/_Game/Data/AudioLibrary.asset");
            gm.runtimeAssets = AssetDatabase.LoadAssetAtPath<RuntimeAssetsSO>("Assets/_Game/Data/RuntimeAssets.asset");
            systems.AddComponent<AudioManager>();
            systems.AddComponent<InputHub>();
            systems.AddComponent<RunController>();
            systems.AddComponent<LassoRope>();
            systems.AddComponent<InteractionSystem>();
            systems.AddComponent<GameUI>();
            var herd = new GameObject("__Herd");
            herd.transform.SetParent(systems.transform, false);
            herd.AddComponent<HerdSpawner>();
            var map = systems.AddComponent<WorldMap>();
            var boot = systems.AddComponent<GameBootstrap>();
            boot.map = map;
            var tut = systems.AddComponent<TutorialManager>();

            // ---- procedural lego world (home plaza, start pad, curving canyon with biomes) ----
            var segments = MapGenerator.Generate(db.zones.Count, out var worldRoot, log);
            Physics.SyncTransforms();
            map.zones.Clear();
            var gateMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Gate.mat");
            if (gateMat) { gateMat.SetColor("_BaseColor", new Color(0.62f, 0.9f, 1f, 0.2f)); EditorUtility.SetDirty(gateMat); }   // soft force field, not a pink wall
            for (int i = 0; i < db.zones.Count; i++)
            {
                var area = new ZoneArea { config = db.zones[i], zMin = MapGenerator.TrackStartZ + i * MapGenerator.ZoneLength, zMax = MapGenerator.TrackStartZ + (i + 1) * MapGenerator.ZoneLength };
                area.segments.AddRange(segments[i]);
                if (i > 0)
                {
                    var gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    gate.name = "Gate_" + db.zones[i].zoneId;
                    gate.transform.SetParent(worldRoot.transform, false);
                    gate.transform.position = new Vector3(MapGenerator.CenterX(area.zMin), 4.5f, area.zMin);
                    gate.transform.localScale = new Vector3(MapGenerator.HalfWidth * 2 + 16f, 9f, 0.4f);
                    gate.transform.rotation = Quaternion.Euler(0, Mathf.Atan(TrackCurve.Slope(area.zMin)) * Mathf.Rad2Deg, 0);   // square to the bend
                    gate.GetComponent<MeshRenderer>().sharedMaterial = gateMat;
                    gate.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    gate.layer = Layers.IgnoreRaycast;
                    area.gate = gate;
                }
                map.zones.Add(area);
            }
            map.startLineZ = MapGenerator.StartPadZ + 7f;   // the far edge of the START ZONE pad (14 m deep): the run starts once you have crossed all of it
            map.trackStartZ = MapGenerator.TrackStartZ;
            map.halfWidth = MapGenerator.HalfWidth;
            map.curveAmplitude = 28f;
            map.curveWavelength = 700f;

            // ---- stations ----
            var machines = new List<MachineStation>();
            var machinePets = new[] { "Kitsune", "Z6_Cerberus", "Z5_IceDragon", "Z9_CosmicDragon", "Z6_Phoenix", "Z6_LavaDragon", "Z9_EternalLunarDragon", "ArchAngel" };   // nicer rides on the stamina machines
            var machineSpots = new[] { new Vector3(-7f, 0, -14f), new Vector3(7f, 0, -14f), new Vector3(-7f, 0, 2f), new Vector3(7f, 0, 2f) };
            var baseRoot = Find("ENVIRONMENT/SAFE_ZONE/BASE");
            var baseModel = Find("ENVIRONMENT/SAFE_ZONE/BASE/Model");
            var aiBases = Find("ENVIRONMENT/SAFE_ZONE/BASE_AI");

            // ---- home layout like the original: pens on both sides of a central path that runs to the START ZONE,
            //      doors facing the path; your pen is front-left, closest to the start ----
            var penSlots = new (Vector3 pos, float yaw)[]
            {
                (new Vector3(-38f, 0, 4f), 90f), (new Vector3(38f, 0, 4f), -90f),
                (new Vector3(-38f, 0, -26f), 90f), (new Vector3(38f, 0, -26f), -90f), (new Vector3(0f, 0, -33f), 0f),
            };
            var houses = new List<Transform>();
            if (baseRoot) houses.Add(baseRoot.transform);
            if (aiBases) foreach (Transform h in aiBases.transform) houses.Add(h);
            for (int i = 0; i < houses.Count && i < penSlots.Length; i++)
            {
                var h = houses[i];
                Vector3 gc = h.position;
                foreach (var r in h.GetComponentsInChildren<MeshRenderer>()) if (r.name == "Ground") gc = r.bounds.center;
                var off = gc - h.position; off.y = 0;   // ground centre relative to the house root (houses start un-rotated)
                var rot = Quaternion.Euler(0, penSlots[i].yaw, 0);
                h.SetPositionAndRotation(penSlots[i].pos - rot * off, rot);
            }
            // door / machine spot of a pen: the door is the gap in the fence on the house's forward side
            const float PenHalfDepth = 11.6f;
            Vector3 PenCentre(Transform h) { foreach (var r in h.GetComponentsInChildren<MeshRenderer>()) if (r.name == "Ground") return r.bounds.center; return h.position; }
            Vector3 MachineSpot(Transform h) { var cc = PenCentre(h); cc.y = 0; return cc + h.forward * (PenHalfDepth + 4f) - h.right * 6.5f; }
            Vector3 penCenter = baseModel ? baseModel.RendererBounds().center : new Vector3(0, 0, -6);
            // pen floor = top of the "Ground" slab (not the fences, which are 1.2 m tall)
            float penFloor = 0.1f;
            if (baseModel)
                foreach (var r in baseModel.GetComponentsInChildren<MeshRenderer>())
                    if (r.name == "Ground") penFloor = r.bounds.max.y;
            // each house owns its machine: the player's tiered machine in BASE, one machine per NPC house
            var tierPrefabs = machinePets.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/Pets/{n}.prefab")).ToArray();
            var tierCfgs = db.machines.Take(machinePets.Length).ToArray();
            // the riding machine stands OUTSIDE the pen, beside the door (the door is the gap in the +z fence)
            machines.Add(MapGenerator.BuildRockingMachine(baseRoot ? baseRoot.transform : worldRoot.transform,
                baseRoot ? MachineSpot(baseRoot.transform) : new Vector3(-6.5f, 0, 10f), baseRoot ? baseRoot.transform.eulerAngles.y : 0f, tierPrefabs, tierCfgs));   // back to the base, facing out (user)

            var npcRnd = new System.Random(77);
            var skinPrefabs = BuildNpcSkins();
            var npcRoot = new GameObject("__NPCs");
            int nameIdx = 0;
            if (aiBases)
                foreach (Transform house in aiBases.transform)
                {
                    // the pen ground slab gives the real pen box (the house root also holds far-away decor)
                    Bounds hb = new Bounds(house.position, new Vector3(21f, 1f, 23f));
                    float floor = 0.1f;
                    foreach (var r in house.GetComponentsInChildren<MeshRenderer>()) if (r.name == "Ground") { floor = r.bounds.max.y; hb = r.bounds; }
                    string owner = NpcManager.Names[nameIdx % NpcManager.Names.Length];
                    int tier = npcRnd.Next(tierPrefabs.Length);
                    var m = MapGenerator.BuildRockingMachine(house, MachineSpot(house), house.eulerAngles.y, tierPrefabs, tierCfgs, true, tier, owner);
                    // their pen is full of strong pets
                    var showcase = new GameObject("NpcPen");
                    showcase.transform.SetParent(house, false);
                    showcase.transform.position = new Vector3(hb.center.x, floor, hb.center.z);
                    var sp = showcase.AddComponent<RanchPen>();
                    sp.npcPen = true;
                    sp.halfSize = new Vector2(hb.extents.x - 2.5f, hb.extents.z - 2.5f);
                    sp.npcMinEra = 1 + (nameIdx / 2) % 4; sp.npcMaxEra = sp.npcMinEra + 4;
                    sp.npcCount = 8 + npcRnd.Next(3);
                    sp.maxPetLength = 12f;
                    sp.npcSeed = 100 + nameIdx;
                    // two NPCs live in each house; the first one owns the machine
                    for (int k = 0; k < 2; k++)
                    {
                        string nm = NpcManager.Names[nameIdx++ % NpcManager.Names.Length];
                        var npc = new GameObject("NPC_" + nm);
                        npc.transform.SetParent(npcRoot.transform, false);
                        npc.transform.position = new Vector3(hb.center.x + (k == 0 ? -2f : 3f), floor, hb.center.z + 4f);
                        npc.layer = Layers.IgnoreRaycast;
                        var npcSkin = skinPrefabs[npcRnd.Next(skinPrefabs.Count)];
                        var model = (GameObject)PrefabUtility.InstantiatePrefab(npcSkin);
                        model.name = "Model";
                        model.transform.SetParent(npc.transform, false);
                        var np = npc.AddComponent<NpcPlayer>();
                        np.displayName = nm;
                        np.homeMachine = m;
                        np.homeCenter = new Vector3(hb.center.x, floor, hb.center.z);
                        np.model = model.transform;
                        np.animator = model.GetComponentInChildren<Animator>();
                    }
                }
            var npcMgr = systems.AddComponent<NpcManager>();
            npcMgr.skins = skinPrefabs.ToArray();
            log.AppendLine($"npc houses: {(aiBases ? aiBases.transform.childCount : 0)}, npcs: {nameIdx}");
            // the start pad moved closer to the pens: pull the shop stalls back so they don't sit on it
            void PlaceAt(string path, Vector3 pos, float yaw)
            {
                var go = Find(path);
                if (go) go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            }
            // like the original: AURAS (purple roof) and SELL (red roof) stalls flank the path right before the START ZONE,
            // the Fuse Machine stands behind them in the middle, Jurassic Airlines at the right corner of the START ZONE
            // the ripped stall models are static-batched "Combined Mesh" pieces (world-space vertices): swap in the
            // original meshes so the stalls actually move with their transforms
            void Unbatch(GameObject root)
            {
                if (!root) return;
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!mf.sharedMesh || !mf.sharedMesh.name.StartsWith("Combined Mesh")) continue;
                    var orig = AssetDatabase.LoadAssetAtPath<Mesh>($"{GameContentBuilder.SE}/Mesh/{mf.name}.asset");
                    if (!orig) continue;
                    mf.sharedMesh = orig;
                    var mr = mf.GetComponent<MeshRenderer>();
                    if (mr)
                    {
                        var so = new SerializedObject(mr);
                        var sb = so.FindProperty("m_StaticBatchInfo");
                        if (sb != null) { sb.FindPropertyRelative("firstSubMesh").intValue = 0; sb.FindPropertyRelative("subMeshCount").intValue = 0; so.ApplyModifiedPropertiesWithoutUndo(); }
                    }
                    GameObjectUtility.SetStaticEditorFlags(mf.gameObject, 0);
                }
            }
            Unbatch(Find("ENVIRONMENT/SAFE_ZONE/SHOP/ShopSellItem"));
            Unbatch(Find("ENVIRONMENT/SAFE_ZONE/SHOP/ShopTrail"));
            var sellGo = Find("ENVIRONMENT/SAFE_ZONE/SHOP/ShopSellItem");
            if (sellGo)
            {
                var auraGo = Object.Instantiate(sellGo, sellGo.transform.parent);
                auraGo.name = "ShopAura";
                RetextureStall(auraGo, "Assets/_Game/Art/Shop/T_Shop_Purple.png", "M_Shop_Purple");   // AURAS: purple roof
            }
            RetextureStall(sellGo, "Assets/_Game/Art/Shop/T_Shop_Red.png", "M_Shop_Red");               // SELL: red roof
            PlaceAt("ENVIRONMENT/SAFE_ZONE/SHOP/ShopAura", new Vector3(-9f, 0, 12f), 0f);
            PlaceAt("ENVIRONMENT/SAFE_ZONE/SHOP/ShopSellItem", new Vector3(9f, 0, 12f), 0f);
            PlaceAt("ENVIRONMENT/SAFE_ZONE/SHOP/FuseMachine", new Vector3(0f, 0, 1f), 0f);
            PlaceAt("ENVIRONMENT/SAFE_ZONE/SHOP/ShopTrail", new Vector3(34f, 0, 17f), -35f);
            // auras are bought in the Shop panel only: remove the aura display from the map
            var auraDisplay = Find("ENVIRONMENT/SAFE_ZONE/SKIN");
            if (auraDisplay) Object.DestroyImmediate(auraDisplay);
            // upgrade signs outside your pen, like the original: "Machine Upgrade" by the machine, "Pen Upgrade" right of the door
            var boardGo = Find("ENVIRONMENT/SAFE_ZONE/BASE/BoardUpgrade");
            if (boardGo && baseRoot)
            {
                foreach (var r in boardGo.GetComponentsInChildren<Renderer>()) r.enabled = false;   // old small blue sign
                var bt = baseRoot.transform; var penC = PenCentre(bt); penC.y = 0;
                boardGo.transform.SetPositionAndRotation(penC + bt.forward * (PenHalfDepth + 2.2f) - bt.right * 12f, bt.rotation);
                boardGo.AddComponent<UpgradeBoard>();
                var penUp = new GameObject("PenUpgrade");
                penUp.transform.SetParent(bt, true);
                penUp.transform.SetPositionAndRotation(penC + bt.forward * (PenHalfDepth + 2.2f) + bt.right * 7f, bt.rotation);
                var ps = penUp.AddComponent<PenUpgradeStation>(); ps.radius = 3.5f; ps.labelOffset = Vector3.up * 4.5f;
                penUp.AddComponent<UpgradeBoard>();
            }
            Add<MachineUpgradeStation>("ENVIRONMENT/SAFE_ZONE/BASE/BoardUpgrade", 3.5f, 4.5f);
            // leaderboard to the left of the START ZONE, facing the plaza
            var lb = new GameObject("Leaderboard");
            lb.transform.SetParent(worldRoot.transform, false);
            lb.transform.SetPositionAndRotation(new Vector3(-34f, 0f, 21f), Quaternion.identity);
            lb.AddComponent<Leaderboard>();
            // breakable props on the track: ride into them and they shatter (user)
            var brk = new GameObject("Breakables");
            brk.transform.SetParent(worldRoot.transform, false);
            var bsp = brk.AddComponent<BreakableSpawner>();
            var tpl = new System.Collections.Generic.List<GameObject>();
            foreach (var (k, h) in new[] { ("rock", 1.7f), ("crystal", 2.2f), ("cactus", 2.6f), ("bone", 1.6f), ("coral", 2.2f), ("bush", 1.6f), ("dryplant", 1.8f) })
            {
                var t = EnvProps.MakeTemplate(k, brk.transform, h);
                if (t) tpl.Add(t);
            }
            bsp.templates = tpl.ToArray();
            bsp.breakClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Sfx/break.ogg");
            Add<SellStation>("ENVIRONMENT/SAFE_ZONE/SHOP/ShopSellItem", 4.5f, 4.3f);
            Add<TravelStation>("ENVIRONMENT/SAFE_ZONE/SHOP/ShopTrail", 4.5f, 6f);
            Add<FuseStation>("ENVIRONMENT/SAFE_ZONE/SHOP/FuseMachine", 6f, 7f);
            Add<AuraShopStation>("ENVIRONMENT/SAFE_ZONE/SHOP/ShopAura", 4.5f, 4.3f);

            // pens: sandy lego floor like the reference instead of the dark brown dirt
            var penSand = MapGenerator.Mat("penSand", new Color(0.93f, 0.8f, 0.55f));
            var safe = Find("ENVIRONMENT/SAFE_ZONE");
            if (safe)
                foreach (var r in safe.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.sharedMaterial && r.sharedMaterial.name.StartsWith("M_Brown_1") && r.bounds.size.y < 0.5f)
                        r.sharedMaterial = penSand;

            PenStation pen = null;
            if (baseModel)
            {
                var b = baseModel.RendererBounds();
                var penGo = new GameObject("PlayerPen");
                penGo.transform.position = new Vector3(b.center.x, penFloor, b.center.z);
                pen = penGo.AddComponent<PenStation>();
                pen.radius = 9f; pen.labelOffset = Vector3.up * 6f;
                var rp = penGo.AddComponent<RanchPen>();
                rp.halfSize = new Vector2(b.extents.x - 3f, b.extents.z - 5f);
                map.penCenter = penGo.transform;
                map.penHalfSize = rp.halfSize;
            }

            // ---- spawn ----
            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(systems.transform, false);
            spawn.position = baseRoot ? PenCentre(baseRoot.transform) + baseRoot.transform.forward * (PenHalfDepth + 4f) + Vector3.up * 0.3f : new Vector3(0, 0.3f, 12f);
            spawn.position = new Vector3(spawn.position.x, 0.3f, spawn.position.z);
            map.spawnPoint = spawn;
            var lineMarker = new GameObject("StartLine").transform;
            lineMarker.SetParent(worldRoot.transform, false);
            lineMarker.position = new Vector3(0, 0.5f, MapGenerator.StartPadZ);

            // balanced lighting: saturated colours like the reference instead of washed-out white ambient
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.46f, 0.54f, 0.64f);   // a little bluer, not brighter
            RenderSettings.ambientEquatorColor = new Color(0.44f, 0.48f, 0.46f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.31f, 0.26f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.56f, 0.86f, 0.94f);   // light cyan haze like the reference
            // pale gradient sky (RideADino/SkyGradient) + per-zone sky/fog colours
            var skyShader = Shader.Find("RideADino/SkyGradient");
            if (skyShader)
            {
                const string skyPath = "Assets/_Game/Generated/Materials/SkyHazy.mat";
                var skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                if (!skyMat) { skyMat = new Material(skyShader); AssetDatabase.CreateAsset(skyMat, skyPath); }
                skyMat.shader = skyShader;
                skyMat.SetColor("_Horizon", new Color(0.56f, 0.86f, 0.94f));
                skyMat.SetColor("_Zenith", new Color(0.22f, 0.52f, 0.76f));
                EditorUtility.SetDirty(skyMat);
                RenderSettings.skybox = skyMat;
            }
            // bright, punchy colours like the original: override the project's default volume
            // (Neutral tonemapping + vignette + bloom made everything grey and dull)
            {
                const string volPath = "Assets/_Game/Generated/GameVolume.asset";
                var prof = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(volPath);
                if (!prof) { prof = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>(); AssetDatabase.CreateAsset(prof, volPath); }
                T Comp<T>() where T : UnityEngine.Rendering.VolumeComponent
                {
                    if (!prof.TryGet<T>(out var comp)) { comp = prof.Add<T>(true); AssetDatabase.AddObjectToAsset(comp, prof); }
                    return comp;
                }
                var tmap = Comp<Tonemapping>(); tmap.mode.overrideState = true; tmap.mode.value = TonemappingMode.None;
                var vig = Comp<Vignette>(); vig.intensity.overrideState = true; vig.intensity.value = 0f;
                var bloom = Comp<Bloom>(); bloom.intensity.overrideState = true; bloom.intensity.value = 0f;
                var adj = Comp<ColorAdjustments>();
                adj.saturation.overrideState = true; adj.saturation.value = 26f;   // rich colours like the reference (monsters too)
                adj.postExposure.overrideState = true; adj.postExposure.value = 0f;    // not brighter (user: last try was too bright)
                adj.contrast.overrideState = true; adj.contrast.value = 18f;
                EditorUtility.SetDirty(prof);
                var volGo = new GameObject("__GameVolume");
                var vol = volGo.AddComponent<UnityEngine.Rendering.Volume>();
                vol.isGlobal = true; vol.priority = 10; vol.sharedProfile = prof;
            }
            var atmo = systems.AddComponent<ZoneAtmosphere>();
            atmo.horizon = new Color[db.zones.Count];
            atmo.zenith = new Color[db.zones.Count];
            for (int i = 0; i < db.zones.Count; i++) MapGenerator.ZoneSky(i, out atmo.horizon[i], out atmo.zenith[i]);
            RenderSettings.fogStartDistance = 35f;
            RenderSettings.fogEndDistance = 175f;

            // ---- player (Steal-Escape character) ----
            var player = new GameObject("__Player");
            player.layer = Layers.IgnoreRaycast;
            player.transform.position = spawn.position;
            var cc = player.AddComponent<CharacterController>();
            cc.height = 2.25f; cc.radius = 0.56f; cc.center = new Vector3(0, 1.19f, 0); cc.stepOffset = 0.6f;   // characters are 1.25x (map feels 20% smaller) cc.slopeLimit = 55f;
            var pc = player.AddComponent<PlayerController>();
            player.AddComponent<PetCarry>();   // holds the selected carried pet over the head at home
            // Mixamo clips from Assets/_Game/Anim: jump-off loop (full body) + lasso throw (upper body)
            var clipAnim = player.AddComponent<PlayerClipAnim>();
            AnimationClip ClipOf(string path) { foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is AnimationClip ac && !ac.name.StartsWith("__")) return ac; return null; }
            const string JumpFbx = "Assets/_Game/Anim/Nhảy Khỏi Monster.fbx", ThrowFbx = "Assets/_Game/Anim/Ném dây.fbx";
            clipAnim.jumpRig = AssetDatabase.LoadAssetAtPath<GameObject>(JumpFbx); clipAnim.jumpClip = ClipOf(JumpFbx);
            clipAnim.throwRig = AssetDatabase.LoadAssetAtPath<GameObject>(ThrowFbx); clipAnim.throwClip = ClipOf(ThrowFbx);
            var skin = AssetDatabase.LoadAssetAtPath<GameObject>(GameContentBuilder.SE + "/_ROOT/Prefabs/Character/Skin/Character_Skin_01.prefab");
            if (skin)
            {
                var m = (GameObject)Object.Instantiate(skin, player.transform);
                m.name = "Model";
                foreach (var t in m.GetComponentsInChildren<Transform>(true)) GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                foreach (var c in m.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity; m.transform.localScale = Vector3.one;
                var b = m.RendererBounds();
                float s = 2.25f / Mathf.Max(0.1f, b.size.y);
                m.transform.localScale = Vector3.one * s;
                b = m.RendererBounds();
                m.transform.position += Vector3.up * (player.transform.position.y - b.min.y);
                m.SetLayerRecursive(Layers.IgnoreRaycast);
                pc.model = m.transform;
                pc.animator = m.GetComponentInChildren<Animator>();
                if (pc.animator) pc.animator.applyRootMotion = false;
                log.AppendLine($"player scale {s:0.00} animator {(pc.animator ? pc.animator.runtimeAnimatorController?.name : "none")}");
            }

            // ---- camera ----
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60; cam.nearClipPlane = 0.2f; cam.farClipPlane = 450f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var rig = camGo.AddComponent<CameraRig>();
            rig.target = player.transform;
            camGo.transform.position = spawn.position + new Vector3(0, 6, -9);

            tut.startLine = lineMarker;
            tut.firstMachine = machines.FirstOrDefault();
            tut.pen = pen;

            var sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
            if (sun) { sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.6f; sun.intensity = 0.85f; sun.color = new Color(1f, 0.97f, 0.9f); sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f); }

            AddSkyAndPlazaDetails(worldRoot.transform);   // last: needs every station (pen, stalls) in place
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.productName = "Ride a Dino";
            PlayerSettings.companyName = "LearningProject";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.learning.rideadino");
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "com.learning.rideadino");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            AssetDatabase.SaveAssets();
            log.AppendLine("scene saved: " + ScenePath);
            return log.ToString();
        }

        /// <summary>Cleaned copies of the Steal-Escape character skins (no missing scripts/colliders), 1.8 m tall.</summary>
        static List<GameObject> BuildNpcSkins()
        {
            const string dir = "Assets/_Game/Prefabs/Npc";
            System.IO.Directory.CreateDirectory(dir);
            var list = new List<GameObject>();
            for (int i = 2; i <= 15; i++)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{GameContentBuilder.SE}/_ROOT/Prefabs/Character/Skin/Character_Skin_{i:00}.prefab")
                          ?? AssetDatabase.LoadAssetAtPath<GameObject>($"{GameContentBuilder.SE}/_ROOT/Prefabs/Character/Skin/Character_Skin_{i:00}_Event.prefab");
                if (!src) continue;
                var go = (GameObject)Object.Instantiate(src);
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                foreach (var col in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
                go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one;
                var b = go.RendererBounds();
                float s = 1.85f / Mathf.Max(0.1f, b.size.y);   // NPCs a bit smaller than the player
                go.transform.localScale = Vector3.one * s;
                foreach (var a in go.GetComponentsInChildren<Animator>()) a.applyRootMotion = false;
                var saved = PrefabUtility.SaveAsPrefabAsset(go, $"{dir}/NpcSkin_{i:00}.prefab");
                Object.DestroyImmediate(go);
                if (saved) list.Add(saved);
            }
            return list;
        }

        static GameObject Find(string path)
        {
            var parts = path.Split('/');
            foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (r.name != parts[0]) continue;
                Transform t = r.transform;
                for (int i = 1; i < parts.Length && t; i++)
                {
                    Transform next = null;
                    foreach (Transform c in t) if (c.name == parts[i]) { next = c; break; }
                    t = next;
                }
                if (t) return t.gameObject;
            }
            return null;
        }

        /// <summary>Stall roof colour: a copy of the stall material with a recoloured copy of its texture.</summary>
        static void RetextureStall(GameObject stall, string texPath, string matName)
        {
            if (!stall) return;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (!tex) return;
            string matPath = $"Assets/_Game/Art/Shop/{matName}.mat";
            foreach (var mr in stall.GetComponentsInChildren<MeshRenderer>(true))
            {
                var ms = mr.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (!ms[i] || !ms[i].name.StartsWith("M_Shop")) continue;
                    var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (!m) { m = new Material(ms[i]) { name = matName }; AssetDatabase.CreateAsset(m, matPath); }
                    m.mainTexture = tex;
                    if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                    EditorUtility.SetDirty(m);
                    ms[i] = m;
                }
                mr.sharedMaterials = ms;
            }
        }

        /// <summary>
        /// Like the reference: puffy white clouds in the blue sky over home and the track, and grass tufts + small grey
        /// rocks scattered on the plaza (kept clear of stations, pens and the START line path).
        /// </summary>
        static void AddSkyAndPlazaDetails(Transform worldRoot)
        {
            var rnd = new System.Random(4711);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var root = new GameObject("SkyAndPlaza").transform; root.SetParent(worldRoot, false);

            // clouds: unlit white so they stay bright against the blue sky
            var cloudTpl = EnvProps.MakeTemplate("cloud", root, 6f);
            if (cloudTpl)
            {
                const string cmPath = "Assets/_Game/Generated/Materials/CloudWhite.mat";
                var cm = AssetDatabase.LoadAssetAtPath<Material>(cmPath);
                if (!cm) { cm = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(cm, cmPath); }
                cm.SetColor("_BaseColor", Color.white); EditorUtility.SetDirty(cm);
                cloudTpl.GetComponent<MeshRenderer>().sharedMaterial = cm;
                for (int i = 0; i < 46; i++)
                {
                    float z = i < 16 ? R(-60f, 60f) : R(60f, 1200f);
                    float x = (rnd.NextDouble() < 0.5 ? -1f : 1f) * R(25f, 140f);
                    var c = Object.Instantiate(cloudTpl, root);
                    c.name = "Cloud"; c.SetActive(true);
                    c.transform.position = new Vector3(x, R(45f, 75f), z);
                    c.transform.rotation = Quaternion.Euler(0, R(0f, 360f), 0);
                    c.transform.localScale = cloudTpl.transform.localScale * R(2.2f, 4f);
                    var mr = c.GetComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
                }
                Object.DestroyImmediate(cloudTpl);
            }

            // plaza + pen details: grass tufts and rocks made in Blender (Tools: Art/Props/RAM_*.fbx, vertex coloured)
            Mesh M(string n) { foreach (var o in AssetDatabase.LoadAllAssetsAtPath($"Assets/_Game/Art/Props/{n}.fbx")) if (o is Mesh m) return m; return null; }
            // own vertex-colour material without the brick texture (the Blender meshes have no UVs)
            const string pmPath = "Assets/_Game/Generated/Materials/PropVertexColor.mat";
            var vmat = AssetDatabase.LoadAssetAtPath<Material>(pmPath);
            if (!vmat)
            {
                var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Ripped/StealEggs/Material/M_VertexColor.mat");
                vmat = new Material(src.shader); AssetDatabase.CreateAsset(vmat, pmPath);
            }
            vmat.SetTexture("_BaseMap", null); vmat.SetTexture("_BumpMap", null); vmat.SetColor("_BaseColor", Color.white); EditorUtility.SetDirty(vmat);
            var grassMeshes = new[] { M("RAM_GrassTuft_A"), M("RAM_GrassTuft_B") }.Where(m => m).ToArray();
            var rockMeshes = new[] { M("RAM_Rock_A"), M("RAM_Rock_B"), M("RAM_Rock_C") }.Where(m => m).ToArray();
            var stations = Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None);
            var pen = Object.FindFirstObjectByType<PenStation>();
            // the player's pen box = the "Ground" slab nearest the pen station
            Bounds penBox = new Bounds(pen ? pen.transform.position : Vector3.zero, Vector3.one * 20f);
            float best = float.MaxValue;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if (r.name == "Ground" && pen) { float d = Vector3.Distance(r.bounds.center, pen.transform.position); if (d < best && d < 25f) { best = d; penBox = r.bounds; } }
            bool Clear(Vector3 p, bool nearPen)
            {
                foreach (var s in stations)
                    if (s && s != pen && Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(s.transform.position.x, 0, s.transform.position.z)) < 6f) return false;
                var inner = penBox; inner.Expand(new Vector3(1.2f, 100f, 1.2f));
                if (inner.Contains(new Vector3(p.x, penBox.center.y, p.z))) return false;   // not inside the pen / on the fence
                if (Mathf.Abs(p.x) < 5f && p.z > -5f) return false;   // path to the START line
                return true;
            }
            int placedTotal = 0;
            void Put(Mesh mesh, Vector3 at, float scale, string name)
            {
                if (!Physics.Raycast(at + Vector3.up * 30f, Vector3.down, out var hit, 60f, Layers.GroundMask, QueryTriggerInteraction.Ignore)) return;
                if (hit.normal.y < 0.9f || hit.point.y > 1.5f || hit.point.y < -0.8f) return;
                var g = new GameObject(name); g.transform.SetParent(root, false);
                g.transform.SetPositionAndRotation(hit.point - Vector3.up * 0.03f, Quaternion.Euler(0, R(0f, 360f), 0));
                g.transform.localScale = Vector3.one * scale;
                g.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = vmat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic);
                placedTotal++;
            }
            if (vmat && grassMeshes.Length > 0 && rockMeshes.Length > 0)
            {
                // around the pen: little clusters (2-4 tufts, sometimes a rock) along the outside of the fence
                float ex = penBox.extents.x + 2.2f, ez = penBox.extents.z + 2.2f;
                for (int i = 0; i < 26; i++)
                {
                    float t = R(0f, 1f) * 4f; int side = (int)t; float f = t - side;
                    var off = side == 0 ? new Vector3(-ex + 2 * ex * f, 0, -ez) : side == 1 ? new Vector3(ex, 0, -ez + 2 * ez * f)
                            : side == 2 ? new Vector3(ex - 2 * ex * f, 0, ez) : new Vector3(-ex, 0, ez - 2 * ez * f);
                    var c0 = penBox.center + off + new Vector3(R(-0.8f, 0.8f), 0, R(-0.8f, 0.8f));
                    if (!Clear(c0, true)) continue;
                    int n = 2 + rnd.Next(3);
                    for (int k = 0; k < n; k++) Put(grassMeshes[rnd.Next(grassMeshes.Length)], c0 + new Vector3(R(-0.7f, 0.7f), 0, R(-0.7f, 0.7f)), R(0.5f, 0.75f), "grass");
                    if (rnd.NextDouble() < 0.35) Put(rockMeshes[rnd.Next(rockMeshes.Length)], c0 + new Vector3(R(-1f, 1f), 0, R(-1f, 1f)), R(0.6f, 1.0f), "rock");
                }
                // the rest of the plaza
                for (int i = 0; i < 90; i++)
                {
                    var p = new Vector3(R(-60f, 60f), 0, R(MapGenerator.HomeZMin + 6f, MapGenerator.StartPadZ - 2f));
                    if (!Clear(p, false)) continue;
                    if (rnd.NextDouble() < 0.82) Put(grassMeshes[rnd.Next(grassMeshes.Length)], p, R(0.5f, 0.8f), "grass");
                    else Put(rockMeshes[rnd.Next(rockMeshes.Length)], p, R(0.5f, 0.9f), "rock");
                }
            }
            Debug.Log("plaza details placed: " + placedTotal);
        }

        static T Add<T>(string path, float radius, float labelHeight) where T : Interactable
        {
            var go = Find(path);
            if (!go) { Debug.LogWarning("station missing " + path); return null; }
            var st = go.AddComponent<T>();
            st.radius = radius;
            var b = new Bounds(go.transform.position, Vector3.one); bool has = false;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                bool fx = false;
                for (var t = r.transform; t && t != go.transform; t = t.parent)
                    if (t.name.Contains("VFX") || t.name.Contains("Highlight") || t.name.Contains("Glow")) { fx = true; break; }
                if (fx) continue;
                if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
            }
            st.labelOffset = new Vector3(b.center.x - go.transform.position.x, labelHeight, b.center.z - go.transform.position.z);
            return st;
        }
    }
}
