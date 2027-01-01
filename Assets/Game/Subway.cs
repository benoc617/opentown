using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OpenTown
{
    /// The subway: a station at Central Square, one in the park, one past Inman Square and one at Vassar Street. A ride is paid for at
    /// any station and sets the rider down at another. There is no train to see yet.
    public class Subway
    {
        public const int Fare = 2;
        /// The park's north-west quarter, clear of its trees, benches and the missions that use its grass.
        public static readonly Vector3 Park = Town.ParkCenter + new Vector3(-14, 0, 14);

        /// Where Hampshire Street leaves the map, north of Inman Square.
        public static readonly Vector3 Inman = new(455, 0, -84);

        public readonly List<(string name, Vector3 at)> Stations = new();

        public static Subway Create(Transform town, TownLayout layout)
        {
            var subway = new Subway();
            var roads = layout.Roads;
            // The map's stations run down the avenue: Central first, and Vassar Street last, since a mission sends
            // its player to the far end of the line. Inman's stands at the nearest stretch of sidewalk.
            var avenue = layout.District.Map.stations.Select(station => (station.name, new Vector3(station.x, 0, station.z))).ToList();
            subway.Stations.Add(avenue[0]);
            subway.Stations.Add(("Park", Park));
            subway.Stations.Add(("Inman", roads.Walk[roads.NearestWalk(Inman)].At));
            subway.Stations.AddRange(avenue.Skip(1));

            Color glass = new(0.6f, 0.8f, 0.95f, 0.4f), sign = new(0.85f, 0.15f, 0.15f), pit = new(0.1f, 0.1f, 0.12f);
            foreach (var (name, at) in subway.Stations)
            {
                // A canopy over a stairwell. None of it is solid, so nobody on the sidewalk is held up.
                Build.Part(town, PrimitiveType.Cube, at + Vector3.up * Town.PavingHeight, new Vector3(5, 0.04f, 5), Palette.Paving);
                Build.Part(town, PrimitiveType.Cube, at + new Vector3(0, Town.MarkingHeight, 0.3f), new Vector3(2, 0.04f, 3.4f), pit);
                foreach (var x in new[] { -2.3f, 2.3f })
                foreach (var z in new[] { -2.3f, 2.3f })
                    Build.Part(town, PrimitiveType.Cube, at + new Vector3(x, 1.5f, z), new Vector3(0.14f, 3, 0.14f), Palette.Steel);
                Build.Part(town, PrimitiveType.Cube, at + Vector3.up * 3.05f, new Vector3(5.2f, 0.1f, 5.2f), glass);
                foreach (var x in new[] { -1.05f, 1.05f }) Build.Part(town, PrimitiveType.Cube, at + new Vector3(x, 0.55f, 0.3f), new Vector3(0.06f, 1.1f, 3.4f), Palette.Steel);
                Build.Part(town, PrimitiveType.Cube, at + new Vector3(0, 3.5f, -2.5f), new Vector3(3.2f, 0.7f, 0.12f), sign);
                layout.Names.Add((at + Vector3.up * 4.3f, $"{name} station"));
                layout.Icons.Add((at, MapIcon.Subway, MapView.IconColor(MapIcon.Subway)));
                layout.Landmarks.Add(at);
                layout.Spots.Add(new Spot { Position = at, Label = _ => "Subway", Use = player => player.Open(subway.Board(player, name)) });
            }
            return subway;
        }

        /// The list at a station: every other station, each a fare away.
        Panel Board(Player player, string here) => new()
        {
            Title = $"{here} station",
            Rows = () => Stations.Where(station => station.name != here).Select(station => new Row
            {
                Label = $"Ride to {station.name}", Value = $"${Fare}",
                Pick = () =>
                {
                    if (!player.Spend(Fare))
                    {
                        player.Say($"The fare is ${Fare}");
                        return;
                    }
                    player.Open(null);
                    player.Teleport(station.at + Vector3.forward * 1.6f, 0);
                    player.Say($"{station.name} station");
                    Sound.Play(Sfx.Door, station.at);
                },
            }).Append(new Row { Label = "Close", Pick = () => player.Open(null) }).ToList(),
        };
    }
}
