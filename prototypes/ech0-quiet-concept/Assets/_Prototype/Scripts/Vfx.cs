// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;
using UnityEngine.Rendering;

namespace Ech0Prototype
{
    /// <summary>
    /// One-shot effects built in code: the red rift and fog a creature is born from, and the burst of a
    /// weak-spot hit. Particles use URP's Particles/Unlit shader with a generated soft dot.
    /// </summary>
    public static class Vfx
    {
        static Texture2D _soft;
        static Material _alpha;
        static Material _additive;

        /// <summary>A glowing red crack tears the street open and red fog seeps out; the creature rises from it.</summary>
        public static void Rift(Vector3 position, float scale = 1f)
        {
            var holder = new GameObject("Rift");
            holder.transform.position = new Vector3(position.x, 0.02f, position.z);
            holder.transform.localScale = Vector3.one * scale; // VfxFade animates the inner root, not this
            var root = new GameObject("Rift body");
            root.transform.SetParent(holder.transform, false);
            root.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            Object.Destroy(holder, Tuning.CreatureEmergeTime + Tuning.RiftHoldTime + Tuning.RiftFadeTime + 5f);

            var glow = Mats.Unlit(new Color(1f, 0.12f, 0.08f));
            var pit = Mats.Unlit(new Color(0.4f, 0.01f, 0.02f));
            Mats.Prim(PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.3f, 0.005f, 1.3f), pit, false, root.transform, "Rift pit");

            // Jagged branches: each a few thin glowing segments that wander off at an angle and taper.
            int branches = Random.Range(5, 8);
            for (int b = 0; b < branches; b++)
            {
                float angle = b * 360f / branches + Random.Range(-20f, 20f);
                Vector3 p = Vector3.zero;
                float width = 0.14f;
                int segments = Random.Range(2, 5);
                for (int s = 0; s < segments; s++)
                {
                    angle += Random.Range(-35f, 35f);
                    Vector3 dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                    float length = Random.Range(0.4f, 0.9f);
                    var seg = Mats.Prim(PrimitiveType.Cube, p + dir * length / 2f + Vector3.up * 0.01f,
                        new Vector3(width, 0.02f, length), glow, false, root.transform, "Crack");
                    seg.transform.localRotation = Quaternion.LookRotation(dir);
                    p += dir * length;
                    width *= 0.65f;
                }
            }

            var light = Mats.PointLight(root.transform, new Vector3(0f, 0.6f, 0f), new Color(1f, 0.1f, 0.08f), 7f * scale, 5f);
            VfxFade.Add(root, 0.3f * scale, Tuning.CreatureEmergeTime * scale + Tuning.RiftHoldTime, Tuning.RiftFadeTime, light, true);

            RedFog(position, scale);
        }

        /// <summary>A crack sealed (or bursting): a soft flash, a spray of sparks all around, a burst of light.</summary>
        public static void SealBurst(Vector3 position, Color color)
        {
            Sparks("Crack sparks", position, Random.onUnitSphere, Color.Lerp(color, Color.white, 0.4f), color, 50, 2f, 7f, 0.03f, 0.08f);
            Flash("Crack flash", position, new Color(color.r, color.g, color.b, 0.9f), 2.5f);
            LightFlash("Crack light", position, color, 12f, 8f, 0.6f);
        }

        /// <summary>A slam: a ring of fiery sparks races out along the street, with a flash of red light.</summary>
        public static void Shockwave(Vector3 position, float radius)
        {
            var ring = MakeSystem("Shockwave", new Vector3(position.x, 0.2f, position.z), AdditiveMaterial());
            var main = ring.main;
            main.duration = 0.1f;
            main.startLifetime = 0.45f;
            main.startSpeed = radius / 0.45f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.45f, 0.1f), new Color(1f, 0.15f, 0.05f));
            main.maxParticles = 120;
            var emission = ring.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)110) });
            var shape = ring.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.rotation = new Vector3(-90f, 0f, 0f); // flat on the street, sparks fly outward
            shape.radius = 0.4f;
            shape.radiusThickness = 0f;
            FadeInOut(ring, 0f);
            ring.Play();
            RedFog(position, 0.8f);
            LightFlash("Shockwave light", position + Vector3.up, new Color(1f, 0.3f, 0.1f), radius * 2f, 8f, 0.4f);
        }

        static void RedFog(Vector3 position, float scale = 1f)
        {
            var ps = MakeSystem("Red fog", new Vector3(position.x, 0f, position.z), AlphaMaterial());
            var main = ps.main;
            main.duration = 1.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.2f * scale, 2.8f * scale);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.05f, 0.05f, 0.55f), new Color(0.35f, 0.02f, 0.03f, 0.4f));
            main.gravityModifier = -0.02f;
            main.maxParticles = 80;

            var emission = ps.emission;
            emission.rateOverTime = Tuning.RiftFogRate;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Tuning.RiftFogBurst) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.9f * scale;
            shape.position = new Vector3(0f, 0.4f, 0f);

            FadeInOut(ps, 0.25f);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.5f));
            ps.Play();
        }

        /// <summary>A weak spot is hit: a white-gold flash, a spray of sparks, a burst of light and a hit-stop.</summary>
        public static void CritBurst(Vector3 position, Vector3 shotDirection)
        {
            Sparks("Crit sparks", position, shotDirection, new Color(1f, 0.95f, 0.75f), new Color(1f, 0.65f, 0.25f),
                Tuning.CritSparkCount, 3f, 9f, 0.03f, 0.08f);
            Flash("Crit flash", position, new Color(1f, 0.9f, 0.7f, 0.9f), 1.6f);
            LightFlash("Crit light", position, new Color(1f, 0.85f, 0.55f), 7f, 8f, 0.3f);
            HitStop.Trigger(Tuning.HitStopTime);
        }

        /// <summary>
        /// An ordinary hit on a creature's body: a smaller spray of glassy sparks in the creature's own glow
        /// colour, dark fragments, a small flash and a flicker of its colour on the street. No hit-stop.
        /// </summary>
        public static void HitBurst(Vector3 position, Vector3 shotDirection, Color glow)
        {
            Color bright = Color.Lerp(glow, Color.white, 0.35f);
            Sparks("Hit sparks", position, shotDirection, bright, glow, Tuning.HitSparkCount, 2f, 6f, 0.025f, 0.06f);
            Fragments(position, shotDirection, glow * 0.25f);
            Flash("Hit flash", position, new Color(bright.r, bright.g, bright.b, 0.7f), 0.7f);
            LightFlash("Hit light", position, glow, 4f, 4f, 0.2f);
        }

        /// <summary>Streaking sparks in a cone back toward the shooter.</summary>
        static void Sparks(string name, Vector3 position, Vector3 shotDirection, Color a, Color b, int count,
            float minSpeed, float maxSpeed, float minSize, float maxSize)
        {
            var sparks = MakeSystem(name, position, AdditiveMaterial());
            sparks.transform.rotation = Quaternion.LookRotation(-shotDirection);
            var main = sparks.main;
            main.duration = 0.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.gravityModifier = 0.6f;
            main.maxParticles = Mathf.Max(count, 1);
            var emission = sparks.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = sparks.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 70f;
            shape.radius = 0.05f;
            FadeInOut(sparks, 0f);
            var renderer = sparks.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.05f;
            renderer.lengthScale = 1.5f;
            sparks.Play();
        }

        /// <summary>A few dark chips knocked off the body: they tumble and fall.</summary>
        static void Fragments(Vector3 position, Vector3 shotDirection, Color color)
        {
            var fragments = MakeSystem("Hit fragments", position, AlphaMaterial());
            fragments.transform.rotation = Quaternion.LookRotation(-shotDirection);
            var main = fragments.main;
            main.duration = 0.1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(color.r, color.g, color.b, 1f);
            main.gravityModifier = 1.5f;
            main.maxParticles = Tuning.HitFragmentCount;
            var emission = fragments.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Tuning.HitFragmentCount) });
            var shape = fragments.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 50f;
            shape.radius = 0.08f;
            FadeInOut(fragments, 0f);
            fragments.Play();
        }

        /// <summary>One soft flash that swells and fades in a moment.</summary>
        static void Flash(string name, Vector3 position, Color color, float size)
        {
            var flash = MakeSystem(name, position, AdditiveMaterial());
            var main = flash.main;
            main.duration = 0.1f;
            main.startLifetime = 0.15f;
            main.startSpeed = 0f;
            main.startSize = size;
            main.startColor = color;
            var emission = flash.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)1) });
            FadeInOut(flash, 0f);
            var sizeOverLife = flash.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.4f, 1f, 1.3f));
            flash.Play();
        }

        /// <summary>A burst of light on the creature and the street around it.</summary>
        static void LightFlash(string name, Vector3 position, Color color, float range, float intensity, float fade)
        {
            var lightGo = new GameObject(name);
            lightGo.transform.position = position;
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            VfxFade.Add(lightGo, 0f, 0f, fade, light, false);
        }

        internal static ParticleSystem MakeSystem(string name, Vector3 position, Material material)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // it starts playing on add; configure stopped
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        /// <summary>Particles fade in over the first part of their life (0 = start fully visible), then out.</summary>
        static void FadeInOut(ParticleSystem ps, float fadeIn)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            var alpha = fadeIn > 0f
                ? new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fadeIn), new GradientAlphaKey(0f, 1f) }
                : new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) };
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, alpha);
            col.color = g;
        }

        static Material AlphaMaterial() => _alpha != null ? _alpha : _alpha = ParticleMaterial(false);
        internal static Material AdditiveMaterial() => _additive != null ? _additive : _additive = ParticleMaterial(true);

        static Material ParticleMaterial(bool additive)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            m.SetTexture("_BaseMap", SoftDot());
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);                 // transparent
            m.SetFloat("_Blend", additive ? 2f : 0f);   // 0 alpha, 2 additive
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        /// <summary>A white dot with soft edges, generated once: the shape of every particle.</summary>
        static Texture2D SoftDot()
        {
            if (_soft != null) return _soft;
            const int size = 64;
            _soft = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                pixels[y * size + x] = new Color(1f, 1f, 1f, a * a);
            }
            _soft.SetPixels(pixels);
            _soft.Apply();
            return _soft;
        }
    }
}
