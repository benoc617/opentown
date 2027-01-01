using UnityEngine;

namespace OpenTown
{
    /// A road bridge over water. The town has none at present: this is kept for when the far bank comes back.
    /// A road carried by one must not be laid on the ground between its feet, and `TownLayout.IsPaved` must
    /// count its approaches as paved.
    public static class Bridges
    {
        static readonly Color stone = new(0.72f, 0.71f, 0.68f), steel = new(0.32f, 0.36f, 0.42f), red = new(0.75f, 0.25f, 0.2f);

        /// How high the bridge decks stand, how far back from each bank they start, and how long the approaches are.
        public const float DeckHeight = 2.4f, Setback = 4, Approach = 36, Buried = 0.5f;
        /// Where the level road ends either side of a bridge and its approach takes over.
        public static float RampFoot => Approach * Buried / (DeckHeight + Buried) + 1;

        /// A closed solid with the given outline in X and Y, running from one Z to another. The outline must be convex.
        static GameObject Extrude(Transform town, Vector2[] outline, float near, float far, Color color)
        {
            var vertices = new System.Collections.Generic.List<Vector3>();
            var triangles = new System.Collections.Generic.List<int>();
            var middle = Vector2.zero;
            foreach (var corner in outline) middle += corner / outline.Length;
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0) (b, c) = (c, b);
                foreach (var corner in new[] { a, b, c })
                {
                    triangles.Add(vertices.Count);
                    vertices.Add(corner);
                }
            }
            for (var i = 0; i < outline.Length; i++)
            {
                Vector2 here = outline[i], next = outline[(i + 1) % outline.Length];
                Vector3 outward = (here + next) / 2 - middle;
                Face(new Vector3(here.x, here.y, near), new Vector3(next.x, next.y, near), new Vector3(next.x, next.y, far), outward);
                Face(new Vector3(here.x, here.y, near), new Vector3(next.x, next.y, far), new Vector3(here.x, here.y, far), outward);
                if (i == 0 || i == outline.Length - 1) continue;
                Face(new Vector3(outline[0].x, outline[0].y, near), new Vector3(here.x, here.y, near), new Vector3(next.x, next.y, near), Vector3.back);
                Face(new Vector3(outline[0].x, outline[0].y, far), new Vector3(here.x, here.y, far), new Vector3(next.x, next.y, far), Vector3.forward);
            }
            var mesh = new Mesh { vertices = vertices.ToArray(), triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var solid = Build.Group(town, "Span").gameObject;
            solid.AddComponent<MeshFilter>().sharedMesh = mesh;
            solid.AddComponent<MeshRenderer>().sharedMaterial = Build.Paint(color);
            solid.AddComponent<MeshCollider>().convex = true;
            return solid;
        }

        /// A raised deck with a long approach either side, high enough for boats to pass beneath. Each approach
        /// starts below the ground and rises through it, so there is no edge at road level for a vehicle to catch.
        public static void Span(Transform town, float z, float westBank, float eastBank)
        {
            const float Half = 9.5f;
            Color asphalt = Palette.Asphalt, paving = Palette.Paving;
            float east = eastBank - Setback, west = westBank + Setback, top = DeckHeight;
            // Where an approach meets the deck, each one's end slopes down inside the other. Square ends would
            // put an edge at road level at the very place vehicles cross from one to the other.
            const float Tuck = 4, Under = 0.5f;
            Extrude(town, new[] { new Vector2(east + Approach, -Buried), new Vector2(east, top), new Vector2(east - Tuck, top - Under), new Vector2(east, -Buried) }, z - Half, z + Half, stone);
            Extrude(town, new[] { new Vector2(west - Approach, -Buried), new Vector2(west, top), new Vector2(west + Tuck, top - Under), new Vector2(west, -Buried) }, z - Half, z + Half, stone);
            Extrude(town, new[] { new Vector2(east + Tuck, top - Under), new Vector2(east, top), new Vector2(west, top), new Vector2(west - Tuck, top - Under) }, z - Half, z + Half, stone);
            // One pier mid-stream, end on to the current, leaves a channel either side.
            Build.Part(town, PrimitiveType.Cube, new Vector3((east + west) / 2, (top - 0.5f - Town.SeaDepth - 0.5f) / 2, z), new Vector3(2.4f, top - 0.5f + Town.SeaDepth + 0.5f, Half * 2 - 2), stone, solid: true);

            // Road, sidewalks, centre line and parapets on each of the three surfaces, following its slope.
            foreach (var (fromX, fromY, toX, toY) in new[] { (east + Approach, -Buried, east, top), (east, top, west, top), (west, top, west - Approach, -Buried) })
            {
                var middle = new Vector3((fromX + toX) / 2, (fromY + toY) / 2, z);
                var length = Mathf.Sqrt((toX - fromX) * (toX - fromX) + (toY - fromY) * (toY - fromY));
                // Measured west to east, so that "up" off the surface is always the sky side.
                var tilt = Quaternion.Euler(0, 0, Mathf.Atan2((toY - fromY) * Mathf.Sign(toX - fromX), Mathf.Abs(toX - fromX)) * Mathf.Rad2Deg);
                void Lay(float aside, float lift, float width, float thick, Color color, bool solid = false) =>
                    Build.Part(town, PrimitiveType.Cube, middle + Vector3.forward * aside + tilt * Vector3.up * lift, new Vector3(length, thick, width), color, solid).transform.localRotation = tilt;
                Lay(0, Town.RoadHeight, RoadGraph.HalfWidth * 2, 0.04f, asphalt);
                foreach (var side in new[] { -1f, 1f })
                {
                    Lay(side * RoadGraph.WalkOffset, Town.PavingHeight, 2.5f, 0.04f, paving);
                    Lay(side * 0.17f, Town.MarkingHeight, 0.14f, 0.04f, Town.CenterLine);
                    Lay(side * (Half - 0.2f), 0.5f, 0.4f, 1, stone, solid: true);
                    Lay(side * (Half - 0.2f), 1.05f, 0.55f, 0.1f, steel);
                }
            }

            // A tower at each corner of the deck, tied across the top, with cables fanning down to the parapets.
            foreach (var end in new[] { east - 1, west + 1 })
            {
                Build.Part(town, PrimitiveType.Cube, new Vector3(end, top + 9.2f, z), new Vector3(0.9f, 0.9f, Half * 2), red);
                foreach (var side in new[] { -1f, 1f })
                {
                    var edge = z + side * (Half - 0.2f);
                    Build.Part(town, PrimitiveType.Cube, new Vector3(end, top / 2 + 4.8f, edge), new Vector3(1.1f, top + 9.6f, 1.1f), red, solid: true);
                    for (var cable = 1; cable <= 4; cable++)
                    {
                        var reach = (end < (east + west) / 2 ? 1 : -1) * cable * 3.4f;
                        var hang = Build.Part(town, PrimitiveType.Cube, new Vector3(end + reach / 2, top + 5.2f, edge), new Vector3(0.12f, Mathf.Sqrt(reach * reach + 64), 0.12f), steel).transform;
                        hang.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(reach, 8) * Mathf.Rad2Deg);
                    }
                }
            }
        }
    }
}
