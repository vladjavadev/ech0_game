// PROTOTYPE - NOT FOR PRODUCTION
// Question: Does "noise -> shadow fear -> creature" create a tense choice between sneaking and hunting?
// Date: 2026-12-03

using UnityEngine;

namespace Ech0Prototype
{
    /// <summary>
    /// Keeps DayNight.RoamerTarget wandering creatures in the district (few by day, more by night). Fills up at once on start;
    /// a killed (or, after a death, despawned) roamer is replaced after RoamerRespawnDelay, far from the player.
    /// </summary>
    public class RoamerSpawner : MonoBehaviour
    {
        float _missingTime;
        bool _filled;

        void Update()
        {
            var player = PlayerController.Instance;
            if (player == null || player.Finished) return;

            int target = DayNight.RoamerTarget;
            int count = Creature.RoamerCount;
            if (count > target)
            {
                // Dawn: extra roamers far from the player dissolve back into the city.
                Creature.DismissFarRoamer(player.transform.position, Tuning.RoamerMinSpawnDistance);
                return;
            }
            if (count == target)
            {
                _missingTime = 0f;
                _filled = true;
                return;
            }

            // Missing roamers come back slowly by day, quickly as night falls.
            float night = DayNight.Instance != null ? DayNight.Instance.Night : 0f;
            float delay = Mathf.Lerp(Tuning.RoamerRespawnDelay, Tuning.RoamerNightArrivalDelay, night);
            _missingTime += Time.deltaTime;
            if (_filled && _missingTime < delay) return;

            if (TryFindSpot(player.transform.position, out var spot))
            {
                Creature.SpawnRoamer(spot);
                _missingTime = 0f;
            }
        }

        static bool TryFindSpot(Vector3 playerPosition, out Vector3 spot)
        {
            for (int i = 0; i < 20; i++)
            {
                spot = CityLayout.RandomStreetPoint();
                float min = Tuning.RoamerMinSpawnDistance * Tuning.RoamerMinSpawnDistance;
                // Away from the player and from the base stairs (the player may come up any moment).
                if ((spot - playerPosition).sqrMagnitude > min && (spot - CityLayout.Start).sqrMagnitude > min)
                    return true;
            }
            spot = Vector3.zero;
            return false;
        }
    }
}
