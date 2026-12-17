namespace EssSharp
{
    /// <summary>
    /// The general settings of a cube.
    /// </summary>
    public class EssCubeGeneralSettings
    {
        /// <summary />
        /// <param name="description">The description of the cube.</param>
        /// <param name="queryTracking">Whether query tracking is on for the cube.</param>
        public EssCubeGeneralSettings( string description, bool queryTracking )
        {
            Description   = description;
            QueryTracking = queryTracking;
        }

        /// <summary>
        /// The description of the cube.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Whether query tracking is on for the cube.
        /// </summary>
        public bool QueryTracking { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssCubeGeneralSettings)} {{ {nameof(Description)} = {Description}, {nameof(QueryTracking)} = {QueryTracking} }}";
    }
}
