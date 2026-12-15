using System;

namespace EssSharp
{
    /// <summary>
    /// The statistics of an application.
    /// </summary>
    public class EssApplicationStatistics
    {
        /// <summary />
        /// <param name="startTime">When the application started.</param>
        /// <param name="elapsedTime">How long the application has been running, which is null when the server's text for it is not days, hours, minutes and seconds.</param>
        /// <param name="numberOfConnections">The number of connections to the application.</param>
        /// <param name="loadStatus">Whether the application is loaded, such as <c>Loaded</c>.</param>
        public EssApplicationStatistics( DateTime startTime, TimeSpan? elapsedTime, int numberOfConnections, string loadStatus )
        {
            StartTime           = startTime;
            ElapsedTime         = elapsedTime;
            NumberOfConnections = numberOfConnections;
            LoadStatus          = loadStatus;
        }

        /// <summary>
        /// When the application started.
        /// </summary>
        public DateTime StartTime { get; }

        /// <summary>
        /// How long the application has been running, which is null when the server's text for it is not days, hours, minutes and seconds.
        /// </summary>
        public TimeSpan? ElapsedTime { get; }

        /// <summary>
        /// The number of connections to the application.
        /// </summary>
        public int NumberOfConnections { get; }

        /// <summary>
        /// Whether the application is loaded, such as <c>Loaded</c>.
        /// </summary>
        public string LoadStatus { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssApplicationStatistics)} {{ {nameof(StartTime)} = {StartTime}, {nameof(ElapsedTime)} = {ElapsedTime}, {nameof(NumberOfConnections)} = {NumberOfConnections}, {nameof(LoadStatus)} = {LoadStatus} }}";
    }
}
