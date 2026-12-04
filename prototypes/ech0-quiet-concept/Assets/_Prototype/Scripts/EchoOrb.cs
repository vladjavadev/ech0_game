// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;

namespace Ech0Prototype
{
    /// <summary>An Echo of memories left by a shattered creature. Walk into it to collect; it heals a little.</summary>
    public class EchoOrb : MonoBehaviour
    {
        static Material _material;
        Vector3 _origin;

        /// <summary>Drops an Echo orb at a position.</summary>
        public static void Spawn(Vector3 position, int value = 1)
        {
            if (_material == null) _material = Mats.Unlit(new Color(1f, 0.7f, 0.25f));
            var go = Mats.Prim(PrimitiveType.Sphere, new Vector3(position.x, 1f, position.z), Vector3.one * 0.35f,
                _material, keepCollider: false, name: "Echo");
            Mats.PointLight(go.transform, Vector3.zero, new Color(1f, 0.7f, 0.3f), 3f, 1.5f);
            var orb = go.AddComponent<EchoOrb>();
            orb._origin = go.transform.position;
            orb._value = value;
            if (value > 1) go.transform.localScale *= 1.4f; // a night orb is bigger: it holds more
        }

        int _value = 1;

        void Update()
        {
            transform.position = _origin + Vector3.up * Mathf.Sin(Time.time * 2f) * 0.15f;
            var player = PlayerController.Instance;
            if (player == null) return;
            Vector3 d = player.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude > Tuning.EchoPickupRadius) return;

            Stats.EchoCollected += _value;
            Upgrades.Echo += _value;
            player.Heal(Tuning.EchoHeal);
            Stats.Log($"Ехо зібрано (з собою {Upgrades.Echo}, всього {Stats.EchoCollected})");
            Destroy(gameObject);
        }
    }
}
