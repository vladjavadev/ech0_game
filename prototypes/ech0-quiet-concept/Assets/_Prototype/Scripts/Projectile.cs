// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;

namespace Ech0Prototype
{
    /// <summary>A glowing arrow from the Sphere. Raycasts each frame so it never tunnels through.</summary>
    public class Projectile : MonoBehaviour
    {
        Vector3 _direction;
        Collider _ignore;
        float _life;

        /// <summary>Sets the flight direction and the collider it must not hit (the shooter).</summary>
        public void Init(Vector3 direction, Collider ignore)
        {
            _direction = direction;
            _ignore = ignore;
        }

        void Update()
        {
            _life += Time.deltaTime;
            if (_life > Tuning.ProjectileLifetime)
            {
                Destroy(gameObject);
                return;
            }

            float step = Tuning.ProjectileSpeed * Time.deltaTime;
            // A sphere sweep instead of a thin ray: a near miss on a moving creature still counts.
            if (Physics.SphereCast(transform.position, Tuning.ProjectileHitRadius, _direction, out RaycastHit hit, step, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider != _ignore)
            {
                var creature = hit.collider.GetComponentInParent<Creature>();
                if (creature != null) creature.Hit(transform.position, _direction);
                transform.position = transform.position + _direction * hit.distance;
                Destroy(gameObject, 0.05f);
                enabled = false;
                return;
            }
            transform.position += _direction * step;
        }
    }
}
