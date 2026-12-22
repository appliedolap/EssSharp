namespace EssSharp
{
    /// <summary>
    /// The settings of a handler of the diagnostic log of the server. The server gives and takes each value as text.
    /// </summary>
    public class EssLogHandlerSettings
    {
        /// <summary>
        /// The name of the handler, such as <c>serverhandler</c>.
        /// </summary>
        public string HandlerName { get; set; }

        /// <summary>
        /// How the log is rotated, such as <c>SIZEBASED</c>.
        /// </summary>
        public string LogType { get; set; }

        /// <summary>
        /// The largest size of one log file.
        /// </summary>
        public string MaxLogSize { get; set; }

        /// <summary>
        /// The largest size of all the log files together.
        /// </summary>
        public string MaxAllLogSize { get; set; }

        /// <summary>
        /// The period at which the log is rotated.
        /// </summary>
        public string RotationPeriod { get; set; }

        /// <summary>
        /// A rotation period that is not one of the periods of <see cref="RotationPeriod"/>.
        /// </summary>
        public string RotationPeriodCustom { get; set; }

        /// <summary>
        /// The period for which log files are kept.
        /// </summary>
        public string RetentionPeriod { get; set; }

        /// <summary>
        /// A retention period that is not one of the periods of <see cref="RetentionPeriod"/>.
        /// </summary>
        public string RetentionPeriodCustom { get; set; }

        /// <inheritdoc />
        public override string ToString() => $"{nameof(EssLogHandlerSettings)} {{ {nameof(HandlerName)} = {HandlerName}, {nameof(LogType)} = {LogType} }}";
    }
}
