using System.Collections.Generic;

namespace EssSharp
{
    /// <summary>
    /// How a cube stores its data. The values that belong to the other storage type are zero.
    /// </summary>
    public class EssCubeStorageStatistics
    {
        /// <summary />
        /// <param name="dimensions">The dimensions of the cube, which an aggregate storage cube lists and a block storage cube does not.</param>
        /// <param name="maxKeyLengthBits">The maximum length of a key, in bits.</param>
        /// <param name="maxKeyLengthBytes">The maximum length of a key, in bytes.</param>
        /// <param name="numberOfInputLevelCells">The number of input level cells.</param>
        /// <param name="numberOfIncrementalDataSlices">The number of incremental data slices.</param>
        /// <param name="numberOfIncrementalInputCells">The number of incremental input cells.</param>
        /// <param name="numberOfAggregateViews">The number of aggregate views.</param>
        /// <param name="numberOfAggregateCells">The number of aggregate cells.</param>
        /// <param name="numberOfIncrementalAggregateCells">The number of incremental aggregate cells.</param>
        /// <param name="costOfQueryingIncrementalData">The cost of querying the incremental data.</param>
        /// <param name="inputLevelDataSize">The size of the input level data.</param>
        /// <param name="aggregateDataSize">The size of the aggregate data.</param>
        /// <param name="numberOfExistingBlocks">The number of blocks that exist.</param>
        /// <param name="blockSize">The size of a block.</param>
        /// <param name="potentialNumberOfBlocks">The number of blocks that could exist.</param>
        /// <param name="existingLevelZeroBlocks">The number of level 0 blocks that exist.</param>
        /// <param name="existingUpperLevelBlocks">The number of upper level blocks that exist.</param>
        /// <param name="blockDensity">The block density.</param>
        /// <param name="percentageOfMaximumBlocksExisting">The percentage of the potential number of blocks that exist.</param>
        /// <param name="compressionRatio">The compression ratio.</param>
        /// <param name="averageClusteringRatio">The average clustering ratio.</param>
        /// <param name="pageFileSize">The size of the page file.</param>
        /// <param name="indexFileSize">The size of the index file.</param>
        public EssCubeStorageStatistics(
            IReadOnlyList<EssCubeStatisticsDimension> dimensions,
            int maxKeyLengthBits,
            int maxKeyLengthBytes,
            int numberOfInputLevelCells,
            int numberOfIncrementalDataSlices,
            int numberOfIncrementalInputCells,
            int numberOfAggregateViews,
            int numberOfAggregateCells,
            int numberOfIncrementalAggregateCells,
            double costOfQueryingIncrementalData,
            int inputLevelDataSize,
            int aggregateDataSize,
            double numberOfExistingBlocks,
            int blockSize,
            double potentialNumberOfBlocks,
            double existingLevelZeroBlocks,
            double existingUpperLevelBlocks,
            double blockDensity,
            double percentageOfMaximumBlocksExisting,
            double compressionRatio,
            double averageClusteringRatio,
            long pageFileSize,
            long indexFileSize
        )
        {
            Dimensions                        = dimensions;
            MaxKeyLengthBits                  = maxKeyLengthBits;
            MaxKeyLengthBytes                 = maxKeyLengthBytes;
            NumberOfInputLevelCells           = numberOfInputLevelCells;
            NumberOfIncrementalDataSlices     = numberOfIncrementalDataSlices;
            NumberOfIncrementalInputCells     = numberOfIncrementalInputCells;
            NumberOfAggregateViews            = numberOfAggregateViews;
            NumberOfAggregateCells            = numberOfAggregateCells;
            NumberOfIncrementalAggregateCells = numberOfIncrementalAggregateCells;
            CostOfQueryingIncrementalData     = costOfQueryingIncrementalData;
            InputLevelDataSize                = inputLevelDataSize;
            AggregateDataSize                 = aggregateDataSize;
            NumberOfExistingBlocks            = numberOfExistingBlocks;
            BlockSize                         = blockSize;
            PotentialNumberOfBlocks           = potentialNumberOfBlocks;
            ExistingLevelZeroBlocks           = existingLevelZeroBlocks;
            ExistingUpperLevelBlocks          = existingUpperLevelBlocks;
            BlockDensity                      = blockDensity;
            PercentageOfMaximumBlocksExisting = percentageOfMaximumBlocksExisting;
            CompressionRatio                  = compressionRatio;
            AverageClusteringRatio            = averageClusteringRatio;
            PageFileSize                      = pageFileSize;
            IndexFileSize                     = indexFileSize;
        }

        /// <summary>
        /// The dimensions of the cube, which an aggregate storage cube lists and a block storage cube does not.
        /// </summary>
        public IReadOnlyList<EssCubeStatisticsDimension> Dimensions { get; }

        /// <summary>
        /// The maximum length of a key, in bits.
        /// </summary>
        public int MaxKeyLengthBits { get; }

        /// <summary>
        /// The maximum length of a key, in bytes.
        /// </summary>
        public int MaxKeyLengthBytes { get; }

        /// <summary>
        /// The number of input level cells.
        /// </summary>
        public int NumberOfInputLevelCells { get; }

        /// <summary>
        /// The number of incremental data slices.
        /// </summary>
        public int NumberOfIncrementalDataSlices { get; }

        /// <summary>
        /// The number of incremental input cells.
        /// </summary>
        public int NumberOfIncrementalInputCells { get; }

        /// <summary>
        /// The number of aggregate views.
        /// </summary>
        public int NumberOfAggregateViews { get; }

        /// <summary>
        /// The number of aggregate cells.
        /// </summary>
        public int NumberOfAggregateCells { get; }

        /// <summary>
        /// The number of incremental aggregate cells.
        /// </summary>
        public int NumberOfIncrementalAggregateCells { get; }

        /// <summary>
        /// The cost of querying the incremental data.
        /// </summary>
        public double CostOfQueryingIncrementalData { get; }

        /// <summary>
        /// The size of the input level data.
        /// </summary>
        public int InputLevelDataSize { get; }

        /// <summary>
        /// The size of the aggregate data.
        /// </summary>
        public int AggregateDataSize { get; }

        /// <summary>
        /// The number of blocks that exist.
        /// </summary>
        public double NumberOfExistingBlocks { get; }

        /// <summary>
        /// The size of a block.
        /// </summary>
        public int BlockSize { get; }

        /// <summary>
        /// The number of blocks that could exist.
        /// </summary>
        public double PotentialNumberOfBlocks { get; }

        /// <summary>
        /// The number of level 0 blocks that exist.
        /// </summary>
        public double ExistingLevelZeroBlocks { get; }

        /// <summary>
        /// The number of upper level blocks that exist.
        /// </summary>
        public double ExistingUpperLevelBlocks { get; }

        /// <summary>
        /// The block density.
        /// </summary>
        public double BlockDensity { get; }

        /// <summary>
        /// The percentage of the potential number of blocks that exist.
        /// </summary>
        public double PercentageOfMaximumBlocksExisting { get; }

        /// <summary>
        /// The compression ratio.
        /// </summary>
        public double CompressionRatio { get; }

        /// <summary>
        /// The average clustering ratio.
        /// </summary>
        public double AverageClusteringRatio { get; }

        /// <summary>
        /// The size of the page file.
        /// </summary>
        public long PageFileSize { get; }

        /// <summary>
        /// The size of the index file.
        /// </summary>
        public long IndexFileSize { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssCubeStorageStatistics)} {{ {nameof(Dimensions)} = {(Dimensions is null ? "null" : $"[{string.Join(", ", Dimensions)}]")}, {nameof(MaxKeyLengthBits)} = {MaxKeyLengthBits}, {nameof(MaxKeyLengthBytes)} = {MaxKeyLengthBytes}, {nameof(NumberOfInputLevelCells)} = {NumberOfInputLevelCells}, {nameof(NumberOfIncrementalDataSlices)} = {NumberOfIncrementalDataSlices}, {nameof(NumberOfIncrementalInputCells)} = {NumberOfIncrementalInputCells}, {nameof(NumberOfAggregateViews)} = {NumberOfAggregateViews}, {nameof(NumberOfAggregateCells)} = {NumberOfAggregateCells}, {nameof(NumberOfIncrementalAggregateCells)} = {NumberOfIncrementalAggregateCells}, {nameof(CostOfQueryingIncrementalData)} = {CostOfQueryingIncrementalData}, {nameof(InputLevelDataSize)} = {InputLevelDataSize}, {nameof(AggregateDataSize)} = {AggregateDataSize}, {nameof(NumberOfExistingBlocks)} = {NumberOfExistingBlocks}, {nameof(BlockSize)} = {BlockSize}, {nameof(PotentialNumberOfBlocks)} = {PotentialNumberOfBlocks}, {nameof(ExistingLevelZeroBlocks)} = {ExistingLevelZeroBlocks}, {nameof(ExistingUpperLevelBlocks)} = {ExistingUpperLevelBlocks}, {nameof(BlockDensity)} = {BlockDensity}, {nameof(PercentageOfMaximumBlocksExisting)} = {PercentageOfMaximumBlocksExisting}, {nameof(CompressionRatio)} = {CompressionRatio}, {nameof(AverageClusteringRatio)} = {AverageClusteringRatio}, {nameof(PageFileSize)} = {PageFileSize}, {nameof(IndexFileSize)} = {IndexFileSize} }}";
    }
}
