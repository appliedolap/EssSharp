namespace EssSharp
{
    /// <summary>
    /// Changes to the settings of a cube's outline. Set the ones to change: a property that is null is not changed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// On an outline that has attribute dimensions, such as Sample.Basic's, give <see cref="TrueMemberName"/> and
    /// <see cref="FalseMemberName"/> together. The server answers a change of only one of them as if it had made it, and does not make it,
    /// unless the same update changes the prefix or suffix. An outline with no attribute dimensions takes either alone.
    /// </para>
    /// <para>
    /// A property says when only a cube of block storage has its setting. The server refuses such a setting for aggregate storage.
    /// </para>
    /// </remarks>
    public class EssOutlineSettingsChanges
    {
        /// <summary>
        /// Whether the outline's member names are case-sensitive: whether <c>East</c> and <c>east</c> name two different members.
        /// </summary>
        public bool? CaseSensitiveMembers { get; set; }

        /// <summary>
        /// The name of the format the outline writes dates in, which has to be one of the cube's date formats, such as <c>yyyy-mm-dd</c>. The
        /// server keeps the format it had for another, without saying so.
        /// </summary>
        public string DateFormat { get; set; }

        /// <summary>
        /// Whether the outline configures its dense and sparse dimensions itself. Only for block storage.
        /// </summary>
        public bool? AutoConfigure { get; set; }

        /// <summary>
        /// What a member name of an attribute dimension is prefixed or suffixed with.
        /// </summary>
        public EssPrefixSuffixValue? PrefixSuffixValue { get; set; }

        /// <summary>
        /// What separates the prefix or suffix from the name.
        /// </summary>
        public EssPrefixSuffixSeparator? PrefixSuffixSeparator { get; set; }

        /// <summary>
        /// Whether the prefix or suffix goes before or after the name.
        /// </summary>
        public EssPrefixSuffixFormat? PrefixSuffixFormat { get; set; }

        /// <summary>
        /// The name of the member of a Boolean attribute dimension that stands for true.
        /// </summary>
        public string TrueMemberName { get; set; }

        /// <summary>
        /// The name of the member of a Boolean attribute dimension that stands for false.
        /// </summary>
        public string FalseMemberName { get; set; }

        /// <summary>
        /// The format of the member names of a date attribute dimension.
        /// </summary>
        public EssDateMemberNames? DateMemberNames { get; set; }

        /// <summary>
        /// What a numeric range of an attribute dimension represents.
        /// </summary>
        public EssNumericRanges? NumericRangesRepresent { get; set; }

        /// <summary>
        /// The name of the attribute calculations dimension.
        /// </summary>
        public string CalcDimensionName { get; set; }

        /// <summary>
        /// The name of the member of the attribute calculations dimension that sums.
        /// </summary>
        public string CalcSumMember { get; set; }

        /// <summary>
        /// The name of the member of the attribute calculations dimension that counts. Only for block storage.
        /// </summary>
        public string CalcCountMember { get; set; }

        /// <summary>
        /// The name of the member of the attribute calculations dimension that finds the minimum. Only for block storage.
        /// </summary>
        public string CalcMinimumMember { get; set; }

        /// <summary>
        /// The name of the member of the attribute calculations dimension that finds the maximum. Only for block storage.
        /// </summary>
        public string CalcMaximumMember { get; set; }

        /// <summary>
        /// The name of the member of the attribute calculations dimension that averages. Only for block storage.
        /// </summary>
        public string CalcAverageMember { get; set; }
    }
}
