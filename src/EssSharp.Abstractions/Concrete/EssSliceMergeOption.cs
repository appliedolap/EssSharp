namespace EssSharp
{
    /// <summary>
    /// Which data slices of an aggregate storage cube <see cref="IEssCube.MergeDataSlices(EssSliceMergeOption)"/> merges.
    /// </summary>
    public enum EssSliceMergeOption
    {
        /// <summary>
        /// All the incremental slices are merged into the main slice.
        /// </summary>
        All = 0,

        /// <summary>
        /// The incremental slices are merged with each other into one incremental slice, and the main slice is left as it is.
        /// </summary>
        Incremental = 1
    }
}
