using System;
using System.Collections.Generic;
using System.Linq;

namespace EssSharp
{
    /// <summary>
    /// What the server reported for a batch outline edit that it carried out: adding members to a cube's outline, or deleting them.
    /// </summary>
    /// <remarks>
    /// A warning means the server skipped an edit without failing the batch, such as adding a member the outline already has. That
    /// is not an error, so it is not thrown: read <see cref="Warnings"/> to see which edits the server skipped. An edit the server
    /// refuses with an error is thrown instead.
    /// </remarks>
    public class EssOutlineEditResult
    {
        /// <summary />
        /// <param name="messages">The messages the server gave for the batch, one to a line.</param>
        public EssOutlineEditResult( string messages )
        {
            Messages = messages ?? string.Empty;

            Warnings = Messages
                .Split('\n')
                .Select(line => line.Trim())
                .Where(line => line.StartsWith(@"Warn[", StringComparison.Ordinal))
                .ToList();
        }

        /// <summary>
        /// The messages the server gave for the batch, one to a line: what it did, and any warnings.
        /// </summary>
        public string Messages { get; }

        /// <summary>
        /// The server's warnings for the batch, such as that a member to add is already in the outline and was left as it is.
        /// </summary>
        public IReadOnlyList<string> Warnings { get; }

        /// <inheritdoc />
        public override string ToString() => Messages;
    }
}
