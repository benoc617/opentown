using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OpenTown
{
    /// The spy heist: a den under a manhole by the park, a maze under the records annex by the north shore, and a
    /// museum beside it with a diamond sealed behind glass. The underground rooms lie far below the town and
    /// are reached by stepping through, not by digging: every way in or out sets the player down at the other end.
    public class Heist
    {
        const float Depth = -20, Ceiling = 3.2f, Cell = 3;
        const int Cells = 6;
        public const string Chief = "The Chief";

        /// The manhole on the sidewalk, the den's floor beneath it, and the desk where missions are handed out.
        public readonly Vector3 Manhole = new(-20, 0, -7), Annex = new(-90, 0, 160), Museum = new(90, 0, 160);
        public Vector3 Den => new(Manhole.x, Depth, Manhole.z - 20);
        public Vector3 Desk => Den + new Vector3(0, 0, -3);
        Vector3 MazeCorner => new(Annex.x - Cells * Cell / 2f, Depth, Annex.z - Cells * Cell / 2f);
        public Vector3 MazeStart => MazeCorner + new Vector3(Cell / 2, 0, Cell / 2);
        public Vector3 MazeEnd => MazeCorner + new Vector3((Cells - 0.5f) * Cell, 0, (Cells - 0.5f) * Cell);
        public Vector3 Roof => Museum + Vector3.up * MuseumHeight;
        const float MuseumHeight = 4.4f, Chamber = 2;

        Game game;
        Npc chief;

        public bool InDen(Vector3 point) => point.y < Depth + Ceiling && Vector3.Distance(point, Den) < 12;
        public bool InMaze(Vector3 point) => point.y < Depth + Ceiling && Vector3.Distance(point, Annex + Vector3.up * Depth) < Cells * Cell;
        public bool InChamber(Vector3 point) => point.y < 3 && Mathf.Abs(point.x - Museum.x) < Chamber && Mathf.Abs(point.z - Museum.z) < Chamber;

        public static Heist Create(Transform town, TownLayout layout)
        {
            var heist = new Heist { game = layout.Moving.GetComponentInParent<Game>() };
            Color concrete = Palette.Concrete, dark = new(0.1f, 0.1f, 0.12f), screen = new(0.3f, 0.9f, 0.7f), wood = new(0.5f, 0.36f, 0.22f);
            void Spot(Vector3 at, System.Func<Player, string> label, System.Action<Player> use) => layout.Spots.Add(new Spot { Position = at, Label = label, Use = use });
            void Box(Vector3 at, Vector3 size, Color color, bool solid = true) => Build.Part(town, PrimitiveType.Cube, at, size, color, solid);
            // A closed room: floor, ceiling and four walls round a floor centre.
            void Room(Vector3 floor, float width, float depth, Color walls)
            {
                Box(floor + Vector3.down * 0.1f, new Vector3(width, 0.2f, depth), concrete);
                Box(floor + Vector3.up * (Ceiling + 0.1f), new Vector3(width, 0.2f, depth), walls);
                foreach (var side in new[] { -1, 1 })
                {
                    Box(floor + new Vector3(side * width / 2, Ceiling / 2, 0), new Vector3(0.3f, Ceiling, depth), walls);
                    Box(floor + new Vector3(0, Ceiling / 2, side * depth / 2), new Vector3(width, Ceiling, 0.3f), walls);
                }
            }
            void Rungs(Vector3 foot, float height)
            {
                foreach (var side in new[] { -0.25f, 0.25f }) Box(foot + new Vector3(side, height / 2, 0), new Vector3(0.06f, height, 0.06f), Palette.Steel, solid: false);
                for (var y = 0.3f; y < height; y += 0.35f) Box(foot + Vector3.up * y, new Vector3(0.5f, 0.05f, 0.05f), Palette.Steel, solid: false);
            }
            string Vent(Player player) => player.Pack.Has(Item.Screwdriver) ? "Unscrew the vent and climb through" : "A vent, screwed shut";
            bool Undo(Player player)
            {
                if (player.Pack.Has(Item.Screwdriver)) return true;
                player.Say("The vent is screwed shut. A screwdriver would do it");
                return false;
            }

            // The manhole, and the den under it: a desk, a wall of screens, and a ladder back up.
            Vector3 den = heist.Den, up = heist.Manhole + Vector3.back * 2;
            Build.Part(town, PrimitiveType.Cylinder, heist.Manhole + Vector3.up * 0.05f, new Vector3(1.1f, 0.01f, 1.1f), dark);
            // Just a cover in the sidewalk to anyone the notice board hasn't sent, or who hasn't been down before.
            bool Sent(Player player) => player.Finished.Contains("manhole") || heist.game.Missions.Current(player)?.Id == "manhole";
            Spot(heist.Manhole, player => Sent(player) ? "Open the manhole and climb down" : null, player =>
            {
                if (!Sent(player)) return;
                heist.Staff();
                player.Teleport(den + new Vector3(4.5f, 0, 2.5f), 270);
            });
            Room(den, 14, 10, new Color(0.3f, 0.32f, 0.36f));
            Build.Lamp(town, den + Vector3.up * 2.8f, 14, 5);
            Rungs(den + new Vector3(6.4f, 0, 2.5f), Ceiling);
            Spot(den + new Vector3(5.8f, 0, 2.5f), _ => "Climb up to the street", player => player.Teleport(up, 180));
            Box(heist.Desk + Vector3.up * 0.4f, new Vector3(3, 0.8f, 1.2f), wood);
            for (var panel = -2; panel <= 2; panel++) Box(den + new Vector3(panel * 2.2f, 1.9f, -4.8f), new Vector3(1.8f, 1.1f, 0.06f), Color.Lerp(dark, screen, 0.5f + 0.25f * (panel % 2)), solid: false);
            Spot(heist.Desk + Vector3.forward * 1.2f, _ => $"Talk to {Chief}", player => player.Open(heist.game.Missions.Notices(player, "spy", Chief)));

            // The records annex: a hut over a stair, and under it a maze with the screwdriver at its far end.
            Box(heist.Annex + Vector3.up * 1.5f, new Vector3(4, 3, 4), new Color(0.62f, 0.33f, 0.27f));
            Box(heist.Annex + new Vector3(2.02f, 1.1f, 0), new Vector3(0.06f, 2.2f, 1.2f), dark, solid: false);
            layout.Names.Add((heist.Annex + Vector3.up * 3.8f, "Records annex"));
            Vector3 door = heist.Annex + Vector3.right * 3.2f, back = heist.Annex + Vector3.left * 3.5f;
            Spot(door, _ => "Go down into the records annex", player => player.Teleport(heist.MazeStart, 0));
            Spot(heist.MazeStart, _ => "Back up the stairs", player => player.Teleport(door + Vector3.right, 90));
            Room(heist.Annex + Vector3.up * Depth, Cells * Cell + 0.3f, Cells * Cell + 0.3f, new Color(0.5f, 0.48f, 0.44f));
            foreach (var x in new[] { -4.5f, 4.5f }) Build.Lamp(town, heist.Annex + new Vector3(x, Depth + 2.9f, x), 16, 4);
            foreach (var (at, size) in heist.Partitions()) Box(at, size, new Color(0.56f, 0.54f, 0.5f));
            Box(heist.MazeEnd + new Vector3(0.8f, 0.4f, 0.8f), new Vector3(0.6f, 0.8f, 0.6f), wood);
            Items.Model(town, Item.Screwdriver).localPosition = heist.MazeEnd + new Vector3(0.8f, 0.95f, 0.8f);
            Spot(heist.MazeEnd + new Vector3(0.5f, 0, 0.5f), player => player.Pack.Has(Item.Screwdriver) ? null : "Take the screwdriver", player => player.Pack.Receive(Item.Screwdriver));
            Box(heist.MazeEnd + new Vector3(-0.3f, 0.5f, 1.3f), new Vector3(0.9f, 0.7f, 0.06f), dark, solid: false);
            Spot(heist.MazeEnd + new Vector3(-0.3f, 0, 0.9f), Vent, player =>
            {
                if (Undo(player)) player.Teleport(back, 270);
            });

            // The museum: one tall gallery with a glass chamber in the middle, a ladder up the back, and a vent in the roof.
            Vector3 museum = heist.Museum, roof = heist.Roof;
            Color stone = new(0.82f, 0.8f, 0.74f);
            Box(museum + Vector3.up * 0.03f, new Vector3(14, 0.06f, 12), new Color(0.75f, 0.7f, 0.62f), solid: false);
            Build.Wall(town, museum + new Vector3(7, 0, -6), museum + new Vector3(7, 0, 6), 0, MuseumHeight, 0.3f, stone, Walls.Style.Stone, Build.Gap.Door(4.5f, 7.5f, 0, 2.6f));
            Build.Wall(town, museum + new Vector3(-7, 0, -6), museum + new Vector3(-7, 0, 6), 0, MuseumHeight, 0.3f, stone, Walls.Style.Stone);
            foreach (var z in new[] { -6, 6 })
                Build.Wall(town, museum + new Vector3(-7, 0, z), museum + new Vector3(7, 0, z), 0, MuseumHeight, 0.3f, stone, Walls.Style.Stone, Build.Gap.Window(2, 5, 1.2f, 3), Build.Gap.Window(9, 12, 1.2f, 3));
            Box(roof + Vector3.down * 0.1f, new Vector3(14.3f, 0.2f, 12.3f), Walls.Roofing);
            Build.Lamp(town, museum + new Vector3(4, 3.6f, 0), 14, 5);
            layout.Names.Add((museum + new Vector3(8, 4, 0), "Museum"));
            layout.Landmarks.Add(museum + Vector3.right * 10);
            foreach (var side in new[] { -1, 1 })
            {
                Box(museum + new Vector3(side * Chamber, MuseumHeight / 2 - 0.1f, 0), new Vector3(0.08f, MuseumHeight - 0.2f, Chamber * 2), Build.Glass);
                Box(museum + new Vector3(0, MuseumHeight / 2 - 0.1f, side * Chamber), new Vector3(Chamber * 2, MuseumHeight - 0.2f, 0.08f), Build.Glass);
            }
            Box(museum + new Vector3(0, 0.5f, -0.9f), new Vector3(0.7f, 1, 0.7f), stone);
            Build.Part(town, PrimitiveType.Cube, museum + new Vector3(0, 1.45f, -0.9f), Vector3.one * 0.5f, new Color(0.6f, 0.95f, 1, 0.75f)).transform.localRotation = Quaternion.Euler(45, 35, 0);
            Rungs(museum + new Vector3(1.6f, 0, 1.2f), MuseumHeight - 0.2f);
            Town.Ladder(town, layout, museum + Vector3.left * 7.15f, Vector3.left, MuseumHeight);
            Box(roof + Vector3.up * 0.03f, new Vector3(1.2f, 0.06f, 1.2f), dark, solid: false);
            Spot(roof, Vent, player =>
            {
                if (Undo(player)) player.Teleport(museum + new Vector3(0.6f, 0, 0.8f), 200);
            });
            Spot(museum + new Vector3(1.2f, 0, 1.1f), _ => "Climb back up through the vent", player => player.Teleport(roof + Vector3.right * 1.5f, 90));
            Spot(museum + new Vector3(0, 0, -0.1f), player => heist.game.Missions.Current(player)?.Id == "diamond" && !player.Pack.Has(Item.Diamond) ? "Take the diamond" : null,
                player => player.Pack.Receive(Item.Diamond));
            return heist;
        }

        /// The chief waits in the den from the first time anyone goes down.
        void Staff()
        {
            if (chief != null) return;
            chief = game.Summon(game.Layout.Roads.NearestWalk(Manhole), 4242, waiting: true);
            chief.Teleport(Desk + Vector3.back * 1.2f, 0);
        }

        /// The maze's inner walls: the same every time, carved by walking to an unvisited neighbour until none is left.
        IEnumerable<(Vector3 at, Vector3 size)> Partitions()
        {
            var dice = new System.Random(11);
            var open = new HashSet<(int, int, int, int)>();
            var seen = new HashSet<(int, int)> { (0, 0) };
            var trail = new Stack<(int x, int z)>();
            trail.Push((0, 0));
            while (trail.Count > 0)
            {
                var (x, z) = trail.Peek();
                var ways = new[] { (x + 1, z), (x - 1, z), (x, z + 1), (x, z - 1) }.Where(next => next.Item1 >= 0 && next.Item2 >= 0 && next.Item1 < Cells && next.Item2 < Cells && !seen.Contains(next)).ToList();
                if (ways.Count == 0)
                {
                    trail.Pop();
                    continue;
                }
                var chosen = ways[dice.Next(ways.Count)];
                open.Add((Mathf.Min(x, chosen.Item1), Mathf.Min(z, chosen.Item2), Mathf.Max(x, chosen.Item1), Mathf.Max(z, chosen.Item2)));
                seen.Add(chosen);
                trail.Push(chosen);
            }
            for (var x = 0; x < Cells; x++)
            for (var z = 0; z < Cells; z++)
            {
                var middle = MazeCorner + new Vector3((x + 0.5f) * Cell, Ceiling / 2, (z + 0.5f) * Cell);
                if (x + 1 < Cells && !open.Contains((x, z, x + 1, z))) yield return (middle + Vector3.right * (Cell / 2), new Vector3(0.3f, Ceiling, Cell + 0.3f));
                if (z + 1 < Cells && !open.Contains((x, z, x, z + 1))) yield return (middle + Vector3.forward * (Cell / 2), new Vector3(Cell + 0.3f, Ceiling, 0.3f));
            }
        }

        /// The three missions: finding the den from the notice board, then the two the chief hands out.
        public IEnumerable<Mission> Write()
        {
            bool AtDesk(Player player) => InDen(player.transform.position) && Vector3.Distance(player.transform.position, Desk) < 4;
            yield return new Mission
            {
                Id = "manhole", Title = "Something under the street", Reward = 50, Pitch = "Someone keeps lifting the manhole on the sidewalk north of the park. Have a look.",
                Steps = (_, _) => new List<Step>
                {
                    new() { Text = "Find the manhole on the sidewalk north of the park, open it and climb down.", Marker = Manhole, Done = player => InDen(player.transform.position) },
                    new() { Text = "Talk to whoever is in charge down here.", Done = player => player.Panel?.Title == Chief },
                },
            };
            yield return new Mission
            {
                Id = "screwdriver", Giver = "spy", Needs = "manhole", Title = "The right tool", Reward = 300,
                Pitch = "The records annex by the north shore keeps a screwdriver at the far end of its cellar. The cellar is a maze. Bring the screwdriver out.",
                Steps = (_, _) => new List<Step>
                {
                    new() { Text = "Go to the records annex by the north shore and go down.", Marker = Annex, Done = player => InMaze(player.transform.position) },
                    new() { Text = "Find the screwdriver at the far end of the maze.", Done = player => player.Pack.Has(Item.Screwdriver) },
                    new() { Text = "There is a vent beside it. Undo it with the screwdriver and climb out.", Done = player => !InMaze(player.transform.position) && player.Pack.Has(Item.Screwdriver) },
                    new() { Text = "Report back to the Chief, down the manhole by the park.", Marker = Manhole, Done = AtDesk },
                },
            };
            yield return new Mission
            {
                Id = "diamond", Giver = "spy", Needs = "screwdriver", Title = "The diamond", Reward = 1500,
                Pitch = "The museum by the north shore keeps a diamond sealed behind glass. There is a vent in the roof over it.",
                Refuse = player => player.Pack.Has(Item.Screwdriver) ? null : "You'll need the screwdriver. There is another in the records annex",
                Steps = (_, _) => new List<Step>
                {
                    new() { Text = "Go to the museum by the north shore.", Marker = Museum + Vector3.right * 9, Done = player => Vector3.Distance(player.transform.position, Museum) < 14 },
                    new() { Text = "The diamond is sealed in glass. Climb the ladder at the back, undo the vent in the roof and climb down inside.", Done = player => InChamber(player.transform.position) },
                    new() { Text = "Take the diamond.", Done = player => player.Pack.Has(Item.Diamond) },
                    new()
                    {
                        Text = "Climb out through the vent and bring the diamond to the Chief.", Marker = Manhole,
                        Done = player =>
                        {
                            if (!AtDesk(player) || !player.Pack.Has(Item.Diamond)) return false;
                            player.Pack.RemoveAll(Item.Diamond);
                            return true;
                        },
                    },
                },
            };
        }
    }
}
