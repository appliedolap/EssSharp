namespace EssSharp
{
    /// <summary>
    /// How a block storage cube calculates.
    /// </summary>
    public class EssCubeCalculationSettings
    {
        /// <summary />
        /// <param name="aggregateMissingValues">Whether a calculation aggregates missing values.</param>
        /// <param name="createBlocksOnEquations">Whether a calculation creates blocks on equations.</param>
        /// <param name="twoPassCalculation">Whether two-pass calculation is on.</param>
        public EssCubeCalculationSettings( bool aggregateMissingValues, bool createBlocksOnEquations, bool twoPassCalculation )
        {
            AggregateMissingValues  = aggregateMissingValues;
            CreateBlocksOnEquations = createBlocksOnEquations;
            TwoPassCalculation      = twoPassCalculation;
        }

        /// <summary>
        /// Whether a calculation aggregates missing values.
        /// </summary>
        public bool AggregateMissingValues { get; }

        /// <summary>
        /// Whether a calculation creates blocks on equations.
        /// </summary>
        public bool CreateBlocksOnEquations { get; }

        /// <summary>
        /// Whether two-pass calculation is on.
        /// </summary>
        public bool TwoPassCalculation { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssCubeCalculationSettings)} {{ {nameof(AggregateMissingValues)} = {AggregateMissingValues}, {nameof(CreateBlocksOnEquations)} = {CreateBlocksOnEquations}, {nameof(TwoPassCalculation)} = {TwoPassCalculation} }}";
    }
}
