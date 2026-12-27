using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    /// The ground floor of one tower: buys fish and sells fishing poles.
    public class FishMarket
    {
        public const int FishPrice = 5, PolePrice = 1;

        public Vector3 SellSpot { get; private set; }
        public Vector3 PoleSpot { get; private set; }

        public static FishMarket Fit(Tower tower, TownLayout layout)
        {
            var market = new FishMarket { SellSpot = tower.Center + new Vector3(2, 0, -4.8f), PoleSpot = tower.Center + new Vector3(4.5f, 0, -4.8f) };
            var clerk = Build.Person(tower.Root, new Color(0.25f, 0.5f, 0.65f));
            clerk.localPosition = new Vector3(3, 0, -7.4f);
            Items.Model(tower.Root, Item.Fish).localPosition = new Vector3(1.6f, 1.2f, -6);
            Items.Model(tower.Root, Item.FishingPole).localPosition = new Vector3(4.6f, 1.1f, -6.3f);
            var sign = Items.Model(tower.Root, Item.Fish);
            sign.SetLocalPositionAndRotation(new Vector3(Tower.Half + 0.9f, 5.2f, 0), Quaternion.Euler(0, 0, 90));
            sign.localScale = Vector3.one * 7;

            layout.Spots.Add(new Spot
            {
                Position = market.SellSpot,
                Label = player => Fish(player) > 0 ? $"Sell {Fish(player)} fish for ${Fish(player) * FishPrice}" : "No fish to sell",
                Use = player => player.Earn(player.Pack.RemoveAll(Item.Fish) * FishPrice),
            });
            layout.Spots.Add(new Spot
            {
                Position = market.PoleSpot,
                Label = player => player.Pack.Has(Item.FishingPole) ? "You have a fishing pole"
                    : player.Cash < PolePrice ? "Not enough cash" : $"Buy fishing pole ${PolePrice}",
                Use = player =>
                {
                    if (player.Pack.Has(Item.FishingPole) || player.Pack.Packed >= Inventory.Capacity || !player.Spend(PolePrice)) return;
                    player.Pack.Add(Item.FishingPole);
                },
            });
            return market;
        }

        static int Fish(Player player) => player.Pack.Count(Item.Fish) + (player.Pack.Left == Item.Fish ? 1 : 0) + (player.Pack.Right == Item.Fish ? 1 : 0);
    }

    /// The burger place: a timed shift taking orders at the counter and fetching food from the kitchen.
    public class Diner : MonoBehaviour
    {
        public const int Pay = 15;
        const float ArrivalDelay = 1.5f, LeaveRange = 18, StormOut = 1.2f;
        static readonly Item[] menu = { Item.Burger, Item.Fries, Item.Drink };

        public Player Worker { get; private set; }
        public int Served { get; private set; }
        /// Customers who gave up waiting or were handed the wrong thing this shift.
        public int Failed { get; private set; }
        public float Remaining => Worker == null ? 0 : endsAt - Time.time;
        public Vector3 StartSpot { get; private set; }
        /// Where the worker stands to deal with each customer, and to collect each dish.
        public Vector3[] Counter { get; private set; }
        public Vector3[] Stations { get; private set; }

        class Seat
        {
            public Vector3 Stand;
            public GameObject Customer;
            public Transform Wanted;
            public Item Order;
            public float NextAt, LeaveBy, GoneAt;
            public List<(Renderer part, Color paint)> Paintwork;
            public bool Leaving => GoneAt > 0;
        }

        Game game;
        Seat[] seats;
        Vector3 center;
        float endsAt;
        int orders;

        public static Diner Fit(Tower tower, TownLayout layout)
        {
            Color steel = new(0.6f, 0.62f, 0.65f), wood = new(0.5f, 0.35f, 0.22f), red = new(0.85f, 0.2f, 0.2f);
            var diner = Build.Group(layout.Moving, "Diner").gameObject.AddComponent<Diner>();
            diner.game = layout.Moving.GetComponentInParent<Game>();
            diner.center = tower.Center;
            Vector3 At(float x, float z) => tower.Center + new Vector3(x, 0, z);

            // Counter across the room, kitchen behind it, tables in front.
            Build.Part(tower.Root, PrimitiveType.Cube, new Vector3(2, 0.55f, -3), new Vector3(8, 1.1f, 0.8f), wood, solid: true);
            foreach (var table in new[] { new Vector3(-2, 0.4f, 4), new Vector3(3, 0.4f, 5) })
                Build.Part(tower.Root, PrimitiveType.Cylinder, table, new Vector3(1.4f, 0.4f, 1.4f), red, solid: true);
            var sign = Items.Model(tower.Root, Item.Burger);
            sign.localPosition = new Vector3(Tower.Half + 0.9f, 4.6f, 0);
            sign.localScale = Vector3.one * 6;

            diner.Stations = new Vector3[menu.Length];
            for (var i = 0; i < menu.Length; i++)
            {
                var dish = menu[i];
                var x = 1.5f + i * 3;
                Build.Part(tower.Root, PrimitiveType.Cube, new Vector3(x, 0.5f, -8), new Vector3(1.6f, 1, 1), steel, solid: true);
                var sample = Items.Model(tower.Root, dish);
                sample.localPosition = new Vector3(x, 1.1f, -8);
                sample.localScale = Vector3.one * 2;
                diner.Stations[i] = At(x, -6.9f);
                layout.Spots.Add(new Spot
                {
                    Position = diner.Stations[i],
                    Label = player => player != diner.Worker ? null : player.Pack.HandFree ? $"Pick up {Items.Name(dish)}" : "Hands full",
                    Use = player => player.Pack.Give(dish),
                });
            }

            diner.seats = new[] { new Seat { Stand = At(0.5f, -2.1f) }, new Seat { Stand = At(3.5f, -2.1f) } };
            diner.Counter = new Vector3[diner.seats.Length];
            for (var i = 0; i < diner.seats.Length; i++)
            {
                var seat = diner.seats[i];
                diner.Counter[i] = seat.Stand + Vector3.back * 1.8f;
                layout.Spots.Add(new Spot { Position = diner.Counter[i], Label = player => diner.Offer(seat, player), Use = player => diner.Attend(seat, player) });
            }

            diner.StartSpot = At(6.6f, -4.6f);
            layout.Spots.Add(new Spot { Position = diner.StartSpot, Label = _ => diner.Worker == null ? "Start shift" : null, Use = diner.Begin });
            return diner;
        }

        /// The dish the player would hand over: the one ordered if they have it, otherwise whatever food they hold.
        Item? Offered(Seat seat, Player player)
        {
            if (player.Pack.Holding(seat.Order)) return seat.Order;
            foreach (var hand in new[] { player.Pack.Right, player.Pack.Left })
                if (hand is { } held && !Items.Stows(held)) return held;
            return null;
        }

        string Offer(Seat seat, Player player)
        {
            if (player != Worker || seat.Customer == null || seat.Leaving) return null;
            if (seat.Wanted == null) return "Take order";
            return Offered(seat, player) is { } dish ? $"Serve {Items.Name(dish)}" : $"Wants {Items.Name(seat.Order)}";
        }

        void Attend(Seat seat, Player player)
        {
            if (seat.Wanted == null)
            {
                // Taking the order shows it above the customer's head.
                seat.Wanted = Items.Model(seat.Customer.transform, seat.Order);
                seat.Wanted.localPosition = Vector3.up * 2.3f;
                seat.Wanted.localScale = Vector3.one * 1.6f;
            }
            else if (Offered(seat, player) is { } dish)
            {
                player.Pack.Drop(dish);
                if (dish != seat.Order) Fail(seat, "Wrong order!");
                else
                {
                    Served++;
                    Clear(seat);
                }
            }
        }

        /// An unhappy customer flashes red and walks out, and the rest of the shift is cut in half.
        void Fail(Seat seat, string complaint)
        {
            Failed++;
            seat.GoneAt = Time.time + StormOut;
            endsAt = Time.time + Remaining / 2;
            Worker.Say($"{complaint} Shift cut short");
        }

        void Clear(Seat seat)
        {
            if (seat.Customer != null) Destroy(seat.Customer);
            (seat.Customer, seat.Wanted, seat.GoneAt, seat.NextAt) = (null, null, 0, Time.time + ArrivalDelay);
        }

        void Begin(Player player)
        {
            if (Worker != null) return;
            (Worker, Served, Failed, endsAt) = (player, 0, 0, Time.time + game.ShiftLength);
            foreach (var seat in seats) seat.NextAt = Time.time + ArrivalDelay;
        }

        void Update()
        {
            if (Worker == null) return;
            var remaining = endsAt - Time.time;
            if (remaining <= 0 || Vector3.Distance(Worker.transform.position, center) > LeaveRange)
            {
                Finish();
                return;
            }
            Worker.Status = $"Shift {(int)remaining / 60}:{(int)remaining % 60:00}   Orders {Served}";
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
                    seat.Order = menu[orders++ % menu.Length];
                    seat.Customer = Build.Person(transform, Color.HSVToRGB(orders * 0.29f % 1, 0.5f, 0.8f)).gameObject;
                    seat.Customer.transform.SetPositionAndRotation(seat.Stand, Quaternion.Euler(0, 180, 0));
                    seat.Paintwork = Build.Paintwork(seat.Customer.transform);
                    seat.LeaveBy = Time.time + game.CustomerPatience;
                }
            }
        }

        /// Pays for the orders served and clears the room.
        void Finish()
        {
            Worker.Earn(Served * Pay);
            Worker.Say($"Shift over: {Served} orders, ${Served * Pay}");
            Worker.Status = null;
            foreach (var dish in menu) Worker.Pack.RemoveAll(dish);
            foreach (var seat in seats) Clear(seat);
            Worker = null;
        }
    }
}
