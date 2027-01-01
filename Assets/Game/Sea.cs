using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    /// A marked patch of sea with fish in it. Catching them empties it; it restocks after a while.
    public class FishingArea
    {
        public const int FullStock = 5;
        public const float Radius = 5;

        public Vector3 Center;
        public int Stock = FullStock;
        /// Fish on someone's line: still in the patch until landed, but not for anyone else to hook.
        public int Hooked;
        /// Which water this is: 0 the sea, 1 the river, 2 the lake. It decides what bites.
        public int Water;
        public float RestockAt;
        public Transform Patch;
        public Transform[] Fish;

        public bool Take(float restockDelay)
        {
            if (Stock == 0) return false;
            if (--Stock == 0) RestockAt = Time.time + restockDelay;
            return true;
        }
    }

    /// The fishing areas along the shore and the fish swimming in them.
    public class Sea : MonoBehaviour
    {
        const float Watched = 90;
        public readonly List<FishingArea> Areas = new();
        Game game;

        public static Sea Create(TownLayout layout)
        {
            var sea = Build.Group(layout.Moving, "Sea").gameObject.AddComponent<Sea>();
            sea.game = layout.Moving.GetComponentInParent<Game>();
            // Within a cast of the beach, spaced along the shore.
            for (var z = Town.HeadNorth + 30; z <= Town.North - 60; z += 60) sea.Stock(new Vector3(Town.Shore + 9, Town.WaterLevel, z), 0);
            // Fish away from the sea too: off the river docks and in the lake.
            foreach (var spot in Water.FishingSpots()) sea.Stock(spot, OpenTown.Water.Lake.Contains(new Vector2(spot.x, spot.z)) ? 2 : 1);
            return sea;
        }

        /// Marks a patch of water as holding fish.
        void Stock(Vector3 center, int water)
        {
            var area = new FishingArea { Center = center, Water = water, Fish = new Transform[FishingArea.FullStock] };
            area.Patch = Build.Part(transform, PrimitiveType.Cylinder, area.Center + Vector3.up * 0.03f,
                new Vector3(FishingArea.Radius * 2, 0.01f, FishingArea.Radius * 2), new Color(0.3f, 1, 0.9f, 0.45f)).transform;
            for (var i = 0; i < area.Fish.Length; i++) area.Fish[i] = Items.Model(transform, Item.Fish);
            Areas.Add(area);
        }


        /// The stocked area a cast at this point would land in, if any.
        public FishingArea AreaAt(Vector3 point)
        {
            foreach (var area in Areas)
                if (area.Stock > 0 && Vector3.ProjectOnPlane(point - area.Center, Vector3.up).magnitude < FishingArea.Radius) return area;
            return null;
        }

        /// On a device in someone else's game the host says how many fish are left.
        public bool Puppet;

        void Update()
        {
            foreach (var area in Areas)
            {
                if (area.Stock == 0 && Time.time >= area.RestockAt && !Puppet) area.Stock = FishingArea.FullStock;
                area.Patch.gameObject.SetActive(area.Stock > 0);
                // Fish only swim where someone could see them.
                if (!game.Players.Exists(player => (player.transform.position - area.Center).sqrMagnitude < Watched * Watched)) continue;
                for (var i = 0; i < area.Fish.Length; i++)
                {
                    // One fish shows for each left to catch, circling inside the patch.
                    area.Fish[i].gameObject.SetActive(i < area.Stock);
                    var turn = Time.time * (0.5f + i * 0.08f) + i * 1.3f;
                    var at = area.Center + new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)) * (1.5f + i * 0.6f);
                    at.y = Town.WaterLevel - Water.Depth(at) * 0.4f;
                    area.Fish[i].SetPositionAndRotation(at, Quaternion.LookRotation(new Vector3(-Mathf.Sin(turn), 0, Mathf.Cos(turn))));
                }
            }
        }
    }
}
