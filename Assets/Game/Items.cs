using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OpenTown
{
    public enum Item { FishingPole, Fish, Burger, Fries, Drink }

    public static class Items
    {
        public static string Name(Item item) => item == Item.FishingPole ? "Fishing pole" : item.ToString();

        /// Food is carried in the hands to whoever ordered it; it never goes in the backpack.
        public static bool Stows(Item item) => item is Item.FishingPole or Item.Fish;

        /// A small model of the item, about hand-sized, as a child of the given parent.
        public static Transform Model(Transform parent, Item item)
        {
            var model = Build.Group(parent, item.ToString(), parent.gameObject.layer);
            Color bun = new(0.85f, 0.62f, 0.3f), red = new(0.85f, 0.2f, 0.2f), gold = new(0.98f, 0.82f, 0.25f);
            void Part(PrimitiveType shape, float y, float sx, float sy, float sz, Color color) =>
                Build.Part(model, shape, Vector3.up * y, new Vector3(sx, sy, sz), color);
            switch (item)
            {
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
        public const int Capacity = 10;

        public Item? Left { get; private set; }
        public Item? Right { get; private set; }
        public int Packed => pack.Values.Sum();
        public bool HandFree => Left == null || Right == null;

        readonly SortedDictionary<Item, int> pack = new();

        public int Count(Item item) => pack.GetValueOrDefault(item);
        public bool Holding(Item item) => Left == item || Right == item;
        public bool Has(Item item) => Holding(item) || Count(item) > 0;
        public IEnumerable<(Item item, int count)> Contents => pack.Select(entry => (entry.Key, entry.Value));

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

        /// Swaps a hand's contents for the next kind of thing in the backpack, ending on an empty hand.
        public void Cycle(bool right)
        {
            var held = right ? Right : Left;
            if (held is { } current && !Add(current)) return;
            Item? next = null;
            foreach (var kind in pack.Keys)
                if (held == null || kind > held) { next = kind; break; }
            if (next is { } taken && --pack[taken] == 0) pack.Remove(taken);
            if (right) Right = next;
            else Left = next;
        }
    }
}
