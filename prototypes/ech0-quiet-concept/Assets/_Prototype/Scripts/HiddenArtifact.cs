// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ech0Prototype
{
    /// <summary>
    /// A hidden artifact: a key to the secret ending. It shows itself only to a player who has been quiet:
    /// a sprint or a shot within ArtifactQuietRadius hides it for ArtifactQuietTime, then it fades back in.
    /// E takes it. One of them is the invisibility artifact (Q); every other one adds a charge.
    /// </summary>
    public class HiddenArtifact : MonoBehaviour
    {
        static readonly List<HiddenArtifact> All = new List<HiddenArtifact>();
        static readonly Color Violet = new Color(0.7f, 0.45f, 1f);

        public static HiddenArtifact Near { get; private set; }
        public static int Total { get; private set; }

        bool _invisibility;
        float _lastLoud = -100f;
        float _shown;
        Transform _core;
        Renderer[] _renderers;
        Light _light;
        bool _wasVisible;

        /// <summary>Places an artifact. invisibility: this one grants invisibility charges.</summary>
        public static HiddenArtifact Build(Transform parent, Vector3 position, bool invisibility)
        {
            var go = new GameObject(invisibility ? "Hidden artifact (invisibility)" : "Hidden artifact");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var a = go.AddComponent<HiddenArtifact>();
            a._invisibility = invisibility;
            var core = Mats.Prim(PrimitiveType.Cube, new Vector3(0f, 0.9f, 0f), Vector3.one * 0.3f,
                Mats.Unlit(Violet * 1.6f), false, go.transform, "Core");
            core.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            a._core = core.transform;
            a._light = Mats.PointLight(go.transform, new Vector3(0f, 1f, 0f), Violet, 5f, 2f);
            a._renderers = go.GetComponentsInChildren<Renderer>();
            All.Add(a);
            Total = All.Count + Stats.ArtifactsFound;
            return a;
        }

        /// <summary>Forgets artifacts from an earlier play session.</summary>
        public static void ResetAll()
        {
            All.Clear();
            Near = null;
            Total = 0;
        }

        /// <summary>True while it shows itself (the player has been quiet near it).</summary>
        public bool Visible => Time.time - _lastLoud > Tuning.ArtifactQuietTime;

        void OnEnable() { NoiseBus.Emitted += OnNoise; }
        void OnDisable() { NoiseBus.Emitted -= OnNoise; }

        void OnNoise(Vector3 position, float radius, float strength, FearCause cause)
        {
            if (cause != FearCause.Sprint && cause != FearCause.Shot) return;
            if (Vector3.Distance(position, transform.position) > Tuning.ArtifactQuietRadius) return;
            if (Visible) Stats.Log("Шум поруч — прихований артефакт згас");
            _lastLoud = Time.time;
        }

        void Update()
        {
            bool visible = Visible;
            if (visible && !_wasVisible && Time.time > 1f) Stats.Log("Тиша — прихований артефакт проявився");
            _wasVisible = visible;
            _shown = Mathf.MoveTowards(_shown, visible ? 1f : 0f, Time.deltaTime * Tuning.ArtifactFadeSpeed);
            foreach (var r in _renderers) r.enabled = _shown > 0.02f;
            _core.localScale = Vector3.one * 0.3f * _shown;
            _core.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
            _light.intensity = 2f * _shown * (0.8f + 0.2f * Mathf.Sin(Time.time * 3f));

            var player = PlayerController.Instance;
            if (player == null) return;
            bool near = _shown > 0.9f && Vector3.Distance(player.transform.position, transform.position) < Tuning.UseRadius;
            if (near) Near = this; else if (Near == this) Near = null;
            if (!near) return;
            var kb = Keyboard.current;
            if (kb != null && kb.eKey.wasPressedThisFrame) Take(player);
        }

        void Take(PlayerController player)
        {
            Stats.ArtifactsFound++;
            int charges = _invisibility ? Tuning.InvisibilityFirstCharges : Tuning.InvisibilityChargesPerArtifact;
            player.InvisibilityCharges += charges;
            string what = _invisibility ? "Артефакт невидимості: Q — сховатися від істот" : "Прихований артефакт";
            PrototypeHud.Flash($"{what}. Ключі таємної кінцівки {Stats.ArtifactsFound}/{Total}");
            Stats.Log($"{what} ({Stats.ArtifactsFound}/{Total}), невидимість +{charges}");
            Vfx.SealBurst(transform.position + Vector3.up, Violet);
            All.Remove(this);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            All.Remove(this);
            if (Near == this) Near = null;
        }
    }
}
