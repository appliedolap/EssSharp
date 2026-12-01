using System.Collections.Generic;
using System.Linq;

namespace EssSharp
{
    /// <summary>
    /// What a backend reports of an outline edit it made: what it said about the edits, and how many members it added and deleted.
    /// </summary>
    /// <remarks>
    /// A warning means the backend skipped an edit without failing the rest, such as adding a member the outline already has. It is
    /// not thrown, so read <see cref="Warnings"/> to see which edits were skipped. An edit the backend refuses with an error is
    /// thrown as an <see cref="EssOutlineEditException"/>, which carries this result.
    /// </remarks>
    public class EssOutlineEditResult
    {
        /// <summary />
        /// <param name="entries">What the backend said about the edits, in order.</param>
        /// <param name="membersAdded">How many members the backend added, or null when it does not say.</param>
        /// <param name="membersDeleted">How many members the backend deleted, or null when it does not say.</param>
        public EssOutlineEditResult( IEnumerable<EssOutlineEditEntry> entries = null, int? membersAdded = null, int? membersDeleted = null )
        {
            Entries        = (entries ?? Enumerable.Empty<EssOutlineEditEntry>()).Where(entry => entry != null).ToList();
            MembersAdded   = membersAdded;
            MembersDeleted = membersDeleted;
        }

        /// <summary>
        /// What the backend said about the edits, in order.
        /// </summary>
        public IReadOnlyList<EssOutlineEditEntry> Entries { get; }

        /// <summary>
        /// The entries that say an edit could not be made.
        /// </summary>
        public IReadOnlyList<EssOutlineEditEntry> Errors => Entries.Where(entry => entry.Severity == EssOutlineEditSeverity.Error).ToList();

        /// <summary>
        /// How many members the backend added, or null when it does not say.
        /// </summary>
        public int? MembersAdded { get; }

        /// <summary>
        /// How many members the backend deleted, or null when it does not say. Deleting a member deletes its descendants, which this does not count.
        /// </summary>
        public int? MembersDeleted { get; }

        /// <summary>
        /// The entries that say an edit was skipped or changed without failing the rest, such as a member to add that the outline already has.
        /// </summary>
        public IReadOnlyList<EssOutlineEditEntry> Warnings => Entries.Where(entry => entry.Severity == EssOutlineEditSeverity.Warning).ToList();

        /// <inheritdoc />
        public override string ToString() => string.Join(" ", Entries.Select(entry => entry.ToString()));
    }
}
