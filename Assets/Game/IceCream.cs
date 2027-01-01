using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OpenTown
{
    /// The ice cream shop at 899 Main Street: a room in the east end of 907 Main's street floor, inside the
    /// building's own outline. Its doorway is the open bay in the building's model (LandmarkMainStreetHotel).
    public static class IceCream
    {
        public const string Building = "907 Main";
        public const int Price = 5;

        // The room's own frame: X along the Main Street front from its east end, +Z out toward the street.
        public const float Near = 0.8f, Far = 8.7f, Back = -8.7f, Bar = -4, Queue = 3.6f, Tubs = 2.6f;
        const float Cut = 8.8f, DoorFrom = 2.3f, DoorTo = 3.7f, DoorHead = 2.6f, Thick = 0.3f, Ceiling = Walls.Storey, Height = 3.4f;

        static (Vector2 origin, Vector2 along, Vector2 inward) Frame(Vector2[] outline)
        {
            var along = (outline[1] - outline[0]).normalized;
            var inward = new Vector2(-along.y, along.x);
            return (outline[0], along, Vector2.Dot(inward, outline[^1] - outline[0]) < 0 ? -inward : inward);
        }

        /// The building's solid parts, in place of one block: everything above the room, the rest of the street
        /// floor, and walls round the room with a way in.
        public static void Shell(Transform town, Vector3 at, Vector2[] outline, float top, Material wall)
        {
            var (origin, along, inward) = Frame(outline);
            Vector2 Q(float s, float t) => origin + along * s + inward * t;
            var depth = Vector2.Dot(outline[^1] - origin, inward);
            Build.Block(town, at + Vector3.up * Ceiling, outline, top - Ceiling, wall, solid: true);

            var rest = new List<Vector2>();
            for (var i = 0; i < outline.Length; i++)
            {
                Vector2 here = outline[i], next = outline[(i + 1) % outline.Length];
                float a = Vector2.Dot(here - origin, along) - Cut, b = Vector2.Dot(next - origin, along) - Cut;
                if (a >= 0) rest.Add(here);
                if (a >= 0 != b >= 0) rest.Add(Vector2.Lerp(here, next, a / (a - b)));
            }
            foreach (var piece in new[]
            {
                rest.ToArray(),
                new[] { Q(0, 0), Q(DoorFrom, 0), Q(DoorFrom, Thick), Q(0, Thick) },
                new[] { Q(DoorTo, 0), Q(Cut, 0), Q(Cut, Thick), Q(DoorTo, Thick) },
                new[] { Q(0, 0), Q(Near, 0), Q(Near, depth), outline[^1] },
                new[] { Q(Near, -Back), Q(Cut, -Back), Q(Cut, depth), Q(Near, depth) },
            })
                Build.Block(town, at, piece, Ceiling, wall, solid: true, roof: false);
            Build.Block(town, at + Vector3.up * DoorHead, new[] { Q(DoorFrom, 0), Q(DoorTo, 0), Q(DoorTo, Thick), Q(DoorFrom, Thick) }, Ceiling - DoorHead, wall, solid: true, roof: false);
        }

        /// The room itself, its counter and tubs, the cone it sells and the job behind the counter.
        public static void Fit(Transform town, TownLayout layout, Vector3 at, Vector2[] outline)
        {
            var (origin, _, inward) = Frame(outline);
            var room = Build.Group(town, "IceCream");
            room.SetLocalPositionAndRotation(at + new Vector3(origin.x, 0, origin.y), Quaternion.LookRotation(new Vector3(-inward.x, 0, -inward.y)));
            Color floor = new(0.86f, 0.8f, 0.7f), paint = new(0.97f, 0.88f, 0.86f), dado = new(0.31f, 0.41f, 0.35f);
            GameObject Box(float x0, float x1, float y0, float y1, float z0, float z1, Color color) =>
                Build.Part(room, PrimitiveType.Cube, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), color);

            Build.Surface(Box(Near, Cut, 0.01f, 0.05f, Back, 0, floor), Walls.Surface.Planks, floor);
            Box(Near, Cut, Height, Height + 0.1f, Back, -0.05f, Color.white);
            Box(Near - 0.1f, Near, 0, Height, Back, -0.05f, paint);
            Box(Far, Cut, 0, Height, Back, -0.05f, paint);
            Box(Near, Far, 0, Height, Back - 0.1f, Back, paint);
            // The street side is left open above the sill: the model's shopfront can be seen out through.
            Box(Near, DoorFrom, 0, 1, -Thick, -0.05f, dado);
            Box(DoorTo, Far, 0, 1, -Thick, -0.05f, dado);
            foreach (var x in new[] { 2, 4, 6, 8 }) Box(x - 0.15f, x + 0.15f, 0, Height, -Thick, -0.05f, dado);

            Furniture.Counter(room, new Vector3(5.3f, 0, Bar), 6, 0.7f);
            for (var flavour = 0; flavour < Items.Flavours.Length; flavour++)
            {
                var shown = Items.Model(room, Items.Cone(flavour, Items.MostScoops));
                shown.localPosition = new Vector3(Tubs + flavour * 2, 2.1f, Back + 0.25f);
                shown.localScale = Vector3.one * 2.5f;
            }
            var sign = Items.Model(room, Item.Strawberry3);
            sign.localPosition = new Vector3((DoorFrom + DoorTo) / 2, 4.5f, 0.9f);
            sign.localScale = Vector3.one * 5;
            foreach (var x in new[] { 3, 6.5f }) Build.Lamp(room, new Vector3(x, Height - 0.4f, -4.5f), 12, 4);

            var middle = new Vector3((Near + Far) / 2, 0, Back / 2);
            layout.IceCream = ServiceJob.Parlour(room, layout, middle);
            layout.IceCreamTill = room.TransformPoint(new Vector3(7.6f, 0, Bar + 0.9f));
            layout.Spots.Add(new Spot
            {
                Position = layout.IceCreamTill,
                Label = player => player.Cash < Price ? "Not enough cash" : $"Buy an ice cream ${Price}",
                Use = player =>
                {
                    if (!player.Spend(Price)) return;
                    player.Heal();
                    player.Say("Ice cream: good as new");
                    Sound.Play(Sfx.Cash, layout.IceCreamTill);
                },
            });

            var door = room.TransformPoint(new Vector3((DoorFrom + DoorTo) / 2, 0, 1.5f));
            layout.SafeZones.Add(new Bounds(room.TransformPoint(middle) + Vector3.up * Height / 2, new Vector3(7, Height, 7)));
            layout.Icons.Add((room.TransformPoint(middle), MapIcon.IceCream, MapView.IconColor(MapIcon.IceCream)));
            layout.Landmarks.Add(door);
            layout.Names.Add((door + Vector3.up * 6, "Ice cream"));
        }
    }
}
