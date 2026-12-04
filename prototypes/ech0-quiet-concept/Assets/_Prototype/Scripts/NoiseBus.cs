// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;

namespace Ech0Prototype
{
    /// <summary>What frightened a shadow. It decides which creature is born.</summary>
    public enum FearCause { Step, Sprint, Shot, Presence }

    /// <summary>Carries every noise the player makes to whoever listens (the shadows).</summary>
    public static class NoiseBus
    {
        /// <summary>Raised with the noise position, its radius, its strength and its cause.</summary>
        public static event System.Action<Vector3, float, float, FearCause> Emitted;

        /// <summary>Makes a noise at a position.</summary>
        public static void Emit(Vector3 position, float radius, float strength, FearCause cause)
        {
            Emitted?.Invoke(position, radius, strength, cause);
        }
    }
}
