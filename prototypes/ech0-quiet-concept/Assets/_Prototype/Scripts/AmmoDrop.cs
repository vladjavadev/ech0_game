// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using System.Collections.Generic;
using UnityEngine;

namespace Ech0Prototype
{
    /// <summary>
    /// Sphere charges a shattered creature may leave: three small pale-gold motes circling each other.
    /// Walk into them to take them (they may go past the maximum, like a cache's); they fade after a
    /// while. Whether a kill drops them is pseudo-random: a shuffled deck (AmmoDropDeckHits of
    /// AmmoDropDeckSize cards drop) and never more than AmmoDropMaxMisses misses in a row.
    /// </summary>
    public class AmmoDrop : MonoBehaviour
    {
        static readonly Color Gold = new Color(1f, 0.92f, 0.6f);
        static readonly List<bool> Deck = new List<bool>();
        static int _missesInARow;
        static Material _material;

        int _charges;
        float _age;
        Vector3 _origin;
        Transform[] _motes;

        /// <summary>Draws the next card: true when this kill drops charges.</summary>
        public static bool Draw()
        {
            if (_missesInARow >= Tuning.AmmoDropMaxMisses) { _missesInARow = 0; return true; }
            if (Deck.Count == 0)
            {
                for (int i = 0; i < Tuning.AmmoDropDeckSize; i++) Deck.Add(i < Tuning.AmmoDropDeckHits);
                for (int i = Deck.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (Deck[i], Deck[j]) = (Deck[j], Deck[i]); }
            }
            bool hit = Deck[Deck.Count - 1];
            Deck.RemoveAt(Deck.Count - 1);
            _missesInARow = hit ? 0 : _missesInARow + 1;
            return hit;
        }

        /// <summary>A new run: a fresh deck.</summary>
        public static void ResetDeck()
        {
            Deck.Clear();
            _missesInARow = 0;
        }

        /// <summary>Leaves charges at a position.</summary>
        public static void Spawn(Vector3 position, int charges)
        {
            if (charges <= 0) return;
            if (_material == null) _material = Mats.Unlit(Gold * 1.4f);
            var go = new GameObject("Sphere charges");
            go.transform.position = new Vector3(position.x, 0.8f, position.z);
            var drop = go.AddComponent<AmmoDrop>();
            drop._charges = charges;
            drop._origin = go.transform.position;
            drop._motes = new Transform[3];
            for (int i = 0; i < 3; i++)
                drop._motes[i] = Mats.Prim(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.14f, _material, false, go.transform, "Mote").transform;
            Mats.PointLight(go.transform, Vector3.zero, Gold, 2.5f, 1.2f);
        }

        void Update()
        {
            _age += Time.deltaTime;
            float left = Tuning.AmmoDropLifetime - _age;
            if (left <= 0f) { Destroy(gameObject); return; }

            // Circling motes; they blink in the last seconds before they fade.
            transform.position = _origin + Vector3.up * Mathf.Sin(_age * 2.5f) * 0.1f;
            bool show = left > 5f || Mathf.Sin(_age * 14f) > -0.3f;
            for (int i = 0; i < _motes.Length; i++)
            {
                float a = _age * 3f + i * Mathf.PI * 2f / 3f;
                _motes[i].localPosition = new Vector3(Mathf.Cos(a) * 0.22f, Mathf.Sin(a * 1.3f) * 0.08f, Mathf.Sin(a) * 0.22f);
                _motes[i].gameObject.SetActive(show);
            }

            var player = PlayerController.Instance;
            if (player == null) return;
            Vector3 d = player.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude > Tuning.AmmoPickupRadius) return;

            var weapon = player.GetComponent<SphereWeapon>();
            if (weapon != null) weapon.AddCharges(_charges);
            PrototypeHud.Flash($"+{_charges} заряди");
            Stats.Log($"Заряди з істоти: +{_charges}");
            Destroy(gameObject);
        }
    }
}
