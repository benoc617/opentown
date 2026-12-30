using UnityEngine;

namespace OpenTown
{
    /// Puts a vehicle's authored model (`Editor/Art/VehicleArt`) under it, painted.
    public partial class Vehicle
    {
        void CreateModel()
        {
            var flies = Kind == VehicleKind.Helicopter;
            // A world server's town is never looked at, but a helicopter still turns its rotor.
            if (!Props.Unseen)
            {
                var wooden = Kind is VehicleKind.Rowboat or VehicleKind.Speedboat;
                var model3D = Resources.Load<ModelAsset>($"Art/Vehicles/{Kind}");
                model3D.Place(model, slot => slot switch
                {
                    ArtSlot.Paint => Build.Paint(bodyPaint, Finish.Coat),
                    ArtSlot.Trim => Build.Paint(Color.Lerp(bodyPaint, Color.black, 0.35f), Finish.Coat),
                    ArtSlot.Glass => Build.Paint(new Color(0.13f, 0.18f, 0.23f), Finish.Window),
                    ArtSlot.Dark => Build.Paint(new Color(0.07f, 0.07f, 0.08f), Finish.Rubber),
                    ArtSlot.Chrome => Build.Paint(new Color(0.78f, 0.8f, 0.83f), Finish.Chrome),
                    ArtSlot.Metal => Build.Paint(new Color(0.36f, 0.37f, 0.4f), Finish.Chrome),
                    ArtSlot.Lens => Build.Paint(new Color(0.96f, 0.95f, 0.86f), Finish.Chrome),
                    ArtSlot.Red => Build.Paint(new Color(0.7f, 0.04f, 0.04f), Finish.Gloss),
                    ArtSlot.White => Build.Paint(new Color(0.9f, 0.9f, 0.89f), Finish.Gloss),
                    _ => wooden ? Build.Paint(new Color(0.62f, 0.45f, 0.26f), Finish.Satin) : Build.Paint(new Color(0.95f, 0.55f, 0.08f), Finish.Gloss),
                });
            }

            wheelTop = Kind switch
            {
                VehicleKind.Truck => 1, VehicleKind.Bus => 1.04f, VehicleKind.Suv => 0.92f, VehicleKind.Pickup => 0.88f, VehicleKind.Van => 0.84f,
                VehicleKind.SportsCar => 0.76f, VehicleKind.Bicycle => 0.7f, VehicleKind.Quad => 0.6f, VehicleKind.Scooter => 0.5f, VehicleKind.Kart => 0.4f,
                VehicleKind.Helicopter or VehicleKind.Rowboat or VehicleKind.Speedboat or VehicleKind.JetSki => wheelTop,
                _ => 0.8f,
            };
            if (!flies) return;
            rotor = Build.Group(model, "Rotor", Build.ActorLayer);
            rotor.localPosition = Vector3.up * 2.8f;
            if (Props.Unseen) return;
            Build.Part(rotor, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.45f, 0.07f, 0.45f), new Color(0.5f, 0.52f, 0.55f), finish: Finish.Chrome);
            Build.Part(rotor, PrimitiveType.Cube, Vector3.zero, new Vector3(9, 0.04f, 0.3f), new Color(0.09f, 0.09f, 0.1f), finish: Finish.Satin);
            Build.Part(rotor, PrimitiveType.Cube, Vector3.zero, new Vector3(0.3f, 0.04f, 9), new Color(0.09f, 0.09f, 0.1f), finish: Finish.Satin);
        }
    }
}
