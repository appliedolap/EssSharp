using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using EssSharp.Model;

namespace EssSharp
{
    /// <summary>
    /// Conversions from the settings and statistics API models to EssSharp's types.
    /// </summary>
    internal static class SettingsExtensions
    {
        #region Cube Settings

        internal static EssCubeSettings ToEssSharp( this SettingsList settings ) => new EssCubeSettings(
                general:      settings.General.ToEssSharp(),
                startup:      settings.Startup?.ToEssSharp(),
                calculation:  settings.Calculation?.ToEssSharp(),
                buffers:      settings.Buffers?.ToEssSharp(),
                caches:       settings.Caches?.ToEssSharp(),
                transactions: settings.Transactions?.ToEssSharp(),
                compression:  settings.Compression?.Where(entry => entry is not null).Select(entry => entry.ToEssSharp()).ToList());

        internal static EssCubeGeneralSettings ToEssSharp( this GeneralSettings general ) => new EssCubeGeneralSettings(
                description: general.Description,
                queryTracking: general.QueryTracking);

        internal static EssCubeStartupSettings ToEssSharp( this StartupSettings startup ) => new EssCubeStartupSettings(
                allowUsersToStartCube: startup.AllowUsersToStartDatabase,
                startCubeWhenApplicationStarts: startup.StartDatabaseWhenApplicationStarts);

        internal static EssCubeCalculationSettings ToEssSharp( this CalculationSettings calculation ) => new EssCubeCalculationSettings(
                aggregateMissingValues: calculation.AggregateMissingValues,
                createBlocksOnEquations: calculation.CreateBlocksOnEquations,
                twoPassCalculation: calculation.TwoPassCalculation);

        internal static EssCubeBufferSettings ToEssSharp( this BufferSettings buffers ) => new EssCubeBufferSettings(
                dataRetrievalBufferSize: buffers.DataRetrievalBufferSize,
                dataRetrievalSortBufferSize: buffers.DataRetrievalSortBufferSize);

        internal static EssCubeCacheSettings ToEssSharp( this CacheSettings caches ) => new EssCubeCacheSettings(
                cacheMemoryLocking: caches.CacheMemoryLocking,
                indexCacheSetting: caches.IndexCacheSetting,
                indexCacheCurrentValue: caches.IndexCacheCurrentValue,
                dataFileCacheSetting: caches.DataFileCacheSetting,
                dataFileCacheCurrentValue: caches.DataFileCacheCurrentValue,
                dataCacheSetting: caches.DataCacheSetting,
                dataCacheCurrentValue: caches.DataCacheCurrentValue,
                indexPageSetting: caches.IndexPageSetting,
                indexPageCurrentValue: caches.IndexPageCurrentValue);

        internal static EssCubeTransactionSettings ToEssSharp( this TransactionSettings transactions ) => new EssCubeTransactionSettings(
                committedAccess: transactions.CommittedAccess,
                concurrencyWaitSeconds: transactions.ConcurrencyWaitSeconds,
                concurrencyPreImageAccess: transactions.ConcurrencyPreImageAccess,
                commitBlocks: transactions.CommitBlocks,
                commitRows: transactions.CommitRows);

        internal static EssCubeCompressionSettings ToEssSharp( this CompressionSettings compression ) => new EssCubeCompressionSettings(
                dimensionName: compression.DimensionName,
                isCompressionDimension: compression.IsCompression,
                storedLevel0Members: compression.StoredLevel0Members,
                averageBundleFill: compression.AverageBundleFill,
                averageValueLength: compression.AverageValueLength,
                level0Megabytes: compression.Level0MB);

        internal static EssCubeCompressionSettings ToEssSharp( this EssbaseASODbCompression compression ) => new EssCubeCompressionSettings(
                dimensionName: compression.DimensionName,
                isCompressionDimension: compression.IsCompression,
                storedLevel0Members: compression.StoredLevel0Members,
                averageBundleFill: compression.AverageBundleFill,
                averageValueLength: compression.AverageValueLength,
                level0Megabytes: compression.Level0MB);

        internal static EssCubeCompressionInfo ToEssSharp( this CompressionInfoOutput info ) => new EssCubeCompressionInfo(
                message:    string.IsNullOrEmpty(info.Message) ? null : info.Message,
                dimensions: info.CompressionInfo?.Where(entry => entry is not null).Select(entry => entry.ToEssSharp()).ToList() ?? new List<EssCubeCompressionSettings>());

        internal static EssOutlineAttributeSettings ToEssSharp( this AttributeOutlineSettings attributes ) => new EssOutlineAttributeSettings(
                prefixSuffixValue: attributes.PrefixSuffixValue,
                prefixSuffixSeparator: attributes.PrefixSuffixSeparator,
                prefixSuffixFormat: attributes.PrefixSuffixFormat,
                trueMemberName: attributes.TrueMemberName,
                falseMemberName: attributes.FalseMemberName,
                dateMemberNames: attributes.DateMemberNames,
                numericRangesRepresent: attributes.NumericRangesRepresent,
                calcDimensionName: attributes.CalcDimensionName,
                calcSumMember: attributes.CalcSumMember,
                calcCountMember: attributes.CalcCountMember,
                calcMinimumMember: attributes.CalcMinimumMember,
                calcMaximumMember: attributes.CalcMaximumMember,
                calcAverageMember: attributes.CalcAverageMember);

        internal static EssOutlineDateFormat ToEssSharp( this OutlineDateFormat format ) => new EssOutlineDateFormat(
                format: format.Name,
                example: format.Value);


        #endregion

        #region Cube Statistics

        internal static EssCubeStatistics ToEssSharp( this StatisticsList statistics ) => new EssCubeStatistics(
                general: statistics.General.ToEssSharp(),
                storage: statistics.Storage?.ToEssSharp(),
                runtime: statistics.Runtime?.ToEssSharp());

        internal static EssCubeGeneralStatistics ToEssSharp( this GeneralStatistics general ) => new EssCubeGeneralStatistics(
                startTime:           general.DatabaseStartTime.ToDateTime(),
                elapsedTime:         general.DatabaseElapsedTime.ToElapsedTime(),
                numberOfConnections: general.NumberOfConnections,
                numberOfDimensions:  general.NumberOfDimensions,
                loadStatus:          general.LoadStatus);

        internal static EssCubeStatisticsDimension ToEssSharp( this StatisticsDimensions dimension ) => new EssCubeStatisticsDimension(
                name: dimension.Name,
                levels: dimension.Levels,
                bits: dimension.Bits);

        internal static EssCubeStorageStatistics ToEssSharp( this StorageStatistics storage ) => new EssCubeStorageStatistics(
                dimensions: storage.Dimensions?.Where(entry => entry is not null).Select(entry => entry.ToEssSharp()).ToList() ?? new List<EssCubeStatisticsDimension>(),
                maxKeyLengthBits: storage.MaxKeyLengthBits,
                maxKeyLengthBytes: storage.MaxKeyLengthBytes,
                numberOfInputLevelCells: storage.NumberOfInputLevelCells,
                numberOfIncrementalDataSlices: storage.NumberOfIncrementalDataSlices,
                numberOfIncrementalInputCells: storage.NumberOfIncrementalInputCells,
                numberOfAggregateViews: storage.NumberOfAggregateViews,
                numberOfAggregateCells: storage.NumberOfAggregateCells,
                numberOfIncrementalAggregateCells: storage.NumberOfIncrementalAggregateCells,
                costOfQueryingIncrementalData: storage.CostOfQueryingIncrementalData,
                inputLevelDataSize: storage.InputLevelDataSize,
                aggregateDataSize: storage.AggregateDataSize,
                numberOfExistingBlocks: storage.NumberOfExistingBlocks,
                blockSize: storage.BlockSize,
                potentialNumberOfBlocks: storage.PotentialNumberOfBlocks,
                existingLevelZeroBlocks: storage.ExistingLevelZeroBlocks,
                existingUpperLevelBlocks: storage.ExistingUpperLevelBlocks,
                blockDensity: storage.BlockDensity,
                percentageOfMaximumBlocksExisting: storage.PercentageOfMaximumBlocksExisting,
                compressionRatio: storage.CompressionRatio,
                averageClusteringRatio: storage.AverageClusteringRatio,
                pageFileSize: storage.PageFileSize,
                indexFileSize: storage.IndexFileSize);

        internal static EssCubeRuntimeStatistics ToEssSharp( this RuntimeStatistics runtime ) => new EssCubeRuntimeStatistics(
                cacheHitRatio: runtime.CacheHitRatio,
                currentCacheSize: runtime.CurrentCacheSize,
                currentCacheSizeLimit: runtime.CurrentCacheSizeLimit,
                pageReadsSinceLastStartup: runtime.PageReadsSinceLastStartup,
                pageWritesSinceLastStartup: runtime.PageWritesSinceLastStartup,
                pageSize: runtime.PageSize,
                diskSpaceAllocatedForData: runtime.DiskSpaceAllocatedForData,
                diskSpaceUsedByData: runtime.DiskSpaceUsedByData,
                temporaryDiskSpaceAllocated: runtime.TemporaryDiskSpaceAllocated,
                temporaryDiskSpaceUsed: runtime.TemporaryDiskSpaceUsed,
                hitRatioOnIndexCache: runtime.HitRatioOnIndexCache,
                hitRatioOnDataCache: runtime.HitRatioOnDataCache,
                numberOfIndexPageReads: runtime.NumberOfIndexPageReads,
                numberOfIndexPageWrites: runtime.NumberOfIndexPageWrites,
                numberOfDataBlockReads: runtime.NumberOfDataBlockReads,
                numberOfDataBlockWrites: runtime.NumberOfDataBlockWrites,
                hitRatioOnDataFileCache: runtime.HitRatioOnDataFileCache);


        #endregion

        #region Application Settings and Statistics

        internal static EssApplicationSettings ToEssSharp( this AppSettingsList settings ) => new EssApplicationSettings(
                general:  settings.General.ToEssSharp(),
                startup:  settings.Startup?.ToEssSharp(),
                security: settings.Security?.ToEssSharp());

        internal static EssApplicationGeneralSettings ToEssSharp( this AppGeneralSettings general ) => new EssApplicationGeneralSettings(
                description: general.Description,
                logLevel: general.LogLevelAsString,
                timeoutOnDataBlockLocks: general.TimeoutOnDataBlockLocks,
                maxAttachmentFileSizeInKbs: general.MaxAttachmentFileSizeInKbs,
                pendingCacheSizeLimitInMbs: general.PendingCacheSizeLimitInMbs);

        internal static EssApplicationStartupSettings ToEssSharp( this AppStartupSettings startup ) => new EssApplicationStartupSettings(
                allowUsersToStartApplication: startup.AllowUsersToStartApplication,
                startApplicationWhenServerStarts: startup.StartApplicationWhenServerStarts);

        internal static EssApplicationSecuritySettings ToEssSharp( this AppSecuritySettings security ) => new EssApplicationSecuritySettings(
                allowCommands: security.AllowCommands,
                allowConnects: security.AllowConnects,
                allowUpdates: security.AllowUpdates);

        internal static EssApplicationStatistics ToEssSharp( this ApplicationStatistics statistics ) => new EssApplicationStatistics(
                startTime:           statistics.ApplicationStartTime.ToDateTime(),
                elapsedTime:         statistics.ApplicationElapsedTime.ToElapsedTime(),
                numberOfConnections: statistics.NumberOfConnections,
                loadStatus:          statistics.LoadStatus);

        #endregion

        #region Private Methods

        /// <summary>
        /// Returns the time of the given number of milliseconds after the Unix epoch, the way the server gives the time a cube or an
        /// application started.
        /// </summary>
        private static DateTime ToDateTime( this long milliseconds ) => DateTimeOffset.FromUnixTimeMilliseconds(milliseconds).DateTime;

        /// <summary>
        /// Returns the time that the server writes as days, hours, minutes and seconds separated by colons, as in <c>0:1:28:10</c>, or
        /// null when the text is not in that form.
        /// </summary>
        private static TimeSpan? ToElapsedTime( this string text )
        {
            var parts = text?.Split(':');

            if ( parts is not { Length: 4 } )
                return null;

            var values = new int[4];

            for ( var i = 0; i < values.Length; i++ )
            {
                if ( !int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out values[i]) )
                    return null;
            }

            try { return new TimeSpan(values[0], values[1], values[2], values[3]); }
            catch ( ArgumentOutOfRangeException ) { return null; }
        }

        #endregion

        #region Updates

        /// <summary>
        /// Returns the patch that replaces the value of each setting, in the order given, with the operation that the server does to settings.
        /// </summary>
        /// <param name="changes">The path of each setting, and its new value.</param>
        /// <exception cref="ArgumentNullException">The changes are null.</exception>
        /// <exception cref="ArgumentException">There are no changes, a path is empty or blank, or a value is null.</exception>
        internal static List<PatchElement> ToPatch( this IEnumerable<KeyValuePair<string, object>> changes )
        {
            if ( changes is null )
                throw new ArgumentNullException(nameof(changes), "Changes are required to update settings.");

            var patch = new List<PatchElement>();

            foreach ( var change in changes )
            {
                if ( string.IsNullOrWhiteSpace(change.Key) )
                    throw new ArgumentException("A path is required to change a setting.", nameof(changes));

                // The server takes a change with no value for no change, and answers that it has made it.
                if ( change.Value is null )
                    throw new ArgumentException($@"A value is required to change the setting ""{change.Key}"", as the server would take a change with none for no change.", nameof(changes));

                patch.Add(new PatchElement(op: "replace", path: change.Key, value: change.Value));
            }

            if ( patch.Count == 0 )
                throw new ArgumentException("At least one change is required to update settings.", nameof(changes));

            return patch;
        }

        #endregion
    }
}
