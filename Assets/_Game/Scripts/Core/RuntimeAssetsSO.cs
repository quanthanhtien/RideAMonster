using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    [CreateAssetMenu(fileName = "RuntimeAssets", menuName = "Game/Runtime Assets")]
    public class RuntimeAssetsSO : ScriptableObject
    {
        public Material ringMaterial;       // unlit transparent, tinted per use
        public Material glowMaterial;       // additive particle
        public Material blockMaterial;      // lit block, tinted per use
        public Material gateMaterial;       // transparent barrier
        public Texture2D ringTexture;
        public GameObject[] obstaclePrefabs;
        public Mesh[] obstacleMeshes;
    }
}
