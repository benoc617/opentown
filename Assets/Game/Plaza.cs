using UnityEngine;

namespace OpenTown
{
    /// Lafayette Square's plaza, in the wedge between Massachusetts Avenue and Columbia Street. The real one
    /// runs on south to Main Street; at the game's scale those streets take that ground, so its planting bed
    /// and fence stand in the strip left beside the avenue and the rest is gathered north of the bend.
    public static class Plaza
    {
        static readonly Color granite = new(0.72f, 0.71f, 0.68f), slabs = new(0.76f, 0.76f, 0.74f), brick = new(0.6f, 0.3f, 0.24f),
            iron = new(0.08f, 0.08f, 0.09f), soil = new(0.3f, 0.24f, 0.18f), frame = new(0.86f, 0.3f, 0.14f), leaf = new(0.3f, 0.46f, 0.2f);

        /// The avenue's middle here, and how far from it the nearest thing may stand without blocking a walker.
        const float Avenue = -120, Clear = 11;

        public static void Lay(Transform town, TownLayout layout)
        {
            Vector3 At(float x, float z, float y = 0) => new(x, y, z);
            GameObject Box(Vector3 at, Vector3 size, Color colour, float yaw = 0, bool solid = false)
            {
                var part = Build.Part(town, PrimitiveType.Cube, at, size, colour, solid);
                part.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                return part;
            }

            // Pale slabs under everything; the streets' asphalt lies over their edges.
            Build.Surface(Box(At(-104.5f, -639.5f, Town.PavingHeight - 0.004f), new Vector3(15, 0.04f, 25), slabs), Walls.Surface.Paving, slabs);
            foreach (var z in new[] { -631.5f, -638, -644.5f }) Box(At(-105, z, Town.PavingHeight + 0.002f), new Vector3(16, 0.04f, 1.1f), brick, 34);

            // Four raised planters in a row down the middle, a young tree in each.
            foreach (var (x, z) in new[] { (-108.2f, -633), (-106.6f, -637.4f), (-104.4f, -641.6f), (-102.4f, -645.4f) })
            {
                Box(At(x, z, 0.24f), new Vector3(3.2f, 0.48f, 1.9f), granite, 62, solid: true);
                Box(At(x, z, 0.5f), new Vector3(2.8f, 0.04f, 1.5f), soil, 62);
                Props.Place(town, "Broadleaf", At(x, z, 0.48f), x * 53, leaf, 0.5f);
            }

            Furniture.Table(town, layout, At(-103.2f, -637.4f));
            Furniture.Table(town, layout, At(-101.8f, -641.2f));
            Furniture.Table(town, layout, At(-108.4f, -642.6f));
            Furniture.Table(town, layout, At(-106.6f, -646.6f));
            Furniture.Bench(town, layout, At(-108.8f, -638.2f), 90);

            // The two open frames: the plaza's own mark.
            foreach (var (x, z, yaw) in new[] { (-107.8f, -649.4f, 20f), (-106.4f, -648.4f, 75) })
            {
                var turn = Quaternion.Euler(0, yaw, 0);
                foreach (var side in new[] { -0.8f, 0.8f }) Box(At(x, z, 1.35f) + turn * Vector3.right * side, new Vector3(0.12f, 2.7f, 0.12f), frame, yaw, solid: true);
                Box(At(x, z, 2.64f), new Vector3(1.72f, 0.12f, 0.12f), frame, yaw);
            }

            // A panel of glass tiles set in the paving.
            for (var tile = 0; tile < 12; tile++)
                Box(At(-106.9f + tile % 4 * 0.22f, -640.3f + tile / 4 * 0.22f, Town.MarkingHeight), new Vector3(0.2f, 0.04f, 0.2f), Color.HSVToRGB(tile * 0.19f % 1, 0.55f, 0.8f));

            Build.Part(town, PrimitiveType.Cylinder, At(-104.9f, -644.2f, 0.45f), new Vector3(0.2f, 0.45f, 0.2f), iron, solid: true);
            Build.Part(town, PrimitiveType.Cylinder, At(-104.9f, -644.2f, 0.92f), new Vector3(0.34f, 0.03f, 0.34f), iron);

            // Stone posts along the avenue's kerb, in line with its lamps.
            for (var z = -629.5f; z > -650; z -= 2.4f) Build.Part(town, PrimitiveType.Cylinder, At(Avenue + RoadGraph.Kerb + 0.45f, z, 0.45f), new Vector3(0.3f, 0.45f, 0.3f), granite, solid: true);
            for (var hoop = 0; hoop < 3; hoop++)
            {
                var at = At(Avenue + Clear + 0.4f, -629.4f - hoop * 0.9f);
                foreach (var side in new[] { -0.3f, 0.3f }) Box(at + new Vector3(side, 0.4f, 0), new Vector3(0.05f, 0.8f, 0.05f), iron);
                Box(at + Vector3.up * 0.8f, new Vector3(0.65f, 0.05f, 0.05f), iron);
            }

            // South of the bend, the triangle the three streets leave: paved, with the long bed behind its rail
            // and brick piers, and the one spreading tree that flowers.
            Build.Prism(town, At(0, 0, 0.015f), new Vector2[] { new(-111.5f, -660.4f), new(-102.3f, -673), new(-111.5f, -676.1f) }, 0.02f, slabs, solid: false);
            Box(At(-107.4f, -666.2f, Town.PavingHeight + 0.002f), new Vector3(5.5f, 0.04f, 0.9f), brick, 34);
            Build.Part(town, PrimitiveType.Cylinder, At(-104.7f, -672.4f, 0.2f), new Vector3(2.2f, 0.2f, 2.2f), granite, solid: true);
            Build.Part(town, PrimitiveType.Cylinder, At(-104.7f, -672.4f, 0.41f), new Vector3(1.9f, 0.01f, 1.9f), soil);
            Props.Place(town, "Broadleaf", At(-104.7f, -672.4f, 0.4f), 40, new Color(0.86f, 0.62f, 0.7f), 0.55f);
            Furniture.Bench(town, layout, At(-105.6f, -669.4f), 90);
            float bed = Avenue + Clear + 1.4f, rail = Avenue + Clear + 0.2f;
            Box(At(bed, -670.5f, 0.2f), new Vector3(1.8f, 0.4f, 6.4f), granite, solid: true);
            Box(At(bed, -670.5f, 0.42f), new Vector3(1.5f, 0.04f, 6.1f), soil);
            for (var plant = 0; plant < 4; plant++)
                Props.Place(town, plant == 2 ? "Conifer" : "Shrub", At(bed, -668 - plant * 1.7f, 0.4f), plant * 70, plant == 2 ? new Color(0.3f, 0.42f, 0.42f) : new Color(0.27f, 0.42f, 0.18f), plant == 2 ? 0.4f : 0.8f);
            for (var pier = 0; pier < 4; pier++)
            {
                var z = -667.5f - pier * 2;
                Box(At(rail, z, 0.6f), new Vector3(0.5f, 1.2f, 0.5f), brick, solid: true);
                Box(At(rail, z, 1.25f), new Vector3(0.6f, 0.1f, 0.6f), granite);
                if (pier == 3) break;
                foreach (var height in new[] { 0.55f, 1 }) Box(At(rail, z - 1, height), new Vector3(0.05f, 0.05f, 1.5f), iron);
            }

            layout.Names.Add((At(-105, -640, 5), "Lafayette Square"));
            layout.Landmarks.Add(At(-105, -640));
        }
    }
}
