// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;
using UnityEngine.InputSystem;

namespace Ech0Prototype
{
    /// <summary>
    /// A metro entrance on the street. The base entrance leads down (E) into the underground hall
    /// (MetroHall): rest, respawn and upgrades are down there. The far entrance is the goal: reaching it
    /// ends the run.
    /// </summary>
    public class MetroGoal : MonoBehaviour
    {
        static readonly Color GoalColor = new Color(0.4f, 0.85f, 1f);
        static readonly Color BaseColor = new Color(0.2f, 1f, 0.45f);

        /// <summary>The home station: its stairs lead down to the hall.</summary>
        public static MetroGoal Base { get; private set; }
        /// <summary>The far station: reaching it ends the run.</summary>
        public static MetroGoal Goal { get; private set; }

        public string StationName { get; private set; }
        public bool IsBase { get; private set; }
        /// <summary>True while the player stands at this entrance, on the street.</summary>
        public bool PlayerInside { get; private set; }

        /// <summary>Where the hero comes out after climbing the stairs up: just past the railings, facing away.</summary>
        public Vector3 StreetExitPoint => transform.position + new Vector3(0f, 0.1f, 3.5f);

        /// <summary>Called by the bootstrap with the station's name, role, light and sign.</summary>
        public void Init(string stationName, bool isBase, Light light, Renderer sign)
        {
            StationName = stationName;
            IsBase = isBase;
            if (isBase) Base = this; else Goal = this;
            Color c = isBase ? BaseColor : GoalColor;
            light.color = c;
            var m = sign.material;
            m.SetColor("_BaseColor", c * 0.3f);
            m.SetColor("_EmissionColor", c);
        }

        void Update()
        {
            var player = PlayerController.Instance;
            PlayerInside = false;
            if (player == null || player.Finished || player.Underground) return;
            Vector3 d = player.transform.position - transform.position;
            d.y = 0f;
            PlayerInside = d.magnitude <= (IsBase ? Tuning.StairsRadius : Tuning.StationRadius);
            if (!PlayerInside) return;

            if (!IsBase)
            {
                player.Finished = true;
                Creature.DespawnAll();
                Stats.Log($"Дійшов до станції «{StationName}»\n" + Stats.Summary());
                return;
            }

            var kb = Keyboard.current;
            if (kb != null && kb.eKey.wasPressedThisFrame && MetroHall.Instance != null)
            {
                player.Underground = true;
                player.Teleport(MetroHall.Instance.ArrivePoint, MetroHall.Instance.ArriveRotation);
                Stats.Log($"Спустився в метро «{StationName}». Ехо: {Upgrades.Echo}");
            }
        }
    }
}
