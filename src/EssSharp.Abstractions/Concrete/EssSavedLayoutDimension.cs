namespace EssSharp
{
    /// <summary>
    /// Says where a dimension sits in a saved layout: on which axis of the grid, and at which place among the dimensions of that axis.
    /// </summary>
    public class EssSavedLayoutDimension
    {
        /// <summary>
        /// The name of the dimension.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// The name that the grid shows for the dimension, or null if the layout has none.
        /// </summary>
        public string DisplayName { get; set; }

        /// <summary>
        /// The axis of the grid that the dimension is on.
        /// </summary>
        public EssSavedLayoutAxis Axis { get; set; }

        /// <summary>
        /// The place of the dimension among the dimensions of its axis, from 0 for the outermost.
        /// </summary>
        public int Position { get; set; }

        /// <summary>
        /// The page of the grid that the dimension is on.
        /// </summary>
        public int Page { get; set; }

        /// <summary>
        /// Whether the dimension is hidden.
        /// </summary>
        public bool Hidden { get; set; }

        /// <summary>
        /// Whether the dimension is expanded.
        /// </summary>
        public bool Expanded { get; set; }
    }
}
