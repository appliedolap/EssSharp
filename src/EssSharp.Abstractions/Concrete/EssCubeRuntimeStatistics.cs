namespace EssSharp
{
    /// <summary>
    /// How a cube has been running.
    /// </summary>
    public class EssCubeRuntimeStatistics
    {
        /// <summary />
        /// <param name="cacheHitRatio">The cache hit ratio.</param>
        /// <param name="currentCacheSize">The current size of the cache.</param>
        /// <param name="currentCacheSizeLimit">The limit of the current size of the cache.</param>
        /// <param name="pageReadsSinceLastStartup">The number of page reads since the cube last started.</param>
        /// <param name="pageWritesSinceLastStartup">The number of page writes since the cube last started.</param>
        /// <param name="pageSize">The size of a page.</param>
        /// <param name="diskSpaceAllocatedForData">The disk space allocated for data.</param>
        /// <param name="diskSpaceUsedByData">The disk space used by data.</param>
        /// <param name="temporaryDiskSpaceAllocated">The temporary disk space allocated.</param>
        /// <param name="temporaryDiskSpaceUsed">The temporary disk space used.</param>
        /// <param name="hitRatioOnIndexCache">The hit ratio on the index cache.</param>
        /// <param name="hitRatioOnDataCache">The hit ratio on the data cache.</param>
        /// <param name="numberOfIndexPageReads">The number of index page reads.</param>
        /// <param name="numberOfIndexPageWrites">The number of index page writes.</param>
        /// <param name="numberOfDataBlockReads">The number of data block reads.</param>
        /// <param name="numberOfDataBlockWrites">The number of data block writes.</param>
        /// <param name="hitRatioOnDataFileCache">The hit ratio on the data file cache.</param>
        public EssCubeRuntimeStatistics(
            double cacheHitRatio,
            double currentCacheSize,
            double currentCacheSizeLimit,
            double pageReadsSinceLastStartup,
            double pageWritesSinceLastStartup,
            double pageSize,
            double diskSpaceAllocatedForData,
            double diskSpaceUsedByData,
            double temporaryDiskSpaceAllocated,
            double temporaryDiskSpaceUsed,
            double hitRatioOnIndexCache,
            double hitRatioOnDataCache,
            double numberOfIndexPageReads,
            double numberOfIndexPageWrites,
            double numberOfDataBlockReads,
            double numberOfDataBlockWrites,
            double hitRatioOnDataFileCache
        )
        {
            CacheHitRatio               = cacheHitRatio;
            CurrentCacheSize            = currentCacheSize;
            CurrentCacheSizeLimit       = currentCacheSizeLimit;
            PageReadsSinceLastStartup   = pageReadsSinceLastStartup;
            PageWritesSinceLastStartup  = pageWritesSinceLastStartup;
            PageSize                    = pageSize;
            DiskSpaceAllocatedForData   = diskSpaceAllocatedForData;
            DiskSpaceUsedByData         = diskSpaceUsedByData;
            TemporaryDiskSpaceAllocated = temporaryDiskSpaceAllocated;
            TemporaryDiskSpaceUsed      = temporaryDiskSpaceUsed;
            HitRatioOnIndexCache        = hitRatioOnIndexCache;
            HitRatioOnDataCache         = hitRatioOnDataCache;
            NumberOfIndexPageReads      = numberOfIndexPageReads;
            NumberOfIndexPageWrites     = numberOfIndexPageWrites;
            NumberOfDataBlockReads      = numberOfDataBlockReads;
            NumberOfDataBlockWrites     = numberOfDataBlockWrites;
            HitRatioOnDataFileCache     = hitRatioOnDataFileCache;
        }

        /// <summary>
        /// The cache hit ratio.
        /// </summary>
        public double CacheHitRatio { get; }

        /// <summary>
        /// The current size of the cache.
        /// </summary>
        public double CurrentCacheSize { get; }

        /// <summary>
        /// The limit of the current size of the cache.
        /// </summary>
        public double CurrentCacheSizeLimit { get; }

        /// <summary>
        /// The number of page reads since the cube last started.
        /// </summary>
        public double PageReadsSinceLastStartup { get; }

        /// <summary>
        /// The number of page writes since the cube last started.
        /// </summary>
        public double PageWritesSinceLastStartup { get; }

        /// <summary>
        /// The size of a page.
        /// </summary>
        public double PageSize { get; }

        /// <summary>
        /// The disk space allocated for data.
        /// </summary>
        public double DiskSpaceAllocatedForData { get; }

        /// <summary>
        /// The disk space used by data.
        /// </summary>
        public double DiskSpaceUsedByData { get; }

        /// <summary>
        /// The temporary disk space allocated.
        /// </summary>
        public double TemporaryDiskSpaceAllocated { get; }

        /// <summary>
        /// The temporary disk space used.
        /// </summary>
        public double TemporaryDiskSpaceUsed { get; }

        /// <summary>
        /// The hit ratio on the index cache.
        /// </summary>
        public double HitRatioOnIndexCache { get; }

        /// <summary>
        /// The hit ratio on the data cache.
        /// </summary>
        public double HitRatioOnDataCache { get; }

        /// <summary>
        /// The number of index page reads.
        /// </summary>
        public double NumberOfIndexPageReads { get; }

        /// <summary>
        /// The number of index page writes.
        /// </summary>
        public double NumberOfIndexPageWrites { get; }

        /// <summary>
        /// The number of data block reads.
        /// </summary>
        public double NumberOfDataBlockReads { get; }

        /// <summary>
        /// The number of data block writes.
        /// </summary>
        public double NumberOfDataBlockWrites { get; }

        /// <summary>
        /// The hit ratio on the data file cache.
        /// </summary>
        public double HitRatioOnDataFileCache { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssCubeRuntimeStatistics)} {{ {nameof(CacheHitRatio)} = {CacheHitRatio}, {nameof(CurrentCacheSize)} = {CurrentCacheSize}, {nameof(CurrentCacheSizeLimit)} = {CurrentCacheSizeLimit}, {nameof(PageReadsSinceLastStartup)} = {PageReadsSinceLastStartup}, {nameof(PageWritesSinceLastStartup)} = {PageWritesSinceLastStartup}, {nameof(PageSize)} = {PageSize}, {nameof(DiskSpaceAllocatedForData)} = {DiskSpaceAllocatedForData}, {nameof(DiskSpaceUsedByData)} = {DiskSpaceUsedByData}, {nameof(TemporaryDiskSpaceAllocated)} = {TemporaryDiskSpaceAllocated}, {nameof(TemporaryDiskSpaceUsed)} = {TemporaryDiskSpaceUsed}, {nameof(HitRatioOnIndexCache)} = {HitRatioOnIndexCache}, {nameof(HitRatioOnDataCache)} = {HitRatioOnDataCache}, {nameof(NumberOfIndexPageReads)} = {NumberOfIndexPageReads}, {nameof(NumberOfIndexPageWrites)} = {NumberOfIndexPageWrites}, {nameof(NumberOfDataBlockReads)} = {NumberOfDataBlockReads}, {nameof(NumberOfDataBlockWrites)} = {NumberOfDataBlockWrites}, {nameof(HitRatioOnDataFileCache)} = {HitRatioOnDataFileCache} }}";
    }
}
