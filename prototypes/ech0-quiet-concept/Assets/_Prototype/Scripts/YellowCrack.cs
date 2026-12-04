// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ech0Prototype
{
    /// <summary>
    /// A yellow crack hanging in the air over a street: a seam to the real world. Holding it shut is a
    /// minigame of silence: hold E and keep the crosshair on the light wandering along the seam, without
    /// moving or making noise, until the ring fills. Strain builds when you lose the light, move, take a
    /// hit or something loud happens nearby; full strain and the crack bursts with a crash that frightens
    /// every shadow around. Sealed, it leaves a trace in the real world: a line of a message, a word on a
    /// wall, a pile of rubble gone, and a warm light that calms the shadows near it.
    /// </summary>
    public class YellowCrack : MonoBehaviour
    {
        // Placeholder lines for narrative design: the message assembles in the order cracks are sealed.
        static readonly string[] MessageLines =
        {
            "«Якщо ти це читаєш — ти ще спиш.»",
            "«Ми тримаємо світло ввімкненим. Іди на нього.»",
            "«Не вір тіням, що стоять до тебе спиною.»",
            "«Прокинься раніше, ніж згасне останній ліхтар.»",
        };
        static readonly string[] WallWords = { "ТИ", "ЩЕ", "НЕ", "ПРОКИНУВСЯ" };

        static readonly List<YellowCrack> All = new List<YellowCrack>();
        static readonly List<Vector3> CalmLights = new List<Vector3>();
        static readonly Color CrackColor = new Color(1f, 0.85f, 0.25f);

        /// <summary>The crack the player is holding right now, for the HUD.</summary>
        public static YellowCrack Active { get; private set; }
        /// <summary>The crack the player stands at (prompt), for the HUD.</summary>
        public static YellowCrack Near { get; private set; }
        public static int SealedCount { get; private set; }
        public static int Total => All.Count + SealedCount;
        /// <summary>The last line of the message revealed, and when.</summary>
        public static string LastMessage { get; private set; }
        public static float LastMessageTime { get; private set; } = -100f;
        /// <summary>Every message line revealed so far.</summary>
        public static readonly List<string> Revealed = new List<string>();

        /// <summary>0..1: how far the seam is held shut.</summary>
        public float Progress { get; private set; }
        /// <summary>0..1: strain; at 1 the crack bursts.</summary>
        public float Strain { get; private set; }
        /// <summary>True while the wandering light is inside the ring.</summary>
        public bool OnTarget { get; private set; }
        /// <summary>The ring you steer with the mouse, in the HUD field (-1..1, centre 0).</summary>
        public Vector2 Ring { get; private set; }
        /// <summary>The wandering light, in the same field.</summary>
        public Vector2 Dot { get; private set; }

        Transform _seam;
        Light _light;
        float _t;
        float _cooldown;
        float _lastSeenDamageTime;
        bool _wasHolding;
        float _holdTime;
        float _phase;
        float _dotClock;

        /// <summary>Builds a crack at a street point.</summary>
        public static YellowCrack Build(Vector3 position)
        {
            var go = new GameObject("Yellow crack");
            go.transform.position = new Vector3(position.x, 0f, position.z);
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            var crack = go.AddComponent<YellowCrack>();
            crack.BuildVisuals();
            All.Add(crack);
            return crack;
        }

        /// <summary>Forgets everything from an earlier play session (statics survive without a domain reload).</summary>
        public static void ResetAll()
        {
            All.Clear();
            CalmLights.Clear();
            Revealed.Clear();
            SealedCount = 0;
            LastMessage = null;
            LastMessageTime = -100f;
            Active = Near = null;
        }

        /// <summary>Fear multiplier for a shadow at a point: calmer near the light of a sealed crack.</summary>
        public static float FearFactor(Vector3 point)
        {
            foreach (var c in CalmLights)
            {
                Vector3 d = c - point;
                d.y = 0f;
                if (d.magnitude < Tuning.CrackCalmRadius) return Tuning.CrackCalmFearFactor;
            }
            return 1f;
        }

        void BuildVisuals()
        {
            _seam = new GameObject("Seam").transform;
            _seam.SetParent(transform, false);
            var glow = Mats.Unlit(CrackColor * 1.3f);

            // A jagged vertical seam: a zigzag of thin glowing segments with a few short branches.
            Vector3 p = new Vector3(0f, Tuning.CrackBottom, 0f);
            float top = Tuning.CrackBottom + Tuning.CrackHeight;
            float width = 0.09f;
            while (p.y < top)
            {
                Vector3 next = new Vector3(Mathf.Clamp(p.x + Random.Range(-0.35f, 0.35f), -0.5f, 0.5f), p.y + Random.Range(0.25f, 0.45f), 0f);
                Segment(p, next, width, glow);
                if (Random.value < 0.35f)
                    Segment(next, next + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.1f, 0.25f), 0f), width * 0.5f, glow);
                p = next;
                width = Mathf.Max(0.04f, width * (p.y < top / 2f ? 1.08f : 0.9f)); // widest in the middle
            }

            _light = Mats.PointLight(transform, new Vector3(0f, Tuning.CrackBottom + Tuning.CrackHeight / 2f, 0f), CrackColor, 7f, 2.5f);

            // Motes of yellow light drifting up from the seam
            var motes = Vfx.MakeSystem("Motes", transform.position + Vector3.up * (Tuning.CrackBottom + Tuning.CrackHeight / 2f), Vfx.AdditiveMaterial());
            motes.transform.SetParent(transform, true);
            var main = motes.main;
            main.loop = true;
            main.duration = 1f;
            main.stopAction = ParticleSystemStopAction.None;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            main.startColor = new ParticleSystem.MinMaxGradient(CrackColor, new Color(1f, 1f, 0.7f));
            main.gravityModifier = -0.05f;
            var emission = motes.emission;
            emission.rateOverTime = 12f;
            var shape = motes.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.8f, Tuning.CrackHeight, 0.1f);
            motes.Play();
        }

        void Segment(Vector3 from, Vector3 to, float width, Material material)
        {
            Vector3 mid = (from + to) / 2f;
            Vector3 dir = to - from;
            var seg = Mats.Prim(PrimitiveType.Cube, mid, new Vector3(width, dir.magnitude, 0.03f), material, false, _seam, "Seam piece");
            seg.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
        }

        void OnEnable() { NoiseBus.Emitted += OnNoise; }
        void OnDisable() { NoiseBus.Emitted -= OnNoise; }

        void OnNoise(Vector3 position, float radius, float strength, FearCause cause)
        {
            if (Active != this) return;
            Vector3 d = position - transform.position;
            d.y = 0f;
            if (d.magnitude > Tuning.CrackNoiseRadius) return;
            // Your own quiet steps do not count (you should not be walking anyway); loud noises do.
            if (cause == FearCause.Step) return;
            Strain += strength * Tuning.CrackNoiseStrain;
        }

        void Update()
        {
            var player = PlayerController.Instance;
            if (player == null) return;
            _t += Time.deltaTime;
            _light.intensity = 2.5f * (0.75f + 0.25f * Mathf.PerlinNoise(_t * 3f, 0.7f)) * (1f + Progress);
            _cooldown -= Time.deltaTime;

            Vector3 flat = player.transform.position - transform.position;
            flat.y = 0f;
            bool near = !player.Underground && !player.Finished && flat.magnitude < Tuning.CrackUseRadius;
            if (near) Near = this; else if (Near == this) Near = null;

            var kb = Keyboard.current;
            bool holding = near && _cooldown <= 0f && kb != null && kb.eKey.isPressed;
            if (holding) Active = this; else if (Active == this) Active = null;
            if (!holding)
            {
                _wasHolding = false;
                Strain = Mathf.Max(0f, Strain - Tuning.CrackStrainDecay * Time.deltaTime);
                Progress = Mathf.Max(0f, Progress - Tuning.CrackProgressDecay * Time.deltaTime);
                _lastSeenDamageTime = player.LastDamageTime;
                return;
            }

            // A fresh hold: the ring and the light both start in the middle.
            if (!_wasHolding)
            {
                _holdTime = 0f;
                _phase = _t;
                Ring = Dot = Vector2.zero;
            }
            _holdTime += Time.deltaTime;

            // The mouse moves the ring (looking is frozen while you hold the crack).
            var mouse = Mouse.current;
            if (mouse != null)
                Ring += mouse.delta.ReadValue() * Tuning.CrackRingMouseSpeed;
            if (Ring.magnitude > 1f) Ring = Ring.normalized;

            // The light follows its own looping path, faster as the seam closes.
            _dotClock += Time.deltaTime * (1f + Progress * Tuning.CrackSpeedUp) * Tuning.CrackDotSpeed;
            float u = _dotClock + _phase;
            Dot = new Vector2(
                Mathf.Sin(u * 1.3f) * 0.6f + Mathf.Sin(u * 2.9f) * 0.2f,
                Mathf.Sin(u * 1.1f + Mathf.Sin(u * 0.7f)) * 0.55f + Mathf.Cos(u * 2.3f) * 0.15f)
                * Mathf.Clamp01(_holdTime / 1.5f); // eases out of the centre at the start

            OnTarget = Vector2.Distance(Ring, Dot) < Tuning.CrackRingRadius;

            if (OnTarget)
            {
                Progress += Time.deltaTime / Tuning.CrackHoldTime;
                Strain = Mathf.Max(0f, Strain - Tuning.CrackOnTargetRelief * Time.deltaTime);
            }
            else
            {
                Progress = Mathf.Max(0f, Progress - Tuning.CrackProgressDecay * Time.deltaTime);
                if (_holdTime > Tuning.CrackGraceTime)
                    Strain += Tuning.CrackOffTargetStrain * Time.deltaTime;
            }
            if (player.IsMoving) Strain += Tuning.CrackMoveStrain * Time.deltaTime;
            if (player.LastDamageTime > _lastSeenDamageTime)
            {
                _lastSeenDamageTime = player.LastDamageTime;
                Strain += Tuning.CrackDamageStrain;
            }

            _wasHolding = true;
            if (Strain >= 1f) Burst();
            else if (Progress >= 1f) Seal();
        }

        /// <summary>Failed: a loud crash that frightens the shadows around; the crack stays for another try.</summary>
        void Burst()
        {
            Strain = 0f;
            Progress = 0f;
            _cooldown = Tuning.CrackRetryDelay;
            _wasHolding = false;
            Active = null;
            Vector3 center = transform.position + Vector3.up * (Tuning.CrackBottom + Tuning.CrackHeight / 2f);
            Vfx.SealBurst(center, new Color(1f, 0.45f, 0.15f));
            NoiseBus.Emit(transform.position, Tuning.CrackBurstNoiseRadius, Tuning.CrackBurstNoiseStrength, FearCause.Shot);
            Stats.Log("Розкол тріснув із гуркотом — тіні довкола злякалися");
        }

        /// <summary>Held shut: the crack closes and leaves its trace in the real world.</summary>
        void Seal()
        {
            Active = null;
            if (Near == this) Near = null;
            All.Remove(this);
            int index = SealedCount;
            SealedCount++;
            Vector3 center = transform.position + Vector3.up * (Tuning.CrackBottom + Tuning.CrackHeight / 2f);
            Vfx.SealBurst(center, CrackColor);

            // 1. A line of the message
            LastMessage = MessageLines[index % MessageLines.Length];
            LastMessageTime = Time.time;
            Revealed.Add(LastMessage);
            Stats.Log($"Розкол закрито ({SealedCount}/{Total}). Послання: {LastMessage}");

            // 2. A word on the nearest wall
            WriteOnWall(WallWords[index % WallWords.Length]);

            // 3. Rubble gone: somebody in the real world cleared the way
            if (EchoBootstrap.RemoveNearestRubble(transform.position))
                Stats.Log("Найближчий завал зник — у справжньому світі хтось розчистив шлях");

            // 4. A warm light stays where the crack was; shadows near it are calmer
            var lamp = new GameObject("Light from the real world");
            lamp.transform.position = center;
            Mats.Prim(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.3f, Mats.Unlit(new Color(1f, 0.92f, 0.7f) * 1.3f), false, lamp.transform, "Glow");
            Mats.PointLight(lamp.transform, Vector3.zero, new Color(1f, 0.88f, 0.6f), Tuning.CrackCalmRadius * 1.2f, 3f);
            CalmLights.Add(transform.position);

            Destroy(gameObject);
        }

        void WriteOnWall(string word)
        {
            // The street this crack is on runs along x or z; the nearest building face is 4 m off its centre line.
            Vector3 p = transform.position;
            float lineX = NearestLine(p.x), lineZ = NearestLine(p.z);
            float dx = p.x - lineX, dz = p.z - lineZ;
            Vector3 position, facing;
            if (Mathf.Abs(dx) <= CityLayout.StreetHalfWidth)
            {
                float side = dx >= 0f ? 1f : -1f;
                position = new Vector3(lineX + side * (CityLayout.StreetHalfWidth - 0.03f), 3.2f, p.z);
                facing = new Vector3(side, 0f, 0f);
            }
            else
            {
                float side = dz >= 0f ? 1f : -1f;
                position = new Vector3(p.x, 3.2f, lineZ + side * (CityLayout.StreetHalfWidth - 0.03f));
                facing = new Vector3(0f, 0f, side);
            }

            var go = new GameObject("Word on the wall: " + word);
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(facing));
            var text = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            text.text = word;
            text.fontSize = 96;
            text.characterSize = 0.08f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(1f, 0.85f, 0.3f);
        }

        static float NearestLine(float v)
        {
            float best = CityLayout.Lines[0];
            foreach (float l in CityLayout.Lines) if (Mathf.Abs(v - l) < Mathf.Abs(v - best)) best = l;
            return best;
        }

        void OnDestroy()
        {
            All.Remove(this);
            if (Active == this) Active = null;
            if (Near == this) Near = null;
        }
    }
}
