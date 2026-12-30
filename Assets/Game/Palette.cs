using UnityEngine;

namespace OpenTown
{
    /// The colours more than one builder uses, so a road or a lawn is the same shade wherever it is laid.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Palette
    {
        public static readonly Color Asphalt = new(0.25f, 0.26f, 0.28f), Paving = new(0.7f, 0.7f, 0.68f), Concrete = new(0.62f, 0.62f, 0.6f),
            Steel = new(0.3f, 0.3f, 0.33f), Windows = new(0.35f, 0.5f, 0.66f),
            Grass = new(0.36f, 0.48f, 0.24f), Lawn = new(0.41f, 0.54f, 0.27f), Sand = new(0.8f, 0.72f, 0.54f),
            Mud = new(0.42f, 0.37f, 0.28f), Kerb = new(0.62f, 0.61f, 0.57f), River = new(0.22f, 0.5f, 0.74f, 0.6f);
    }
}
