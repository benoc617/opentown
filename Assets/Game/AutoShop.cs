using UnityEngine;

namespace OpenTown
{
    /// A drive-in garage. An owned vehicle stopped inside is repaired, and its driver can repaint and tune it.
    public class AutoShop
    {
        /// Where a vehicle counts as in the shop: the bays under the canopy, and the canopy roof for helicopters.
        public Bounds Zone { get; private set; }
        public Vector3 Bay { get; private set; }

        public bool Serves(Vehicle vehicle) => vehicle.Owner != null && Zone.Contains(vehicle.transform.position);

        public static AutoShop Create(Transform town, TownLayout layout, Vector3 at)
        {
            Color paint = new(0.75f, 0.76f, 0.78f), brand = MapView.IconColor(MapIcon.AutoShop), concrete = new(0.62f, 0.62f, 0.6f),
                dark = new(0.2f, 0.21f, 0.23f), yellow = new(0.95f, 0.8f, 0.2f), red = new(0.8f, 0.15f, 0.15f);
            GameObject Box(float x, float y, float z, float sx, float sy, float sz, Color color, bool solid = false) =>
                Build.Part(town, PrimitiveType.Cube, at + new Vector3(x, y, z), new Vector3(sx, sy, sz), color, solid);
            void Drum(float x, float y, float z, float width, float height, Color color) =>
                Build.Part(town, PrimitiveType.Cylinder, at + new Vector3(x, y, z), new Vector3(width, height / 2, width), color, solid: true);

            // The workshop at the back, with two roller doors, and a canopy over three bays open to the street.
            Box(0, 0.03f, 0, 18, 0.04f, 18, concrete);
            Box(-6.75f, 2.75f, 0, 4.5f, 5.5f, 18, paint, solid: true);
            foreach (var z in new[] { -4.5f, 4.5f })
            {
                Box(-4.47f, 1.9f, z, 0.06f, 3.8f, 5.4f, dark);
                for (var slat = 0; slat < 6; slat++) Box(-4.43f, 0.5f + slat * 0.6f, z, 0.03f, 0.05f, 5.3f, paint);
            }
            Box(2.25f, 5.35f, 0, 13.5f, 0.3f, 18, paint, solid: true);
            Box(9, 5.35f, 0, 0.12f, 0.7f, 18.1f, brand);
            foreach (var z in new[] { -9f, 9 }) Box(2.25f, 5.35f, z, 13.6f, 0.7f, 0.12f, brand);
            foreach (var z in new[] { -8.6f, 8.6f }) Box(8.6f, 2.6f, z, 0.5f, 5.2f, 0.5f, dark, solid: true);
            foreach (var z in new[] { -3f, 3 }) Box(2.5f, 0.06f, z, 11, 0.02f, 0.14f, yellow);

            // Tool chest, tyres, oil drums and a two-post lift at the back of the middle bay.
            Box(-3.9f, 0.6f, 7.8f, 0.8f, 1.2f, 1.6f, red, solid: true);
            for (var drawer = 0; drawer < 4; drawer++) Box(-3.48f, 0.25f + drawer * 0.28f, 7.8f, 0.03f, 0.04f, 1.2f, paint);
            for (var tyre = 0; tyre < 4; tyre++) Drum(-3.8f, 0.14f + tyre * 0.28f, -8, 0.9f, 0.26f, dark);
            Drum(-3.9f, 0.5f, -6.6f, 0.7f, 1, new Color(0.15f, 0.4f, 0.75f));
            Drum(-3.9f, 0.5f, 6.2f, 0.7f, 1, yellow);
            foreach (var z in new[] { -1.5f, 1.5f }) Box(-3.6f, 1.4f, z, 0.3f, 2.8f, 0.3f, brand, solid: true);
            Box(-3.6f, 2.85f, 0, 0.3f, 0.12f, 3.3f, brand);

            // A sign over the front: a spanner on a board.
            Box(9.05f, 6.7f, 0, 0.2f, 1.8f, 9, brand);
            Box(9.17f, 6.7f, 0, 0.04f, 0.34f, 5, Color.white);
            foreach (var z in new[] { -2.9f, 2.9f })
            {
                Box(9.17f, 6.7f, z, 0.04f, 1, 1, Color.white);
                Box(9.19f, 6.7f, z + Mathf.Sign(z) * 0.3f, 0.04f, 0.4f, 0.5f, brand);
            }

            var shop = new AutoShop
            {
                // It starts below ground: a parked vehicle's origin rests a little under the surface.
                Zone = new Bounds(at + new Vector3(2.5f, 4, 0), new Vector3(14, 12, 18)),
                Bay = at + new Vector3(3, 0, 0),
            };
            layout.AutoShop = shop;
            layout.SafeZones.Add(shop.Zone);
            layout.Icons.Add((at, MapIcon.AutoShop, brand));
            layout.Landmarks.Add(at + Vector3.right * 12);
            layout.Spots.Add(new Spot { Position = shop.Bay, Label = _ => "Drive in a vehicle you own for service" });
            return shop;
        }
    }
}
