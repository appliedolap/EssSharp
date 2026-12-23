namespace EssSharp
{
    /// <summary>
    /// The statistics of a cube.
    /// </summary>
    public class EssCubeStatistics
    {
        /// <summary />
        /// <param name="general">The general statistics of the cube.</param>
        /// <param name="storage">How the cube stores its data. Null if the server's answer leaves it out.</param>
        /// <param name="runtime">How the cube has been running. Null if the server's answer leaves it out.</param>
        public EssCubeStatistics( EssCubeGeneralStatistics general, EssCubeStorageStatistics storage, EssCubeRuntimeStatistics runtime )
        {
            General = general;
            Storage = storage;
            Runtime = runtime;
        }

        /// <summary>
        /// The general statistics of the cube.
        /// </summary>
        public EssCubeGeneralStatistics General { get; }

        /// <summary>
        /// How the cube stores its data. Null if the server's answer leaves it out.
        /// </summary>
        public EssCubeStorageStatistics Storage { get; }

        /// <summary>
        /// How the cube has been running. Null if the server's answer leaves it out.
        /// </summary>
        public EssCubeRuntimeStatistics Runtime { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssCubeStatistics)} {{ {nameof(General)} = {General}, {nameof(Storage)} = {Storage}, {nameof(Runtime)} = {Runtime} }}";
    }
}
