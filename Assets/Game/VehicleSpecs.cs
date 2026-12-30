using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace OpenTown
{
    /// New kinds go at the end: saves store these as numbers.
    public enum VehicleKind { Car, Truck, Motorcycle, Helicopter, Bicycle, SportsCar, SportBike, Pickup, Van, Bus, Scooter, Rowboat, Speedboat, Taxi, Suv, Limo, Quad, Kart, JetSki }

    /// The parts the auto shop upgrades: top speed, acceleration, braking and turning, in that order.
    public enum Tune { Engine, Transmission, Brakes, Steering }

    /// What one model of vehicle is like before any tuning. Speeds are metres a second, turning degrees a second.
    public class VehicleSpec
    {
        public string Name;
        public int Price;
        public Vector3 Size;
        public Color Paint;
        public float Health = 100, TopSpeed, Acceleration, Braking = 30, Turning;
        public bool ShowsRider, Flies, Destructible = true;
        /// A boat: it goes only where there is water under it. Oversize won't fit a garage. Silent has no engine.
        public bool Floats, Oversize, Silent;
        /// Built for rough ground: grass and sand don't slow it.
        public bool OffRoad;
    }

    /// One vehicle's kind, paint and upgrades, as kept in a save and for a wreck's replacement.
    [System.Serializable]
    public class VehicleSave
    {
        public VehicleKind Kind;
        /// An entry in VehicleSpecs.Paints, or -1 for the model's own colour.
        public int Paint = -1;
        public int[] Tuning = new int[4];
    }

    // Fixed tables only, so there is nothing to reset between runs.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class VehicleSpecs
    {
        public const int MaxTune = 3;
        /// How much of the model's own figure each upgrade level adds.
        public const float TuneGain = 0.08f;

        public static readonly (string name, Color color)[] Paints =
        {
            ("Red", new(0.6f, 0.05f, 0.07f)), ("Blue", new(0.07f, 0.22f, 0.5f)), ("Green", new(0.07f, 0.3f, 0.2f)), ("Yellow", new(0.9f, 0.66f, 0.05f)),
            ("Orange", new(0.82f, 0.34f, 0.04f)), ("Teal", new(0.05f, 0.4f, 0.44f)), ("Black", new(0.04f, 0.04f, 0.05f)), ("White", new(0.88f, 0.88f, 0.87f)),
            ("Silver", new(0.6f, 0.62f, 0.64f)), ("Pink", new(0.82f, 0.42f, 0.56f)), ("Purple", new(0.3f, 0.14f, 0.46f)),
        };

        static readonly Dictionary<VehicleKind, VehicleSpec> specs = new()
        {
            [VehicleKind.Car] = new() { Name = "Car", Price = 3000, Size = new(1.9f, 1.4f, 4.2f), Paint = Paints[0].color, TopSpeed = 28, Acceleration = 14, Turning = 110 },
            [VehicleKind.SportsCar] = new()
            {
                Name = "Sports car", Price = 8000, Size = new(2, 1.2f, 4.3f), Paint = Paints[1].color,
                Health = 90, TopSpeed = 40, Acceleration = 20, Braking = 38, Turning = 125,
            },
            [VehicleKind.Truck] = new()
            {
                Name = "Truck", Price = 5000, Size = new(2.4f, 2.6f, 6.4f), Paint = Paints[2].color,
                Health = 150, TopSpeed = 20, Acceleration = 9, Braking = 22, Turning = 80,
            },
            [VehicleKind.Motorcycle] = new()
            {
                Name = "Motorcycle", Price = 1000, Size = new(0.8f, 1.3f, 2.2f), Paint = Paints[4].color,
                Health = 80, TopSpeed = 26, Acceleration = 13, Braking = 28, Turning = 130, ShowsRider = true,
            },
            [VehicleKind.SportBike] = new()
            {
                Name = "Sport bike", Price = 4000, Size = new(0.8f, 1.25f, 2.2f), Paint = new(0.36f, 0.66f, 0.08f),
                Health = 80, TopSpeed = 42, Acceleration = 22, Braking = 36, Turning = 150, ShowsRider = true,
            },
            [VehicleKind.Helicopter] = new() { Name = "Helicopter", Price = 10000, Size = new(2.2f, 2.4f, 4.6f), Paint = Paints[3].color, TopSpeed = 24, Acceleration = 14, Turning = 90, Flies = true },
            [VehicleKind.Pickup] = new()
            {
                Name = "Pickup", Price = 4000, Size = new(2, 1.7f, 4.8f), Paint = Paints[8].color,
                Health = 120, TopSpeed = 26, Acceleration = 12, Braking = 28, Turning = 100,
            },
            [VehicleKind.Van] = new()
            {
                Name = "Van", Price = 4500, Size = new(2.1f, 2.2f, 5), Paint = Paints[7].color,
                Health = 130, TopSpeed = 22, Acceleration = 10, Braking = 26, Turning = 90,
            },
            [VehicleKind.Bus] = new()
            {
                Name = "Bus", Price = 9000, Size = new(2.6f, 3.1f, 9.5f), Paint = Paints[3].color,
                Health = 200, TopSpeed = 18, Acceleration = 7, Braking = 20, Turning = 60, Oversize = true,
            },
            [VehicleKind.Scooter] = new()
            {
                Name = "Scooter", Price = 600, Size = new(0.7f, 1.2f, 1.8f), Paint = Paints[9].color,
                Health = 70, TopSpeed = 18, Acceleration = 10, Braking = 26, Turning = 150, ShowsRider = true,
            },
            [VehicleKind.Rowboat] = new()
            {
                Name = "Rowboat", Price = 500, Size = new(1.5f, 0.7f, 3.4f), Paint = Paints[2].color,
                TopSpeed = 6, Acceleration = 3, Braking = 6, Turning = 70, ShowsRider = true, Floats = true, Silent = true,
            },
            [VehicleKind.Speedboat] = new()
            {
                Name = "Speedboat", Price = 6000, Size = new(2.1f, 1.1f, 5.2f), Paint = Paints[7].color,
                TopSpeed = 24, Acceleration = 10, Braking = 14, Turning = 80, ShowsRider = true, Floats = true,
            },
            [VehicleKind.Taxi] = new() { Name = "Taxi", Price = 3500, Size = new(1.9f, 1.5f, 4.2f), Paint = Paints[3].color, TopSpeed = 28, Acceleration = 14, Turning = 110 },
            [VehicleKind.Suv] = new()
            {
                Name = "SUV", Price = 5500, Size = new(2.05f, 1.8f, 4.6f), Paint = Paints[6].color,
                Health = 130, TopSpeed = 27, Acceleration = 12, Braking = 28, Turning = 100,
            },
            [VehicleKind.Limo] = new()
            {
                Name = "Limousine", Price = 12000, Size = new(1.95f, 1.4f, 7), Paint = Paints[7].color,
                Health = 110, TopSpeed = 26, Acceleration = 10, Braking = 24, Turning = 70, Oversize = true,
            },
            [VehicleKind.Quad] = new()
            {
                Name = "Quad bike", Price = 1500, Size = new(1.2f, 1.1f, 1.9f), Paint = Paints[0].color,
                Health = 80, TopSpeed = 22, Acceleration = 14, Braking = 28, Turning = 140, ShowsRider = true, OffRoad = true,
            },
            [VehicleKind.Kart] = new()
            {
                Name = "Go-kart", Price = 800, Size = new(1.2f, 0.7f, 1.8f), Paint = Paints[1].color,
                Health = 60, TopSpeed = 24, Acceleration = 16, Braking = 30, Turning = 160, ShowsRider = true,
            },
            [VehicleKind.JetSki] = new()
            {
                Name = "Jet ski", Price = 2500, Size = new(1, 0.9f, 2.6f), Paint = Paints[9].color,
                TopSpeed = 28, Acceleration = 16, Braking = 16, Turning = 120, ShowsRider = true, Floats = true,
            },
            // Bicycles shrug off everything, so a player's first vehicle can't be lost.
            [VehicleKind.Bicycle] = new()
            {
                Name = "Bicycle", Price = 100, Size = new(0.6f, 1.2f, 1.8f), Paint = Paints[5].color,
                TopSpeed = 11, Acceleration = 8, Turning = 150, ShowsRider = true, Destructible = false, Silent = true,
            },
        };

        public static VehicleSpec Of(VehicleKind kind) => specs[kind];

        /// What the next upgrade level costs: a tenth of the vehicle's price for the first, more for each after.
        public static int TunePrice(VehicleKind kind, int level) => Mathf.Max(50, Of(kind).Price / 10) * (level + 1);
    }
}
