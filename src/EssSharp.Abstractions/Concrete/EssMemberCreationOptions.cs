using System;
using System.Collections.Generic;

namespace EssSharp
{
    /// <summary>
    /// A member to add to a cube's outline: its name, where it goes, and the properties it starts with.
    /// </summary>
    public class EssMemberCreationOptions
    {
        /// <summary />
        /// <param name="name">The name of the new member.</param>
        /// <param name="parent">The name of the member the new member is added under. A dimension's name adds the member as a child of the dimension's top member.</param>
        /// <param name="previousSibling">(optional) The name of the child of <paramref name="parent"/> the new member follows. Where the new member goes among the parent's children when none is given is not specified.</param>
        public EssMemberCreationOptions( string name, string parent, string previousSibling = null )
        {
            Name = !string.IsNullOrWhiteSpace(name) ? name :
                throw new ArgumentException($@"A name is required to create an {nameof(EssMemberCreationOptions)}.", nameof(name));

            Parent = !string.IsNullOrWhiteSpace(parent) ? parent :
                throw new ArgumentException($@"A parent is required to create an {nameof(EssMemberCreationOptions)}.", nameof(parent));

            PreviousSibling = previousSibling;
        }

        /// <summary>
        /// The name of the new member.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// The name of the member the new member is added under.
        /// </summary>
        public string Parent { get; }

        /// <summary>
        /// The name of the child of <see cref="Parent"/> the new member follows. Where the new member goes among its parent's children when this is null is not
        /// specified: name a previous sibling when the order matters.
        /// </summary>
        public string PreviousSibling { get; }

        /// <summary>
        /// The new member's aliases, by the name of the alias table that holds each one. The member has none when this is empty.
        /// </summary>
        public Dictionary<string, string> Aliases { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// The new member's comment. The member has none when this is null.
        /// </summary>
        public string Comment { get; set; } = null;

        /// <summary>
        /// The new member's consolidation operator: <c>+</c>, <c>-</c>, <c>*</c>, <c>/</c>, <c>%</c>, <c>~</c>, or <c>^</c>. The outline's default, which is <c>+</c>, applies when this is null.
        /// </summary>
        public string Consolidation { get; set; } = null;

        /// <summary>
        /// How the new member stores its data. The outline's default, which is to store data, applies when this is null.
        /// </summary>
        /// <remarks>
        /// The server checks the outline once every edit is made, and refuses the whole batch when a member's storage does not suit it:
        /// a label-only member, or one that calculates and stores its value, needs children, which the same batch can add.
        /// </remarks>
        public EssMemberDataStorage? DataStorage { get; set; } = null;

        /// <summary>
        /// The new member's formula, as the outline holds it, with its closing semicolon. The member has none when this is null.
        /// </summary>
        public string Formula { get; set; } = null;

        /// <summary>
        /// The new member's user-defined attributes (UDAs). The member has none when this is empty.
        /// </summary>
        public List<string> Udas { get; set; } = new List<string>();

        /// <inheritdoc />
        public override string ToString() => $"{nameof(EssMemberCreationOptions)} {{ {nameof(Name)} = {Name}, {nameof(Parent)} = {Parent} }}";
    }
}
