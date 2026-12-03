// PROTOTYPE - NOT FOR PRODUCTION
// Question: Does "noise -> shadow fear -> creature" create a tense choice between sneaking and hunting?
// Date: 2026-12-03

using UnityEngine;

namespace Ech0Prototype
{
    /// <summary>A tiny freeze of the world on a weak-spot hit, so the crit lands with weight.</summary>
    public class HitStop : MonoBehaviour
    {
        static HitStop _instance;
        float _until;

        /// <summary>Slows the world to Tuning.HitStopScale for a moment of real time.</summary>
        public static void Trigger(float seconds)
        {
            if (_instance == null) _instance = new GameObject("Hit stop").AddComponent<HitStop>();
            _instance._until = Time.unscaledTime + seconds;
            Time.timeScale = Tuning.HitStopScale;
        }

        void Update()
        {
            if (Time.timeScale < 1f && Time.unscaledTime >= _until) Time.timeScale = 1f;
        }

        void OnDestroy() { Time.timeScale = 1f; }
    }
}
