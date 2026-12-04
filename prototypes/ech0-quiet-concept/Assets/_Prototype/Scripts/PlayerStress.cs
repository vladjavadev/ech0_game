// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;

namespace Ech0Prototype
{
    /// <summary>
    /// The hero's stress, 0..1: chaos raises it (shots, sprinting, blows taken, kills), silence lets it
    /// fall. Shadows gain fear faster the higher it is, and a zone around the hero grows with it: a
    /// shadow the zone touches is alarmed. A ring of dim red motes on the ground shows the zone.
    /// Invisibility and the metro calm it faster.
    /// </summary>
    public class PlayerStress : MonoBehaviour
    {
        public static PlayerStress Instance { get; private set; }

        /// <summary>Stress, 0..1.</summary>
        public float Level { get; private set; }

        /// <summary>The zone's radius around the hero in metres; 0 while stress is low.</summary>
        public float Radius => Level < Tuning.StressZoneMinLevel ? 0f
            : Mathf.Lerp(Tuning.StressZoneMinRadius, Tuning.StressZoneMaxRadius, (Level - Tuning.StressZoneMinLevel) / (1f - Tuning.StressZoneMinLevel));

        /// <summary>Shadows gain fear this many times faster (1 at no stress).</summary>
        public static float FearFactor => Instance == null ? 1f : 1f + Instance.Level * Tuning.StressFearBonus;

        PlayerController _player;
        float _lastChaos = -100f;
        Transform[] _motes;
        static Material _moteMaterial;

        /// <summary>Adds chaos (a shot, a blow, a kill).</summary>
        public static void Add(float amount)
        {
            if (Instance == null || amount <= 0f) return;
            Instance.Level = Mathf.Clamp01(Instance.Level + amount);
            Instance._lastChaos = Time.time;
            if (Instance.Level > Stats.MaxStress) Stats.MaxStress = Instance.Level;
        }

        /// <summary>A new run: calm.</summary>
        public void ResetStress() { Level = 0f; _lastChaos = -100f; }

        void Awake()
        {
            Instance = this;
            _player = GetComponent<PlayerController>();
            if (_moteMaterial == null) _moteMaterial = Mats.Unlit(new Color(0.55f, 0.08f, 0.08f));
            var ring = new GameObject("Stress zone").transform;
            _motes = new Transform[Tuning.StressRingMotes];
            for (int i = 0; i < _motes.Length; i++)
                _motes[i] = Mats.Prim(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.12f, _moteMaterial, false, ring, "Mote").transform;
        }

        void OnEnable() { NoiseBus.Emitted += OnNoise; }
        void OnDisable() { NoiseBus.Emitted -= OnNoise; }

        void OnNoise(Vector3 position, float radius, float strength, FearCause cause)
        {
            if (cause == FearCause.Shot && (position - transform.position).sqrMagnitude < 4f) Add(Tuning.StressPerShot);
            else if (cause == FearCause.Sprint) Add(Tuning.StressPerSprintStep);
        }

        void Update()
        {
            if (_player == null) return;
            // Calms down after a moment of quiet; faster when invisible or safe in the metro.
            float decay = _player.Underground ? Tuning.StressDecayMetro
                : _player.Invisible ? Tuning.StressDecayInvisible
                : Time.time - _lastChaos > Tuning.StressCalmDelay ? Tuning.StressDecay : 0f;
            Level = Mathf.Max(0f, Level - decay * Time.deltaTime);

            float r = _player.Underground || _player.Invisible || _player.Finished ? 0f : Radius;
            bool show = r > 0.1f;
            Vector3 c = transform.position;
            for (int i = 0; i < _motes.Length; i++)
            {
                _motes[i].gameObject.SetActive(show);
                if (!show) continue;
                float a = i / (float)_motes.Length * Mathf.PI * 2f + Time.time * 0.3f;
                _motes[i].position = new Vector3(c.x + Mathf.Cos(a) * r, c.y + 0.08f, c.z + Mathf.Sin(a) * r);
            }
        }

        /// <summary>True when the stress zone touches a point (a shadow): it is alarmed.</summary>
        public static bool Touches(Vector3 point)
        {
            if (Instance == null || Instance._player == null) return false;
            var p = Instance._player;
            if (p.Underground || p.Invisible || p.Finished) return false;
            float r = Instance.Radius;
            if (r <= 0f) return false;
            Vector3 d = point - p.transform.position;
            d.y = 0f;
            return d.sqrMagnitude < r * r;
        }
    }
}
