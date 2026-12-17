using System;

namespace EssSharp
{
    /// <summary>
    /// The general statistics of a cube.
    /// </summary>
    public class EssCubeGeneralStatistics
    {
        /// <summary />
        /// <param name="startTime">When the cube started.</param>
        /// <param name="elapsedTime">How long the cube has been running, which is null when the server's text for it is not days, hours, minutes and seconds.</param>
        /// <param name="numberOfConnections">The number of connections to the cube.</param>
        /// <param name="numberOfDimensions">The number of dimensions the cube has.</param>
        /// <param name="loadStatus">Whether the cube is loaded, such as <c>Loaded</c> or <c>Not loaded</c>.</param>
        public EssCubeGeneralStatistics(
            DateTime startTime,
            TimeSpan? elapsedTime,
            int numberOfConnections,
            int numberOfDimensions,
            string loadStatus
        )
        {
            StartTime           = startTime;
            ElapsedTime         = elapsedTime;
            NumberOfConnections = numberOfConnections;
            NumberOfDimensions  = numberOfDimensions;
            LoadStatus          = loadStatus;
        }

        /// <summary>
        /// When the cube started.
        /// </summary>
        public DateTime StartTime { get; }

        /// <summary>
        /// How long the cube has been running, which is null when the server's text for it is not days, hours, minutes and seconds.
        /// </summary>
        public TimeSpan? ElapsedTime { get; }

        /// <summary>
        /// The number of connections to the cube.
        /// </summary>
        public int NumberOfConnections { get; }

        /// <summary>
        /// The number of dimensions the cube has.
        /// </summary>
        public int NumberOfDimensions { get; }

        /// <summary>
        /// Whether the cube is loaded, such as <c>Loaded</c> or <c>Not loaded</c>.
        /// </summary>
        public string LoadStatus { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssCubeGeneralStatistics)} {{ {nameof(StartTime)} = {StartTime}, {nameof(ElapsedTime)} = {ElapsedTime}, {nameof(NumberOfConnections)} = {NumberOfConnections}, {nameof(NumberOfDimensions)} = {NumberOfDimensions}, {nameof(LoadStatus)} = {LoadStatus} }}";
    }
}
