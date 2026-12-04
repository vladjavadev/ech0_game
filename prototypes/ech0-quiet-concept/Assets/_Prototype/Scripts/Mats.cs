// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;

namespace Ech0Prototype
{
    /// <summary>Builds placeholder URP materials and primitives at runtime.</summary>
    public static class Mats
    {
        static Shader _lit;
        static Shader _unlit;

        /// <summary>Finds a shader by name, or fails with a message naming it (a build strips unreferenced shaders).</summary>
        public static Shader Need(string name)
        {
            var shader = Shader.Find(name);
            if (shader == null)
                throw new System.InvalidOperationException("Shader not in build: " + name + " (add it to Graphics > Always Included Shaders)");
            return shader;
        }

        /// <summary>A URP Lit material, optionally glowing.</summary>
        public static Material Lit(Color color, Color? emission = null)
        {
            if (_lit == null) _lit = Need("Universal Render Pipeline/Lit");
            var m = new Material(_lit);
            m.SetColor("_BaseColor", color);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            return m;
        }

        /// <summary>A URP Unlit material: flat colour, ignores lights.</summary>
        public static Material Unlit(Color color)
        {
            if (_unlit == null) _unlit = Need("Universal Render Pipeline/Unlit");
            var m = new Material(_unlit);
            m.SetColor("_BaseColor", color);
            return m;
        }

        /// <summary>Creates a primitive with a material; removes its collider unless asked to keep it.</summary>
        public static GameObject Prim(PrimitiveType type, Vector3 position, Vector3 scale, Material material,
            bool keepCollider = true, Transform parent = null, string name = null)
        {
            var go = GameObject.CreatePrimitive(type);
            if (name != null) go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            // Immediate, so a NavMesh baked in the same frame does not see decorative colliders.
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Adds a point light under a parent.</summary>
        public static Light PointLight(Transform parent, Vector3 localPosition, Color color, float range, float intensity)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            return light;
        }
    }
}
