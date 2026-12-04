// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;

namespace Ech0Prototype
{
    /// <summary>
    /// Animates a one-shot effect made of primitives: grows in, holds, then dims to black and destroys
    /// itself. Its unlit colours and its light (optionally flickering) follow the same envelope.
    /// </summary>
    public class VfxFade : MonoBehaviour
    {
        float _grow, _hold, _fade, _t;
        Material[] _materials;
        Color[] _colors;
        Light _light;
        float _lightMax;
        bool _flicker;

        /// <summary>Adds the envelope to an effect root. Times in seconds; grow 0 = appears at full size.</summary>
        public static VfxFade Add(GameObject root, float grow, float hold, float fade, Light light, bool flicker)
        {
            var f = root.AddComponent<VfxFade>();
            f._grow = grow;
            f._hold = hold;
            f._fade = Mathf.Max(0.01f, fade);
            f._light = light;
            f._lightMax = light != null ? light.intensity : 0f;
            f._flicker = flicker;
            var renderers = root.GetComponentsInChildren<Renderer>();
            f._materials = new Material[renderers.Length];
            f._colors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                f._materials[i] = renderers[i].sharedMaterial;
                f._colors[i] = f._materials[i].GetColor("_BaseColor");
            }
            if (grow > 0f) root.transform.localScale = Vector3.zero;
            return f;
        }

        void Update()
        {
            _t += Time.deltaTime;
            float k;
            if (_t < _grow)
            {
                float g = _t / _grow;
                transform.localScale = Vector3.one * (1f - (1f - g) * (1f - g)); // fast crack, slow finish
                k = 1f;
            }
            else
            {
                transform.localScale = Vector3.one;
                k = _t < _grow + _hold ? 1f : 1f - (_t - _grow - _hold) / _fade;
            }

            if (k <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            for (int i = 0; i < _materials.Length; i++) _materials[i].SetColor("_BaseColor", _colors[i] * k);
            if (_light != null)
            {
                float flicker = _flicker ? 0.65f + 0.35f * Mathf.PerlinNoise(Time.time * 9f, 0.3f) : 1f;
                _light.intensity = _lightMax * k * flicker;
            }
        }
    }
}
