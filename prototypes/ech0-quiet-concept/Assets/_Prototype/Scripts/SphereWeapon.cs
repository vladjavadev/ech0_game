// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;
using UnityEngine.InputSystem;

namespace Ech0Prototype
{
    /// <summary>
    /// The Sphere of Dispersion: LMB fires a glowing projectile. Every shot is loud. Charges do not
    /// come back on their own: glass caches on the streets and the metro stations refill them.
    /// </summary>
    public class SphereWeapon : MonoBehaviour
    {
        public float Charges { get; private set; } = Tuning.SphereMaxCharges;
        /// <summary>Charges after upgrades.</summary>
        public int MaxCharges => Upgrades.SphereCharges;

        /// <summary>Adds charges from a cache; they may go past the maximum by up to CacheBonusMax.</summary>
        public void AddCharges(int amount)
        {
            Charges = Mathf.Min(MaxCharges + Tuning.CacheBonusMax, Charges + amount);
        }

        /// <summary>A station or a respawn: back up to the maximum; bonus charges above it are kept.</summary>
        public void Refill()
        {
            Charges = Mathf.Max(Charges, MaxCharges);
        }

        /// <summary>A new run: exactly the maximum.</summary>
        public void ResetCharges()
        {
            Charges = MaxCharges;
        }

        PlayerController _player;
        Transform _hand;
        Material _projectileMaterial;
        float _cooldown;
        float _pulse;

        /// <summary>Called by the bootstrap with the glowing sphere held in front of the camera.</summary>
        public void Init(PlayerController player, Transform hand)
        {
            _player = player;
            _hand = hand;
            _projectileMaterial = Mats.Unlit(new Color(1f, 0.75f, 0.3f));
        }

        void Update()
        {
            _cooldown -= Time.deltaTime;

            _pulse = Mathf.MoveTowards(_pulse, 0f, Time.deltaTime * 4f);
            _hand.localScale = Vector3.one * (0.16f + 0.06f * _pulse + 0.01f * Mathf.Sin(Time.time * 3f));

            if (_player.Finished) return;
            if (!GameInput.Looking || _player.LockFrame == Time.frameCount) return;
            if (!GameInput.FirePressed || GlassCache.Active != null) return;
            if (_cooldown > 0f || Charges < 1f) return;

            Fire();
        }

        void Fire()
        {
            Charges -= 1f;
            _cooldown = Tuning.SphereFireCooldown;
            _pulse = 1f;
            Stats.ShotsFired++;

            Transform cam = _player.CameraTransform;
            Vector3 target = Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore)
                ? hit.point
                : cam.position + cam.forward * 200f;
            Vector3 start = _hand.position;
            Vector3 direction = (target - start).normalized;

            // Point blank: a creature right against you (the hand may already be inside it, where the
            // arrow's sweep cannot see it) takes the hit at once, along the camera's ray.
            var close = PointBlankCreature(cam);
            if (close != null)
            {
                close.Hit(cam.position, cam.forward);
                NoiseBus.Emit(_player.transform.position, Tuning.ShotNoiseRadius, Tuning.ShotNoiseStrength, FearCause.Shot);
                return;
            }

            var go = Mats.Prim(PrimitiveType.Sphere, start, Vector3.one * 0.15f, _projectileMaterial, keepCollider: false, name: "Arrow");
            var trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = _projectileMaterial;
            trail.time = 0.15f;
            trail.widthMultiplier = 0.08f;
            go.AddComponent<Projectile>().Init(direction, _player.Controller);

            NoiseBus.Emit(_player.transform.position, Tuning.ShotNoiseRadius, Tuning.ShotNoiseStrength, FearCause.Shot);
        }

        Creature PointBlankCreature(Transform cam)
        {
            Vector3 probe = cam.position + cam.forward * Tuning.PointBlankReach;
            Creature best = null;
            float bestDistance = float.MaxValue;
            foreach (var c in Physics.OverlapCapsule(cam.position, probe, Tuning.PointBlankRadius, ~0, QueryTriggerInteraction.Ignore))
            {
                if (c == _player.Controller) continue;
                var creature = c.GetComponentInParent<Creature>();
                if (creature == null) continue;
                float d = Vector3.Distance(c.ClosestPoint(cam.position), cam.position);
                if (d < bestDistance) { bestDistance = d; best = creature; }
            }
            return best;
        }
    }
}
