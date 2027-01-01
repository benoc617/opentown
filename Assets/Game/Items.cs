using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OpenTown
{
    /// Saved as numbers: add at the end.
    public enum Item { FishingPole, Fish, Burger, Fries, Drink, Apple, Bread, Milk, Coffee, Cake, Sandwich, Trout, Bass, Tuna, Pike, Catfish, Parcel, Pizza, FoamBat, Zapper, Balloon, Screwdriver, Diamond, Suitcase,
        Vanilla1, Vanilla2, Vanilla3, Chocolate1, Chocolate2, Chocolate3, Strawberry1, Strawberry2, Strawberry3 }

    public static class Items
    {
        public static string Name(Item item) => item switch
        {
            Item.FishingPole => "Fishing pole", Item.FoamBat => "Foam bat", Item.Balloon => "Water balloon",
            _ when IsCone(item) => $"{Flavours[Flavour(item)]} cone, {Scoops(item)} scoop{(Scoops(item) > 1 ? "s" : "")}", _ => item.ToString(),
        };

        public const int MostScoops = 3;
        public static readonly string[] Flavours = { "Vanilla", "Chocolate", "Strawberry" };
        static readonly Color[] scoop = { new(0.97f, 0.93f, 0.8f), new(0.4f, 0.24f, 0.15f), new(0.95f, 0.55f, 0.65f) };

        /// An ice cream cone is one item for each flavour and number of scoops.
        public static bool IsCone(Item item) => item >= Item.Vanilla1 && item <= Item.Strawberry3;
        public static int Flavour(Item cone) => (cone - Item.Vanilla1) / MostScoops;
        public static int Scoops(Item cone) => (cone - Item.Vanilla1) % MostScoops + 1;
        public static Item Cone(int flavour, int scoops) => Item.Vanilla1 + flavour * MostScoops + scoops - 1;

        /// What the fish market pays for each kind of fish; zero for anything that isn't one.
        public static int FishPrice(Item item) => item switch
        {
            Item.Fish => FishMarket.FishPrice, Item.Trout => 30, Item.Bass => 35, Item.Pike => 60, Item.Catfish => 70, Item.Tuna => 80, _ => 0,
        };

        public static bool IsFish(Item item) => FishPrice(item) > 0;

        /// Whether it can go in the backpack. A counter job's goods can't: they are carried to whoever ordered them.
        public static bool Stows(Item item) => IsFish(item) || item is Item.FishingPole or Item.Suitcase or Item.Parcel or Item.Pizza or Item.FoamBat or Item.Zapper or Item.Balloon or Item.Screwdriver or Item.Diamond;

        /// A small model of the item, about hand-sized, as a child of the given parent.
        public static Transform Model(Transform parent, Item item)
        {
            var model = Build.Group(parent, item.ToString(), parent.gameObject.layer);
            Color bun = new(0.85f, 0.62f, 0.3f), red = new(0.85f, 0.2f, 0.2f), gold = new(0.98f, 0.82f, 0.25f);
            void Part(PrimitiveType shape, float y, float sx, float sy, float sz, Color color) =>
                Build.Part(model, shape, Vector3.up * y, new Vector3(sx, sy, sz), color);
            if (IsFish(item) && item != Item.Fish)
            {
                // The other fish are the common one in different colours and sizes.
                var (skin, size) = item switch
                {
                    Item.Trout => (new Color(0.75f, 0.6f, 0.5f), 1.1f), Item.Bass => (new Color(0.4f, 0.55f, 0.3f), 1.2f), Item.Pike => (new Color(0.5f, 0.6f, 0.35f), 1.7f),
                    Item.Catfish => (new Color(0.35f, 0.33f, 0.3f), 1.6f), _ => (new Color(0.3f, 0.4f, 0.6f), 2),
                };
                Part(PrimitiveType.Sphere, 0, 0.12f * size, 0.2f * size, 0.42f * size, skin);
                Build.Part(model, PrimitiveType.Cube, new Vector3(0, 0, -0.26f * size), new Vector3(0.03f, 0.2f * size, 0.12f * size), Color.Lerp(skin, Color.black, 0.3f));
                return model;
            }
            if (IsCone(item))
            {
                Build.Part(model, PrimitiveType.Cylinder, Vector3.up * 0.02f, new Vector3(0.09f, 0.1f, 0.09f), new Color(0.82f, 0.6f, 0.32f));
                Part(PrimitiveType.Cylinder, 0.13f, 0.15f, 0.02f, 0.15f, new Color(0.82f, 0.6f, 0.32f));
                for (var ball = 0; ball < Scoops(item); ball++) Part(PrimitiveType.Sphere, 0.21f + ball * 0.13f, 0.17f, 0.17f, 0.17f, scoop[Flavour(item)]);
                return model;
            }
            switch (item)
            {
                case Item.FoamBat:
                    // Held by the grip, the foam end up and forward.
                    Build.Part(model, PrimitiveType.Cylinder, new Vector3(0, 0.12f, 0.1f), new Vector3(0.06f, 0.14f, 0.06f), new Color(0.15f, 0.15f, 0.17f)).transform.localRotation = Quaternion.Euler(60, 0, 0);
                    Build.Part(model, PrimitiveType.Capsule, new Vector3(0, 0.42f, 0.6f), new Vector3(0.16f, 0.42f, 0.16f), gold).transform.localRotation = Quaternion.Euler(60, 0, 0);
                    break;
                case Item.Zapper:
                    Part(PrimitiveType.Cube, 0, 0.07f, 0.2f, 0.09f, new Color(0.3f, 0.75f, 0.9f));
                    Build.Part(model, PrimitiveType.Cube, new Vector3(0, 0.1f, 0.2f), new Vector3(0.1f, 0.1f, 0.4f), new Color(0.3f, 0.75f, 0.9f));
                    foreach (var z in new[] { 0.15f, 0.27f }) Build.Part(model, PrimitiveType.Cylinder, new Vector3(0, 0.1f, z), new Vector3(0.18f, 0.015f, 0.18f), red).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    Build.Part(model, PrimitiveType.Sphere, new Vector3(0, 0.1f, 0.44f), Vector3.one * 0.12f, gold);
                    break;
                case Item.Screwdriver:
                    Part(PrimitiveType.Cylinder, 0.06f, 0.07f, 0.07f, 0.07f, red);
                    Part(PrimitiveType.Cylinder, 0.24f, 0.025f, 0.12f, 0.025f, new Color(0.75f, 0.76f, 0.8f));
                    break;
                case Item.Diamond:
                    Build.Part(model, PrimitiveType.Cube, Vector3.up * 0.14f, Vector3.one * 0.2f, new Color(0.6f, 0.95f, 1, 0.75f)).transform.localRotation = Quaternion.Euler(45, 35, 0);
                    break;
                case Item.Balloon:
                    Part(PrimitiveType.Sphere, 0.02f, 0.26f, 0.3f, 0.26f, new Color(0.2f, 0.6f, 1));
                    break;
                case Item.Suitcase:
                    Part(PrimitiveType.Cube, 0, 0.42f, 0.3f, 0.14f, new Color(0.45f, 0.26f, 0.14f));
                    Part(PrimitiveType.Cube, 0.17f, 0.14f, 0.04f, 0.03f, new Color(0.15f, 0.15f, 0.17f));
                    break;
                case Item.Parcel:
                    Part(PrimitiveType.Cube, 0, 0.34f, 0.26f, 0.3f, new Color(0.72f, 0.55f, 0.35f));
                    Part(PrimitiveType.Cube, 0, 0.35f, 0.27f, 0.05f, new Color(0.9f, 0.85f, 0.7f));
                    break;
                case Item.Pizza:
                    Part(PrimitiveType.Cube, 0, 0.42f, 0.06f, 0.42f, new Color(0.9f, 0.88f, 0.8f));
                    Part(PrimitiveType.Cylinder, 0.035f, 0.2f, 0.004f, 0.2f, red);
                    break;
                case Item.FishingPole:
                    Build.Part(model, PrimitiveType.Cylinder, new Vector3(0, 0.55f, 0.45f), new Vector3(0.04f, 0.9f, 0.04f), new Color(0.4f, 0.28f, 0.15f))
                        .transform.localRotation = Quaternion.Euler(40, 0, 0);
                    break;
                case Item.Fish:
                    Part(PrimitiveType.Sphere, 0, 0.12f, 0.2f, 0.42f, new Color(0.6f, 0.72f, 0.8f));
                    Build.Part(model, PrimitiveType.Cube, new Vector3(0, 0, -0.26f), new Vector3(0.03f, 0.2f, 0.12f), new Color(0.45f, 0.58f, 0.7f));
                    break;
                case Item.Burger:
                    Part(PrimitiveType.Cylinder, 0, 0.32f, 0.04f, 0.32f, bun);
                    Part(PrimitiveType.Cylinder, 0.07f, 0.34f, 0.03f, 0.34f, new Color(0.35f, 0.2f, 0.12f));
                    Part(PrimitiveType.Sphere, 0.13f, 0.32f, 0.16f, 0.32f, bun);
                    break;
                case Item.Fries:
                    Part(PrimitiveType.Cube, 0, 0.2f, 0.22f, 0.12f, red);
                    Part(PrimitiveType.Cube, 0.14f, 0.16f, 0.12f, 0.08f, gold);
                    break;
                case Item.Apple:
                    Part(PrimitiveType.Sphere, 0, 0.26f, 0.24f, 0.26f, red);
                    Part(PrimitiveType.Cube, 0.15f, 0.03f, 0.08f, 0.03f, new Color(0.35f, 0.25f, 0.1f));
                    break;
                case Item.Bread:
                    Part(PrimitiveType.Capsule, 0, 0.2f, 0.2f, 0.42f, bun);
                    break;
                case Item.Coffee:
                    Part(PrimitiveType.Cylinder, 0, 0.16f, 0.12f, 0.16f, Color.white);
                    Part(PrimitiveType.Cylinder, 0.125f, 0.13f, 0.01f, 0.13f, new Color(0.35f, 0.22f, 0.12f));
                    Build.Part(model, PrimitiveType.Cube, new Vector3(0.11f, 0, 0), new Vector3(0.08f, 0.1f, 0.03f), Color.white);
                    break;
                case Item.Cake:
                    Part(PrimitiveType.Cylinder, 0, 0.3f, 0.07f, 0.3f, new Color(0.95f, 0.75f, 0.8f));
                    Part(PrimitiveType.Cylinder, 0.08f, 0.31f, 0.012f, 0.31f, Color.white);
                    Part(PrimitiveType.Sphere, 0.12f, 0.07f, 0.07f, 0.07f, red);
                    break;
                case Item.Sandwich:
                    Part(PrimitiveType.Cube, 0, 0.3f, 0.05f, 0.3f, bun);
                    Part(PrimitiveType.Cube, 0.045f, 0.32f, 0.03f, 0.32f, new Color(0.35f, 0.65f, 0.3f));
                    Part(PrimitiveType.Cube, 0.09f, 0.3f, 0.05f, 0.3f, bun);
                    break;
                case Item.Milk:
                    Part(PrimitiveType.Cube, 0, 0.16f, 0.3f, 0.16f, Color.white);
                    Part(PrimitiveType.Cube, 0.17f, 0.1f, 0.06f, 0.1f, new Color(0.2f, 0.45f, 0.9f));
                    break;
                default:
                    Part(PrimitiveType.Cylinder, 0, 0.18f, 0.16f, 0.18f, Color.white);
                    Part(PrimitiveType.Cylinder, 0.2f, 0.03f, 0.08f, 0.03f, red);
                    break;
            }
            return model;
        }
    }

    /// What a player carries: one thing in each hand, and a backpack of stowable items.
    public class Inventory
    {
        public const int Capacity = 20;

        public Item? Left { get; private set; }
        public Item? Right { get; private set; }
        public int Packed => pack.Values.Sum();
        public bool HandFree => Left == null || Right == null;
        /// True if one more thing can be taken, in a hand or the backpack.
        public bool HasRoom => HandFree || Packed < Capacity;

        /// Takes something the way anything picked up is taken: to a free hand, or with both full, the backpack.
        public bool Receive(Item item) => Give(item) || Add(item);

        readonly SortedDictionary<Item, int> pack = new();

        public int Count(Item item) => pack.GetValueOrDefault(item);
        public bool Holding(Item item) => Left == item || Right == item;
        public bool Has(Item item) => Holding(item) || Count(item) > 0;
        public IEnumerable<(Item item, int count)> Contents => pack.Select(entry => (entry.Key, entry.Value));

        /// Uses up one of an item, from the backpack first and then a hand. False if there was none.
        public bool Spend(Item item)
        {
            if (Count(item) == 0) return Drop(item);
            if (--pack[item] == 0) pack.Remove(item);
            return true;
        }

        /// Sets what is in each hand, for a copy of a player on another device.
        public void Hold(Item? left, Item? right) => (Left, Right) = (left, right);

        /// Replaces everything carried, for loading a saved character.
        public void Restore(Item? left, Item? right, List<Item> packed)
        {
            (Left, Right) = (left, right);
            pack.Clear();
            foreach (var item in packed) pack[item] = Count(item) + 1;
        }

        /// Puts items in the backpack; false, changing nothing, if they don't fit or can't be stowed.
        public bool Add(Item item, int count = 1)
        {
            if (!Items.Stows(item) || Packed + count > Capacity) return false;
            pack[item] = Count(item) + count;
            return true;
        }

        /// Puts an item straight into a free hand, right first.
        public bool Give(Item item)
        {
            if (Right == null) Right = item;
            else if (Left == null) Left = item;
            else return false;
            return true;
        }

        /// Changes what a hand holds for something else, in the same hand.
        public bool Swap(Item held, Item with)
        {
            if (Right == held) Right = with;
            else if (Left == held) Left = with;
            else return false;
            return true;
        }

        /// Takes an item out of whichever hand holds it.
        public bool Drop(Item item)
        {
            if (Right == item) Right = null;
            else if (Left == item) Left = null;
            else return false;
            return true;
        }

        /// Removes every one of an item, from hands and backpack, and says how many there were.
        public int RemoveAll(Item item)
        {
            var total = Count(item);
            pack.Remove(item);
            while (Drop(item)) total++;
            return total;
        }

        /// Empties a hand and says what was in it.
        public Item? Release(bool right)
        {
            var held = right ? Right : Left;
            if (right) Right = null;
            else Left = null;
            return held;
        }

        /// Moves what a hand holds into the backpack, if it can be packed and there is room.
        public bool Stow(bool right)
        {
            if ((right ? Right : Left) is not { } held || !Add(held)) return false;
            Release(right);
            return true;
        }

        /// Puts away whatever is in both hands, room or not, as happens when a shift starts.
        public void StowHands()
        {
            foreach (var right in new[] { false, true })
                if (Release(right) is { } held && Items.Stows(held)) pack[held] = Count(held) + 1;
        }

        /// Takes one of an item out of the backpack into a free hand.
        public bool Take(Item item)
        {
            if (Count(item) == 0 || !Give(item)) return false;
            if (--pack[item] == 0) pack.Remove(item);
            return true;
        }
    }
}
