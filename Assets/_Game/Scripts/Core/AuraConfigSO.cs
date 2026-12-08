using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    [CreateAssetMenu(fileName = "AuraConfig", menuName = "Game/Aura Config")]
    public class AuraConfigSO : ScriptableObject
    {
        public string auraId;
        public string displayName;
        public Rarity rarity;
        public float staminaMultiplier = 1f;
        public double cost;
        public int requiredLevel;
        public Color color = Color.white;
        public int particleCount = 10;
        public float radius = 1f;
    }
}
