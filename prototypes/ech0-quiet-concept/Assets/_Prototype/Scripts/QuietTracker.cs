// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;

namespace Ech0Prototype
{
    /// <summary>Counts the interiors the player has entered and whether they reached the roofs, for the hypothesis.</summary>
    public class QuietTracker : MonoBehaviour
    {
        bool[] _entered;

        void Update()
        {
            var player = PlayerController.Instance;
            if (player == null) return;
            if (_entered == null) _entered = new bool[QuietWorld.InteriorCount];
            Vector3 p = player.transform.position;

            for (int k = 0; k < _entered.Length; k++)
            {
                if (_entered[k]) continue;
                Vector3 c = QuietWorld.InteriorCenter(k);
                if (Mathf.Abs(p.x - c.x) < 4.6f && Mathf.Abs(p.z - c.z) < 4.6f && p.y < Tuning.RoomHeight)
                {
                    _entered[k] = true;
                    Stats.InteriorsEntered++;
                    Stats.Log($"Інтер'єр: {QuietWorld.InteriorName(k)} ({Stats.InteriorsEntered}/{_entered.Length})");
                }
            }

            if (!Stats.RoofReached && p.y > Tuning.RouteRoofHeight - 0.5f && Mathf.Abs(p.x) < 60f)
            {
                Stats.RoofReached = true;
                Stats.Log("Дах: маршрут над вулицями, істоти сюди не залізуть");
            }
        }
    }
}
