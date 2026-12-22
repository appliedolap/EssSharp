namespace EssSharp
{
    /// <summary>
    /// The maintenance settings of the server: the disk space and the memory of its machine.
    /// </summary>
    public class EssMaintenanceSettings
    {
        /// <summary />
        /// <param name="disk">The disk space, or null when the server gives none.</param>
        /// <param name="ram">The memory, or null when the server gives none.</param>
        public EssMaintenanceSettings( EssResourceLimit disk, EssResourceLimit ram )
        {
            Disk = disk;
            Ram  = ram;
        }

        /// <summary>
        /// The disk space.
        /// </summary>
        public EssResourceLimit Disk { get; }

        /// <summary>
        /// The memory.
        /// </summary>
        public EssResourceLimit Ram { get; }
    }
}
