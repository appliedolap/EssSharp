namespace EssSharp
{
    /// <summary>
    /// Which values a data load buffer of an aggregate storage cube leaves out.
    /// </summary>
    public enum EssLoadBufferIgnore
    {
        /// <summary>
        /// No values are left out.
        /// </summary>
        None = 0,

        /// <summary>
        /// Missing values are left out.
        /// </summary>
        MissingValues = 1,

        /// <summary>
        /// Zero values are left out.
        /// </summary>
        ZeroValues = 2,

        /// <summary>
        /// Missing values and zero values are left out.
        /// </summary>
        MissingAndZeroValues = 3
    }
}
