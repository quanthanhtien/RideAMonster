using UnityEngine;

namespace RideADino
{
    [CreateAssetMenu(fileName = "ZoneConfig", menuName = "Game/Zone Config")]
    public class ZoneConfigSO : ScriptableObject
    {
        public string zoneId;
        public string displayName;
        public int order;
        [Tooltip("Stamina needed before Jurassic Airlines will sell a ticket")]
        public int minimumStamina;
        [Tooltip("One-time Jurassic Airlines fare")]
        public double cashCost;
        public Color themeColor = Color.white;
        public AudioClip music;
        public Sprite icon;
        [TextArea] public string description;
    }
}
