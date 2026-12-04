// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ech0Prototype
{
    /// <summary>
    /// A dark glass cache on a street with sphere charges glowing inside. A short press of E smashes it:
    /// few charges, loud. Holding E starts the "don't crack the glass" timing game: three hits in the
    /// moving zone open it quietly for more charges; three misses crack it and it shatters (as a smash).
    /// </summary>
    public class GlassCache : MonoBehaviour
    {
        static readonly List<GlassCache> All = new List<GlassCache>();
        static readonly Color Amber = new Color(1f, 0.75f, 0.3f);

        /// <summary>The cache the player stands at (for the HUD prompt), if any.</summary>
        public static GlassCache Near { get; private set; }
        /// <summary>The cache whose timing game is open, if any.</summary>
        public static GlassCache Active { get; private set; }

        /// <summary>Where the moving marker is on the bar, 0..1.</summary>
        public float Marker { get; private set; }
        /// <summary>Centre of the zone to hit, 0..1.</summary>
        public float ZoneCenter { get; private set; }
        /// <summary>Width of the zone to hit, 0..1.</summary>
        public float ZoneWidth { get; private set; }
        public int Hits { get; private set; }
        public int Cracks { get; private set; }
        /// <summary>Time of the last miss, for the HUD's red flash.</summary>
        public float LastMissTime { get; private set; } = -100f;

        Transform _glass;
        Light _light;
        float _pressStart = -1f;   // when E went down while idle at the cache; -1 when not pressed
        bool _waitRelease;         // the game opened on a hold: ignore E until it is let go
        float _markerTime;
        bool _broken;

        /// <summary>Places caches on streets, spread apart and away from the start.</summary>
        public static void BuildAll(Transform parent)
        {
            All.Clear();
            Near = Active = null;
            var placed = new List<Vector3>();
            for (int attempt = 0; attempt < 600 && placed.Count < Tuning.CacheCount; attempt++)
            {
                Vector3 p = CityLayout.RandomStreetPoint();
                if (Vector3.Distance(p, CityLayout.Start) < Tuning.CacheStartClearance) continue;
                bool tooClose = false;
                foreach (var q in placed) if (Vector3.Distance(p, q) < Tuning.CacheMinSpacing) { tooClose = true; break; }
                if (tooClose) continue;
                placed.Add(p);
                Build(parent, p);
            }
        }

        static void Build(Transform parent, Vector3 position)
        {
            var go = new GameObject("Glass cache");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            var c = go.AddComponent<GlassCache>();

            var dark = Mats.Lit(new Color(0.05f, 0.05f, 0.07f));
            Mats.Prim(PrimitiveType.Cube, new Vector3(0f, 0.1f, 0f), new Vector3(0.9f, 0.2f, 0.6f), dark, true, go.transform, "Base");
            var glass = Mats.Prim(PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(0.8f, 0.6f, 0.5f), GlassMaterial(), true, go.transform, "Glass");
            c._glass = glass.transform;
            var glow = Mats.Unlit(Amber * 1.5f);
            for (int i = 0; i < 3; i++)
                Mats.Prim(PrimitiveType.Sphere, new Vector3(-0.2f + 0.2f * i, 0.32f, Random.Range(-0.08f, 0.08f)), Vector3.one * 0.12f, glow, false, go.transform, "Charge");
            c._light = Mats.PointLight(go.transform, new Vector3(0f, 0.6f, 0f), Amber, 3f, 0.8f);
            All.Add(c);
        }

        /// <summary>See-through dark glass: URP Lit switched to transparent.</summary>
        static Material GlassMaterial()
        {
            var m = Mats.Lit(new Color(0.08f, 0.1f, 0.14f, 0.45f));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_Smoothness", 0.92f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        void Update()
        {
            if (_broken) return;
            _light.intensity = 0.8f + 0.15f * Mathf.Sin(Time.time * 2.3f + transform.position.x);

            var player = PlayerController.Instance;
            if (player == null) return;
            float distance = Vector3.Distance(player.transform.position, transform.position);

            if (Active == this)
            {
                if (distance > Tuning.UseRadius * 1.6f || player.Finished) { Close(); return; }
                PlayGame();
                return;
            }

            bool near = distance < Tuning.UseRadius && !player.Finished && Active == null;
            if (near) Near = this; else if (Near == this) Near = null;
            if (!near) { _pressStart = -1f; return; }

            if (GameInput.UsePressed) _pressStart = Time.time;
            if (_pressStart < 0f) return;
            if (!GameInput.UseHeld)
            {
                _pressStart = -1f;
                Smash(player);                   // a short press: break it
            }
            else if (Time.time - _pressStart >= Tuning.CacheHoldToOpen)
            {
                _pressStart = -1f;
                Open();                          // held: the careful way
            }
        }

        void Open()
        {
            Active = this;
            Near = null;
            Hits = 0;
            _waitRelease = true;
            _markerTime = 0f;
            NewZone();
        }

        void Close()
        {
            if (Active == this) Active = null;
            Hits = 0;
        }

        void NewZone()
        {
            ZoneWidth = Mathf.Max(0.05f, Tuning.CacheZoneWidth - Hits * Tuning.CacheZoneShrink);
            ZoneCenter = Random.Range(ZoneWidth / 2f + 0.05f, 1f - ZoneWidth / 2f - 0.05f);
        }

        void PlayGame()
        {
            float speed = Tuning.CacheMarkerSpeed * (1f + Hits * Tuning.CacheMarkerSpeedup);
            _markerTime += Time.deltaTime * speed;
            Marker = Mathf.PingPong(_markerTime, 1f);

            if (_waitRelease)
            {
                if (!GameInput.UseHeld) _waitRelease = false;
                return;
            }
            if (!GameInput.UsePressed) return;

            if (Mathf.Abs(Marker - ZoneCenter) <= ZoneWidth / 2f)
            {
                Hits++;
                if (Hits >= Tuning.CacheHitsNeeded) { QuietOpen(PlayerController.Instance); return; }
                NewZone();
            }
            else
            {
                Cracks++;
                LastMissTime = Time.time;
                AddCrackLine();
                if (Cracks >= Tuning.CacheCracksToBreak) Smash(PlayerController.Instance);
            }
        }

        void AddCrackLine()
        {
            var line = Mats.Prim(PrimitiveType.Cube, Vector3.zero, new Vector3(0.9f, 0.015f, 1.02f),
                Mats.Unlit(new Color(0.75f, 0.8f, 0.9f)), false, _glass, "Crack");
            line.transform.localPosition = new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(-0.25f, 0.25f), 0f);
            line.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-50f, 50f));
            line.transform.localScale = new Vector3(Random.Range(0.4f, 0.9f), 0.03f, 1.02f);
        }

        void QuietOpen(PlayerController player)
        {
            Give(player, Tuning.CacheQuietCharges);
            PrototypeHud.Flash($"Скло відкрито обережно: +{Tuning.CacheQuietCharges} заряди");
            Stats.Log($"Скляна скриня: тихо відкрито, +{Tuning.CacheQuietCharges}");
            Vfx.SealBurst(transform.position + Vector3.up * 0.5f, Amber);
            Finish(false);
        }

        void Smash(PlayerController player)
        {
            Give(player, Tuning.CacheSmashCharges);
            PrototypeHud.Flash($"Скло розбито: +{Tuning.CacheSmashCharges} заряди. Це чули");
            Stats.Log($"Скляна скриня: розбито, +{Tuning.CacheSmashCharges}, шум");
            NoiseBus.Emit(transform.position, Tuning.CacheSmashNoiseRadius, Tuning.CacheSmashNoiseStrength, FearCause.Shot);
            Finish(true);
        }

        static void Give(PlayerController player, int charges)
        {
            if (player == null) return;
            var weapon = player.GetComponent<SphereWeapon>();
            if (weapon != null) weapon.AddCharges(charges);
        }

        void Finish(bool shatter)
        {
            _broken = true;
            Close();
            if (Near == this) Near = null;
            All.Remove(this);
            if (shatter) StartCoroutine(Shatter());
            else Destroy(gameObject);
        }

        System.Collections.IEnumerator Shatter()
        {
            // Hide the cache; throw a handful of dark glass shards that fall, settle and are gone.
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            foreach (var col in GetComponentsInChildren<Collider>()) col.enabled = false;
            _light.enabled = false;
            var shardMaterial = Mats.Lit(new Color(0.1f, 0.12f, 0.16f));
            var shards = new List<Transform>();
            var velocities = new List<Vector3>();
            for (int i = 0; i < Tuning.CacheShardCount; i++)
            {
                var s = Mats.Prim(PrimitiveType.Cube, transform.position + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.3f, 0.7f), Random.Range(-0.2f, 0.2f)),
                    new Vector3(Random.Range(0.05f, 0.18f), 0.01f, Random.Range(0.05f, 0.15f)), shardMaterial, false, null, "Glass shard");
                s.transform.rotation = Random.rotation;
                shards.Add(s.transform);
                velocities.Add(new Vector3(Random.Range(-3f, 3f), Random.Range(1.5f, 4f), Random.Range(-3f, 3f)));
            }
            Vfx.SealBurst(transform.position + Vector3.up * 0.5f, new Color(0.6f, 0.7f, 0.9f));
            float t = 0f;
            while (t < 2.5f)
            {
                t += Time.deltaTime;
                for (int i = 0; i < shards.Count; i++)
                {
                    var s = shards[i];
                    if (s.position.y <= 0.02f) continue;
                    velocities[i] += Vector3.up * Tuning.Gravity * Time.deltaTime;
                    s.position += velocities[i] * Time.deltaTime;
                    s.Rotate(velocities[i] * 60f * Time.deltaTime, Space.World);
                    if (s.position.y < 0.02f) s.position = new Vector3(s.position.x, 0.02f, s.position.z);
                }
                yield return null;
            }
            foreach (var s in shards) Destroy(s.gameObject);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            All.Remove(this);
            if (Near == this) Near = null;
            if (Active == this) Active = null;
        }
    }
}
