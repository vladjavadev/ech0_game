// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;
using UnityEngine.InputSystem;

namespace Ech0Prototype
{
    /// <summary>
    /// A hatch: E takes the player through it to its exit point (a cellar into the secret tunnel and out
    /// in another quarter). Creatures cannot follow: the tunnel is off their NavMesh.
    /// </summary>
    public class Hatch : MonoBehaviour
    {
        public static Hatch Near { get; private set; }

        public string Label { get; private set; }
        Vector3 _exit;
        Quaternion _exitRotation;
        bool _intoTunnel;

        /// <summary>Places a hatch; label is the HUD prompt, exit where it leads.</summary>
        public static Hatch Build(Transform parent, Vector3 position, string label, Vector3 exit, Quaternion exitRotation, bool intoTunnel)
        {
            var go = new GameObject("Hatch: " + label);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            Mats.Prim(PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(1.2f, 0.04f, 1.2f),
                Mats.Lit(new Color(0.12f, 0.1f, 0.08f)), false, go.transform, "Lid");
            Mats.Prim(PrimitiveType.Cube, new Vector3(0f, 0.05f, 0f), new Vector3(0.9f, 0.04f, 0.08f),
                Mats.Lit(new Color(0.3f, 0.25f, 0.18f)), false, go.transform, "Handle");
            var hatch = go.AddComponent<Hatch>();
            hatch.Label = label;
            hatch._exit = exit;
            hatch._exitRotation = exitRotation;
            hatch._intoTunnel = intoTunnel;
            return hatch;
        }

        void Update()
        {
            var player = PlayerController.Instance;
            if (player == null) return;
            bool near = Vector3.Distance(player.transform.position, transform.position) < Tuning.UseRadius;
            if (near) Near = this; else if (Near == this) Near = null;
            if (!near) return;
            var kb = Keyboard.current;
            if (kb == null || !kb.eKey.wasPressedThisFrame) return;
            if (Note.Near != null || HiddenArtifact.Near != null) return; // those take E first
            player.Teleport(_exit, _exitRotation);
            Near = null;
            if (_intoTunnel)
            {
                Stats.TunnelTrips++;
                Stats.Log("Таємний прохід: униз, у тунель під кварталами");
            }
            else Stats.Log("Таємний прохід: нагору, в інший квартал");
        }

        void OnDestroy() { if (Near == this) Near = null; }
    }
}
