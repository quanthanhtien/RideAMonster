using UnityEngine;

namespace RideADino
{
    /// <summary>Initializes runtime-only pieces after all scene services exist.</summary>
    [DefaultExecutionOrder(-10)]
    public class GameBootstrap : MonoBehaviour
    {
        public WorldMap map;

        void Start()
        {
            var g = GameManager.I;
            if (!g || !map) return;
            if (PlayerController.I) PlayerController.I.Teleport(map.SpawnPoint, 0f);
            if (AudioManager.I && g.audioLibrary) AudioManager.I.PlayMusic(g.audioLibrary.musicRanch);
            Analytics.Log("session_start", ("level", g.Data.playerLevel), ("tutorial_step", g.Data.tutorialStep));
            if (g.Data.tutorialStep == 0) Analytics.Log("tutorial_started");
        }
    }
}
