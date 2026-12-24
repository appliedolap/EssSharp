using System;
using System.Collections.Generic;

namespace EssSharp
{
    /// <summary>
    /// The changes to make to a member that a cube's outline already has: the member's name, and the new value of each property to change.
    /// </summary>
    /// <remarks>
    /// A property left null, and a list or a dictionary left empty, is left as the outline has it. A member's name, parent, and position are not
    /// properties to change here: this updates a member, and does not move or rename it.
    /// </remarks>
    public class EssMemberUpdateOptions
    {
        /// <summary />
        /// <param name="name">The name of the member to update.</param>
        public EssMemberUpdateOptions( string name )
        {
            Name = !string.IsNullOrWhiteSpace(name) ? name :
                throw new ArgumentException($@"A name is required to create an {nameof(EssMemberUpdateOptions)}.", nameof(name));
        }

        /// <summary>
        /// The name of the member to update.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// The member's new aliases, by the name of the alias table that holds each one. The member's aliases are left as they are when this is empty.
        /// </summary>
        public Dictionary<string, string> Aliases { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// The member's new comment. The member's comment is left as it is when this is null.
        /// </summary>
        public string Comment { get; set; } = null;

        /// <summary>
        /// The member's new consolidation operator: <c>+</c>, <c>-</c>, <c>*</c>, <c>/</c>, <c>%</c>, <c>~</c>, or <c>^</c>. The member's is left as it is when this is null.
        /// </summary>
        public string Consolidation { get; set; } = null;

        /// <summary>
        /// How the member now stores its data. The member's is left as it is when this is null.
        /// </summary>
        /// <remarks>
        /// The server checks the outline once every edit is made, and refuses the whole batch when a member's storage does not suit it:
        /// a label-only member, or one that calculates and stores its value, needs children.
        /// </remarks>
        public EssMemberDataStorage? DataStorage { get; set; } = null;

        /// <summary>
        /// The member's new formula, as the outline holds it, with its closing semicolon. The member's is left as it is when this is null.
        /// </summary>
        public string Formula { get; set; } = null;

        /// <summary>
        /// The user-defined attributes (UDAs) to give the member. The server adds them to the UDAs the member has, and does not remove any, and an
        /// empty list changes nothing.
        /// </summary>
        public List<string> Udas { get; set; } = new List<string>();

        /// <summary>
        /// Whether any property is to change.
        /// </summary>
        public bool HasChanges => Aliases?.Count > 0 || Comment != null || Consolidation != null || DataStorage != null || Formula != null || Udas?.Count > 0;

        /// <inheritdoc />
        public override string ToString() => $"{nameof(EssMemberUpdateOptions)} {{ {nameof(Name)} = {Name} }}";
    }
}
