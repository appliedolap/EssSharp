namespace EssSharp
{
    /// <summary>
    /// The settings of a cube's outline that decide how its members are named.
    /// </summary>
    public class EssOutlineSettings
    {
        /// <summary />
        /// <param name="caseSensitiveMembers">Whether the outline's member names are case-sensitive.</param>
        /// <param name="allowDuplicateMemberNames">Whether the outline allows two members to have the same name.</param>
        public EssOutlineSettings( bool caseSensitiveMembers, bool allowDuplicateMemberNames )
        {
            CaseSensitiveMembers      = caseSensitiveMembers;
            AllowDuplicateMemberNames = allowDuplicateMemberNames;
        }

        /// <summary>
        /// Whether the outline's member names are case-sensitive: whether <c>East</c> and <c>east</c> name two different members.
        /// </summary>
        public bool CaseSensitiveMembers { get; }

        /// <summary>
        /// Whether the outline allows two members to have the same name, which are then told apart by a qualified name.
        /// </summary>
        public bool AllowDuplicateMemberNames { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssOutlineSettings)} {{ {nameof(CaseSensitiveMembers)} = {CaseSensitiveMembers}, {nameof(AllowDuplicateMemberNames)} = {AllowDuplicateMemberNames} }}";
    }
}
