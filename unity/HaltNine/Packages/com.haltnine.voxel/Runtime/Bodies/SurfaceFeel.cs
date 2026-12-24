#nullable enable
using System.Collections.Generic;
using UnityEngine;

namespace HaltNine.Voxel.Bodies
{
    /// <summary>
    /// How grippy and bouncy things are, by the sound set of their material. From Phase 2 these
    /// become fields of the material table.
    /// </summary>
    public static class SurfaceFeel
    {
        private static readonly Dictionary<string, (float Grip, float Bounce)> Feels = new Dictionary<string, (float, float)>
        {
            ["leather"] = (0.65f, 0.08f),
            ["cloth"] = (0.85f, 0.01f),
            ["metal"] = (0.35f, 0.32f),
            ["wood"] = (0.5f, 0.22f),
            ["paper"] = (0.55f, 0.04f),
            ["glass"] = (0.3f, 0.28f),
        };

        private static readonly Dictionary<string, PhysicsMaterial> Made = new Dictionary<string, PhysicsMaterial>();

        /// <summary>Sound sets without a feel of their own are treated like leather.</summary>
        public static PhysicsMaterial Of(string soundSet)
        {
            string key = Feels.ContainsKey(soundSet) ? soundSet : "leather";
            if (Made.TryGetValue(key, out PhysicsMaterial? known) && known != null)
            {
                return known;
            }

            (float grip, float bounce) = Feels[key];
            var made = new PhysicsMaterial(key)
            {
                staticFriction = grip * 1.15f,
                dynamicFriction = grip,
                bounciness = bounce,
                hideFlags = HideFlags.DontSave,
            };
            Made[key] = made;
            return made;
        }
    }
}
