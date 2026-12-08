using System;
using System.IO;
using UnityEngine;

namespace RideADino
{
    /// <summary>Versioned JSON save in persistentDataPath with a backup copy (GDD 14.6/14.7).</summary>
    public static class SaveManager
    {
        public const int CurrentVersion = 2;
        static string PathMain => Path.Combine(Application.persistentDataPath, "ridadino_save.json");
        static string PathBackup => PathMain + ".bak";

        public static PlayerSaveData Load()
        {
            foreach (var p in new[] { PathMain, PathBackup })
            {
                try
                {
                    if (!File.Exists(p)) continue;
                    var data = JsonUtility.FromJson<PlayerSaveData>(File.ReadAllText(p));
                    if (data != null) return Migrate(data);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Save load failed for " + p + ": " + e.Message);
                }
            }
            return new PlayerSaveData { lastSaveUnix = TimeUtil.Now };
        }

        public static void Save(PlayerSaveData data)
        {
            try
            {
                data.version = CurrentVersion;
                data.lastSaveUnix = TimeUtil.Now;
                var json = JsonUtility.ToJson(data);
                var tmp = PathMain + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(PathMain)) File.Copy(PathMain, PathBackup, true);
                if (File.Exists(PathMain)) File.Delete(PathMain);
                File.Move(tmp, PathMain);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Save failed: " + e.Message);
            }
        }

        public static void Delete()
        {
            if (File.Exists(PathMain)) File.Delete(PathMain);
            if (File.Exists(PathBackup)) File.Delete(PathBackup);
        }

        static PlayerSaveData Migrate(PlayerSaveData d)
        {
            if (d.version < CurrentVersion) return new PlayerSaveData { lastSaveUnix = TimeUtil.Now };   // v1 layout is incompatible
            d.unlockedAuraIds ??= new System.Collections.Generic.List<string>();
            d.unlockedMachineIds ??= new System.Collections.Generic.List<string>();
            d.unlockedZoneIds ??= new System.Collections.Generic.List<string>();
            d.discoveredDinoIds ??= new System.Collections.Generic.List<string>();
            d.claimedIndexIds ??= new System.Collections.Generic.List<string>();
            d.dinosaurs ??= new System.Collections.Generic.List<OwnedDino>();
            d.securedCatches ??= new System.Collections.Generic.List<OwnedDino>();
            if (!d.unlockedZoneIds.Contains("zone_1")) d.unlockedZoneIds.Add("zone_1");
            d.equippedAuraId ??= "";
            if (string.IsNullOrEmpty(d.startZoneId)) d.startZoneId = "zone_1";
            if (d.cash < 0 || double.IsNaN(d.cash)) d.cash = 0;
            if (d.trainedStamina < 0) d.trainedStamina = 0;
            if (d.playerLevel < 1) d.playerLevel = 1;
            return d;
        }
    }
}
