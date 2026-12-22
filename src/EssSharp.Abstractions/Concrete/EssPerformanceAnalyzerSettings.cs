namespace EssSharp
{
    /// <summary>
    /// The settings of Performance Analyzer, which records how the server is used in data files.
    /// </summary>
    public class EssPerformanceAnalyzerSettings
    {
        /// <summary>
        /// Whether Performance Analyzer records. It has to be set, to true or false, to change the settings.
        /// </summary>
        public bool? Enabled { get; set; }

        /// <summary>
        /// The interval at which data files are written, as the server counts it. An interval of 0 is not sent.
        /// </summary>
        public long Interval { get; set; }

        /// <summary>
        /// The most data files that are kept. A count of 0 is not sent.
        /// </summary>
        public long MaxFileCount { get; set; }

        /// <inheritdoc />
        public override string ToString() => $"{nameof(EssPerformanceAnalyzerSettings)} {{ {nameof(Enabled)} = {Enabled}, {nameof(Interval)} = {Interval}, {nameof(MaxFileCount)} = {MaxFileCount} }}";
    }
}
