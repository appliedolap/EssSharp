namespace EssSharp
{
    /// <summary>
    /// A row of a filter: the access that the filter gives to the members that the row names.
    /// </summary>
    public class EssFilterRow
    {
        /// <summary />
        /// <param name="access">What the row lets the filter's users do with the members.</param>
        /// <param name="memberSpecification">The members that the row names, written as Essbase writes them in a filter, such as <c>East</c>,
        /// <c>@IDESCENDANTS("East")</c>, or members of several dimensions separated by commas, such as <c>East, Sales</c>.</param>
        public EssFilterRow( EssFilterAccess access, string memberSpecification )
        {
            Access              = access;
            MemberSpecification = memberSpecification;
        }

        /// <summary>
        /// What the row lets the filter's users do with the members.
        /// </summary>
        public EssFilterAccess Access { get; }

        /// <summary>
        /// The members that the row names, written as Essbase writes them in a filter, such as <c>East</c>, <c>@IDESCENDANTS("East")</c>, or
        /// members of several dimensions separated by commas, such as <c>East, Sales</c>.
        /// </summary>
        public string MemberSpecification { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssFilterRow)} {{ {nameof(Access)} = {Access}, {nameof(MemberSpecification)} = {MemberSpecification} }}";
    }
}
