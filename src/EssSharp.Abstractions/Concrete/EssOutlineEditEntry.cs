namespace EssSharp
{
    /// <summary>
    /// One thing the backend said about an outline edit: what it did, what it skipped, or what it could not do.
    /// </summary>
    public class EssOutlineEditEntry
    {
        /// <summary />
        /// <param name="severity">How serious the entry is.</param>
        /// <param name="number">The backend's number for the message, or null when it gives none.</param>
        /// <param name="text">What the backend said.</param>
        public EssOutlineEditEntry( EssOutlineEditSeverity severity, int? number, string text )
        {
            Severity = severity;
            Number   = number;
            Text     = text ?? string.Empty;
        }

        /// <summary>
        /// How serious the entry is.
        /// </summary>
        public EssOutlineEditSeverity Severity { get; }

        /// <summary>
        /// The backend's number for the message, or null when it gives none.
        /// </summary>
        public int? Number { get; }

        /// <summary>
        /// What the backend said.
        /// </summary>
        public string Text { get; }

        /// <inheritdoc />
        public override string ToString()
        {
            var label = Severity switch
            {
                EssOutlineEditSeverity.Information => @"Info",
                EssOutlineEditSeverity.Warning     => @"Warn",
                _                                  => @"Error"
            };

            return Number is { } number ? $"{label}[{number}]: {Text}" : $"{label}: {Text}";
        }
    }
}
