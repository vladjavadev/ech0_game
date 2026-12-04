// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;

namespace Ech0Prototype
{
    /// <summary>
    /// The district's grid: streets run along these lines in both directions, 4 x 4 blocks sit between
    /// them, some street segments are blocked by rubble, the base metro station is in one corner and the goal station in the opposite one.
    /// </summary>
    public static class CityLayout
    {
        /// <summary>Street centre lines, used for both x and z.</summary>
        public static readonly float[] Lines = { -56f, -28f, 0f, 28f, 56f };
        public const float StreetHalfWidth = 4f;
        public const float Extent = 60f;
        public const float BlockSize = 20f;

        public static readonly Vector3 Start = new Vector3(-56f, 0.1f, -56f);

        // Station 0 is the base, where the run starts (rest, respawn, upgrades); station 1, at the far
        // corner of the district, is the goal.
        public static readonly Vector2[] Stations = { new Vector2(-56f, -56f), new Vector2(56f, 56f) };
        public static readonly string[] StationNames = { "Ливарна", "Кінцева" };

        /// <summary>
        /// Where the base station's underground hall is built: far outside the district's walls, so the
        /// stairs are a teleport and nothing on the street can reach, hear or see the hero down there.
        /// </summary>
        public static readonly Vector3 HallOrigin = new Vector3(-180f, 0f, -56f);

        /// <summary>Blocks with no buildings: an open square (index i, j in 0..3).</summary>
        public static readonly Vector2Int[] Plazas = { new Vector2Int(2, 2) };

        /// <summary>
        /// Rubble across a street segment. x: the street runs along z at this x (true) or along x at this z (false).
        /// Line is the street's line, Mid the point along it where the rubble lies.
        /// </summary>
        public struct Barricade
        {
            public bool AlongZ;
            public float Line;
            public float Mid;
            public Barricade(bool alongZ, float line, float mid) { AlongZ = alongZ; Line = line; Mid = mid; }
        }

        public static readonly Barricade[] Barricades =
        {
            new Barricade(false, -56f, -14f), // bottom edge, between the start and the next crossing
            new Barricade(true, -56f, -14f),  // left edge, above the start
            new Barricade(true, 0f, 14f),
            new Barricade(false, 28f, 42f),
            new Barricade(true, 28f, -42f),
            new Barricade(false, 0f, -42f),
        };

        /// <summary>Centre of block (i, j), i and j in 0..3.</summary>
        public static Vector2 BlockCenter(int i, int j) => new Vector2(-42f + 28f * i, -42f + 28f * j);

        /// <summary>True when a point lies on a street (not inside a block, inside the district).</summary>
        public static bool IsOnStreet(Vector3 p, float margin = 0.5f)
        {
            if (Mathf.Abs(p.x) > Extent - 2f || Mathf.Abs(p.z) > Extent - 2f) return false;
            foreach (float line in Lines)
            {
                if (Mathf.Abs(p.x - line) <= StreetHalfWidth - margin) return true;
                if (Mathf.Abs(p.z - line) <= StreetHalfWidth - margin) return true;
            }
            for (int k = 0; k < Plazas.Length; k++)
            {
                Vector2 c = BlockCenter(Plazas[k].x, Plazas[k].y);
                if (Mathf.Abs(p.x - c.x) <= BlockSize / 2f && Mathf.Abs(p.z - c.y) <= BlockSize / 2f) return true;
            }
            return false;
        }

        /// <summary>A random point on some street, inside its width.</summary>
        public static Vector3 RandomStreetPoint()
        {
            float line = Lines[Random.Range(0, Lines.Length)];
            float along = Random.Range(-56f, 56f);
            float across = Random.Range(-StreetHalfWidth + 1f, StreetHalfWidth - 1f);
            return Random.value < 0.5f
                ? new Vector3(line + across, 0f, along)
                : new Vector3(along, 0f, line + across);
        }
    }
}
