using UnityEngine;

namespace RideADino
{
    /// <summary>A rideable/catchable pet (monster) species.</summary>
    [CreateAssetMenu(fileName = "PetConfig", menuName = "Game/Pet Config")]
    public class DinosaurConfigSO : ScriptableObject
    {
        public string dinosaurId;
        public string displayName;
        public Rarity rarity;
        public int zoneIndex;
        [Tooltip("⚡ Required: player stamina must be >= this to ride (x size multiplier)")]
        public int requiredStamina;
        public float baseIncomePerSecond;
        [Tooltip("Seconds of riding needed to fill the capture heart")]
        public float captureTime = 4f;
        public float runSpeed = 9f;
        public float spawnWeight = 1f;
        public bool isEvent;
        public double sellValue;
        public GameObject prefab;
        public Sprite icon;
        public AudioClip roar;
        public Color tint = Color.white;
        public float modelLength = 3f;
        [TextArea] public string description;

        public int RequiredFor(PetSize s) => Mathf.Max(1, Mathf.RoundToInt(requiredStamina * SizeInfo.Required(s)));
    }
}
