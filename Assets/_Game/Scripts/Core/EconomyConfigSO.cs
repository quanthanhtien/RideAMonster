using UnityEngine;

namespace RideADino
{
    [CreateAssetMenu(fileName = "EconomyConfig", menuName = "Game/Economy Config")]
    public class EconomyConfigSO : ScriptableObject
    {
        [Header("Stamina")]
        public float baseStamina = 10f;
        [Header("Run")]
        public float runDuration = 45f;
        public float baseRideSeconds = 5f;          // ride time when stamina == required
        public float maxRideSeconds = 20f;
        public float starterRideSeconds = 14f;
        public int freeRevivesPerDay = 3;
        [Header("Pen")]
        public int[] penCapacity = { 5, 7, 9, 12, 15, 20 };
        public double[] penCapacityCost = { 1000, 12000, 150000, 2000000, 30000000 };
        [Header("Machine upgrade board")]
        public float machineUpgradeStep = 0.25f;
        public double machineUpgradeBaseCost = 500;
        public float machineUpgradeGrowth = 2.6f;
        public int machineUpgradeMaxLevel = 20;
        [Header("Fuse / sell / offline")]
        public float fuseChance = 0.5f;
        public float sellSeconds = 60f;             // sell value = income * this
        public float offlineEfficiency = 0.35f;
        public float offlineMaxHours = 8f;
        public float xpPerCatch = 20f;
        public float xpPerTrainSecond = 0.5f;
    }
}
