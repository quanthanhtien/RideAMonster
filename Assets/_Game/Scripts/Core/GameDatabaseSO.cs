using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    [CreateAssetMenu(fileName = "GameDatabase", menuName = "Game/Game Database")]
    public class GameDatabaseSO : ScriptableObject
    {
        public List<DinosaurConfigSO> dinosaurs = new List<DinosaurConfigSO>();
        public List<ZoneConfigSO> zones = new List<ZoneConfigSO>();
        public List<DinoMachineConfigSO> machines = new List<DinoMachineConfigSO>();
        public List<AuraConfigSO> auras = new List<AuraConfigSO>();
        [Tooltip("Mount used to start runs before the player picks a pen pet")]
        public DinosaurConfigSO starterPet;
        public EconomyConfigSO economy;

        Dictionary<string, DinosaurConfigSO> dinoMap;

        public DinosaurConfigSO GetDino(string id)
        {
            if (dinoMap == null || dinoMap.Count != dinosaurs.Count)
            {
                dinoMap = new Dictionary<string, DinosaurConfigSO>();
                foreach (var d in dinosaurs) if (d) dinoMap[d.dinosaurId] = d;
            }
            return id != null && dinoMap.TryGetValue(id, out var c) ? c : null;
        }

        public ZoneConfigSO GetZone(string id) => zones.Find(z => z.zoneId == id);
        public AuraConfigSO GetAura(string id) => auras.Find(a => a.auraId == id);
        public DinoMachineConfigSO GetMachine(string id) => machines.Find(m => m.machineId == id);
    }
}
