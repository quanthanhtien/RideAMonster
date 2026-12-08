using UnityEngine;

namespace RideADino
{
    /// <summary>Dino Machine: stand on it and it trains automatically (stamina per second).</summary>
    [CreateAssetMenu(fileName = "MachineConfig", menuName = "Game/Dino Machine Config")]
    public class DinoMachineConfigSO : ScriptableObject
    {
        public string machineId;
        public string displayName;
        public int tier;
        public float staminaPerSecond = 0.5f;
        public double unlockCost;
        public string sceneObjectName;
    }
}
