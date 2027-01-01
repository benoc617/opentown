namespace OpenTown
{
    /// The river down the town's west side. It has no far bank: the water runs on to the edge of the world.
    public static class West
    {
        /// The bank beside the grid. South of JogSouth it lies Jog further west, leaving ground for the blocks
        /// between the avenue and Franklin Street.
        public const float RiverEast = -200, JogSouth = -250, Jog = 62;

        /// The river's bank at a point along it.
        public static float Bank(float z) => z > JogSouth ? RiverEast : RiverEast - Jog;
    }
}
