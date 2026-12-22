namespace EssSharp
{
    /// <summary>
    /// What a data load buffer of an aggregate storage cube does with more than one value for the same cell.
    /// </summary>
    public enum EssLoadBufferDuplicates
    {
        /// <summary>
        /// The values are added together.
        /// </summary>
        Add = 0,

        /// <summary>
        /// The values are assumed to be equal.
        /// </summary>
        AssumeEqual = 1,

        /// <summary>
        /// The last value is used.
        /// </summary>
        UseLast = 2
    }
}
