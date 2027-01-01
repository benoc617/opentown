using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Real buildings drawn by hand, each on its outline from the map. Proportions and features follow
    /// photographs seen as reference only (docs/landmarks.md); nothing from them is in the project.
    public static partial class LandmarkArt
    {
        /// The map's name for each building ("#" and its number for one with none), its asset, and what draws it. One line each; a building's own
        /// drawing lives in a file of its own beside this one.
        static readonly (string name, string asset, System.Action<Maker, Vector2[]> make)[] Drawn =
        {
            ("Cambridge City Hall", "CityHall", CityHall),
            ("Lafayette Square Fire Station", "FireStation", FireStation),
            ("Saint Mary of the Annunciation", "SaintMary", SaintMary),
            ("Saint Paul African Methodist Episcopal Church", "SaintPaul", SaintPaul),
            ("907 Main", "MainStreetHotel", MainStreetHotel),
            ("Cambridge Post Office", "PostOffice", PostOffice),
            ("Central Square Building", "CentralSquareBuilding", CentralSquareBuilding),
            ("Margaret Fuller House", "FullerHouse", FullerHouse),
            ("Market Central", "MarketCentral", MarketCentral),
            ("Central Plaza", "CentralPlaza", CentralPlaza),
            ("Cambridge Senior Center", "AvenueSeniorCenter", AvenueSeniorCenter),
            ("#29889724", "AvenueInmanCorner", AvenueInmanCorner),
            ("#29680218", "AvenueEast729", AvenueEast729),
            ("Gas-Light Company Building", "AvenueGasLight", AvenueGasLight),
            ("#1164511132", "AvenueSidingPair", AvenueSidingPair),
            ("#1164511133", "AvenueWest704", AvenueWest704),
            ("#29680231", "AvenueWest698", AvenueWest698),
            ("#29680232", "AvenueStonePiers", AvenueStonePiers),
            ("Savings Bank Building", "AvenueSavingsBank", AvenueSavingsBank),
            ("#1164511134", "AvenueWest684", AvenueWest684),
            ("#29589984", "AvenueProspectCorner", AvenueProspectCorner),
            ("#29825391", "AvenueEast625", AvenueEast625),
            ("#824959626", "AvenueEssexCorner", AvenueEssexCorner),
            ("Barron Building", "AvenueBarron", AvenueBarron),
            ("Odd Fellows Hall", "AvenueOddFellows", AvenueOddFellows),
            ("#1159718852", "AvenueEast515", AvenueEast515),
            ("#1159718848", "AvenueStoneFront", AvenueStoneFront),
            ("#1159718846", "AvenueCharcoalStore", AvenueCharcoalStore),
            ("#1159718849", "AvenueRedFront", AvenueRedFront),
            ("#29590190", "AvenueGlassRoof", AvenueGlassRoof),
            ("#1159718845", "AvenueArchedBlock", AvenueArchedBlock),
            ("#1110799060", "AvenueEast599", AvenueEast599),
            ("#1110799061", "AvenueEast589", AvenueEast589),
            ("#29790307", "AvenueBlueBlock", AvenueBlueBlock),
            ("H Mart", "AvenueEast581", AvenueEast581),
            ("#32608039", "AvenueYellowBlock", AvenueYellowBlock),
            ("#29907521", "AvenuePearlCorner", AvenuePearlCorner),
            ("#29628937", "AvenueEast541", AvenueEast541),
            ("Kennedy Building", "NamedKennedy", NamedKennedy),
            ("Salvation Army Cambridge Corps", "NamedCorpsHall", NamedCorpsHall),
            ("Takeda", "NamedLabBlock", NamedLabBlock),
            ("Union Baptist Church", "NamedUnionBaptist", NamedUnionBaptist),
            ("Rush Memorial African Methodist Episcopal Zion Church", "NamedRushMemorial", NamedRushMemorial),
            ("Zion Pentecostal Tabernacle Church", "NamedZionPentecostal", NamedZionPentecostal),
            ("Pentecostal Tabernacle", "NamedPentecostal", NamedPentecostal),
            ("Squirrel Brand Building", "NamedSquirrel", NamedSquirrel),
            ("Aletheia Church", "NamedAletheia", NamedAletheia),
            ("Cambridge Brands", "NamedCandyWorks", NamedCandyWorks),
            ("Saint Peter's Episcopal Church", "NamedSaintPeter", NamedSaintPeter),
            ("Lombardi Municipal Building", "NamedLombardi", NamedLombardi),
            ("Charles Montague House", "NamedMontague", NamedMontague),
            ("YWCA", "NamedYwca", NamedYwca),
            ("Temple Place", "NamedTemplePlace", NamedTemplePlace),
            ("Saint Mary Orthodox Church", "NamedSaintMaryOrthodox", NamedSaintMaryOrthodox),
            ("Christ the King Presbyterian Church", "NamedChristTheKing", NamedChristTheKing),
            ("Cambridge City Hall Annex", "NamedCityHallAnnex", NamedCityHallAnnex),
            ("Coffin Building", "NamedCoffin", NamedCoffin),
            ("Harvard Towers", "NamedHarvardTowers", NamedHarvardTowers),
            ("U.S. Trust Building", "NamedTrustTower", NamedTrustTower),
            ("50 Hampshire", "NamedHampshireBlock", NamedHampshireBlock),
            ("210 Broadway Offices", "NamedBroadwayOffices", NamedBroadwayOffices),
            ("200 Broadway", "NamedClapboardHouse", NamedClapboardHouse),
            ("Kendall Square Life Science Center", "NamedGlassLab", NamedGlassLab),
            ("Novartis Amenities Building", "NamedAmenitiesBlock", NamedAmenitiesBlock),
            ("Jackson Building", "NamedJacksonBuilding", NamedJacksonBuilding),
            ("NW61 Random Hall", "NamedRandomHall", NamedRandomHall),
            ("NW12 Nuclear Reactor Lab", "NamedReactorLab", NamedReactorLab),
            ("700 Technology Square", "NamedLimestoneOffices", NamedLimestoneOffices),
            ("JFK Apartments", "NamedJfkApartments", NamedJfkApartments),
            ("Clinton Apartments", "NamedClintonApartments", NamedClintonApartments),
            ("Propect Apartments", "NamedPropectApartments", NamedPropectApartments),
            ("Maria Baldwin House", "NamedBaldwinHouse", NamedBaldwinHouse),
            ("Islamic Society of Boston", "NamedIslamicSociety", NamedIslamicSociety),
            ("Temple Beth Shalom", "NamedTempleBethShalom", NamedTempleBethShalom),
            ("Cambridge Fire Department", "NamedFireStation", NamedFireStation),
            ("First Reformed Presbyterian Church", "NamedReformedChurch", NamedReformedChurch),
            ("Massachusetts Avenue Baptist Church", "NamedBaptistChurch", NamedBaptistChurch),
            ("Whole Foods Market", "NamedGrocery", NamedGrocery),
            ("First Baptist Church", "NamedCentralSquareChurch", NamedCentralSquareChurch),
            ("Frank J. Manning Apartments", "NamedManningTower", NamedManningTower),
            ("Church Corner Apartments", "NamedCornerApartments", NamedCornerApartments),
            ("Alice K. Wolf Center", "NamedGreenStreetOffices", NamedGreenStreetOffices),
            ("Green Street Garage", "NamedGreenStreetGarage", NamedGreenStreetGarage),
            ("Kennedy Biscuit Lofts", "NamedBiscuitWorks", NamedBiscuitWorks),
            ("Loft23", "NamedGreenTileLofts", NamedGreenTileLofts),
            ("#1098003654", "CornerBrickApartments", CornerBrickApartments),
            ("#29802646", "CornerClapboardHouse", CornerClapboardHouse),
            ("#29681575", "CornerPatternedBrick", CornerPatternedBrick),
            ("#29940501", "CornerArchedBrick", CornerArchedBrick),
            ("#1007901724", "CornerWalkUpApartments", CornerWalkUpApartments),
            ("#29640038", "CornerBrickOffices", CornerBrickOffices),
            ("#29746763", "CornerFillingStation", CornerFillingStation),
            ("#29934964", "CornerClapboardFlatsHampshire", CornerClapboardFlatsHampshire),
            ("#29828254", "CornerRoundedBrickHampshire", CornerRoundedBrickHampshire),
            ("#1232544154", "CornerBrickShopsCambridge", CornerBrickShopsCambridge),
            ("#835584042", "CornerBowedFlatsBroadway", CornerBowedFlatsBroadway),
            ("#29564146", "CornerClapboardShopColumbia", CornerClapboardShopColumbia),
            ("#1007901730", "CornerTurretApartmentsHarvard", CornerTurretApartmentsHarvard),
            ("#29639643", "CornerMansardHouseInman", CornerMansardHouseInman),
            ("#1316975911", "KendallLabBuilding", KendallLabBuilding),
            ("One Kendall Square Garage", "KendallGarage", KendallGarage),
            ("399 Binney", "KendallBinney399", KendallBinney399),
            ("500", "KendallMill500", KendallMill500),
            ("600", "KendallMill600", KendallMill600),
            ("700", "KendallMill700", KendallMill700),
            ("1400", "KendallMill1400", KendallMill1400),
            ("W41 Metropolitan Storage Warehouse", "KendallStorageWarehouse", KendallStorageWarehouse),
            ("100", "KendallMill100", KendallMill100),
            ("200", "KendallMill200", KendallMill200),
            ("300", "KendallMill300", KendallMill300),
            ("400", "KendallMill400", KendallMill400),
        };

        public static void All()
        {
            var map = District.Load().Map;
            foreach (var (name, asset, make) in Drawn)
            {
                var building = map.buildings.First(b => name.StartsWith("#") ? "#" + b.id == name : b.name == name);
                var outline = Enumerable.Range(0, building.outline.Length / 2).Select(i => new Vector2(building.outline[i * 2], building.outline[i * 2 + 1])).ToArray();
                (Mesh, ArtSlot[]) Made(bool far)
                {
                    var maker = new Maker { Far = far };
                    make(maker, outline);
                    var mesh = maker.Shape.Finish(out var slots, tangents: true);
                    return (mesh, slots);
                }
                ArtAssets.Model($"{ArtAssets.Folder}/Landmarks/{asset}.asset", Made(false), Made(true));
            }
        }

        static Vector3 V(float x, float y, float z) => new(x, y, z);

        /// A stretch of wall: where it starts at ground level, how long it is and which way it looks. Things
        /// are placed on it by how far along, how high and how far out from it they are.
        readonly struct Wall
        {
            public readonly Vector3 Start, Along, Out;
            public readonly float Length;

            public Wall(Vector3 start, Vector3 end, Vector3 outward)
            {
                (Start, Length) = (start, Vector3.Distance(start, end));
                (Along, Out) = ((end - start).normalized, outward.normalized);
            }

            public Vector3 P(float along, float up, float proud = 0) => Start + Along * along + Vector3.up * up + Out * proud;
            public Quaternion Turn => Quaternion.LookRotation(Out);
        }

        class Maker
        {
            public readonly Sculpt Shape = new();
            public bool Far;

            // Bricks and stones are painted three metres by 3.6, slates and boards in metres.
            static Vector2 Unit(ArtSlot slot) => slot is Brick or Stone or Brownstone ? new Vector2(Walls.Bay, Walls.Storey) : Vector2.one;

            public void Panel(ArtSlot slot, Vector3 normal, params Vector3[] ring) => Shape.Panel(Unit(slot), slot, normal, ring);

            public void Face(Wall wall, ArtSlot slot, float from, float to, float low, float high, float proud = 0) =>
                Panel(slot, wall.Out, wall.P(from, low, proud), wall.P(to, low, proud), wall.P(to, high, proud), wall.P(from, high, proud));

            /// A block standing on the wall, its middle so far along and up.
            public void Block(Wall wall, ArtSlot slot, float along, float up, float width, float height, float depth, float proud = 0, float radius = 0) =>
                Shape.Box(wall.P(along, up, proud + depth / 2 - 0.02f), V(width, height, depth), Far ? 0 : radius, slot, Far || radius == 0 ? 0 : 1, wall.Turn, slot is Brick or Stone or Brownstone ? Unit(slot) : null);

            /// The points of an opening with a round head, from its bottom left round to its bottom right.
            Vector3[] Arch(Wall wall, float along, float sill, float spring, float half, float proud)
            {
                var steps = Far ? 6 : 16;
                return new[] { wall.P(along - half, sill, proud) }
                    .Concat(Enumerable.Range(0, steps + 1).Select(i => wall.P(along - Mathf.Cos(i * Mathf.PI / steps) * half, spring + Mathf.Sin(i * Mathf.PI / steps) * half, proud)))
                    .Append(wall.P(along + half, sill, proud)).ToArray();
            }

            /// The ring of wedge stones round an arch's head, standing proud of the wall.
            public void Voussoirs(Wall wall, ArtSlot slot, float along, float spring, float half, float thick, float depth)
            {
                var steps = Far ? 6 : 18;
                for (var i = 0; i < steps; i++)
                {
                    float a = i * Mathf.PI / steps, b = (i + 1) * Mathf.PI / steps;
                    // Alternate wedges stand a little further out, which picks out the joints.
                    var out_ = depth + (i % 2 == 0 && !Far ? 0.03f : 0);
                    Vector3 P(float angle, float r, float proud) => wall.P(along - Mathf.Cos(angle) * r, spring + Mathf.Sin(angle) * r, proud);
                    Panel(slot, wall.Out, P(a, half, out_), P(a, half + thick, out_), P(b, half + thick, out_), P(b, half, out_));
                    var middle = (a + b) / 2;
                    var up = wall.Along * -Mathf.Cos(middle) + Vector3.up * Mathf.Sin(middle);
                    Panel(slot, up, P(a, half + thick, 0), P(b, half + thick, 0), P(b, half + thick, out_), P(a, half + thick, out_));
                    Panel(slot, -up, P(a, half, 0), P(b, half, 0), P(b, half, out_), P(a, half, out_));
                }
            }

            /// An arched window: glass, its bars, wedge stones over it and a stone on each side of the sill.
            public void ArchWindow(Wall wall, float along, float sill, float spring, float half, ArtSlot surround, float thick = 0.34f, ArtSlot glazing = Glass)
            {
                Panel(glazing, wall.Out, Arch(wall, along, sill, spring, half, 0.05f));
                Voussoirs(wall, surround, along, spring, half, thick, 0.22f);
                if (Far) return;
                foreach (var side in new[] { -1f, 1f }) Block(wall, surround, along + side * (half + thick / 2), (sill + spring) / 2, thick, spring - sill, 0.2f);
                Block(wall, surround, along, sill - 0.09f, half * 2 + thick * 2, 0.18f, 0.32f);
                Block(wall, Sash, along, (sill + spring + half * 0.7f) / 2, 0.07f, spring - sill + half * 0.7f, 0.05f, 0.05f, 0);
                Block(wall, Sash, along, spring, half * 2, 0.08f, 0.05f, 0.05f, 0);
                Block(wall, Sash, along, (sill + spring) / 2, half * 2, 0.05f, 0.05f, 0.05f, 0);
            }

            /// A square-headed window with a sill and a lintel.
            public void Window(Wall wall, float along, float sill, float width, float height, ArtSlot surround, ArtSlot glazing = Glass)
            {
                Face(wall, glazing, along - width / 2, along + width / 2, sill, sill + height, 0.04f);
                if (Far) return;
                Block(wall, surround, along, sill - 0.08f, width + 0.3f, 0.16f, 0.22f);
                Block(wall, surround, along, sill + height + 0.13f, width + 0.34f, 0.26f, 0.16f);
                foreach (var side in new[] { -1f, 1f })
                {
                    Block(wall, surround, along + side * (width / 2 + 0.07f), sill + height / 2, 0.14f, height, 0.13f);
                    Block(wall, Sash, along + side * (width / 2 - 0.03f), sill + height / 2, 0.07f, height, 0.05f, 0.05f, 0);
                }
                Block(wall, Sash, along, sill + height * 0.5f, width, 0.07f, 0.05f, 0.05f, 0);
                Block(wall, Sash, along, sill + height * 0.75f, 0.05f, height * 0.5f, 0.05f, 0.05f, 0);
            }

            /// A band of stone the length of a wall.
            public void Band(Wall wall, ArtSlot slot, float up, float height, float depth) =>
                Block(wall, slot, wall.Length / 2, up, wall.Length + depth, height, depth);

            /// A hipped roof over a rectangle, its ridge along the longer side.
            public void Hip(float x0, float x1, float z0, float z1, float eave, float rise, float overhang = 0.35f)
            {
                (x0, x1, z0, z1) = (x0 - overhang, x1 + overhang, z0 - overhang, z1 + overhang);
                var long_ = z1 - z0 > x1 - x0;
                var half = Mathf.Min(x1 - x0, z1 - z0) / 2 * 0.96f;
                float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
                Vector3 a = V(x0, eave, z0), b = V(x1, eave, z0), c = V(x1, eave, z1), d = V(x0, eave, z1);
                Vector3 e = long_ ? V(cx, eave + rise, z0 + half) : V(x0 + half, eave + rise, cz), f = long_ ? V(cx, eave + rise, z1 - half) : V(x1 - half, eave + rise, cz);
                if (long_)
                {
                    Panel(Slate, V(-rise, half, 0), a, e, f, d);
                    Panel(Slate, V(rise, half, 0), b, c, f, e);
                    Panel(Slate, V(0, half, -rise), a, b, e);
                    Panel(Slate, V(0, half, rise), d, f, c);
                }
                else
                {
                    Panel(Slate, V(0, half, -rise), a, b, f, e);
                    Panel(Slate, V(0, half, rise), d, e, f, c);
                    Panel(Slate, V(-rise, half, 0), a, e, d);
                    Panel(Slate, V(rise, half, 0), b, c, f);
                }
                Panel(Trim, Vector3.down, a, b, c, d);
                Shape.Tube(0.09f, Metal, Far ? 4 : 6, e, f);
            }

            /// A pyramid over a square tower, with a finial.
            public void Spire(Vector3 middle, float half, float rise)
            {
                var corners = new[] { V(-half, 0, -half), V(half, 0, -half), V(half, 0, half), V(-half, 0, half) };
                var top = middle + Vector3.up * rise;
                for (var i = 0; i < 4; i++)
                {
                    Vector3 a = middle + corners[i], b = middle + corners[(i + 1) % 4], out_ = (corners[i] + corners[(i + 1) % 4]).normalized;
                    Panel(Slate, out_ * rise + Vector3.up * half, a, b, top);
                    Shape.Tube(0.08f, Metal, 4, a, top);
                }
                Panel(Trim, Vector3.down, corners.Select(corner => middle + corner).ToArray());
                Shape.Tube(0.07f, Metal, 6, top - Vector3.up * 0.1f, top + Vector3.up * 1.1f);
                Shape.Box(top + Vector3.up * 0.75f, V(0.3f, 0.3f, 0.3f), 0.14f, Gilt, 2);
                Shape.Box(top + Vector3.up * 1.15f, V(0.5f, 0.09f, 0.09f), 0.03f, Gilt, 1);
            }

            /// The four faces of a square tower between two heights, outward from its middle.
            public Wall[] Tower(float cx, float cz, float half, ArtSlot slot, float low, float high)
            {
                var walls = new[]
                {
                    new Wall(V(cx - half, 0, cz - half), V(cx - half, 0, cz + half), Vector3.left), new Wall(V(cx + half, 0, cz + half), V(cx + half, 0, cz - half), Vector3.right),
                    new Wall(V(cx + half, 0, cz - half), V(cx - half, 0, cz - half), Vector3.back), new Wall(V(cx - half, 0, cz + half), V(cx + half, 0, cz + half), Vector3.forward),
                };
                foreach (var wall in walls) Face(wall, slot, 0, wall.Length, low, high);
                return walls;
            }

            /// Every edge of an outline as a wall looking away from the building.
            public static Wall[] Round(Vector2[] outline)
            {
                var twice = outline.Select((p, i) => p.x * outline[(i + 1) % outline.Length].y - outline[(i + 1) % outline.Length].x * p.y).Sum();
                return outline.Select((p, i) =>
                {
                    var q = outline[(i + 1) % outline.Length];
                    var outward = V(q.y - p.y, 0, p.x - q.x) * Mathf.Sign(twice);
                    return new Wall(V(p.x, 0, p.y), V(q.x, 0, q.y), outward);
                }).ToArray();
            }

            public void Clock(Wall wall, float along, float up, float radius)
            {
                var steps = Far ? 10 : 32;
                Vector3[] Disc(float r, float proud) => Enumerable.Range(0, steps).Select(i => wall.P(along + Mathf.Cos(i * Mathf.PI * 2 / steps) * r, up + Mathf.Sin(i * Mathf.PI * 2 / steps) * r, proud)).ToArray();
                Panel(Stone, wall.Out, Disc(radius * 1.35f, 0.08f));
                Panel(Dark, wall.Out, Disc(radius, 0.11f));
                Panel(Red, wall.Out, Disc(radius * 0.55f, 0.12f));
                if (Far) return;
                for (var hour = 0; hour < 12; hour++)
                {
                    var turn = Quaternion.AngleAxis(hour * 30, wall.Out);
                    Shape.Box(wall.P(along, up, 0.13f) + turn * Vector3.up * radius * 0.82f, V(0.08f, radius * 0.2f, 0.02f), 0, Gilt, 0, Quaternion.LookRotation(wall.Out, turn * Vector3.up));
                }
                foreach (var (angle, reach) in new[] { (-62f, 0.55f), (95f, 0.82f) })
                {
                    var turn = Quaternion.AngleAxis(angle, wall.Out);
                    Shape.Box(wall.P(along, up, 0.16f) + turn * Vector3.up * radius * reach / 2, V(0.09f, radius * reach, 0.03f), 0, Gilt, 0, Quaternion.LookRotation(wall.Out, turn * Vector3.up));
                }
            }
        }

        // ---- City Hall ----

        /// Richardsonian Romanesque: cream granite banded in brownstone, arched windows between square ones,
        /// gabled stone dormers in a slate roof and a clock tower over an arched door.
        static void CityHall(Maker m, Vector2[] outline)
        {
            const float Eave = 14.6f;
            float front = outline.Min(p => p.x), back = outline.Max(p => p.x), south = outline.Min(p => p.y), north = outline.Max(p => p.y);
            var middle = (south + north) / 2;
            const float half = 2.95f;

            void Courses(Wall wall)
            {
                m.Band(wall, Brownstone, 0.45f, 0.9f, 0.3f);
                m.Band(wall, Brownstone, 4.75f, 0.34f, 0.26f);
                m.Band(wall, Brownstone, 10.3f, 0.34f, 0.26f);
                m.Band(wall, Brownstone, Eave - 0.7f, 0.3f, 0.3f);
                m.Band(wall, Stone, Eave - 0.35f, 0.4f, 0.4f);
                m.Band(wall, Brownstone, Eave - 0.06f, 0.18f, 0.6f);
                if (!m.Far)
                    for (var along = 0.2f; along < wall.Length; along += 0.45f) m.Block(wall, Brownstone, along, Eave - 1, 0.18f, 0.26f, 0.2f);
            }

            /// Three floors of windows in so many bays between two distances along a wall.
            void Bays(Wall wall, float from, float to)
            {
                var bays = Mathf.Max(1, Mathf.RoundToInt((to - from) / 2.7f));
                var bay = (to - from) / bays;
                if (to - from < 1.8f) return;
                for (var i = 0; i < bays; i++)
                {
                    var along = from + bay * (i + 0.5f);
                    var width = Mathf.Min(1.75f, bay - 0.8f);
                    m.Window(wall, along, 1.5f, width, 2.5f, Brownstone);
                    if (!m.Far) m.Block(wall, Brownstone, along, 2.75f, 0.14f, 2.5f, 0.14f);
                    m.ArchWindow(wall, along, 5.6f, 8.3f, Mathf.Min(0.9f, width / 2), Brownstone, 0.4f);
                    foreach (var side in new[] { -0.42f, 0.42f }) m.Window(wall, along + side * width / 1.75f, 11, width * 0.4f, 1.8f, Brownstone);
                }
            }

            foreach (var wall in Maker.Round(outline))
            {
                m.Face(wall, Stone, 0, wall.Length, 0, Eave);
                Courses(wall);
                var atFront = Vector3.Dot(wall.Out, Vector3.left) > 0.9f && Mathf.Abs(wall.Start.x - front) < 0.5f;
                if (!atFront)
                {
                    Bays(wall, 0.6f, wall.Length - 0.6f);
                    continue;
                }
                // The front: a wing either side of the tower, five bays each, with two gabled dormers.
                var centre = Mathf.Abs(Vector3.Dot(V(wall.Start.x, 0, middle) - wall.Start, wall.Along));
                foreach (var (from, to) in new[] { (0.7f, centre - half - 0.3f), (centre + half + 0.3f, wall.Length - 0.7f) })
                {
                    Bays(wall, from, to);
                    var bay = (to - from) / 5;
                    foreach (var at in new[] { from + bay * 1.5f, from + bay * 3.5f }) Dormer(m, wall, at, Eave);
                }
                foreach (var along in new[] { 0.3f, centre - half - 0.25f, centre + half + 0.25f, wall.Length - 0.3f })
                    m.Block(wall, Metal, along, Eave / 2, 0.14f, Eave - 0.8f, 0.14f, 0.1f);
            }
            m.Hip(front, back, south, north, Eave, 4.6f);
            // Chimneys behind the dormers.
            foreach (var z in new[] { south + 4, north - 4 })
            {
                m.Shape.Box(V(front + 9, Eave + 3.6f, z), V(1.1f, 3.4f, 1.6f), 0, Stone, 0);
                m.Shape.Box(V(front + 9, Eave + 5.4f, z), V(1.4f, 0.3f, 1.9f), 0, Brownstone, 0);
            }

            ClockTower(m, front, middle, half, Eave);
            Approach(m, front, middle);
        }

        static void Dormer(Maker m, Wall wall, float along, float eave)
        {
            const float half = 1.15f;
            var (foot, shoulder, peak) = (eave, eave + 2.8f, eave + 4.9f);
            m.Face(wall, Stone, along - half, along + half, foot, shoulder, 0.02f);
            m.Panel(Stone, wall.Out, wall.P(along - half, shoulder, 0.02f), wall.P(along + half, shoulder, 0.02f), wall.P(along, peak, 0.02f));
            const float back = -2.6f;
            foreach (var side in new[] { -1f, 1f })
            {
                m.Panel(Stone, wall.Along * side, wall.P(along + side * half, foot, 0), wall.P(along + side * half, shoulder, 0), wall.P(along + side * half, shoulder, back), wall.P(along + side * half, foot, back));
                m.Panel(Slate, wall.Along * side + Vector3.up, wall.P(along + side * half, shoulder, 0), wall.P(along, peak, 0), wall.P(along, peak, back - 1), wall.P(along + side * half, shoulder, back));
                m.Shape.Tube(0.13f, Brownstone, m.Far ? 4 : 8, wall.P(along + side * (half + 0.05f), shoulder, 0.1f), wall.P(along, peak + 0.05f, 0.1f));
                m.Block(wall, Brownstone, along + side * (half + 0.05f), shoulder, 0.34f, 0.5f, 0.3f);
                m.Window(wall, along + side * 0.34f, eave + 0.9f, 0.5f, 1.5f, Brownstone);
            }
            m.Band(new Wall(wall.P(along - half, 0), wall.P(along + half, 0), wall.Out), Brownstone, shoulder - 0.05f, 0.18f, 0.18f);
            m.Shape.Box(wall.P(along, peak + 0.35f, 0.1f), V(0.18f, 0.7f, 0.18f), 0.07f, Brownstone, 1);
        }

        static void ClockTower(Maker m, float front, float middle, float half, float eave)
        {
            var cx = front - 0.35f + half;
            var walls = m.Tower(cx, middle, half, Stone, 0, 30);
            foreach (var wall in walls)
            {
                var centre = wall.Length / 2;
                var facing = Vector3.Dot(wall.Out, Vector3.left) > 0.9f;
                // Corner strips, and the belts that mark the stages.
                foreach (var along in new[] { 0.2f, wall.Length - 0.2f }) m.Block(wall, Stone, along, 15, 0.42f, 30, 0.14f);
                foreach (var (up, slot) in new[] { (4.75f, Brownstone), (10.3f, Brownstone), (eave, Brownstone), (25.2f, Brownstone), (29.7f, Brownstone) })
                    m.Band(wall, slot, up, 0.36f, 0.36f);
                m.Band(wall, Stone, 30.1f, 0.4f, 0.55f);
                if (!m.Far)
                    for (var along = 0.35f; along < wall.Length; along += 0.5f) m.Block(wall, Brownstone, along, 29.3f, 0.2f, 0.4f, 0.3f);

                if (facing)
                {
                    // The door, deep in its arch, and the balcony over it with three small arches.
                    m.Panel(Dark, wall.Out, wall.P(centre - 1.65f, 0.5f, 0.03f), wall.P(centre + 1.65f, 0.5f, 0.03f), wall.P(centre + 1.65f, 3, 0.03f), wall.P(centre - 1.65f, 3, 0.03f));
                    m.ArchWindow(wall, centre, 3.0f, 3.05f, 1.65f, Brownstone, 0.7f);
                    foreach (var side in new[] { -1f, 1f })
                    {
                        m.Face(wall, ArtSlot.Door, centre + side * 0.07f - 0.62f * (side < 0 ? 1 : 0), centre + side * 0.07f + 0.62f * (side > 0 ? 1 : 0), 0.55f, 2.95f, 0.07f);
                        m.Face(wall, Glass, centre + side * 0.38f - 0.18f, centre + side * 0.38f + 0.18f, 1.5f, 2.6f, 0.09f);
                        m.Block(wall, Brownstone, centre + side * 2.05f, 1.75f, 0.6f, 2.5f, 0.45f, 0, 0.08f);
                        // A lantern on each side.
                        m.Block(wall, Dark, centre + side * 2.55f, 3.0f, 0.1f, 1.0f, 0.3f);
                        foreach (var out_ in new[] { -0.2f, 0, 0.2f }) m.Shape.Box(wall.P(centre + side * 2.55f + out_, 3.55f + (out_ == 0 ? 0.18f : 0), 0.4f), V(0.16f, 0.24f, 0.16f), 0.07f, Lens, m.Far ? 0 : 1);
                    }
                    m.Block(wall, Brownstone, centre, 5.35f, wall.Length - 0.5f, 0.26f, 0.95f);
                    for (var along = centre - 2.4f; along <= centre + 2.41f; along += m.Far ? 1.2f : 0.34f) m.Block(wall, Brownstone, along, 5.85f, 0.14f, 0.7f, 0.14f, 0.7f);
                    m.Block(wall, Brownstone, centre, 6.25f, wall.Length - 0.5f, 0.14f, 0.24f, 0.65f);
                    foreach (var at in new[] { -1.45f, 0, 1.45f }) m.ArchWindow(wall, centre + at, 6.3f, 7.9f, 0.5f, Brownstone, 0.24f);
                    foreach (var at in new[] { -1.1f, 0, 1.1f }) m.Window(wall, centre + at, 10.9f, 0.7f, 2.1f, Brownstone);
                    // The flagpole, with its flag.
                    m.Shape.Tube(0.06f, Metal, m.Far ? 4 : 8, wall.P(centre, 5.5f, 1.3f), wall.P(centre, 17, 1.3f));
                    for (var stripe = 0; stripe < 7; stripe++) m.Block(wall, stripe % 2 == 0 ? Red : Sash, centre + 1, 16.8f - stripe * 0.17f, 1.9f, 0.17f, 0.03f, 1.3f, 0);
                    m.Block(wall, Trim, centre + 0.45f, 16.62f, 0.8f, 0.52f, 0.05f, 1.29f, 0);
                }
                // Slit windows in pairs up the shaft, the clock, then the belfry's two tall arches.
                for (var floor = 0; floor < 3; floor++)
                    foreach (var at in new[] { -0.5f, 0.5f }) m.Window(wall, centre + at, 15.4f + floor * 2.2f, 0.34f, 1.1f, Brownstone, Dark);
                m.Clock(wall, centre, 23.2f, 1.15f);
                foreach (var at in new[] { -1.15f, 1.15f })
                {
                    m.ArchWindow(wall, centre + at, 25.8f, 28.0f, 0.82f, Brownstone, 0.3f, Dark);
                    if (!m.Far) m.Block(wall, Brownstone, centre + at, 26.9f, 0.14f, 2.2f, 0.16f, 0.05f);
                }
            }
            m.Spire(V(cx, 30.3f, middle), half + 0.35f, 4.6f);
        }

        /// The granite steps up to the door, with cheek walls and a hand rail, and a clipped hedge along the foot.
        static void Approach(Maker m, float front, float middle)
        {
            for (var step = 0; step < 3; step++)
                m.Shape.Box(V(front - 2.2f + step * 0.55f, 0.09f + step * 0.16f, middle), V(1.6f - step * 0.3f, 0.17f, 6.4f - step * 0.6f), 0, Stone, 0);
            foreach (var side in new[] { -1f, 1f })
            {
                m.Shape.Box(V(front - 1.3f, 0.35f, middle + side * 3.45f), V(2.4f, 0.7f, 0.5f), 0, Brownstone, 0);
                for (var at = 5.2f; at < 15; at += 0.8f)
                    m.Shape.Box(V(front - 0.65f, 0.36f, middle + side * at), V(0.75f, 0.72f, 0.9f), 0.22f, Trim, 1);
            }
            m.Shape.Tube(0.035f, Dark, 6, V(front - 2.8f, 0, middle), V(front - 2.8f, 0.95f, middle), V(front - 0.5f, 1.45f, middle), V(front - 0.5f, 0.5f, middle));
        }

        // ---- The fire station ----

        /// Red brick: three arched engine doors, a row of sash windows over them, a steep slate roof with a
        /// white dormer, and the square hose tower behind with its belfry.
        static void FireStation(Maker m, Vector2[] outline)
        {
            const float Eave = 7.8f;
            float front = outline.Max(p => p.x), south = outline.Where(p => p.x > front - 1).Min(p => p.y), north = outline.Where(p => p.x > front - 1).Max(p => p.y);
            // The tower is the bump the outline has on its south side; the main block stops short of the back wing.
            var bump = outline.Min(p => p.y);
            var towerBack = outline.Where(p => p.y < bump + 0.1f).Min(p => p.x);
            var towerFront = outline.Where(p => p.y < bump + 0.1f).Max(p => p.x);
            var mainBack = outline.Where(p => p.y < south + 0.5f && p.y > bump + 0.5f).Min(p => p.x);

            foreach (var wall in Maker.Round(outline))
            {
                m.Face(wall, Brick, 0, wall.Length, 0, Eave);
                m.Band(wall, Stone, 0.25f, 0.5f, 0.16f);
                m.Band(wall, Stone, 4.95f, 0.2f, 0.22f);
                m.Band(wall, Brick, Eave - 0.55f, 0.22f, 0.22f);
                m.Band(wall, Trim, Eave - 0.2f, 0.34f, 0.5f);
                if (!m.Far)
                    for (var along = 0.2f; along < wall.Length; along += 0.4f) m.Block(wall, Trim, along, Eave - 0.45f, 0.14f, 0.18f, 0.18f);
                var atFront = Vector3.Dot(wall.Out, Vector3.right) > 0.9f && Mathf.Abs(wall.Start.x - front) < 1;
                if (!atFront)
                {
                    var bays = Mathf.FloorToInt(wall.Length / 2.2f);
                    for (var i = 0; i < bays; i++)
                    {
                        var along = wall.Length * (i + 0.5f) / bays;
                        m.Window(wall, along, 1.4f, 0.9f, 2.1f, Stone);
                        m.Window(wall, along, 5.3f, 0.9f, 1.7f, Stone);
                    }
                    continue;
                }
                var bay = wall.Length / 3;
                for (var door = 0; door < 3; door++)
                {
                    var along = bay * (door + 0.5f);
                    var width = Mathf.Min(1.35f, bay / 2 - 0.5f);
                    EngineDoor(m, wall, along, width);
                }
                // Lamps between the doors.
                foreach (var at in new[] { bay, bay * 2 })
                {
                    m.Block(wall, Dark, at, 3.5f, 0.28f, 0.5f, 0.24f, 0.02f, 0.08f);
                    m.Block(wall, Lens, at, 3.5f, 0.16f, 0.3f, 0.1f, 0.24f, 0.04f);
                }
                for (var i = 0; i < 7; i++) m.Window(wall, wall.Length * (i + 0.5f) / 7, 5.3f, 0.82f, 1.75f, Stone);
            }

            m.Hip(mainBack, front, south, north, Eave, 4.6f);
            // The back wing is flat-roofed behind a parapet.
            var rear = outline.Where(p => p.x < mainBack - 1).ToArray();
            if (rear.Length > 1)
                m.Panel(Metal, Vector3.up, V(rear.Min(p => p.x), Eave, rear.Min(p => p.y)), V(mainBack, Eave, rear.Min(p => p.y)), V(mainBack, Eave, rear.Max(p => p.y)), V(rear.Min(p => p.x), Eave, rear.Max(p => p.y)));
            GableDormer(m, front, (south + north) / 2, Eave);
            m.Shape.Box(V(mainBack + 2.2f, Eave + 3.4f, north - 2), V(0.9f, 3.6f, 1.3f), 0, Brick, 0);
            m.Shape.Box(V(mainBack + 2.2f, Eave + 5.25f, north - 2), V(1.15f, 0.22f, 1.55f), 0, Stone, 0);
            HoseTower(m, (towerBack + towerFront) / 2, bump + (towerFront - towerBack) / 2, (towerFront - towerBack) / 2);
        }

        static void EngineDoor(Maker m, Wall wall, float along, float half)
        {
            const float spring = 2.9f;
            m.ArchWindow(wall, along, spring, spring + 0.02f, half, Brick, 0.42f);
            m.Face(wall, ArtSlot.Door, along - half, along + half, 0.05f, spring, 0.05f);
            foreach (var side in new[] { -1f, 1f })
            {
                m.Block(wall, Brick, along + side * (half + 0.21f), spring / 2, 0.42f, spring, 0.22f);
                m.Block(wall, Stone, along + side * (half + 0.21f), 0.45f, 0.5f, 0.9f, 0.34f, 0, 0.1f);
                m.Block(wall, Stone, along + side * (half + 0.21f), spring, 0.54f, 0.24f, 0.34f);
            }
            if (m.Far) return;
            // Folding leaves: two rows of small panes over raised panels.
            for (var leaf = 0; leaf < 4; leaf++)
            {
                var at = along - half + half / 2 * (leaf + 0.5f);
                foreach (var up in new[] { 2.05f, 2.55f }) m.Face(wall, Glass, at - half / 6, at + half / 6, up - 0.19f, up + 0.19f, 0.075f);
                m.Block(wall, ArtSlot.Door, at, 0.85f, half / 2 - 0.2f, 1.1f, 0.05f, 0.05f);
                m.Block(wall, Dark, along - half + half / 2 * leaf, spring / 2, 0.035f, spring, 0.03f, 0.05f, 0);
            }
        }

        static void GableDormer(Maker m, float front, float middle, float eave)
        {
            const float half = 2.3f;
            var wall = new Wall(V(front - 0.55f, 0, middle - half), V(front - 0.55f, 0, middle + half), Vector3.right);
            float foot = eave + 0.6f, shoulder = eave + 2.2f, peak = eave + 3.4f;
            m.Face(wall, Sash, 0, half * 2, foot, shoulder);
            m.Panel(Sash, wall.Out, wall.P(0, shoulder), wall.P(half * 2, shoulder), wall.P(half, peak));
            foreach (var side in new[] { 0f, 1 })
            {
                var edge = side * half * 2;
                m.Panel(Sash, wall.Along * (side * 2 - 1), wall.P(edge, foot), wall.P(edge, shoulder), wall.P(edge, shoulder, -1.6f), wall.P(edge, foot, -0.6f));
                m.Panel(Slate, wall.Along * (side * 2 - 1) + Vector3.up * 1.8f, wall.P(edge + (side * 2 - 1) * 0.25f, shoulder, 0.25f), wall.P(half, peak + 0.14f, 0.25f), wall.P(half, peak + 0.14f, -3), wall.P(edge + (side * 2 - 1) * 0.25f, shoulder, -1.9f));
                m.Shape.Tube(0.09f, Trim, m.Far ? 4 : 8, wall.P(edge + (side * 2 - 1) * 0.2f, shoulder, 0.2f), wall.P(half, peak + 0.1f, 0.2f));
            }
            m.Band(wall, Trim, shoulder, 0.16f, 0.2f);
            m.Band(wall, Trim, foot, 0.16f, 0.26f);
            for (var i = 0; i < 4; i++) m.Window(wall, half - 1.35f + i * 0.9f, foot + 0.3f, 0.6f, 1.05f, Sash);
        }

        static void HoseTower(Maker m, float cx, float cz, float half)
        {
            var walls = m.Tower(cx, cz, half, Brick, 0, 19.4f);
            foreach (var wall in walls)
            {
                var centre = wall.Length / 2;
                foreach (var along in new[] { 0.18f, wall.Length - 0.18f }) m.Block(wall, Brick, along, 9.7f, 0.36f, 19.4f, 0.12f);
                m.Band(wall, Stone, 0.25f, 0.5f, 0.2f);
                m.Band(wall, Stone, 15.1f, 0.3f, 0.4f);
                m.Band(wall, Brick, 18.9f, 0.22f, 0.3f);
                m.Band(wall, Trim, 19.3f, 0.36f, 0.66f);
                if (!m.Far)
                    for (var along = 0.2f; along < wall.Length; along += 0.34f) m.Block(wall, Brick, along, 14.75f, 0.14f, 0.32f, 0.26f);
                m.Window(wall, centre, 8.8f, 0.5f, 1.1f, Stone);
                m.Window(wall, centre, 11.4f, 0.5f, 1.1f, Stone);
                // A round window under the belfry, then its pair of open arches.
                m.Clock(wall, centre, 13.6f, 0.5f);
                foreach (var at in new[] { -0.55f, 0.55f }) m.ArchWindow(wall, centre + at, 15.8f, 17.7f, 0.4f, Stone, 0.18f, Dark);
            }
            m.Spire(V(cx, 19.5f, cz), half + 0.4f, 3.2f);
        }
    }
}
