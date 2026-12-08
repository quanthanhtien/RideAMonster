using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RideADino.EditorTools
{
    /// <summary>
    /// Generates all content from the ripped Steal-Escape-Egg-Speed data
    /// (Tools/RipImport/steal_escape_zones.json = its 13 ZoneConfigs + 111 PetConfigs).
    /// Every monster/pet model becomes a rideable, catchable pet.
    /// </summary>
    public static class GameContentBuilder
    {
        /// <summary>
        /// Each monster gets the closest creature sound from Assets/_Game/Audio/Monsters (played once when you land on it).
        /// First keyword match wins; anything else roars like a lion.
        /// </summary>
        static void AssignRoars(GameDatabaseSO db)
        {
            const string M = "Assets/_Game/Audio/Monsters/";
            var map = new (string[] keys, string clip)[]
            {
                (new[] { "spider", "scorpion", "crustacia", "mantaris" }, "sfx_scorpion"),
                (new[] { "kitsune", "tiger", "sabertooth", "cerberus" }, "15-tiger"),
                (new[] { "centaur", "pegasus", "unicorn" }, "9-horse"),
                (new[] { "lamb" }, "8-lamb"),
                (new[] { "peacock", "phoenix", "angel" }, "18-parrot"),
                (new[] { "minotaur", "rhinotaur", "bull" }, "7-cow"),
                (new[] { "gorilla" }, "20-gorilla"),
                (new[] { "mammoth", "behemoth", "colossus" }, "13-elephant"),
                (new[] { "yeti", "frost giant" }, "sfx_yeti"),
                (new[] { "triceratops" }, "23-Triceratops"),
                (new[] { "ankylosaurus" }, "24-Ankylosaurus"),
                (new[] { "bronto", "mosasaurus", "leviathan" }, "25-Apatosaurus"),
                (new[] { "dragon", "t-rex", "spinex", "pterodactyl", "nightflame", "worldburner", "devourer" }, "22-Stegosaurus"),
                (new[] { "demon", "oni", "gargoyle", "void", "skeleton", "magma", "bladehide" }, "21-Bear"),
                (new[] { "snake", "iguana", "gecko", "gemtrail" }, "19-turtle"),
                (new[] { "jellyfish", "kraken", "shark", "abyss", "maja" }, "12-hippo"),
                (new[] { "sphinx" }, "lion"),
            };
            var lion = AssetDatabase.LoadAssetAtPath<AudioClip>(M + "lion.ogg");
            foreach (var d in db.dinosaurs)
            {
                if (!d) continue;
                string n = d.displayName.ToLowerInvariant();
                AudioClip clip = null;
                foreach (var (keys, c) in map)
                    if (keys.Any(k => n.Contains(k))) { clip = AssetDatabase.LoadAssetAtPath<AudioClip>(M + c + ".ogg"); break; }
                d.roar = clip ? clip : lion;
                EditorUtility.SetDirty(d);
            }
        }

        /// <summary>Long music: streamed + Vorbis so it doesn't bloat memory.</summary>
        static AudioClip LoadMusic(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as AudioImporter;
            if (imp)
            {
                var s = imp.defaultSampleSettings;
                if (s.loadType != AudioClipLoadType.Streaming || s.compressionFormat != AudioCompressionFormat.Vorbis)
                {
                    s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.6f;
                    imp.defaultSampleSettings = s; imp.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        public const string Root = "Assets/_Game";
        public const string SE = "Assets/_Game/Ripped/StealEscape";
        const string DataDir = Root + "/Data";
        const string JsonPath = "Tools/RipImport/steal_escape_zones.json";

        [Serializable] class PetJ { public string id, name, prefab, icon; public int rarity; public float income, spawn, cash, speed; }
        [Serializable] class ZoneJ { public string file, index, name, speedReq, speed, speedMax; public List<PetJ> pets; }
        [Serializable] class Root_ { public List<ZoneJ> zones; }

        // ⚡ needed to buy each Jurassic Airlines ticket (and the base for pet Required values)
        static readonly int[] ZoneStamina = { 8, 30, 80, 200, 450, 900, 1700, 3200, 6000, 11000, 20000 };

        // The original's 10 eras in order (bloxodes.com/wiki/ride-a-dino/eras), the Steal-Escape zones whose pets
        // fill each one, the Jurassic Airlines flyer and its price (Desert $25M and Snow $1B are the verified ones;
        // the rest are interpolated on the same curve until checked in game).
        public const string SEM = "Assets/_Game/Ripped/StealEggs";   // Steal-Eggs-Monster-Escape (animated monsters + biome bosses)

        // Ride a Monster: every era is monsters only (no farm animals), weakest first, the biome boss last.
        // Plain names come from the Steal-Escape pet list; "sem:Prefab|Display|Icon" are Steal-Eggs monsters.
        static readonly string[][] EraMonsters =
        {
            new[] { "sem:Kitsune|Kitsune|Kitsune", "Spider", "sem:Centaur|Centaur|", "sem:Pegasus|Pegasus|", "Spinex" },
            new[] { "Spider Ver 2", "Unicorn", "sem:WingedLamb|Winged Lamb|", "sem:HolyPeacock|Holy Peacock|", "Minotaur" },
            new[] { "Scorpion", "sem:SandSpider_Anim|Sand Spider|SandSpider", "sem:RoyalSphinx_Anim|Royal Sphinx|RoyalSphinx", "sem:Bladehide|Bladehide|Bladehide", "King Snake", "sem:Monster_Desert|Dune Colossus|" },
            new[] { "sem:Crustacia|Crustacia|Crustacia", "sem:Mantaris|Mantaris|Mantaris", "sem:Rhinotaur|Rhinotaur|Rhinotaur", "sem:GorillaKing|Gorilla King|GorillaKing", "sem:OniTiger|Oni Tiger|OniTiger", "sem:Monster_Jungle|Jungle Behemoth|" },
            new[] { "Sabertooth Tiger", "Mammoth", "King Mammoth", "Yeti", "Ice Dragon", "sem:Monster_Snow|Frost Giant|" },
            new[] { "Pterodactyl", "Triceratops", "Ankylosaurus", "Bronto" },
            new[] { "sem:PureJellyfish|Pure Jellyfish|", "sem:MutantShark|Mutant Shark|MutantShark", "Mosasaurus", "Leviathan", "sem:Kraken|Kraken|Kraken", "sem:ElMaja|El Maja|ElMaja", "sem:Monster_Ocean|Abyss Terror|" },
            new[] { "Lava Iguana", "Flaming Bull", "Cerberus", "Phoenix", "Lava Dragon", "sem:Nightflame|Nightflame|Nightflame", "sem:Monster_Vocalno|Magma Lord|" },
            new[] { "T-Rex", "Cosmic Gorilla", "Cosmic Skeleton Boss", "sem:Monster_Prehistoric|Primal Devourer|" },
            new[] { "Cosmic Gecko", "Cosmic Dragon", "Eternal Lunar Dragon", "sem:ArchAngel|Arch Angel|", "sem:Monster_Cosmic|Void Emperor|" },
        };
        // low-rarity / joke event pets left out of the monster roster
        static readonly HashSet<string> DroppedEvents = new HashSet<string> { "SacredMoth" };
        static readonly string[] ExtraEvents = { "sem:Monster_CherryBlossom|Sakura Oni|" };

        static PetJ ResolveMonster(string key, Dictionary<string, PetJ> byName)
        {
            if (!key.StartsWith("sem:")) return byName.TryGetValue(key, out var pj) ? pj : null;
            var parts = key.Substring(4).Split('|');
            return new PetJ
            {
                id = "m_" + parts[0].ToLowerInvariant(), name = parts[1],
                prefab = $"{SEM}/GameObject/{parts[0]}.prefab",
                icon = parts.Length > 2 && parts[2] != "" ? $"{SEM}/Texture2D/{parts[2]}_Icon_512.png" : null,
                rarity = 0, income = 1, spawn = 10,
            };
        }

        static readonly (string name, int[] src, string flyer, double cost)[] Eras =
        {
            ("Plains",        new[] { 1 },     "",               0),
            ("Forest",        new[] { 10 },    "Fern Flyer",     2500000),
            ("Desert",        new[] { 3 },     "Dune Hopper",    25000000),
            ("Jungle",        new[] { 4 },     "Vine Glider",    160000000),
            ("Snow",          new[] { 5 },     "Frostwing",      1000000000),
            ("Giant Forest",  new[] { 11 },    "Canopy",         6300000000),
            ("Abyss Ocean",   new[] { 7, 2 },  "Tide Rider",     40000000000),
            ("Volcano",       new[] { 6, 12 }, "Ember Wing",     250000000000),
            ("Extinction",    new[] { 8 },     "Fossil Flyer",   1600000000000),
            ("Cosmic",        new[] { 9, 13 }, "Star Sail",      10000000000000),
        };
        /// <summary>Base $/s of an era's commonest pet; each era earns ~10x the previous (original Plains: $2-$60/s).</summary>
        static double EraIncome(int era, float rankFrac) => 2.0 * Math.Pow(10, era) * Math.Pow(30, rankFrac);
        static readonly Color[] ZoneColors =
        {
            new Color(0.45f,0.85f,0.4f), new Color(0.3f,0.65f,0.35f), new Color(0.95f,0.85f,0.45f), new Color(0.25f,0.7f,0.3f),
            new Color(0.8f,0.92f,1f), new Color(0.95f,0.4f,0.25f), new Color(0.3f,0.65f,0.95f), new Color(0.85f,0.75f,0.55f),
            new Color(0.4f,0.35f,0.9f), new Color(1f,0.65f,0.85f), new Color(1f,0.75f,0.9f), new Color(0.7f,0.2f,0.25f), new Color(0.55f,0.95f,0.85f)
        };

        // source rarityType -> our ordered Rarity (by value: 8 < 7 < 9 < 6)
        static Rarity MapRarity(int r) => r switch
        {
            0 => Rarity.Common, 1 => Rarity.Uncommon, 2 => Rarity.Rare, 3 => Rarity.Epic, 4 => Rarity.Legendary, 5 => Rarity.Mythic,
            8 => Rarity.Cosmic, 7 => Rarity.Divine, 9 => Rarity.Eternal, 6 => Rarity.Secret, _ => Rarity.Common
        };

        public static GameDatabaseSO BuildAll()
        {
            foreach (var d in new[] { DataDir, DataDir + "/Pets", DataDir + "/Zones", DataDir + "/Machines", DataDir + "/Auras", Root + "/Prefabs/Pets", Root + "/Prefabs/Obstacles", Root + "/Materials" }) Dir(d);
            var json = JsonUtility.FromJson<Root_>(File.ReadAllText(JsonPath));
            var srcZones = json.zones.Where(z => !z.file.EndsWith("_0.asset") && z.name != "Event").ToDictionary(z => int.Parse(z.index));
            var zonesJ = new List<ZoneJ>();
            var byName = new Dictionary<string, PetJ>();
            foreach (var z in json.zones) if (!z.file.EndsWith("_0.asset")) foreach (var pj0 in z.pets) byName[pj0.name] = pj0;
            for (int e = 0; e < Eras.Length; e++)
            {
                var ej = new ZoneJ { name = Eras[e].name, index = (zonesJ.Count + 1).ToString(), file = "era", pets = new List<PetJ>() };
                var list = EraMonsters[e];
                for (int k = 0; k < list.Length; k++)
                {
                    var src = ResolveMonster(list[k], byName);
                    if (src == null) { Debug.LogWarning("Monster not found: " + list[k]); continue; }
                    var pj = JsonUtility.FromJson<PetJ>(JsonUtility.ToJson(src));   // copy: order/income/rarity are set per era below
                    pj.income = k + 1;                                              // keeps the listed order (weakest -> boss)
                    if (list[k].Contains("Monster_")) pj.rarity = -1;              // -1 marks the era boss
                    ej.pets.Add(pj);
                }
                zonesJ.Add(ej);
            }
            var eventJ = json.zones.FirstOrDefault(z => z.name == "Event");
            if (eventJ != null)
            {
                eventJ = JsonUtility.FromJson<ZoneJ>(JsonUtility.ToJson(eventJ));
                eventJ.pets.RemoveAll(e => DroppedEvents.Contains(e.name));
                foreach (var key in ExtraEvents) { var pj = ResolveMonster(key, byName); if (pj != null) { pj.rarity = 6; pj.income = eventJ.pets.Count + 1; eventJ.pets.Add(pj); } }
            }

            var db = Asset<GameDatabaseSO>(DataDir + "/GameDatabase.asset");
            db.economy = Asset<EconomyConfigSO>(DataDir + "/EconomyConfig.asset");
            var eco = db.economy;
            eco.baseStamina = 20f; eco.runDuration = 45f; eco.baseRideSeconds = 5f; eco.maxRideSeconds = 20f; eco.starterRideSeconds = 14f;
            eco.freeRevivesPerDay = 3; eco.penCapacity = new[] { 5, 7, 9, 12, 15, 20 }; eco.penCapacityCost = new double[] { 1000, 25000, 600000, 15000000, 500000000 };
            eco.machineUpgradeStep = 0.25f; eco.machineUpgradeBaseCost = 500; eco.machineUpgradeGrowth = 2.6f; eco.machineUpgradeMaxLevel = 20;
            eco.fuseChance = 0.5f; eco.sellSeconds = 60f; eco.offlineEfficiency = 0.35f; eco.offlineMaxHours = 8f; eco.xpPerCatch = 20f; eco.xpPerTrainSecond = 0.5f;
            EditorUtility.SetDirty(eco);
            var audio = BuildAudio();
            var prefabCache = new Dictionary<string, GameObject>();

            // ---- pets ----
            db.dinosaurs.Clear();
            var zoneMaxIncome = new List<double>();
            var zoneMidIncome = new List<double>();
            int rosterRank = 0, rosterTotal = zonesJ.Sum(z => z.pets.Count(pj => pj.rarity != -1));
            Rarity eraTopRarity = Rarity.Common;
            for (int zi = 0; zi < zonesJ.Count; zi++)
            {
                var pets = zonesJ[zi].pets.OrderBy(p => p.income).ToList();
                zoneMaxIncome.Add(pets.Count > 0 ? pets.Max(p => p.income) : 1);
                zoneMidIncome.Add(pets.Count > 0 ? pets[Mathf.Min(pets.Count - 1, pets.Count / 2 + 1)].income : 1);
                for (int k = 0; k < pets.Count; k++)
                {
                    float frac = pets.Count > 1 ? k / (float)(pets.Count - 1) : 0f;
                    int req = Mathf.RoundToInt(Mathf.Lerp(ZoneStamina[zi], ZoneStamina[zi + 1], Mathf.Pow(frac, 1.3f)));
                    bool boss = pets[k].rarity == -1;
                    var pet = MakePet(pets[k], zi, req, k, false, prefabCache);
                    // rarity climbs with the era and the rank inside it; the biome boss is the rarest of its era
                    // rarity re-divided over the whole monster roster: rank 0 (first Plains monster) = Common ...
                    // last Cosmic monster = Eternal; the biome boss is one step rarer than the strongest of its era
                    if (!boss) { pet.rarity = (Rarity)Mathf.Clamp(Mathf.FloorToInt(rosterRank * 9f / Mathf.Max(1, rosterTotal)), 0, 8); rosterRank++; eraTopRarity = pet.rarity; }
                    else pet.rarity = (Rarity)Mathf.Min((int)Rarity.Secret, (int)eraTopRarity + 1);
                    if (boss) pet.modelLength *= 1.7f;   // the bosses are the giants of each era
                    // common monsters fill the track, the strong ones are rarer and the boss is a rare sight
                    pet.spawnWeight = boss ? 0.35f : Mathf.Max(0.6f, 10f * Mathf.Pow(0.62f, k));
                    // income by era and rank (each era ~10x the last), so the 10-era ladder pays like the original
                    pet.baseIncomePerSecond = (float)Math.Round(EraIncome(zi, frac), EraIncome(zi, frac) < 100 ? 1 : 0);
                    pet.sellValue = pet.baseIncomePerSecond * 60;
                    db.dinosaurs.Add(pet);
                }
            }
            if (eventJ != null)
            {
                var pets = eventJ.pets.OrderBy(p => p.income).ToList();
                for (int k = 0; k < pets.Count; k++)
                {
                    int req = Mathf.RoundToInt(Mathf.Lerp(ZoneStamina[3], ZoneStamina[9], k / (float)Mathf.Max(1, pets.Count - 1)));
                    var ev = MakePet(pets[k], 99, req, k, true, prefabCache);
                    ev.baseIncomePerSecond = (float)Math.Round(EraIncome(3 + k, 0.8f));
                    ev.sellValue = ev.baseIncomePerSecond * 60;
                    db.dinosaurs.Add(ev);
                }
            }

            // starter mount (not catchable, not in the index)
            var dodo = zonesJ.SelectMany(z => z.pets).FirstOrDefault(p => p.name == "Kitsune");
            var starter = Asset<DinosaurConfigSO>(DataDir + "/Pets/_Starter.asset");
            starter.dinosaurId = "starter"; starter.displayName = "Starter Kitsune"; starter.rarity = Rarity.Common; starter.zoneIndex = 0;
            starter.requiredStamina = 1; starter.runSpeed = 20f; starter.captureTime = 99; starter.modelLength = 4.5f;
            starter.prefab = dodo != null ? CleanPrefab(dodo.prefab, prefabCache) : db.dinosaurs[0].prefab;
            starter.icon = dodo != null ? LoadSpriteAt(dodo.icon) : null;
            EditorUtility.SetDirty(starter);
            db.starterPet = starter;

            // ---- zones (Jurassic Airlines) ----
            db.zones.Clear();
            for (int i = 0; i < zonesJ.Count; i++)
            {
                var z = Asset<ZoneConfigSO>($"{DataDir}/Zones/{i:00}_zone_{i + 1}.asset");
                z.zoneId = "zone_" + (i + 1); z.displayName = zonesJ[i].name; z.order = i;
                z.minimumStamina = i == 0 ? 0 : ZoneStamina[i];
                z.cashCost = Eras[i].cost;
                z.themeColor = ZoneColors[i % ZoneColors.Length];
                var best = db.dinosaurs.Where(d => d.zoneIndex == i).OrderByDescending(d => d.rarity).FirstOrDefault();
                z.description = (string.IsNullOrEmpty(Eras[i].flyer) ? "" : Eras[i].flyer + " · ") + (best ? $"Rarest: {best.displayName} ({best.rarity})" : "");
                z.icon = best ? best.icon : null;
                z.music = audio.musicZones != null && audio.musicZones.Length > 0 ? audio.musicZones[i % audio.musicZones.Length] : null;
                EditorUtility.SetDirty(z);
                db.zones.Add(z);
            }

            // ---- Dino Machines ----
            db.machines.Clear();
            var mdefs = new (string id, string name, float rate, double cost, string obj)[]
            {
                ("machine_1", "Kitsune Machine", 2f, 300, "BASE/Treadmill"),
                ("machine_2", "Cerberus Machine", 5f, 15000, "TREADMILL_IAP/Treadmill_IAP_Epic"),
                ("machine_3", "Ice Dragon Machine", 12f, 250000, "TREADMILL_IAP/Treadmill_IAP_Legendary"),
                ("machine_4", "Cosmic Dragon Machine", 30f, 5000000, "TREADMILL_IAP/Treadmill_IAP_Ultimate"),
                // more tiers: every upgrade puts a cooler monster on the machine
                ("machine_5", "Phoenix Machine", 75f, 80000000, "TREADMILL_IAP/Treadmill_IAP_Ultimate"),
                ("machine_6", "Lava Dragon Machine", 180f, 1500000000, "TREADMILL_IAP/Treadmill_IAP_Ultimate"),
                ("machine_7", "Lunar Dragon Machine", 450f, 30000000000, "TREADMILL_IAP/Treadmill_IAP_Ultimate"),
                ("machine_8", "Arch Angel Machine", 1100f, 600000000000, "TREADMILL_IAP/Treadmill_IAP_Ultimate"),
            };
            for (int i = 0; i < mdefs.Length; i++)
            {
                var d = mdefs[i];
                var m = Asset<DinoMachineConfigSO>($"{DataDir}/Machines/{i:00}_{d.id}.asset");
                m.machineId = d.id; m.displayName = d.name; m.tier = i + 1; m.staminaPerSecond = d.rate; m.unlockCost = d.cost; m.sceneObjectName = d.obj;
                EditorUtility.SetDirty(m);
                db.machines.Add(m);
            }

            // ---- Auras (first four from the guides) ----
            db.auras.Clear();
            var adefs = new (string id, string name, Rarity r, float mult, double cost, Color c, int count, float radius)[]
            {
                ("aura_silver","Silver Aura",Rarity.Common,1.5f,100,new Color(0.85f,0.88f,0.95f),6,1f),
                ("aura_lime","Lime Aura",Rarity.Common,1.75f,5000,new Color(0.6f,1f,0.3f),10,1f),
                ("aura_cyan","Cyan Aura",Rarity.Uncommon,2f,75000,new Color(0.3f,0.95f,1f),12,1.1f),
                ("aura_cobalt","Cobalt Aura",Rarity.Uncommon,2.25f,1500000,new Color(0.2f,0.4f,1f),14,1.15f),
                ("aura_violet","Violet Aura",Rarity.Rare,2.5f,30000000,new Color(0.7f,0.35f,1f),18,1.2f),
                ("aura_pink","Pink Aura",Rarity.Rare,2.75f,750000000,new Color(1f,0.45f,0.8f),20,1.25f),
                ("aura_gold","Golden Aura",Rarity.Epic,3f,20000000000,new Color(1f,0.8f,0.2f),22,1.3f),
                ("aura_blaze","Blaze Aura",Rarity.Epic,3.25f,500000000000,new Color(1f,0.5f,0.15f),24,1.35f),
                ("aura_crimson","Crimson Aura",Rarity.Legendary,3.5f,12500000000000,new Color(0.9f,0.12f,0.2f),26,1.4f),
                ("aura_emerald","Emerald Aura",Rarity.Legendary,3.75f,300000000000000,new Color(0.2f,0.9f,0.5f),28,1.45f),
                ("aura_divine","Divine Aura",Rarity.Mythic,4f,5000000000000000,new Color(1f,0.95f,0.8f),32,1.5f),
            };
            for (int i = 0; i < adefs.Length; i++)
            {
                var d = adefs[i];
                var a = Asset<AuraConfigSO>($"{DataDir}/Auras/{i:00}_{d.id}.asset");
                a.auraId = d.id; a.displayName = d.name; a.rarity = d.r; a.staminaMultiplier = d.mult; a.cost = d.cost; a.requiredLevel = 1;
                a.color = d.c; a.particleCount = d.count; a.radius = d.radius;
                EditorUtility.SetDirty(a);
                db.auras.Add(a);
            }

            EditorUtility.SetDirty(db);
            BuildSkin();
            BuildRuntimeAssets();
            AssignRoars(db);
            AssetDatabase.SaveAssets();
            return db;
        }

        static DinosaurConfigSO MakePet(PetJ p, int zi, int req, int rank, bool isEvent, Dictionary<string, GameObject> cache)
        {
            string safe = new string(p.name.Where(char.IsLetterOrDigit).ToArray());
            var c = Asset<DinosaurConfigSO>($"{DataDir}/Pets/{(isEvent ? "E" : zi.ToString("00"))}_{safe}.asset");
            c.dinosaurId = p.id ?? safe.ToLower();
            c.displayName = p.name;
            c.rarity = MapRarity(p.rarity);
            c.zoneIndex = zi;
            c.isEvent = isEvent;
            c.requiredStamina = Mathf.Max(1, req);
            c.baseIncomePerSecond = p.income;
            c.captureTime = Mathf.Round((2.5f + rank * 0.45f + Mathf.Min(zi, 12) * 0.2f) * 10f) / 10f;
            c.runSpeed = 2.5f * Mathf.Min(17f, 8.5f + Mathf.Min(zi, 12) * 0.55f + rank * 0.12f);   // x2 (user: x3 was too fast, -1/3)
            c.spawnWeight = Mathf.Max(0.05f, p.spawn);
            c.sellValue = p.income * 60;
            // sizes vary a lot (user): each species gets a fixed size class from its name — ~55% normal (0.8-1.1x),
            // ~30% big (1.25-1.6x), ~15% giant (1.75-2.3x); rarer and later-era monsters are bigger on top of that
            uint hsh = 2166136261; foreach (char ch in p.name) hsh = (hsh ^ ch) * 16777619;   // stable per name
            float u = (hsh % 1000) / 1000f;
            float speciesMul = u < 0.55f ? Mathf.Lerp(0.8f, 1.1f, u / 0.55f)
                             : u < 0.85f ? Mathf.Lerp(1.25f, 1.6f, (u - 0.55f) / 0.3f)
                                         : Mathf.Lerp(1.75f, 2.3f, (u - 0.85f) / 0.15f);
            c.modelLength = 1.25f * (4.4f + (int)c.rarity * 0.3f + Mathf.Min(zi, 9) * 0.25f) * speciesMul;
            c.prefab = CleanPrefab(p.prefab, cache);
            c.icon = LoadSpriteAt(p.icon);
            if (!c.icon && c.prefab) c.icon = MonsterIconRenderer.Render(c.prefab, safe);   // no ripped icon: portrait of the model
            c.description = isEvent ? "Event pet: appears rarely anywhere on the track." : "";
            EditorUtility.SetDirty(c);
            return c;
        }

        /// <summary>Copies a ripped pet prefab into a clean prefab without lost scripts/canvases/colliders.</summary>
        static GameObject CleanPrefab(string relPath, Dictionary<string, GameObject> cache)
        {
            if (string.IsNullOrEmpty(relPath)) return null;
            if (cache.TryGetValue(relPath, out var p)) return p;
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(relPath.StartsWith("Assets/") ? relPath : $"{SE}/{relPath}");
            if (!src) { Debug.LogWarning("Missing prefab " + relPath); return null; }
            var inst = (GameObject)UnityEngine.Object.Instantiate(src);
            string name = Path.GetFileNameWithoutExtension(relPath).Replace(" ", "_");
            inst.name = name;
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            foreach (var cv in inst.GetComponentsInChildren<Canvas>(true)) if (cv) UnityEngine.Object.DestroyImmediate(cv.gameObject);
            foreach (var rt in inst.GetComponentsInChildren<RectTransform>(true)) if (rt) UnityEngine.Object.DestroyImmediate(rt.gameObject);
            foreach (var col in inst.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(col);
            foreach (var rb in inst.GetComponentsInChildren<Rigidbody>(true)) UnityEngine.Object.DestroyImmediate(rb);
            inst.transform.position = Vector3.zero;
            var saved = PrefabUtility.SaveAsPrefabAsset(inst, $"{Root}/Prefabs/Pets/{name}.prefab");
            UnityEngine.Object.DestroyImmediate(inst);
            cache[relPath] = saved;
            return saved;
        }

        static AudioLibrarySO BuildAudio()
        {
            var a = Asset<AudioLibrarySO>(DataDir + "/AudioLibrary.asset");
            AudioClip C(params string[] names)
            {
                foreach (var n in names)
                {
                    foreach (var ext in new[] { ".ogg", ".wav", ".mp3" })
                    {
                        var c = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SE}/AudioClip/{n}{ext}");
                        if (c) return c;
                    }
                }
                return null;
            }
            var all = AssetDatabase.FindAssets("t:AudioClip", new[] { SE + "/AudioClip" }).Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).Where(c => c).ToList();
            AudioClip Find(params string[] keys) => all.FirstOrDefault(c => keys.Any(k => c.name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0));
            var music = all.Where(c => c.name.IndexOf("bgm", StringComparison.OrdinalIgnoreCase) >= 0 || c.name.IndexOf("music", StringComparison.OrdinalIgnoreCase) >= 0).OrderBy(c => c.name).ToList();
            a.musicRanch = music.FirstOrDefault();
            a.musicZones = music.Skip(1).ToArray();
            if (a.musicZones.Length == 0 && a.musicRanch) a.musicZones = new[] { a.musicRanch };
            // user's own music (Assets/_Game/Audio): home background + the catching run
            var homeMusic = LoadMusic("Assets/_Game/Audio/MusicBackground.wav");
            var runMusic = LoadMusic("Assets/_Game/Audio/Bắt Monster.wav");
            if (homeMusic) a.musicRanch = homeMusic;
            if (runMusic) a.musicZones = new[] { runMusic };
            a.jump = Find("jump"); a.jumpLand = Find("land", "hit"); a.tameSuccess = Find("hatch_success", "success", "done");
            var ting = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Sfx/sfx_home_sparkle.ogg");
            if (ting) a.tameSuccess = ting;   // short "ting" when a monster is tamed (user)
            a.fail = null; a.buy = Find("buy", "purchase", "coin"); a.upgrade = Find("upgrade", "level"); a.click = Find("click", "button");
            a.confirm = Find("done_tutorial", "confirm", "reward"); a.deposit = Find("place", "collect"); a.impact = Find("hit", "slap", "impact");
            a.dinoRun = Find("run"); a.huntStart = Find("escape", "start"); a.train = Find("swing", "train"); a.secretAlert = null;   // harsh alert sounds removed on request
            EditorUtility.SetDirty(a);
            return a;
        }

        static void BuildSkin()
        {
            var s = Asset<UISkinSO>(DataDir + "/UISkin.asset");
            Sprite L(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{SE}/Sprite/{n}.asset");
            s.font = AssetDatabase.LoadAssetAtPath<Font>($"{SE}/Font/Simply Rounded.ttf") ?? AssetDatabase.LoadAssetAtPath<Font>($"{SE}/Font/Lexend-VariableFont_wght.ttf");
            s.titleFont = s.font;
            s.panel = L("bg_popup"); s.panelHeader = L("btn_purple");
            s.buttonGreen = L("btn_green"); s.buttonBlue = L("btn_index") ? L("btn_default") : null; s.buttonOrange = L("btn_orange"); s.buttonRed = L("btn_red"); s.buttonGrey = L("btn_gray");
            s.buttonBlue = L("btn_purple");
            s.frameMoney = L("frame_inventory"); s.frameItem = L("frame_pet_default"); s.frameSelect = L("frame_pet_selected");
            // give 9-slice borders to sprites the source game stretched without them
            Border("btn_gray", 40); Border("btn_default", 30); Border("frame_pet_default", 26); Border("frame_pet_selected", 26);
            Border("frame_inventory", 22); Border("cash_bar", 26); Border("frame_bag_common", 30);
            s.circle = L("bg_joystick"); s.roundButton = L("btn_round"); s.rounded = L("bg_panel"); s.white = L("White1px");
            s.jumpButton = L("btn_jump"); s.joystickBase = L("bg_joystick"); s.joystickKnob = L("control_joystick"); s.closeButton = L("btn_close");
            s.barBackground = L("cash_bar");
            s.iconMoney = L("icon_cash"); s.iconStamina = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/UI/icon_stamina_bolt.png") ?? L("icon_speed"); s.iconLock = L("icon_lock"); s.iconMap = L("icon_world"); s.iconWorld = L("icon_world");
            s.iconSettings = L("btn_setting"); s.iconCollection = L("icon_index"); s.iconIndex = L("icon_index"); s.iconStar = L("icon_star_active");
            s.iconHeart = L("icon_bag"); s.iconBag = L("icon_bag"); s.iconHome = L("icon_home"); s.iconShop = L("icon_shop"); s.iconTrophy = L("icon_star_active");
            s.iconAds = L("icon_ad"); s.iconMusic = L("icon_music"); s.iconSound = L("icon_sound"); s.iconHunt = L("icon_speed");
            s.iconArrow = L("arrow"); s.iconFinger = L("icon_tick"); s.iconCheck = L("icon_tick"); s.iconSearch = L("SearchIcon");
            s.iconTime = L("icon_clock"); s.iconBuild = L("icon_home");
            s.panelTextColor = new Color(0.22f, 0.24f, 0.34f);
            EditorUtility.SetDirty(s);
        }

        static void Border(string sprite, float px)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{SE}/Sprite/{sprite}.asset");
            if (!sp) return;
            var so = new SerializedObject(sp);
            var b = so.FindProperty("m_Border");
            if (b == null) return;
            float max = Mathf.Min(sp.rect.width, sp.rect.height) * 0.45f;
            float v = Mathf.Min(px, max);
            b.vector4Value = new Vector4(v, v, v, v);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(sp);
        }

        static void BuildRuntimeAssets()
        {
            var ra = Asset<RuntimeAssetsSO>(DataDir + "/RuntimeAssets.asset");
            var unlit = Shader.Find("RideADino/UnlitTint");
            var lit = Shader.Find("RideADino/BlockLit");
            ra.ringMaterial = Mat(Root + "/Materials/Ring.mat", unlit, new Color(1f, 0.9f, 0.2f, 0.9f), m => { m.SetFloat("_SrcBlend", 5); m.SetFloat("_DstBlend", 10); });
            var flare = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Ripped/RideDinos/Sprite/Flare01.asset");
            ra.glowMaterial = Mat(Root + "/Materials/Glow.mat", unlit, Color.white, m => { m.SetFloat("_SrcBlend", 5); m.SetFloat("_DstBlend", 1); if (flare) m.SetTexture("_BaseMap", flare.texture); });
            ra.gateMaterial = Mat(Root + "/Materials/Gate.mat", unlit, new Color(1f, 0.35f, 0.3f, 0.35f), m => { m.SetFloat("_SrcBlend", 5); m.SetFloat("_DstBlend", 10); m.SetFloat("_ScrollSpeed", 0.3f); });
            ra.blockMaterial = Mat(Root + "/Materials/Block.mat", lit, Color.white, null);
            ra.obstaclePrefabs = new GameObject[0];
            EditorUtility.SetDirty(ra);
        }

        static Material Mat(string path, Shader shader, Color color, Action<Material> setup)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetColor("_BaseColor", color);
            setup?.Invoke(m);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Sprite LoadSpriteAt(string rel)
        {
            if (string.IsNullOrEmpty(rel)) return null;
            var p = rel.StartsWith("Assets/") ? rel : $"{SE}/{rel}";
            if (rel.EndsWith(".png") && AssetImporter.GetAtPath(p) is TextureImporter ti && ti.textureType != TextureImporterType.Sprite)
            { ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Sprite>(p) ?? AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>().FirstOrDefault();
        }

        static double RoundNice(double v)
        {
            if (v <= 0) return 0;
            double mag = Math.Pow(10, Math.Floor(Math.Log10(v)) - 1);
            return Math.Round(v / mag) * mag;
        }

        public static T Asset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        static void Dir(string p) { if (!AssetDatabase.IsValidFolder(p)) { Directory.CreateDirectory(p); AssetDatabase.Refresh(); } }
    }
}
