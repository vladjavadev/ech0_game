// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ech0Prototype
{
    /// <summary>
    /// An Echo vortex: where a creature is shattered, a column of amber light rises into the sky and a
    /// whirl of sparks spins at its foot. Nearby shadows are drawn to it and gather around it. Every
    /// further kill close by feeds the same column: it grows wider and brighter and pulls shadows from
    /// farther away. It fades if no creature dies near it for a while.
    /// </summary>
    public class EchoPillar : MonoBehaviour
    {
        static readonly List<EchoPillar> All = new List<EchoPillar>();

        /// <summary>Kills not yet part of a column: where and when. The next kill close by raises one.</summary>
        static readonly List<(Vector3 position, float time)> Seeds = new List<(Vector3, float)>();
        static readonly Color PillarColor = new Color(1f, 0.62f, 0.22f);
        const float BeamHeight = 90f;

        int _kills;
        bool _bossCalled;
        float _life;
        float _radius;             // current visual radius, eases toward the target
        Transform _beam, _core;
        Material _beamMaterial, _coreMaterial;
        Light _light;
        ParticleSystem _swirl;

        /// <summary>How far this column pulls shadows.</summary>
        public float AttractRadius => Mathf.Min(Tuning.PillarAttractBase + Tuning.PillarAttractPerKill * Growth, Tuning.PillarAttractMax);

        /// <summary>Kills beyond the ones that raised the column: what makes it grow.</summary>
        int Growth => Mathf.Max(0, _kills - Tuning.PillarSeedKills);

        /// <summary>Whether it still pulls (a fading column lets go).</summary>
        public bool Pulling => _life > Tuning.PillarFadeTime;

        /// <summary>
        /// A creature was shattered here. Close to a column: it feeds it. Otherwise it leaves a seed; when
        /// enough kills (Tuning.PillarSeedKills) happen close together within the seed window, a column
        /// rises between them.
        /// </summary>
        public static void OnKill(Vector3 position)
        {
            position.y = 0f;
            foreach (var p in All)
            {
                Vector3 d = p.transform.position - position;
                d.y = 0f;
                if (d.magnitude > Tuning.PillarMergeRadius) continue;
                p.AddKill();
                return;
            }

            Seeds.RemoveAll(s => Time.time - s.time > Tuning.PillarSeedWindow);
            var near = new List<int>();
            Vector3 sum = position;
            for (int i = 0; i < Seeds.Count; i++)
            {
                Vector3 d = Seeds[i].position - position;
                if (d.magnitude > Tuning.PillarMergeRadius) continue;
                near.Add(i);
                sum += Seeds[i].position;
            }

            if (near.Count + 1 < Tuning.PillarSeedKills)
            {
                Seeds.Add((position, Time.time));
                Stats.Log("Ехо дрижить у повітрі: ще вбивство поруч, і підніметься вихор");
                return;
            }

            for (int i = near.Count - 1; i >= 0; i--) Seeds.RemoveAt(near[i]);
            var go = new GameObject("Echo pillar");
            go.transform.position = sum / (near.Count + 1); // between the kills that raised it
            go.AddComponent<EchoPillar>().Build(near.Count + 1);
        }

        /// <summary>The strongest column pulling a point, or null when none reaches it.</summary>
        public static EchoPillar Attracting(Vector3 point)
        {
            EchoPillar best = null;
            foreach (var p in All)
            {
                if (!p.Pulling) continue;
                Vector3 d = p.transform.position - point;
                d.y = 0f;
                if (d.magnitude > p.AttractRadius) continue;
                if (best == null || p._kills > best._kills) best = p;
            }
            return best;
        }

        /// <summary>A street point in a ring around the column, where a group can gather.</summary>
        public Vector3 GatherPoint()
        {
            Vector3 c = transform.position;
            for (int i = 0; i < 12; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized * Random.Range(Tuning.PillarGatherMin, Tuning.PillarGatherMax);
                var candidate = new Vector3(c.x + dir.x, 0.1f, c.z + dir.y);
                if (CityLayout.IsOnStreet(candidate, 1f)) return candidate;
            }
            return new Vector3(c.x, 0.1f, c.z);
        }

        void Build(int kills)
        {
            _kills = kills - 1; // AddKill below counts the last one
            All.Add(this);
            _beamMaterial = BeamMaterial(PillarColor * 0.35f);
            _coreMaterial = BeamMaterial(new Color(1f, 0.9f, 0.7f) * 0.6f);
            _beam = Mats.Prim(PrimitiveType.Cylinder, new Vector3(0f, BeamHeight / 2f, 0f), Vector3.one, _beamMaterial, false, transform, "Beam").transform;
            _core = Mats.Prim(PrimitiveType.Cylinder, new Vector3(0f, BeamHeight / 2f, 0f), Vector3.one, _coreMaterial, false, transform, "Core").transform;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            _light = Mats.PointLight(transform, new Vector3(0f, 1.5f, 0f), PillarColor, 10f, 3f);
            BuildSwirl();
            AddKill();
        }

        void AddKill()
        {
            _kills++;
            _life = Tuning.PillarLifetime;
            var emission = _swirl.emission;
            emission.rateOverTime = Tuning.PillarSwirlRate * Mathf.Min(Growth + 1, 6);
            var shape = _swirl.shape;
            shape.radius = TargetRadius() * 3f;
            Stats.Log($"Вихор Ехо: стовп світла (вбивств тут {_kills}), тягне тіні з {AttractRadius:0} м");

            // Fed enough, the vortex calls out its guardian (one per column).
            if (!_bossCalled && _kills >= Tuning.PillarBossKills)
            {
                _bossCalled = true;
                Creature.SpawnBoss(transform.position);
            }
        }

        /// <summary>The guardian was broken near here: its column dies down.</summary>
        public static void OnBossKilled(Vector3 position)
        {
            foreach (var p in All)
            {
                Vector3 d = p.transform.position - position;
                d.y = 0f;
                if (d.magnitude > Tuning.PillarMergeRadius * 2f) continue;
                p._life = Mathf.Min(p._life, Tuning.PillarFadeTime);
            }
        }

        float TargetRadius() => Mathf.Min(Tuning.PillarRadiusBase + Tuning.PillarRadiusPerKill * Growth, Tuning.PillarRadiusMax);

        void Update()
        {
            _life -= Time.deltaTime;
            if (_life <= 0f)
            {
                All.Remove(this);
                Destroy(gameObject);
                return;
            }

            // Grows smoothly toward its size, breathes a little, and fades out at the end of its life.
            _radius = Mathf.MoveTowards(_radius, TargetRadius(), Time.deltaTime * 0.8f);
            float breathe = 1f + 0.08f * Mathf.Sin(Time.time * 3f);
            float fade = Mathf.Clamp01(_life / Tuning.PillarFadeTime);
            _beam.localScale = new Vector3(_radius * 2f * breathe, BeamHeight / 2f, _radius * 2f * breathe);
            _core.localScale = new Vector3(_radius * 0.7f, BeamHeight / 2f, _radius * 0.7f);
            _beam.Rotate(0f, 90f * Time.deltaTime, 0f);
            float strength = Mathf.Min(1f + 0.25f * Growth, 2.5f) * fade;
            _beamMaterial.SetColor("_BaseColor", PillarColor * 0.35f * strength);
            _coreMaterial.SetColor("_BaseColor", new Color(1f, 0.9f, 0.7f) * 0.6f * strength);
            _light.intensity = (2.5f + 1f * Mathf.Min(Growth + 1, 6)) * fade * breathe;
            _light.range = 8f + 2f * Mathf.Min(Growth + 1, 6);
            if (_life < Tuning.PillarFadeTime && _swirl.isEmitting) _swirl.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        void OnDestroy() { All.Remove(this); }

        /// <summary>The whirl at the foot of the column: sparks circling inward and rising.</summary>
        void BuildSwirl()
        {
            _swirl = Vfx.MakeSystem("Vortex", transform.position, Vfx.AdditiveMaterial());
            _swirl.transform.SetParent(transform, true);
            var main = _swirl.main;
            main.loop = true;
            main.duration = 1f;
            main.stopAction = ParticleSystemStopAction.None;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.4f), PillarColor);
            main.maxParticles = 400;

            var shape = _swirl.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.rotation = new Vector3(-90f, 0f, 0f); // the circle lies on the street
            shape.radius = 1.5f;
            shape.radiusThickness = 0.3f;

            var velocity = _swirl.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(0f);
            velocity.y = new ParticleSystem.MinMaxCurve(Tuning.PillarSwirlRise);
            velocity.z = new ParticleSystem.MinMaxCurve(0f);
            velocity.orbitalY = new ParticleSystem.MinMaxCurve(Tuning.PillarSwirlSpin);
            velocity.radial = new ParticleSystem.MinMaxCurve(-0.4f);

            var col = _swirl.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            _swirl.Play();
        }

        /// <summary>A see-through glowing material: URP Unlit, transparent, additive.</summary>
        static Material BeamMaterial(Color color)
        {
            var m = Mats.Unlit(color);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.One);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }
    }
}
