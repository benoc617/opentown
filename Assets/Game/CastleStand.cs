using UnityEngine;

namespace OpenTown
{
    /// The little white castle beside the Central Square Building: a 1932 hamburger stand in glazed brick, with
    /// a corner tower and battlements. Too small for the map's importer to keep, so it is placed by hand.
    public static class CastleStand
    {
        /// Its footprint: the front looks west over Western Avenue, the tower stands on the southern corner.
        public const float Front = -151, Back = -146.7f, North = -352.7f, South = -357, Tower = 1.8f, Eave = 3.1f, Top = 5.5f;

        public static Vector3 Middle => new((Front + Back) / 2, 0, (North + South) / 2);

        static readonly Color white = new(0.93f, 0.93f, 0.9f), green = new(0.08f, 0.27f, 0.19f), glass = new(0.12f, 0.17f, 0.22f),
            cap = new(0.5f, 0.51f, 0.52f), board = new(0.82f, 0.82f, 0.8f);

        public static void Stand(Transform town)
        {
            GameObject Box(float x, float y, float z, float wide, float high, float deep, Color colour, bool solid = false, Finish finish = Finish.Satin) =>
                Build.Part(town, PrimitiveType.Cube, new Vector3(x, y, z), new Vector3(wide, high, deep), colour, solid, finish);
            float midX = (Front + Back) / 2, midZ = (North + South) / 2, wide = Back - Front, deep = North - South;
            float towerX = Front + Tower / 2, towerZ = South + Tower / 2;

            Box(midX, 0.18f, midZ, wide + 0.12f, 0.36f, deep + 0.12f, green);
            Box(midX, Eave / 2, midZ, wide, Eave, deep, white, solid: true, Finish.Gloss);
            Box(midX, Eave - 0.32f, midZ, wide + 0.04f, 0.1f, deep + 0.04f, green);
            Box(towerX, Top / 2, towerZ, Tower, Top, Tower, white, solid: true, Finish.Gloss);

            // Battlements: a merlon with a grey cap every 80 cm along each top edge.
            void Merlons(float fromX, float fromZ, float toX, float toZ, float at)
            {
                var length = Mathf.Max(Mathf.Abs(toX - fromX), Mathf.Abs(toZ - fromZ));
                var count = Mathf.Max(2, Mathf.RoundToInt(length / 0.8f) + 1);
                for (var i = 0; i < count; i++)
                {
                    float x = Mathf.Lerp(fromX, toX, i / (count - 1f)), z = Mathf.Lerp(fromZ, toZ, i / (count - 1f));
                    Box(x, at + 0.25f, z, 0.36f, 0.5f, 0.36f, white, finish: Finish.Gloss);
                    Box(x, at + 0.53f, z, 0.4f, 0.06f, 0.4f, cap);
                }
            }
            float inset = 0.18f;
            Merlons(Front + inset, South + Tower + 0.5f, Front + inset, North - inset, Eave);
            Merlons(Front + inset, North - inset, Back - inset, North - inset, Eave);
            Merlons(Front + Tower + 0.5f, South + inset, Back - inset, South + inset, Eave);
            Merlons(Front + inset, South + inset, Front + inset, South + Tower - inset, Top);
            Merlons(Front + Tower - inset, South + inset, Front + Tower - inset, South + Tower - inset, Top);
            Box(towerX, Top + 0.25f, South + inset, 0.36f, 0.5f, 0.36f, white);
            Box(towerX, Top + 0.25f, South + Tower - inset, 0.36f, 0.5f, 0.36f, white);

            // The tower's corner piers, and a green tile diamond on each where it shows.
            foreach (var (x, z) in new[] { (Front, South), (Front, South + Tower), (Front + Tower, South) })
            {
                Box(x, (Top + 0.2f) / 2, z, 0.3f, Top + 0.2f, 0.3f, white, finish: Finish.Gloss);
                if (z < South + 1) Box(x + (x > Front ? -0.02f : 0.02f), 3.3f, z - 0.16f, 0.2f, 0.2f, 0.03f, green).transform.localRotation = Quaternion.Euler(0, 0, 45);
                if (x < Front + 1) Box(x - 0.16f, 3.3f, z + (z > South ? -0.02f : 0.02f), 0.03f, 0.2f, 0.2f, green).transform.localRotation = Quaternion.Euler(45, 0, 0);
            }

            // West front: the door in the tower under two slits, and the wing's window with its sill and blank board.
            Box(Front - 0.02f, 1.05f, towerZ, 0.05f, 2.1f, 0.85f, glass, finish: Finish.Window);
            Box(Front - 0.02f, 2.35f, towerZ, 0.05f, 0.35f, 0.85f, glass, finish: Finish.Window);
            float windowZ = (South + Tower + North) / 2 + 0.1f;
            Box(Front - 0.02f, 1.7f, windowZ, 0.05f, 1.3f, 1.7f, glass, finish: Finish.Window);
            Box(Front - 0.1f, 1.0f, windowZ, 0.22f, 0.1f, 1.9f, green);
            Box(Front - 0.03f, 2.62f, windowZ, 0.05f, 0.32f, 1.7f, board);
            foreach (var side in new[] { -0.32f, 0.32f })
            {
                Box(Front - 0.02f, 4.3f, towerZ + side, 0.05f, 1.2f, 0.18f, glass, finish: Finish.Window);
                Box(Front - 0.06f, 3.66f, towerZ + side, 0.12f, 0.06f, 0.24f, green);
                Box(towerX + side, 4.3f, South - 0.02f, 0.18f, 1.2f, 0.05f, glass, finish: Finish.Window);
                Box(towerX + side, 3.66f, South - 0.06f, 0.24f, 0.06f, 0.12f, green);
            }
            // South side, on the alley: a window in the tower and one in the wing behind.
            Box(towerX, 1.7f, South - 0.02f, 0.9f, 1.1f, 0.05f, glass, finish: Finish.Window);
            Box((Front + Tower + Back) / 2, 1.7f, South - 0.02f, 0.9f, 1.1f, 0.05f, glass, finish: Finish.Window);

            // White lamps reaching out over the board and the door.
            foreach (var z in new[] { windowZ - 0.5f, windowZ + 0.5f, towerZ })
            {
                Box(Front - 0.22f, 3.0f, z, 0.44f, 0.04f, 0.04f, white);
                Build.Part(town, PrimitiveType.Cylinder, new Vector3(Front - 0.44f, 2.93f, z), new Vector3(0.22f, 0.07f, 0.22f), white);
            }
            Build.Part(town, PrimitiveType.Cylinder, new Vector3(Back - 0.7f, Eave + 0.6f, North - 0.8f), new Vector3(0.4f, 0.6f, 0.4f), cap);
        }
    }
}
