using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace EssSharp
{
    /// <summary>
    /// The <see cref="EssOutlineEditResult"/> of a batch outline edit, read from the log the Essbase REST server writes for it.
    /// </summary>
    /// <remarks>
    /// The server writes one entry to a line, as a label, a message number in brackets, and the text: <c>Warn[1370101]: ...</c>.
    /// The labels seen are <c>Info</c>, <c>Warn</c> and <c>Error</c>. A line with any other label is read as an error, so that a
    /// failure written under a label that is not known cannot be returned as a success. The log ends with the totals of the
    /// members it added, updated, and deleted. A log that does not read this way gives no entries and no totals, and never throws:
    /// <see cref="Log"/> still holds the text.
    /// </remarks>
    public sealed class EssBatchOutlineEditResult : EssOutlineEditResult
    {
        private static readonly Regex EntryPattern   = new Regex(@"^\s*(?<label>[A-Za-z]+)\[(?<number>\d+)\]:\s*(?<text>.*?)\s*$", RegexOptions.CultureInvariant);
        private static readonly Regex AddedPattern   = new Regex(@"^\s*Total member added\s*:\s*(?<count>\d+)\s*$",   RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        private static readonly Regex DeletedPattern = new Regex(@"^\s*Total member deleted\s*:\s*(?<count>\d+)\s*$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        /// <summary />
        /// <param name="log">The log the server wrote for the batch, one entry to a line.</param>
        public EssBatchOutlineEditResult( string log ) : this(log, (log ?? string.Empty).Split('\n').Select(line => line.TrimEnd('\r')).ToList()) { }

        private EssBatchOutlineEditResult( string log, List<string> lines ) : base(ReadEntries(lines), ReadCount(lines, AddedPattern), ReadCount(lines, DeletedPattern))
        {
            Log = log ?? string.Empty;
        }

        /// <summary>
        /// The log the server wrote for the batch, as it wrote it.
        /// </summary>
        public string Log { get; }

        /// <summary>
        /// Reads the entries of the given lines of the log. A line that is not an entry, such as one of the totals, is left out.
        /// </summary>
        /// <param name="lines">The lines of the log.</param>
        private static List<EssOutlineEditEntry> ReadEntries( List<string> lines )
        {
            var entries = new List<EssOutlineEditEntry>();

            foreach (var line in lines)
            {
                if (EntryPattern.Match(line) is not { Success: true } match)
                    continue;

                var number = int.TryParse(match.Groups[@"number"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) ? parsed : (int?)null;
                var text   = match.Groups[@"text"].Value;

                entries.Add(match.Groups[@"label"].Value.ToLowerInvariant() switch
                {
                    @"info"             => new EssOutlineEditEntry(EssOutlineEditSeverity.Information, number, text),
                    @"warn" or @"warning" => new EssOutlineEditEntry(EssOutlineEditSeverity.Warning,     number, text),
                    @"error"            => new EssOutlineEditEntry(EssOutlineEditSeverity.Error,       number, text),

                    // A label that is not known is read as a failure, with the label ahead of its text so that it is not lost.
                    _                   => new EssOutlineEditEntry(EssOutlineEditSeverity.Error,       number, $"{match.Groups[@"label"].Value}: {text}")
                });
            }

            return entries;
        }

        /// <summary>
        /// Reads a total from the lines of the log, or null when the log gives none.
        /// </summary>
        /// <param name="lines">The lines of the log.</param>
        /// <param name="pattern">The pattern of the line that gives the total.</param>
        private static int? ReadCount( List<string> lines, Regex pattern ) =>
            lines.Select(line => pattern.Match(line)).FirstOrDefault(match => match.Success) is { } found &&
            int.TryParse(found.Groups[@"count"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var count) ? count : (int?)null;
    }
}
