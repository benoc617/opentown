using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenTown
{
    /// Everything that is kept of one character between sessions. The town itself is not saved.
    [Serializable]
    public class CharacterSave
    {
        /// The most one character can own: two garage spots, and one each on the roof, stand, slip and driveway.
        public const int MaxVehicles = 6;
        public const int Current = 2;

        public int Version = Current;
        public string Id;
        /// When it was last written, to list the most recent first.
        public long Played;
        public Appearance Look;
        public List<Garment> Closet = new(), Worn = new();
        public List<Outfit> Outfits = new();
        /// The ids of the missions this character has finished.
        public List<string> Missions = new();
        public int Cash;
        /// Item numbers, -1 for an empty hand.
        public int Left = -1, Right = -1;
        public List<Item> Pack = new();
        public List<Upgrade> Upgrades = new();
        /// Version 1 listed owned vehicles by kind alone; version 2 keeps each one's paint and upgrades in Garage.
        public List<VehicleKind> Vehicles = new();
        public List<VehicleSave> Garage = new();

        /// The same save with anything out of range put right, for one that came from another device.
        public CharacterSave Checked()
        {
            Look ??= new Appearance();
            Looks.Check(Look, Closet);
            Looks.Check(Look, Worn);
            Outfits = Outfits.Where(outfit => outfit?.Garments != null).Take(Player.MaxOutfits).ToList();
            foreach (var outfit in Outfits) Looks.Check(Look, outfit.Garments);
            Cash = Mathf.Clamp(Cash, 0, 10_000_000);
            bool Real<T>(T value) => Enum.IsDefined(typeof(T), value);
            if (Left >= 0 && !Real((Item)Left)) Left = -1;
            if (Right >= 0 && !Real((Item)Right)) Right = -1;
            Pack = Pack.Where(Real).Take(Inventory.Capacity).ToList();
            Upgrades = Upgrades.Where(Real).ToList();
            Vehicles = Vehicles.Where(Real).Take(MaxVehicles).ToList();
            Garage = Garage.Where(saved => saved?.Tuning != null && Real(saved.Kind)).Take(MaxVehicles).ToList();
            return this;
        }
    }

    /// Character files on this device, one JSON file each.
    [AutoStaticsCleanup]
    public static partial class Saves
    {
        /// Where the files live. Null turns saving off, which is how tests run.
        public static string Folder;
        /// Goes up each time a file is written or deleted, so a list read earlier can tell it is stale.
        public static int Changes;

        public static bool On => Folder != null;

        public static List<CharacterSave> All()
        {
            var found = new List<CharacterSave>();
            if (!On || !Directory.Exists(Folder)) return found;
            foreach (var file in Directory.GetFiles(Folder, "*.json"))
            {
                try
                {
                    var save = JsonUtility.FromJson<CharacterSave>(File.ReadAllText(file));
                    // A file from a newer version of the game is left alone, not loaded and half understood.
                    if (save?.Look != null && save.Version <= CharacterSave.Current) found.Add(save);
                }
                catch (Exception problem) when (problem is ArgumentException or IOException or UnauthorizedAccessException)
                {
                    Debug.LogWarning($"Skipping unreadable save {file}: {problem.Message}");
                }
            }
            return found.OrderByDescending(save => save.Played).ToList();
        }

        /// Writes beside the old file and swaps the two, so a crash mid-write can't leave a broken save.
        public static void Write(CharacterSave save)
        {
            Directory.CreateDirectory(Folder);
            string file = Path(save.Id), draft = file + ".new";
            File.WriteAllText(draft, JsonUtility.ToJson(save, true));
            if (File.Exists(file)) File.Replace(draft, file, null);
            else File.Move(draft, file);
            Changes++;
        }

        /// Sets a copy of a character aside before someone else's idea of it is written over it.
        public static void Backup(string id)
        {
            if (File.Exists(Path(id))) File.Copy(Path(id), Path(id) + ".before-visit", true);
        }

        public static void Delete(string id)
        {
            File.Delete(Path(id));
            Changes++;
        }

        /// A save's id becomes its file name, and one can arrive from another device, so anything but plain
        /// letters, digits and dashes is refused.
        static string Path(string id) => !string.IsNullOrEmpty(id) && id.Length <= 64 && id.All(letter => char.IsLetterOrDigit(letter) || letter is '-' or '_')
            ? System.IO.Path.Combine(Folder, id + ".json")
            : throw new ArgumentException($"Not a save id: {id}");
    }
}
