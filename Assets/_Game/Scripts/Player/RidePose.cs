using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    /// <summary>
    /// Riding (sitting) pose taken from the Ride-a-Dino asset clip "Sitting_Player" (Mixamo rig).
    /// The clip's bone paths were CRC32-hashed by the ripper; they were resolved with
    /// Tools/RipImport/resolve_anim_paths.py. Values are local euler angles (Unity ZXY order) per bone,
    /// matching our Steal-Escape character, which uses the same Mixamo skeleton without the prefix.
    /// </summary>
    public static class RidePose
    {
        public static readonly Dictionary<string, Vector3> LocalEuler = new Dictionary<string, Vector3>
        {
            { "Spine", new Vector3(366.6561f, 0.1196f, 0.0158f) },
            { "Spine1", new Vector3(7.0178f, 2.4825f, -0.0019f) },
            { "Spine2", new Vector3(5.0127f, 2.4807f, 359.9546f) },
            { "Neck", new Vector3(351.5623f, 359.1196f, 1.4342f) },
            { "Head", new Vector3(-0.4244f, 1.5315f, 356.4544f) },
            { "LeftUpLeg", new Vector3(254.4829f, 333.7362f, 192.8833f) },
            { "RightUpLeg", new Vector3(255.0957f, 39.1045f, 163.7590f) },
            { "LeftLeg", new Vector3(359.6989f, 152.1940f, 203.8948f) },
            { "RightLeg", new Vector3(352.0281f, 229.7211f, 147.2625f) },
            { "LeftFoot", new Vector3(85.9800f, 8.3552f, 0.2445f) },
            { "RightFoot", new Vector3(76.4715f, 346.8437f, 355.0349f) },
            { "LeftArm", new Vector3(44.4659f, 337.3152f, 288.1485f) },
            { "RightArm", new Vector3(56.4932f, 17.4750f, 72.1426f) },
            { "LeftForeArm", new Vector3(274.5700f, 4.9732f, 280.8215f) },
            { "RightForeArm", new Vector3(241.9232f, 86.5170f, 1.3348f) },
            { "LeftHand", new Vector3(7.9502f, 352.0687f, 1.9057f) },
            { "RightHand", new Vector3(345.8449f, 264.4683f, 346.3726f) },
        };
    
        /// <summary>Finds the posed bones under a character model.</summary>
        public static List<(Transform bone, Quaternion rot)> Collect(Transform model)
        {
            var list = new List<(Transform, Quaternion)>();
            if (!model) return list;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (LocalEuler.TryGetValue(t.name, out var e)) list.Add((t, Quaternion.Euler(e)));
            return list;
        }

        /// <summary>Blends the sitting pose over the animator's pose (call from LateUpdate).</summary>
        public static void Apply(List<(Transform bone, Quaternion rot)> bones, float weight)
        {
            if (weight <= 0f || bones == null) return;
            foreach (var (bone, rot) in bones)
                if (bone) bone.localRotation = Quaternion.Slerp(bone.localRotation, rot, weight);
        }
    }
}
