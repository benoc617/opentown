using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OpenTown
{
    /// The ground floor of one tower: buys fish and sells fishing poles.
    public class FishMarket
    {
        public const int FishPrice = 20, PolePrice = 1;

        public Vector3 SellSpot { get; private set; }
        public Vector3 PoleSpot { get; private set; }

        public static FishMarket Fit(Tower tower, TownLayout layout)
        {
            var market = new FishMarket { SellSpot = tower.Center + new Vector3(2, 0, -4.8f), PoleSpot = tower.Center + new Vector3(4.5f, 0, -4.8f) };
            Figure.Create(tower.Root, Looks.RandomLook(5), Looks.RandomOutfit(5)).Root.localPosition = new Vector3(3, 0, -7.4f);
            Items.Model(tower.Root, Item.Fish).localPosition = new Vector3(1.6f, 1.2f, -6);
            Items.Model(tower.Root, Item.FishingPole).localPosition = new Vector3(4.6f, 1.1f, -6.3f);
            var sign = Items.Model(tower.Root, Item.Fish);
            sign.SetLocalPositionAndRotation(new Vector3(Tower.Half + 0.9f, 5.2f, 0), Quaternion.Euler(0, 0, 90));
            sign.localScale = Vector3.one * 7;

            layout.Spots.Add(new Spot
            {
                Position = market.SellSpot,
                Label = player => Haul(player).count > 0 ? $"Sell {Haul(player).count} fish for ${Haul(player).worth}" : "No fish to sell",
                Use = player => player.Earn(Kinds.Where(kind => !player.Reserved.Contains(kind)).Sum(kind => player.Pack.RemoveAll(kind) * Items.FishPrice(kind))),
            });
            layout.Spots.Add(new Spot
            {
                Position = market.PoleSpot,
                Label = player => player.Pack.Has(Item.FishingPole) ? "You have a fishing pole"
                    : player.Cash < PolePrice ? "Not enough cash" : $"Buy fishing pole ${PolePrice}",
                Use = player =>
                {
                    if (player.Pack.Has(Item.FishingPole) || !player.Pack.HasRoom || !player.Spend(PolePrice)) return;
                    player.Pack.Receive(Item.FishingPole);
                },
            });
            return market;
        }

        static readonly Item[] Kinds = System.Enum.GetValues(typeof(Item)).Cast<Item>().Where(Items.IsFish).ToArray();

        /// How many fish of every kind a player is carrying, in backpack and hands, and what the lot would fetch.
        public static (int count, int worth) Haul(Player player)
        {
            // Fish kept back for a mission are not for sale.
            int Carried(Item kind) => player.Reserved.Contains(kind) ? 0 : player.Pack.Count(kind) + (player.Pack.Left == kind ? 1 : 0) + (player.Pack.Right == kind ? 1 : 0);
            return (Kinds.Sum(Carried), Kinds.Sum(kind => Carried(kind) * Items.FishPrice(kind)));
        }
    }

    /// A timed shift behind a counter, the same at the diner and the grocery store: take a customer's order,
    /// fetch what they asked for, and hand it over with whichever hand is holding it.
    public class ServiceJob : MonoBehaviour
    {
        public const int Pay = 15;
        const float ArrivalDelay = 1.5f, LeaveRange = 18, StormOut = 1.2f;

        public Player Worker { get; private set; }
        public int Served { get; private set; }
        /// Customers who gave up waiting or were handed the wrong thing this shift.
        public int Failed { get; private set; }
        public float Remaining => Worker == null ? 0 : endsAt - Time.time;
        public Vector3 StartSpot { get; private set; }
        public Vector3 Bin { get; private set; }
        /// Where the worker stands to deal with each customer, and to collect each of the goods.
        public Vector3[] Counter { get; private set; }
        public Vector3[] Stations { get; private set; }

        class Seat
        {
            public Vector3 Stand;
            public GameObject Customer;
            public Transform Wanted;
            public Item Order;
            public float NextAt, LeaveBy, GoneAt;
            /// Which customer this is since the job opened, which fixes how they look.
            public int Number;
            public List<(Renderer part, int slot, Color paint)> Paintwork;
            public bool Leaving => GoneAt > 0;
        }

        Game game;
        Item[] goods;
        Seat[] seats;
        Vector3 center;
        float endsAt, facing = 180;
        int orders;
        string task = "Take an order at the counter, fetch what was asked for and hand it over with the button for the hand holding it.";

        /// The ice cream shop's shift: a cone is scooped at a flavour's tub, and again for each scoop more.
        /// Points are given in the room's own frame, customers on its +Z side.
        public static ServiceJob Parlour(Transform room, TownLayout layout, Vector3 middle)
        {
            var job = Build.Group(layout.Moving, "Job").gameObject.AddComponent<ServiceJob>();
            job.game = layout.Moving.GetComponentInParent<Game>();
            (job.center, job.facing) = (room.TransformPoint(middle), room.eulerAngles.y + 180);
            job.task = "Take an order at the counter, scoop the flavour asked for at its tub, once for each scoop, and hand the cone over with the button for the hand holding it.";
            // Every customer in nine wants something different from the one before.
            job.goods = Enumerable.Range(0, 9).Select(order => (Item)((int)Item.Vanilla1 + order * 4 % 9)).ToArray();
            Vector3 At(float x, float z) => room.TransformPoint(new Vector3(x, 0, z));

            job.Stations = new Vector3[Items.Flavours.Length];
            for (var i = 0; i < job.Stations.Length; i++)
            {
                var (flavour, x) = (i, IceCream.Tubs + i * 2);
                Furniture.Station(room, new Vector3(x, 0, IceCream.Back + 0.65f));
                var sample = Items.Model(room, Items.Cone(flavour, 1));
                sample.localPosition = new Vector3(x, 1.1f, IceCream.Back + 0.65f);
                sample.localScale = Vector3.one * 2;
                job.Stations[i] = At(x, IceCream.Back + 1.7f);
                Item? Held(Player player) => new[] { player.Pack.Right, player.Pack.Left }.FirstOrDefault(held => held is { } cone && Items.IsCone(cone) && Items.Flavour(cone) == flavour);
                layout.Spots.Add(new Spot
                {
                    Position = job.Stations[i],
                    Label = player => player != job.Worker ? null
                        : Held(player) is { } cone ? Items.Scoops(cone) < Items.MostScoops ? $"Add a scoop of {Items.Flavours[flavour].ToLower()}" : "Three scoops is the most"
                        : player.Pack.HandFree ? $"Scoop {Items.Flavours[flavour].ToLower()}" : "Hands full",
                    Use = player =>
                    {
                        if (Held(player) is not { } cone) player.Pack.Give(Items.Cone(flavour, 1));
                        else if (Items.Scoops(cone) < Items.MostScoops) player.Pack.Swap(cone, cone + 1);
                    },
                });
            }
            job.Staff(layout, new[] { At(IceCream.Queue, IceCream.Bar + 0.9f), At(IceCream.Queue + 2, IceCream.Bar + 0.9f) }, room.TransformDirection(Vector3.back),
                At(IceCream.Far - 0.8f, IceCream.Back + 2.5f), At(IceCream.Near + 0.7f, IceCream.Bar - 1.5f));
            Build.Part(room, PrimitiveType.Cylinder, new Vector3(IceCream.Far - 0.55f, 0.45f, IceCream.Back + 1.7f), new Vector3(0.7f, 0.45f, 0.7f), new Color(0.15f, 0.15f, 0.17f), solid: true);
            return job;
        }

        /// The spots every counter job has: one behind the counter for each customer, a bin, and where a shift starts.
        void Staff(TownLayout layout, Vector3[] stands, Vector3 behind, Vector3 bin, Vector3 start)
        {
            seats = stands.Select(stand => new Seat { Stand = stand }).ToArray();
            Counter = new Vector3[seats.Length];
            for (var i = 0; i < seats.Length; i++)
            {
                var seat = seats[i];
                Counter[i] = seat.Stand + behind * 1.8f;
                layout.Spots.Add(new Spot
                {
                    Position = Counter[i],
                    Label = player => Offer(seat, player),
                    Use = _ => TakeOrder(seat),
                    Receive = (player, item) => HandOver(seat, player, item),
                });
            }
            // A bin, for anything picked up by mistake.
            Bin = bin;
            layout.Spots.Add(new Spot
            {
                Position = Bin,
                Label = player => player == Worker && System.Array.Exists(goods, player.Pack.Holding) ? "Bin" : null,
                Receive = (player, item) => player == Worker && System.Array.IndexOf(goods, item) >= 0,
            });
            StartSpot = start;
            layout.Spots.Add(new Spot { Position = StartSpot, Label = _ => Worker == null ? "Start shift" : null, Use = Begin });
        }

        public static ServiceJob Fit(Tower tower, TownLayout layout, params Item[] goods) => Fit(tower.Root, layout, Tower.Half + 0.9f, goods);

        /// Fits a room out for the job. The room is laid out as a tower's street floor is, whichever way it is
        /// turned: the door in its +X wall and the goods along the wall at -Z. The sign hangs `out` from its middle.
        public static ServiceJob Fit(Transform room, TownLayout layout, float @out, params Item[] goods)
        {
            var dark = new Color(0.15f, 0.15f, 0.17f);
            var job = Build.Group(layout.Moving, "Job").gameObject.AddComponent<ServiceJob>();
            job.game = layout.Moving.GetComponentInParent<Game>();
            job.center = room.position;
            job.goods = goods;
            job.facing = room.eulerAngles.y + 180;
            Vector3 At(float x, float z) => room.TransformPoint(new Vector3(x, 0, z));

            // Counter across the room with the stock behind it, and the first of the goods as a sign outside.
            Furniture.Counter(room, new Vector3(2, 0, -3), 8, 0.7f);
            // The diner has tables to sit at; the grocery store has shelves.
            foreach (var x in new[] { 0.5f, 4.5f })
                if (goods[0] != Item.Apple) Furniture.Table(room, layout, new Vector3(x, 0, 6));
                else Furniture.Shelves(room, new Vector3(x, 0, 8.2f), 180, 3.6f);
            var sign = Items.Model(room, goods[0]);
            sign.localPosition = new Vector3(@out, 4.6f, 0);
            sign.localScale = Vector3.one * 6;

            job.Stations = new Vector3[goods.Length];
            for (var i = 0; i < goods.Length; i++)
            {
                var stock = goods[i];
                var x = 1.5f + i * 3;
                Furniture.Station(room, new Vector3(x, 0, -8));
                var sample = Items.Model(room, stock);
                sample.localPosition = new Vector3(x, 1.1f, -8);
                sample.localScale = Vector3.one * 2;
                job.Stations[i] = At(x, -6.9f);
                layout.Spots.Add(new Spot
                {
                    Position = job.Stations[i],
                    Label = player => player != job.Worker ? null : player.Pack.HandFree ? $"Pick up {Items.Name(stock)}" : "Hands full",
                    Use = player => player.Pack.Give(stock),
                });
            }

            job.Staff(layout, new[] { At(0.5f, -2.1f), At(3.5f, -2.1f) }, room.TransformDirection(Vector3.back), At(-1.3f, -5), At(6.6f, -4.6f));
            Build.Part(room, PrimitiveType.Cylinder, new Vector3(-1.3f, 0.45f, -5.9f), new Vector3(0.7f, 0.45f, 0.7f), dark, solid: true);
            return job;
        }

        string Offer(Seat seat, Player player)
        {
            if (player != Worker || seat.Customer == null || seat.Leaving) return null;
            // Once the order is taken there is nothing to read: the worker goes by what shows over the customer's head.
            return seat.Wanted == null ? "Take order" : "";
        }

        /// Taking the order shows it above the customer's head.
        void TakeOrder(Seat seat)
        {
            if (seat.Wanted != null) return;
            seat.Wanted = Items.Model(seat.Customer.transform, seat.Order);
            seat.Wanted.localPosition = Vector3.up * 2.3f;
            seat.Wanted.localScale = Vector3.one * 1.6f;
        }

        /// The worker holds something out to a customer who has ordered. Returns true if they took it.
        bool HandOver(Seat seat, Player player, Item item)
        {
            if (player != Worker || seat.Customer == null || seat.Leaving || seat.Wanted == null) return false;
            if (item != seat.Order) Fail(seat, "Wrong order!");
            else
            {
                Served++;
                Sound.Play(Sfx.Cash, seat.Stand);
                Clear(seat);
            }
            return true;
        }

        /// An unhappy customer flashes red and walks out, and the rest of the shift is cut in half.
        void Fail(Seat seat, string complaint)
        {
            Failed++;
            Sound.Play(Sfx.Buzz, seat.Stand);
            seat.GoneAt = Time.time + StormOut;
            endsAt = Time.time + Remaining / 2;
            Worker.Say($"{complaint} Shift cut short");
        }

        void Clear(Seat seat)
        {
            if (seat.Customer != null) Destroy(seat.Customer);
            (seat.Customer, seat.Wanted, seat.GoneAt, seat.NextAt) = (null, null, 0, Time.time + ArrivalDelay);
        }

        /// Whatever the worker was carrying goes in their backpack, which stays shut until the shift is over.
        void Begin(Player player)
        {
            if (Worker != null) return;
            player.Pack.StowHands();
            player.Job = this;
            (Worker, Served, Failed, endsAt) = (player, 0, 0, Time.time + game.ShiftLength);
            foreach (var seat in seats) seat.NextAt = Time.time + ArrivalDelay;
        }

        void Update()
        {
            // A worker who has left the town altogether leaves the counter free for the next.
            if (Worker == null && !ReferenceEquals(Worker, null))
            {
                foreach (var seat in seats) Clear(seat);
                Worker = null;
            }
            if (Worker == null) return;
            var remaining = endsAt - Time.time;
            if (remaining <= 0 || Vector3.Distance(Worker.transform.position, center) > LeaveRange)
            {
                Finish();
                return;
            }
            Worker.Instruct(this, "Shift", $"{task} ${Pay} an order, paid at the end.",
                "Walk out of the building at any time to end the shift.", $"{Served} orders", endsAt);
            foreach (var seat in seats)
            {
                if (seat.Leaving)
                {
                    Build.Tint(seat.Paintwork, Color.red, Mathf.PingPong(Time.time * 6, 1));
                    if (Time.time >= seat.GoneAt) Clear(seat);
                }
                else if (seat.Customer != null)
                {
                    if (Time.time >= seat.LeaveBy) Fail(seat, "Too slow!");
                }
                else if (Time.time >= seat.NextAt)
                {
                    seat.Order = goods[orders++ % goods.Length];
                    Arrive(seat, orders);
                    seat.LeaveBy = Time.time + game.CustomerPatience;
                }
            }
        }

        void Arrive(Seat seat, int number)
        {
            seat.Number = number;
            seat.Customer = Figure.Create(transform, Looks.RandomLook(number * 13), Looks.RandomOutfit(number * 13)).Root.gameObject;
            seat.Customer.transform.SetPositionAndRotation(seat.Stand, Quaternion.Euler(0, facing, 0));
            seat.Paintwork = Build.Paintwork(seat.Customer.transform);
        }

        /// Who is at the counter, for a device in someone else's game: nobody, waiting, ordered or walking out.
        // Read back by the matching Mirror in exactly this order. Change both together and raise Session.Version.
        public void Describe(System.IO.BinaryWriter writer)
        {
            foreach (var seat in seats)
            {
                writer.Write((byte)(seat.Customer == null ? 0 : seat.Leaving ? 3 : seat.Wanted != null ? 2 : 1));
                writer.Write(seat.Number);
                writer.Write((byte)seat.Order);
            }
        }

        public void Mirror(System.IO.BinaryReader reader)
        {
            foreach (var seat in seats)
            {
                var (state, number, order) = (reader.ReadByte(), reader.ReadInt32(), (Item)reader.ReadByte());
                if (seat.Customer != null && (state == 0 || number != seat.Number)) Clear(seat);
                if (state == 0) continue;
                if (seat.Customer == null) Arrive(seat, number);
                seat.Order = System.Array.IndexOf(goods, order) >= 0 ? order : goods[0];
                if (state >= 2) TakeOrder(seat);
                Build.Tint(seat.Paintwork, Color.red, state == 3 ? Mathf.PingPong(Time.time * 6, 1) : 0);
            }
        }

        /// Pays for the orders served and clears the room.
        void Finish()
        {
            Worker.Earn(Served * Pay);
            Worker.Say($"Shift over: {Served} orders, ${Served * Pay}");
            Worker.Dismiss(this);
            Worker.Job = null;
            foreach (var stock in goods) Worker.Pack.RemoveAll(stock);
            foreach (var seat in seats) Clear(seat);
            Worker = null;
        }
    }
}
