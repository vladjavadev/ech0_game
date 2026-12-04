// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;

namespace Ech0Prototype
{
    /// <summary>
    /// Prototype 2's additions to the district: four interiors (one storey with a door to the street),
    /// a roof route (crate stairs, low roofs, planks across two streets) that creatures cannot climb,
    /// a secret tunnel between two quarters reached through cellar hatches, six notes (three key notes on
    /// open routes, three on the quiet ones) and five hidden artifacts that show only to a quiet player.
    /// </summary>
    public static class QuietWorld
    {
        struct Interior
        {
            public int I, J, Q, DoorFace; // DoorFace: 0 +x, 1 -x, 2 +z, 3 -z
            public string Name;
            public Interior(int i, int j, int q, int door, string name) { I = i; J = j; Q = q; DoorFace = door; Name = name; }
        }

        static readonly Interior[] Interiors =
        {
            new Interior(0, 1, 1, 0, "Квартира з картотекою"),   // (-37, -19), near the start
            new Interior(1, 2, 0, 1, "Пральня з люком"),         // (-19, 9), the tunnel's west hatch
            new Interior(3, 2, 2, 1, "Склад над тунелем"),       // (37, 19), the tunnel's east hatch
            new Interior(2, 0, 3, 0, "Кімната на маршруті дахів"), // (19, -37), under the roof route
        };

        // Low buildings of the roof route: (block i, block j, quarter q)
        static readonly Vector3Int[] RouteBuildings =
        {
            new Vector3Int(1, 0, 2), new Vector3Int(1, 0, 3), new Vector3Int(2, 0, 2), new Vector3Int(2, 0, 3), new Vector3Int(3, 0, 2),
        };

        static readonly Vector3 TunnelOrigin = new Vector3(230f, 0f, 0f);
        const float TunnelLength = 40f;

        public static int InteriorCount => Interiors.Length;

        /// <summary>Centre of interior k (for the tracker).</summary>
        public static Vector3 InteriorCenter(int k) => QuarterCenter(Interiors[k].I, Interiors[k].J, Interiors[k].Q);
        public static string InteriorName(int k) => Interiors[k].Name;

        static Vector3 QuarterCenter(int i, int j, int q)
        {
            Vector2 c = CityLayout.BlockCenter(i, j);
            return new Vector3(c.x + ((q & 1) == 0 ? -5f : 5f), 0f, c.y + ((q & 2) == 0 ? -5f : 5f));
        }

        /// <summary>
        /// Builds the building in block (i, j), quarter q if it is special (an interior or a roof-route
        /// building) and returns true; otherwise the bootstrap builds an ordinary one.
        /// </summary>
        public static bool TryBuildSpecial(Transform root, int i, int j, int q, Vector3 center)
        {
            bool route = false;
            foreach (var r in RouteBuildings) if (r.x == i && r.y == j && r.z == q) route = true;
            float height = route ? Tuning.RouteRoofHeight : 9f;
            var wall = Mats.Lit(new Color(0.17f, 0.16f, 0.16f));
            foreach (var k in Interiors)
            {
                if (k.I != i || k.J != j || k.Q != q) continue;
                Hollow(root, center, height, k.DoorFace, wall, k.Name);
                return true;
            }
            if (!route) return false;
            Mats.Prim(PrimitiveType.Cube, new Vector3(center.x, height / 2f, center.z), new Vector3(10f, height, 10f), wall, true, root, "Roof-route building");
            return true;
        }

        static void Hollow(Transform root, Vector3 c, float height, int doorFace, Material wall, string name)
        {
            const float s = 10f, t = 0.3f, door = 1.6f, doorH = 2.4f;
            float h = Tuning.RoomHeight;
            var room = new GameObject("Interior: " + name).transform;
            room.SetParent(root, false);
            room.localPosition = c;
            for (int f = 0; f < 4; f++)
            {
                Vector3 n = f == 0 ? Vector3.right : f == 1 ? Vector3.left : f == 2 ? Vector3.forward : Vector3.back;
                Vector3 along = f < 2 ? Vector3.forward : Vector3.right;
                Vector3 wc = n * (s / 2f - t / 2f) + Vector3.up * h / 2f;
                Vector3 size = f < 2 ? new Vector3(t, h, s) : new Vector3(s, h, t);
                if (f != doorFace)
                {
                    Mats.Prim(PrimitiveType.Cube, wc, size, wall, true, room, "Wall");
                    continue;
                }
                float seg = (s - door) / 2f;
                Vector3 segSize = f < 2 ? new Vector3(t, h, seg) : new Vector3(seg, h, t);
                Mats.Prim(PrimitiveType.Cube, wc + along * (door / 2f + seg / 2f), segSize, wall, true, room, "Wall");
                Mats.Prim(PrimitiveType.Cube, wc - along * (door / 2f + seg / 2f), segSize, wall, true, room, "Wall");
                Vector3 lintel = f < 2 ? new Vector3(t, h - doorH, door) : new Vector3(door, h - doorH, t);
                Mats.Prim(PrimitiveType.Cube, n * (s / 2f - t / 2f) + Vector3.up * (doorH + (h - doorH) / 2f), lintel, wall, true, room, "Lintel");
            }
            Mats.Prim(PrimitiveType.Cube, Vector3.up * (h + 0.1f), new Vector3(s, 0.2f, s), wall, true, room, "Ceiling");
            if (height > h + 0.3f)
                Mats.Prim(PrimitiveType.Cube, Vector3.up * ((h + 0.2f + height) / 2f), new Vector3(s, height - h - 0.2f, s), wall, true, room, "Upper floors");
            Mats.PointLight(room, Vector3.up * 2.6f, new Color(1f, 0.8f, 0.55f), 8f, 1.2f);
        }

        /// <summary>Crate stairs and planks of the roof route, the tunnel and hatches, notes and artifacts.</summary>
        public static void BuildExtras(Transform root)
        {
            Note.ResetAll();
            HiddenArtifact.ResetAll();
            var wood = Mats.Lit(new Color(0.25f, 0.18f, 0.11f));

            // Roof route: crate stairs against the first building, planks across the streets at x = 0 and x = 28.
            for (int k = 0; k < 4; k++)
            {
                float top = Tuning.CrateStep * (k + 1);
                Mats.Prim(PrimitiveType.Cube, new Vector3(-24.7f, top / 2f, -41f + 1.4f * k), new Vector3(1.4f, top, 1.4f), wood, true, root, "Crate");
            }
            float plankY = Tuning.RouteRoofHeight - 0.05f;
            Mats.Prim(PrimitiveType.Cube, new Vector3(0f, plankY, -37f), new Vector3(8.6f, 0.2f, 1.2f), wood, true, root, "Plank");
            Mats.Prim(PrimitiveType.Cube, new Vector3(28f, plankY, -37f), new Vector3(8.6f, 0.2f, 1.2f), wood, true, root, "Plank");

            // The tunnel: far off the district, off the creatures' NavMesh (not under root).
            BuildTunnel();
            var toEast = Quaternion.LookRotation(Vector3.right);
            var toWest = Quaternion.LookRotation(Vector3.left);
            Vector3 west = TunnelOrigin, east = TunnelOrigin + Vector3.right * TunnelLength;
            Hatch.Build(root, new Vector3(-22f, 0f, 12f), "спуститися в люк (таємний прохід)", west + new Vector3(5f, 0.1f, 0f), toEast, true);
            Hatch.Build(root, new Vector3(40f, 0f, 22f), "спуститися в люк (таємний прохід)", east + new Vector3(-5f, 0.1f, 0f), toWest, true);
            Hatch.Build(null, west + new Vector3(2f, 0f, 0f), "піднятися (пральня, захід)", new Vector3(-17f, 0.1f, 7f), toWest, false);
            Hatch.Build(null, east + new Vector3(-2f, 0f, 0f), "піднятися (склад, схід)", new Vector3(35f, 0.1f, 17f), toWest, false);

            // Notes: key ones on open routes, quiet ones on the roof route, in the tunnel and the far store.
            Note.Build(root, new Vector3(-37f, 0f, -19f), "Картотека",
                "«Справа №0. Слідчий: я. Підозрюваний: я. Свідок: той, хто дивиться згори.\nЯкщо прокинешся — шукай станцію «Кінцева».»", true);
            Note.Build(root, new Vector3(19f, 0f, -37f), "Лист без адреси",
                "«Тіні не винні. Вони просто бояться. Кошмар народжується там, де ти шумиш.»", true);
            Note.Build(root, new Vector3(14f, 0f, 11f), "Табличка на пам'ятнику",
                "«Місто зібране з мрій. Кожна вулиця — чийсь сон. Твій теж тут.»", true);
            Note.Build(root, new Vector3(9f, Tuning.RouteRoofHeight, -37f), "Записка на даху",
                "«Звідси видно, як вони сходяться на шум. Нагорі тихо. Вони не вміють лазити.»", false);
            Note.Build(null, TunnelOrigin + new Vector3(16f, 0f, 0.8f), "Записка в тунелі",
                "«Деякі речі показуються лише в тиші. Якщо побіжиш — вони згаснуть.\nЗбери їх усі, і двері, яких немає, відчиняться.»", false);
            Note.Build(root, new Vector3(34f, 0f, 22f), "Накладна зі складу",
                "«П'ять ключів. Жодного пострілу. Тоді ти побачиш, хто дивиться.»", false);

            // Hidden artifacts: keys to the secret ending, visible only after a quiet spell.
            HiddenArtifact.Build(root, new Vector3(-34.5f, 0f, -22f), true);   // invisibility, near the start
            HiddenArtifact.Build(root, new Vector3(38f, Tuning.RouteRoofHeight, -37f), false); // end of the roof route
            HiddenArtifact.Build(null, TunnelOrigin + new Vector3(28f, 0f, 0f), false);       // in the tunnel
            HiddenArtifact.Build(root, new Vector3(38f, 0f, 16f), false);                      // the store over the tunnel
            HiddenArtifact.Build(root, new Vector3(57f, 0f, -10f), false);                     // the east edge street

            new GameObject("Interior and roof tracker").AddComponent<QuietTracker>();
        }

        static void BuildTunnel()
        {
            var tunnel = new GameObject("Secret tunnel").transform;
            tunnel.position = TunnelOrigin;
            var stone = Mats.Lit(new Color(0.13f, 0.12f, 0.11f));
            const float w = 3f, h = 2.6f;
            float l = TunnelLength;
            Mats.Prim(PrimitiveType.Cube, new Vector3(l / 2f, -0.1f, 0f), new Vector3(l + 1f, 0.2f, w + 1f), stone, true, tunnel, "Floor");
            Mats.Prim(PrimitiveType.Cube, new Vector3(l / 2f, h + 0.1f, 0f), new Vector3(l + 1f, 0.2f, w + 1f), stone, true, tunnel, "Ceiling");
            Mats.Prim(PrimitiveType.Cube, new Vector3(l / 2f, h / 2f, w / 2f + 0.15f), new Vector3(l + 1f, h, 0.3f), stone, true, tunnel, "Wall");
            Mats.Prim(PrimitiveType.Cube, new Vector3(l / 2f, h / 2f, -w / 2f - 0.15f), new Vector3(l + 1f, h, 0.3f), stone, true, tunnel, "Wall");
            Mats.Prim(PrimitiveType.Cube, new Vector3(-0.15f, h / 2f, 0f), new Vector3(0.3f, h, w), stone, true, tunnel, "End");
            Mats.Prim(PrimitiveType.Cube, new Vector3(l + 0.15f, h / 2f, 0f), new Vector3(0.3f, h, w), stone, true, tunnel, "End");
            for (float x = 4f; x < l; x += 12f)
                Mats.PointLight(tunnel, new Vector3(x, 2.2f, 0f), new Color(0.7f, 0.75f, 1f), 7f, 0.9f);
        }
    }
}
