using System.Linq;
using UnityEngine;

namespace OpenTown
{
    /// The grocery store on Prospect Street, a room in the middle of the real building's own rectangle. `Stand`
    /// puts up the building round it in place of the map's one solid block, and fits the room and its job.
    public static class Market
    {
        public const string Building = "Whole Foods Market";
        /// The room, in its own frame: the door in the +X wall, the building's length along Z.
        const float Deep = 9.3f, Middle = 1.9f, Ceiling = 3.4f, Thick = 0.3f;

        public static void Stand(Transform town, TownLayout layout, Vector3 at, float[] box, float top, Color paint, Walls.Style style)
        {
            float length = box[2], wide = box[3];
            var along = Quaternion.Euler(0, -box[4], 0) * Vector3.right;
            // The door is on the west side, where the store's lot is: the east wall is hard against its neighbour.
            if (Vector3.Cross(Vector3.up, along).x > 0) along = -along;
            var room = Build.Group(town, "Market");
            room.SetLocalPositionAndRotation(at + new Vector3(box[0], 0, box[1]), Quaternion.LookRotation(along));
            room.localPosition -= room.right * Middle;
            float west = Middle - wide, east = Middle + wide;
            Vector2[] Footprint(float from, float to) => new[] { (west, from), (east, from), (east, to), (west, to) }
                .Select(corner => room.TransformPoint(new Vector3(corner.Item1, 0, corner.Item2)) - at).Select(corner => new Vector2(corner.x, corner.z)).ToArray();

            // Solid building either end of the room and over it.
            var wall = Walls.Of(paint, style, Walls.Face.Plain);
            Build.Block(town, at, Footprint(Deep, length), top, wall, solid: true);
            Build.Block(town, at, Footprint(-length, -Deep), top, wall, solid: true);
            Build.Block(town, at + Vector3.up * (Ceiling + 0.2f), Footprint(-Deep, Deep), top - Ceiling - 0.2f, wall, solid: true);

            Color floor = new(0.8f, 0.78f, 0.72f), inner = new(0.93f, 0.92f, 0.88f);
            float inWest = west + Thick, inEast = east - Thick;
            Build.Surface(Build.Part(room, PrimitiveType.Cube, new Vector3(Middle, 0.03f, 0), new Vector3(inEast - inWest, 0.04f, Deep * 2), floor), Walls.Surface.Planks, floor);
            Build.Part(room, PrimitiveType.Cube, new Vector3(Middle, Ceiling + 0.1f, 0), new Vector3(inEast - inWest, 0.2f, Deep * 2), inner);
            foreach (var end in new[] { -1f, 1f })
                Build.Part(room, PrimitiveType.Cube, new Vector3(Middle, Ceiling / 2, end * (Deep - 0.1f)), new Vector3(inEast - inWest, Ceiling, 0.2f), inner);
            Build.Wall(room, new Vector3(west + Thick / 2, 0, -Deep), new Vector3(west + Thick / 2, 0, Deep), 0, Ceiling, Thick, paint, style);
            // The front is mostly glass, with the way in at its middle.
            Build.Wall(room, new Vector3(east - Thick / 2, 0, -Deep), new Vector3(east - Thick / 2, 0, Deep), 0, Ceiling, Thick, paint, style,
                Build.Gap.Window(1.5f, 6.8f, 0.9f, 2.9f), Build.Gap.Door(Deep - 1.6f, Deep + 1.6f, 0, 2.7f), Build.Gap.Window(Deep * 2 - 6.8f, Deep * 2 - 1.5f, 0.9f, 2.9f));
            foreach (var z in new[] { -4.5f, 4.5f }) Build.Lamp(room, new Vector3(Middle, Ceiling - 0.4f, z), 14, 4);
            // A green awning over the door.
            Build.Part(room, PrimitiveType.Cube, new Vector3(east + 0.8f, 3.1f, 0), new Vector3(1.6f, 0.15f, 5), new Color(0.13f, 0.42f, 0.25f));

            layout.Grocery = ServiceJob.Fit(room, layout, east + 0.9f, Item.Apple, Item.Bread, Item.Milk);
            var door = room.TransformPoint(new Vector3(east + 2.5f, 0, 0));
            layout.SafeZones.Add(new Bounds(room.TransformPoint(new Vector3(Middle, Ceiling / 2, 0)), new Vector3(wide * 2, Ceiling, Deep * 2)));
            layout.Icons.Add((room.position, MapIcon.Grocery, MapView.IconColor(MapIcon.Grocery)));
            layout.Landmarks.Add(door);
            layout.Addresses.Add(door);
            layout.Names.Add((room.TransformPoint(new Vector3(east + 0.5f, 4.2f, 0)), "Grocery"));
        }
    }
}
