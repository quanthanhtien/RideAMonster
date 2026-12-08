using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    [CreateAssetMenu(fileName = "AudioLibrary", menuName = "Game/Audio Library")]
    public class AudioLibrarySO : ScriptableObject
    {
        public AudioClip musicRanch;
        public AudioClip[] musicZones;
        public AudioClip jump;
        public AudioClip jumpLand;
        public AudioClip tameSuccess;
        public AudioClip fail;
        public AudioClip buy;
        public AudioClip upgrade;
        public AudioClip click;
        public AudioClip confirm;
        public AudioClip deposit;
        public AudioClip impact;
        public AudioClip footsteps;
        public AudioClip dinoRun;
        public AudioClip huntStart;
        public AudioClip train;
        public AudioClip secretAlert;
    }
}
