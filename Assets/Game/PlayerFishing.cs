using UnityEngine;

namespace OpenTown
{
    /// The fight with a hooked fish: winding brings it in, the fish takes line back.
    public partial class Player
    {
        /// How much fight a fish has, in turns of the reel's handle: the line to bring in, how much is in when
        /// it is hooked, and the turns a second it takes back while resting and while running.
        class Fighter
        {
            public float Line, Start, Rest, Run;
        }

        // Steady winding at five turns a second lands an ordinary fish in about four seconds and a prize in
        // about twelve; below about three and three quarters a prize is never landed.
        static readonly Fighter Ordinary = new() { Line = 24, Start = 10, Rest = 1.5f, Run = 1.5f };
        static readonly Fighter Prize = new() { Line = 40, Start = 14, Rest = 2, Run = 5 };
        const float RestsFor = 3, RunsFor = 1.5f, FightLimit = 30;
        /// The fastest anyone winds, and the most that counts at once: inputs from far away arrive bunched.
        public const float FastestWind = 10, MostWound = 5;

        Fighter fish;
        Item hooked;
        float turnsIn, allowance, hookedAt;
        Vector3 castTo;
        bool sticksHeld, bigSeen;
        float? reelSeen;

        public Winder Winding
        {
            get
            {
                winder.PoleRight = Pack.Left == Item.FishingPole ? false : Pack.Right == Item.FishingPole ? true : null;
                return winder;
            }
        }
        readonly Winder winder = new();

        bool PoleRight => Pack.Left != Item.FishingPole;

        /// How far in the hooked fish is, from 0 to 1; null with nothing on the line.
        public float? Reel => Puppet ? reelSeen : fish != null ? Mathf.Clamp01(turnsIn / fish.Line) : null;
        public bool Reeling => Reel != null;
        public bool BigOne => Puppet ? bigSeen : fish == Prize;

        void Hook()
        {
            if (Pack.Packed >= Inventory.Capacity)
            {
                StopFishing("Backpack full");
                return;
            }
            if (fishingIn.Hooked >= fishingIn.Stock)
            {
                StopFishing("It got away");
                return;
            }
            // Each water has its everyday catch and, now and then, a prize.
            var prize = Random.value < game.RareCatch;
            hooked = fishingIn.Water switch
            {
                1 => prize ? Item.Pike : Item.Trout, 2 => prize ? Item.Catfish : Item.Bass, _ => prize ? Item.Tuna : Item.Fish,
            };
            fish = prize ? Prize : Ordinary;
            fishingIn.Hooked++;
            (turnsIn, allowance, hookedAt) = (fish.Start, 1, Time.time);
            Sound.Play(Sfx.Splash, bobber.position, 0.8f);
        }

        void Fight(float wound)
        {
            allowance = Mathf.Min(allowance + FastestWind * Time.deltaTime, MostWound);
            wound = Mathf.Min(wound, allowance);
            allowance -= wound;
            if (Mathf.Floor(turnsIn + wound) > Mathf.Floor(turnsIn)) Hear(Sfx.Reel);
            var running = (Time.time - hookedAt) % (RestsFor + RunsFor) >= RestsFor && fish.Run > fish.Rest;
            turnsIn += wound - (running ? fish.Run : fish.Rest) * Time.deltaTime;

            if (turnsIn >= fish.Line)
            {
                var caught = hooked;
                fishingIn.Take(game.FishRestock);
                LetGo();
                Pack.Add(caught);
                Sound.Play(Sfx.Landed, transform.position);
                Sound.Play(Sfx.Splash, bobber.position);
                StopFishing($"Caught a {Items.Name(caught).ToLowerInvariant()}");
                return;
            }
            if (turnsIn <= 0 || Time.time - hookedAt > FightLimit)
            {
                StopFishing("It got away");
                return;
            }
            // The float is drawn in toward the angler, and thrashes about while the fish runs.
            var near = Vector3.Lerp(castTo, new Vector3(castFrom.x, castTo.y, castFrom.z), 0.6f * turnsIn / fish.Line);
            var thrash = running ? new Vector3(Mathf.Sin(Time.time * 23), 0, Mathf.Cos(Time.time * 17)) * 0.35f : Vector3.zero;
            bobber.position = near + thrash;
            var how = Says($"Tap {(PoleRight ? "R" : "Q")} again and again", "Circle a stick", "Circle a finger on the screen");
            Tip = running ? $"It's running! {how}" : $"{how} to wind it in";
        }

        /// Ends the fight, if there is one. A fish that was not landed stays in its patch.
        void LetGo()
        {
            if (fish == null) return;
            fishingIn.Hooked--;
            fish = null;
            sticksHeld = true;
        }

        /// A panel or the map takes both hands off the reel.
        void Interrupt()
        {
            if (fish != null) StopFishing("You let it go");
        }

        /// A controller's sticks wind the reel, so while they do they neither walk nor look, and not again until
        /// they have been let go: a thumb still circling as the fish comes out would walk its owner off the dock.
        void HoldSticks(ref Controls controls)
        {
            if (!Reeling && controls.Move.magnitude < 0.2f && controls.Look.magnitude < 0.2f) sticksHeld = false;
            if (Uses == Device.Pad && (Reeling || sticksHeld)) (controls.Move, controls.Look) = (default, default);
        }
    }
}
