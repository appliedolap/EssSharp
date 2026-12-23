namespace EssSharp
{
    /// <summary>
    /// Changes to the settings of a cube. Set the ones to change: a property that is null is not sent, and the cube keeps its setting.
    /// </summary>
    /// <remarks>
    /// A property says when only a cube of block storage, or of aggregate storage, has its setting. The server refuses a setting that a cube
    /// does not have. It does not refuse every value that it will not take, so reading the settings back is how to see what was changed.
    /// </remarks>
    public class EssCubeSettingsChanges
    {
        /// <summary>
        /// The description of the cube. The server refuses more than 80 characters. An empty string clears it.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Whether query tracking is on for the cube. Only for aggregate storage.
        /// </summary>
        public bool? QueryTracking { get; set; }

        /// <summary>
        /// Whether users are allowed to start the cube. Only for block storage.
        /// <para>
        /// Do not set this to false. The server then refuses to load the cube for anyone, an administrator included, with
        /// <c>Loading database X is not currently permitted</c>, so that the cube can no longer be read, started, stopped or changed, not even
        /// to set this to true again, and restarting the application does not help. Deleting the cube is what is left.
        /// </para>
        /// </summary>
        public bool? AllowUsersToStartCube { get; set; }

        /// <summary>
        /// Whether the cube starts when its application starts. Only for block storage.
        /// </summary>
        public bool? StartCubeWhenApplicationStarts { get; set; }

        /// <summary>
        /// Whether a calculation aggregates missing values. Only for block storage.
        /// </summary>
        public bool? AggregateMissingValues { get; set; }

        /// <summary>
        /// Whether a calculation creates blocks on equations. Only for block storage.
        /// </summary>
        public bool? CreateBlocksOnEquations { get; set; }

        /// <summary>
        /// Whether two-pass calculation is on. Only for block storage.
        /// </summary>
        public bool? TwoPassCalculation { get; set; }

        /// <summary>
        /// The size of the data retrieval buffer. The server keeps the size it had for a size that it does not take, such as 1000.
        /// </summary>
        public long? DataRetrievalBufferSize { get; set; }

        /// <summary>
        /// The size of the data retrieval sort buffer. The server keeps the size it had for a size that it does not take, such as 10000.
        /// </summary>
        public long? DataRetrievalSortBufferSize { get; set; }

        /// <summary>
        /// The size to set the index cache to. Only for block storage. A size below the smallest, which is 1048576, is stored as the smallest.
        /// Do not give a negative size: the server does not refuse it, stored 0 for -1, and could not start the cube afterwards.
        /// </summary>
        public long? IndexCacheSetting { get; set; }

        /// <summary>
        /// The size to set the data file cache to. Only for block storage. A size below the smallest, which is 33554432, is stored as the
        /// smallest. Do not give a negative size, which the server does not refuse.
        /// </summary>
        public long? DataFileCacheSetting { get; set; }

        /// <summary>
        /// Whether the cube uses committed access. Only for block storage. It can be changed in the same update as the settings that depend on it.
        /// </summary>
        public bool? CommittedAccess { get; set; }

        /// <summary>
        /// The concurrency wait, in seconds. Only for block storage, and only changed while the cube uses committed access: the server keeps
        /// the wait it had otherwise, without saying so. -1 is a wait with no end, which the server stores as 2147483647.
        /// </summary>
        public int? ConcurrencyWaitSeconds { get; set; }

        /// <summary>
        /// Whether pre-image access is on. Only for block storage, and only changed while the cube uses committed access: the server keeps what
        /// it had otherwise, without saying so.
        /// </summary>
        public bool? ConcurrencyPreImageAccess { get; set; }

        /// <summary>
        /// The number of commit blocks. Only for block storage, and only changed while the cube does not use committed access: the server keeps
        /// the number it had otherwise, without saying so. The server refuses a negative number.
        /// </summary>
        public long? CommitBlocks { get; set; }

        /// <summary>
        /// The number of commit rows. Only for block storage, and only changed while the cube does not use committed access: the server keeps
        /// the number it had otherwise, without saying so. The server refuses a negative number.
        /// </summary>
        public long? CommitRows { get; set; }
    }
}
