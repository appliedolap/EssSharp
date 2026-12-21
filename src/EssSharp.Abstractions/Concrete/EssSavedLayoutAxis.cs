namespace EssSharp
{
    /// <summary>
    /// Where a dimension of a saved layout sits in the grid that the layout was saved from.
    /// </summary>
    public enum EssSavedLayoutAxis
    {
        /// <summary>
        /// The server did not say.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// The members of the dimension run across the top of the grid, in a row of headings.
        /// </summary>
        Column = 1,

        /// <summary>
        /// The members of the dimension run down the side of the grid, in a column of headings.
        /// </summary>
        Row = 2,

        /// <summary>
        /// The dimension is a point of view: the grid shows one member of it.
        /// </summary>
        Pov = 3
    }
}
