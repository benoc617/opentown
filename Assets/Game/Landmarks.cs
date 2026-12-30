using UnityEngine;

namespace OpenTown
{
    /// Real buildings that have a model of their own (`Editor/Art/LandmarkArt`). The map's block still stands
    /// behind each, unseen, as what people and vehicles run into. Put it where nothing is merged: these meshes
    /// are too big for static batching.
    public static class Landmarks
    {
        static string Asset(string name) => name switch
        {
            "Cambridge City Hall" => "CityHall",
            "Lafayette Square Fire Station" => "FireStation",
            _ => null,
        };

        public static bool Has(string name) => Asset(name) != null;

        public static void Show(Transform town, Vector3 at, string name)
        {
            if (Props.Unseen) return;
            var brick = new Color(0.56f, 0.24f, 0.18f);
            var stone = name == "Cambridge City Hall" ? new Color(0.76f, 0.7f, 0.59f) : new Color(0.66f, 0.63f, 0.57f);
            var model = Resources.Load<ModelAsset>($"Art/Landmarks/{Asset(name)}").Place(town, slot => slot switch
            {
                ArtSlot.Brick => Walls.Of(brick, Walls.Style.Brick, Walls.Face.Plain),
                ArtSlot.Stone => Walls.Of(stone, Walls.Style.Stone, Walls.Face.Plain),
                ArtSlot.Brownstone => Walls.Of(new Color(0.52f, 0.3f, 0.23f), Walls.Style.Stone, Walls.Face.Plain),
                ArtSlot.Slate => Walls.Ground(new Color(0.33f, 0.36f, 0.42f), Walls.Surface.Shingle, Vector2.one),
                ArtSlot.Glass => Build.Paint(new Color(0.12f, 0.17f, 0.22f), Finish.Window),
                // The station's engine doors are painted a deep teal; City Hall's are oak.
                ArtSlot.Door => Build.Paint(name == "Cambridge City Hall" ? new Color(0.36f, 0.22f, 0.12f) : new Color(0.12f, 0.36f, 0.34f), Finish.Satin),
                ArtSlot.Sash => Build.Paint(new Color(0.86f, 0.85f, 0.8f), Finish.Satin),
                ArtSlot.Trim => Build.Paint(name == "Cambridge City Hall" ? new Color(0.17f, 0.27f, 0.12f) : new Color(0.3f, 0.2f, 0.16f), Finish.Matte),
                ArtSlot.Metal => Build.Paint(new Color(0.33f, 0.4f, 0.37f), Finish.Satin),
                ArtSlot.Gilt => Build.Paint(new Color(0.85f, 0.67f, 0.26f), Finish.Chrome),
                ArtSlot.Lens => Build.Paint(new Color(1, 0.88f, 0.6f), Finish.Glow),
                ArtSlot.Red => Build.Paint(new Color(0.55f, 0.07f, 0.08f), Finish.Satin),
                _ => Build.Paint(new Color(0.07f, 0.07f, 0.08f), Finish.Satin),
            });
            model.transform.localPosition = at;
        }
    }
}
