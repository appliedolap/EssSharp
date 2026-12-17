namespace EssSharp
{
    /// <summary>
    /// The caches of a block storage cube. Each has the size the cube is set to use and the size it is using now.
    /// </summary>
    public class EssCubeCacheSettings
    {
        /// <summary />
        /// <param name="cacheMemoryLocking">Whether cache memory locking is on.</param>
        /// <param name="indexCacheSetting">The size the index cache is set to.</param>
        /// <param name="indexCacheCurrentValue">The size of the index cache that the cube is using now.</param>
        /// <param name="dataFileCacheSetting">The size the data file cache is set to.</param>
        /// <param name="dataFileCacheCurrentValue">The size of the data file cache that the cube is using now.</param>
        /// <param name="dataCacheSetting">The size the data cache is set to.</param>
        /// <param name="dataCacheCurrentValue">The size of the data cache that the cube is using now.</param>
        /// <param name="indexPageSetting">The size the index page is set to.</param>
        /// <param name="indexPageCurrentValue">The size of the index page that the cube is using now.</param>
        public EssCubeCacheSettings(
            bool cacheMemoryLocking,
            long indexCacheSetting,
            long indexCacheCurrentValue,
            long dataFileCacheSetting,
            long dataFileCacheCurrentValue,
            long dataCacheSetting,
            long dataCacheCurrentValue,
            int indexPageSetting,
            int indexPageCurrentValue
        )
        {
            CacheMemoryLocking        = cacheMemoryLocking;
            IndexCacheSetting         = indexCacheSetting;
            IndexCacheCurrentValue    = indexCacheCurrentValue;
            DataFileCacheSetting      = dataFileCacheSetting;
            DataFileCacheCurrentValue = dataFileCacheCurrentValue;
            DataCacheSetting          = dataCacheSetting;
            DataCacheCurrentValue     = dataCacheCurrentValue;
            IndexPageSetting          = indexPageSetting;
            IndexPageCurrentValue     = indexPageCurrentValue;
        }

        /// <summary>
        /// Whether cache memory locking is on.
        /// </summary>
        public bool CacheMemoryLocking { get; }

        /// <summary>
        /// The size the index cache is set to.
        /// </summary>
        public long IndexCacheSetting { get; }

        /// <summary>
        /// The size of the index cache that the cube is using now.
        /// </summary>
        public long IndexCacheCurrentValue { get; }

        /// <summary>
        /// The size the data file cache is set to.
        /// </summary>
        public long DataFileCacheSetting { get; }

        /// <summary>
        /// The size of the data file cache that the cube is using now.
        /// </summary>
        public long DataFileCacheCurrentValue { get; }

        /// <summary>
        /// The size the data cache is set to.
        /// </summary>
        public long DataCacheSetting { get; }

        /// <summary>
        /// The size of the data cache that the cube is using now.
        /// </summary>
        public long DataCacheCurrentValue { get; }

        /// <summary>
        /// The size the index page is set to.
        /// </summary>
        public int IndexPageSetting { get; }

        /// <summary>
        /// The size of the index page that the cube is using now.
        /// </summary>
        public int IndexPageCurrentValue { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssCubeCacheSettings)} {{ {nameof(CacheMemoryLocking)} = {CacheMemoryLocking}, {nameof(IndexCacheSetting)} = {IndexCacheSetting}, {nameof(IndexCacheCurrentValue)} = {IndexCacheCurrentValue}, {nameof(DataFileCacheSetting)} = {DataFileCacheSetting}, {nameof(DataFileCacheCurrentValue)} = {DataFileCacheCurrentValue}, {nameof(DataCacheSetting)} = {DataCacheSetting}, {nameof(DataCacheCurrentValue)} = {DataCacheCurrentValue}, {nameof(IndexPageSetting)} = {IndexPageSetting}, {nameof(IndexPageCurrentValue)} = {IndexPageCurrentValue} }}";
    }
}
