// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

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
        float _crowdUntil = -100f;

        void OnEnable() { NoiseBus.Emitted += OnNoise; }
        void OnDisable() { NoiseBus.Emitted -= OnNoise; }

        /// <summary>
        /// Prototype 2: a shot or a sprint draws the CrowdCallCount nearest wandering roamers to the noise;
        /// a shot may also bring one more roamer from the city.
        /// </summary>
        void OnNoise(Vector3 position, float radius, float strength, FearCause cause)
        {
            var player = PlayerController.Instance;
            if (player == null || player.Underground || player.Invisible) return;
            if (cause == FearCause.Shot || cause == FearCause.Sprint)
                Stats.CrowdCalled += Creature.CallNearestRoamers(position, Tuning.CrowdCallCount, Tuning.CrowdCallRadius);
            if (cause != FearCause.Shot) return;
            if (Creature.RoamerCount >= DayNight.RoamerTarget + Tuning.CrowdExtraMax) return;
            if (Random.value > Tuning.CrowdSpawnChance) return;
            for (int i = 0; i < 20; i++)
            {
                Vector3 spot = CityLayout.RandomStreetPoint();
                float d = Vector3.Distance(spot, position);
                if (d < 25f || d > 45f) continue;
                Creature.SpawnRoamer(spot).HeadTo(position);
                _crowdUntil = Time.time + Tuning.CrowdLinger;
                Stats.CrowdCalled++;
                Stats.Log("Шум покликав ще одного блукача з міста");
                return;
            }
        }

        void Update()
        {
            var player = PlayerController.Instance;
            if (player == null || player.Finished) return;

            int target = DayNight.RoamerTarget;
            int count = Creature.RoamerCount;
            if (count > target && Time.time > _crowdUntil)
            {
                // Dawn: extra roamers far from the player dissolve back into the city.
                Creature.DismissFarRoamer(player.transform.position, Tuning.RoamerMinSpawnDistance);
                return;
            }
            if (count >= target)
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
