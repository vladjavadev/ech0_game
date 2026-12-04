// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;
using UnityEngine.InputSystem;

namespace Ech0Prototype
{
    /// <summary>
    /// The underground hall under the base station: the one safe place. The run starts here and the hero
    /// comes back here after dying. Inside it health and stamina refill; at the Echo hearth Echo is spent
    /// on upgrades (keys 1-4); the stairs at the end lead back up (E). It is built far outside the district,
    /// so no creature can reach it and none of them hears or sees the player while they are down here.
    /// </summary>
    public class MetroHall : MonoBehaviour
    {
        const float HallWidth = 10f;
        const float HallLength = 24f;
        const float HallHeight = 4.5f;
        static readonly Vector3 HearthLocal = new Vector3(0f, 0f, -2f);
        static readonly Vector3 ExitLocal = new Vector3(0f, 0f, HallLength / 2f - 1.5f);
        static readonly Vector3 BenchLocal = new Vector3(-HallWidth / 2f + 0.6f, 0f, -7f);
        static readonly Key[] BuyKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };

        public static MetroHall Instance { get; private set; }

        /// <summary>Where the hero stands after coming down the stairs, after dying, and at the start.</summary>
        public Vector3 ArrivePoint => transform.position + new Vector3(0f, 0.1f, HallLength / 2f - 5f);
        public Quaternion ArriveRotation => Quaternion.Euler(0f, 180f, 0f);

        /// <summary>True while the hero stands at the Echo hearth (the upgrade menu shows).</summary>
        public bool PlayerNearHearth { get; private set; }
        /// <summary>True while the hero stands at the stairs up.</summary>
        public bool PlayerNearExit { get; private set; }
        /// <summary>True while the hero stands at the bench, where E sleeps through the night.</summary>
        public bool PlayerNearBench { get; private set; }

        /// <summary>Builds the hall at a world position, outside the district.</summary>
        public static MetroHall Build(Vector3 origin, string stationName)
        {
            var root = new GameObject("Metro hall " + stationName).transform;
            root.position = origin;

            var tile = Mats.Lit(new Color(0.32f, 0.3f, 0.27f));
            var dark = Mats.Lit(new Color(0.1f, 0.1f, 0.11f));
            var marble = Mats.Lit(new Color(0.45f, 0.42f, 0.38f));
            float w = HallWidth, l = HallLength, h = HallHeight;

            Mats.Prim(PrimitiveType.Cube, new Vector3(0f, -0.1f, 0f), new Vector3(w, 0.2f, l), tile, true, root, "Floor");
            Mats.Prim(PrimitiveType.Cube, new Vector3(0f, h + 0.1f, 0f), new Vector3(w, 0.2f, l), dark, true, root, "Ceiling");
            Mats.Prim(PrimitiveType.Cube, new Vector3(-w / 2f - 0.25f, h / 2f, 0f), new Vector3(0.5f, h, l), marble, true, root, "Wall");
            Mats.Prim(PrimitiveType.Cube, new Vector3(w / 2f + 0.25f, h / 2f, 0f), new Vector3(0.5f, h, l), marble, true, root, "Wall");
            Mats.Prim(PrimitiveType.Cube, new Vector3(0f, h / 2f, -l / 2f - 0.25f), new Vector3(w, h, 0.5f), marble, true, root, "Wall");
            Mats.Prim(PrimitiveType.Cube, new Vector3(0f, h / 2f, l / 2f + 0.25f), new Vector3(w, h, 0.5f), marble, true, root, "Wall");

            // The platform edge and the dark track along one wall (just paint: no falling in)
            Mats.Prim(PrimitiveType.Cube, new Vector3(w / 2f - 1.2f, 0.005f, 0f), new Vector3(2.4f, 0.01f, l), Mats.Unlit(Color.black), false, root, "Track");
            Mats.Prim(PrimitiveType.Cube, new Vector3(w / 2f - 2.5f, 0.01f, 0f), new Vector3(0.15f, 0.01f, l), Mats.Unlit(new Color(0.8f, 0.65f, 0.2f)), false, root, "Edge line");

            // Columns
            for (int i = -1; i <= 1; i++)
            {
                Mats.Prim(PrimitiveType.Cube, new Vector3(-2.2f, h / 2f, i * 7f), new Vector3(0.7f, h, 0.7f), marble, true, root, "Column");
                Mats.Prim(PrimitiveType.Cube, new Vector3(1.6f, h / 2f, i * 7f), new Vector3(0.7f, h, 0.7f), marble, true, root, "Column");
            }

            // A bench to sleep through the night on (E)
            Mats.Prim(PrimitiveType.Cube, BenchLocal + new Vector3(0f, 0.25f, 0f), new Vector3(0.8f, 0.5f, 3f), dark, true, root, "Bench");

            // The Echo hearth: where Echo turns into strength
            Mats.Prim(PrimitiveType.Cylinder, HearthLocal + new Vector3(0f, 0.3f, 0f), new Vector3(1.2f, 0.3f, 1.2f), dark, true, root, "Hearth base");
            Mats.Prim(PrimitiveType.Sphere, HearthLocal + new Vector3(0f, 1f, 0f), Vector3.one * 0.6f,
                Mats.Unlit(new Color(1f, 0.7f, 0.25f)), false, root, "Hearth Echo");
            Mats.PointLight(root, HearthLocal + new Vector3(0f, 1.2f, 0f), new Color(1f, 0.7f, 0.3f), 7f, 2.5f);

            // The stairs up: a lit slope rising into the end wall
            var stairs = Mats.Prim(PrimitiveType.Cube, ExitLocal + new Vector3(0f, 1.2f, 0.8f), new Vector3(2.6f, 0.2f, 3.4f), tile, false, root, "Stairs up");
            stairs.transform.localRotation = Quaternion.Euler(-40f, 0f, 0f);
            Mats.PointLight(root, ExitLocal + new Vector3(0f, 3f, 0.5f), new Color(0.6f, 0.8f, 1f), 6f, 1.5f);

            // Old station lamps
            for (int i = -1; i <= 1; i++)
                Mats.PointLight(root, new Vector3(0f, h - 0.4f, i * 8f), new Color(1f, 0.85f, 0.65f), 9f, 1.6f);

            var hall = root.gameObject.AddComponent<MetroHall>();
            Instance = hall;
            return hall;
        }

        void Update()
        {
            var player = PlayerController.Instance;
            PlayerNearHearth = PlayerNearExit = PlayerNearBench = false;
            if (player == null || player.Finished || !player.Underground) return;

            player.RestAtStation();
            PlayerNearHearth = FlatDistance(player.transform.position, transform.TransformPoint(HearthLocal)) < Tuning.HearthRadius;
            PlayerNearExit = FlatDistance(player.transform.position, transform.TransformPoint(ExitLocal)) < Tuning.StairsRadius;
            PlayerNearBench = FlatDistance(player.transform.position, transform.TransformPoint(BenchLocal)) < Tuning.BenchRadius;

            var kb = Keyboard.current;
            if (kb == null) return;
            if (PlayerNearHearth)
                for (int i = 0; i < BuyKeys.Length; i++)
                    if (kb[BuyKeys[i]].wasPressedThisFrame) Upgrades.TryBuy((UpgradeKind)i);

            var clock = DayNight.Instance;
            if (PlayerNearBench && kb.eKey.wasPressedThisFrame && clock != null && clock.CanSleep)
            {
                player.Blink();
                clock.SleepUntilMorning();
            }

            if (PlayerNearExit && kb.eKey.wasPressedThisFrame && MetroGoal.Base != null)
            {
                player.Underground = false;
                player.Teleport(MetroGoal.Base.StreetExitPoint, Quaternion.identity);
                Stats.Log("Піднявся на вулицю");
            }
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
