namespace EssSharp
{
    /// <summary>
    /// What the server says is wrong with the definition of a partition that it validated.
    /// </summary>
    public class EssPartitionValidationMessage
    {
        /// <summary />
        /// <param name="message">The text of the message.</param>
        /// <param name="isAtSource">Whether the message is about the source of the partition.</param>
        /// <param name="errorType">The number that the server gives the kind of the problem.</param>
        /// <param name="lineNumber">The line that the server gives for the problem, which numbers the area it is about from 1.</param>
        /// <param name="overlapNumber">The number that the server gives for an overlap of areas.</param>
        public EssPartitionValidationMessage( string message, bool isAtSource, int errorType, int lineNumber, int overlapNumber )
        {
            Message       = message;
            IsAtSource    = isAtSource;
            ErrorType     = errorType;
            LineNumber    = lineNumber;
            OverlapNumber = overlapNumber;
        }

        /// <summary>
        /// The text of the message.
        /// </summary>
        public string Message { get; }

        /// <summary>
        /// Whether the message is about the source of the partition, as the server marks it.
        /// </summary>
        public bool IsAtSource { get; }

        /// <summary>
        /// The number that the server gives the kind of the problem, such as 1 for a member that it cannot read, 5 for areas that overlap and
        /// 6 for areas that do not have the same number of cells.
        /// </summary>
        public int ErrorType { get; }

        /// <summary>
        /// The line that the server gives for the problem, which numbers the area it is about from 1.
        /// </summary>
        public int LineNumber { get; }

        /// <summary>
        /// The number that the server gives for an overlap of areas.
        /// </summary>
        public int OverlapNumber { get; }

        /// <inheritdoc />
        public override string ToString() => $"{nameof(EssPartitionValidationMessage)} {{ {nameof(Message)} = {Message}, {nameof(ErrorType)} = {ErrorType} }}";
    }
}
