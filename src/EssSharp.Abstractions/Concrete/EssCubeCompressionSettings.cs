namespace EssSharp
{
    /// <summary>
    /// The compression of one dimension of an aggregate storage cube.
    /// </summary>
    public class EssCubeCompressionSettings
    {
        /// <summary />
        /// <param name="dimensionName">The name of the dimension.</param>
        /// <param name="isCompressionDimension">Whether the dimension is the cube's compression dimension.</param>
        /// <param name="storedLevel0Members">The number of level 0 members of the dimension that are stored.</param>
        /// <param name="averageBundleFill">The average bundle fill of the dimension.</param>
        /// <param name="averageValueLength">The average length of a value of the dimension.</param>
        /// <param name="level0Megabytes">The size of the dimension's level 0 data, in megabytes.</param>
        public EssCubeCompressionSettings(
            string dimensionName,
            bool isCompressionDimension,
            double storedLevel0Members,
            double averageBundleFill,
            double averageValueLength,
            double level0Megabytes
        )
        {
            DimensionName          = dimensionName;
            IsCompressionDimension = isCompressionDimension;
            StoredLevel0Members    = storedLevel0Members;
            AverageBundleFill      = averageBundleFill;
            AverageValueLength     = averageValueLength;
            Level0Megabytes        = level0Megabytes;
        }

        /// <summary>
        /// The name of the dimension.
        /// </summary>
        public string DimensionName { get; }

        /// <summary>
        /// Whether the dimension is the cube's compression dimension.
        /// </summary>
        public bool IsCompressionDimension { get; }

        /// <summary>
        /// The number of level 0 members of the dimension that are stored.
        /// </summary>
        public double StoredLevel0Members { get; }

        /// <summary>
        /// The average bundle fill of the dimension.
        /// </summary>
        public double AverageBundleFill { get; }

        /// <summary>
        /// The average length of a value of the dimension.
        /// </summary>
        public double AverageValueLength { get; }

        /// <summary>
        /// The size of the dimension's level 0 data, in megabytes.
        /// </summary>
        public double Level0Megabytes { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssCubeCompressionSettings)} {{ {nameof(DimensionName)} = {DimensionName}, {nameof(IsCompressionDimension)} = {IsCompressionDimension}, {nameof(StoredLevel0Members)} = {StoredLevel0Members}, {nameof(AverageBundleFill)} = {AverageBundleFill}, {nameof(AverageValueLength)} = {AverageValueLength}, {nameof(Level0Megabytes)} = {Level0Megabytes} }}";
    }
}
