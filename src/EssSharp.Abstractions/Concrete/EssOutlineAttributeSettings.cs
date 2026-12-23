namespace EssSharp
{
    /// <summary>
    /// The settings of a cube's outline that decide how its attribute dimensions are named and calculated.
    /// </summary>
    public class EssOutlineAttributeSettings
    {
        /// <summary />
        /// <param name="prefixSuffixValue">What a member name of an attribute dimension is prefixed or suffixed with, such as <c>None</c> or <c>Parent</c>.</param>
        /// <param name="prefixSuffixSeparator">What separates the prefix or suffix from the name, such as <c>Underscore</c>.</param>
        /// <param name="prefixSuffixFormat">Whether the prefix or suffix goes before or after the name, such as <c>Prefix</c>.</param>
        /// <param name="trueMemberName">The name of the member of a Boolean attribute dimension that stands for true.</param>
        /// <param name="falseMemberName">The name of the member of a Boolean attribute dimension that stands for false.</param>
        /// <param name="dateMemberNames">The format of the member names of a date attribute dimension, such as <c>Month First (mm-dd-yyyy)</c>.</param>
        /// <param name="numericRangesRepresent">What a numeric range of an attribute dimension represents, such as <c>Upper bound inclusive</c>.</param>
        /// <param name="calcDimensionName">The name of the attribute calculations dimension.</param>
        /// <param name="calcSumMember">The name of the member of the attribute calculations dimension that sums.</param>
        /// <param name="calcCountMember">The name of the member of the attribute calculations dimension that counts. Null for an aggregate storage cube.</param>
        /// <param name="calcMinimumMember">The name of the member of the attribute calculations dimension that finds the minimum. Null for an aggregate storage cube.</param>
        /// <param name="calcMaximumMember">The name of the member of the attribute calculations dimension that finds the maximum. Null for an aggregate storage cube.</param>
        /// <param name="calcAverageMember">The name of the member of the attribute calculations dimension that averages. Null for an aggregate storage cube.</param>
        public EssOutlineAttributeSettings(
            string prefixSuffixValue,
            string prefixSuffixSeparator,
            string prefixSuffixFormat,
            string trueMemberName,
            string falseMemberName,
            string dateMemberNames,
            string numericRangesRepresent,
            string calcDimensionName,
            string calcSumMember,
            string calcCountMember,
            string calcMinimumMember,
            string calcMaximumMember,
            string calcAverageMember
        )
        {
            PrefixSuffixValue      = prefixSuffixValue;
            PrefixSuffixSeparator  = prefixSuffixSeparator;
            PrefixSuffixFormat     = prefixSuffixFormat;
            TrueMemberName         = trueMemberName;
            FalseMemberName        = falseMemberName;
            DateMemberNames        = dateMemberNames;
            NumericRangesRepresent = numericRangesRepresent;
            CalcDimensionName      = calcDimensionName;
            CalcSumMember          = calcSumMember;
            CalcCountMember        = calcCountMember;
            CalcMinimumMember      = calcMinimumMember;
            CalcMaximumMember      = calcMaximumMember;
            CalcAverageMember      = calcAverageMember;
        }

        /// <summary>
        /// What a member name of an attribute dimension is prefixed or suffixed with, such as <c>None</c> or <c>Parent</c>.
        /// </summary>
        public string PrefixSuffixValue { get; }

        /// <summary>
        /// What separates the prefix or suffix from the name, such as <c>Underscore</c>.
        /// </summary>
        public string PrefixSuffixSeparator { get; }

        /// <summary>
        /// Whether the prefix or suffix goes before or after the name, such as <c>Prefix</c>.
        /// </summary>
        public string PrefixSuffixFormat { get; }

        /// <summary>
        /// The name of the member of a Boolean attribute dimension that stands for true.
        /// </summary>
        public string TrueMemberName { get; }

        /// <summary>
        /// The name of the member of a Boolean attribute dimension that stands for false.
        /// </summary>
        public string FalseMemberName { get; }

        /// <summary>
        /// The format of the member names of a date attribute dimension, such as <c>Month First (mm-dd-yyyy)</c>.
        /// </summary>
        public string DateMemberNames { get; }

        /// <summary>
        /// What a numeric range of an attribute dimension represents, such as <c>Upper bound inclusive</c>.
        /// </summary>
        public string NumericRangesRepresent { get; }

        /// <summary>
        /// The name of the attribute calculations dimension.
        /// </summary>
        public string CalcDimensionName { get; }

        /// <summary>
        /// The name of the member of the attribute calculations dimension that sums.
        /// </summary>
        public string CalcSumMember { get; }

        /// <summary>
        /// The name of the member of the attribute calculations dimension that counts. Null for an aggregate storage cube.
        /// </summary>
        public string CalcCountMember { get; }

        /// <summary>
        /// The name of the member of the attribute calculations dimension that finds the minimum. Null for an aggregate storage cube.
        /// </summary>
        public string CalcMinimumMember { get; }

        /// <summary>
        /// The name of the member of the attribute calculations dimension that finds the maximum. Null for an aggregate storage cube.
        /// </summary>
        public string CalcMaximumMember { get; }

        /// <summary>
        /// The name of the member of the attribute calculations dimension that averages. Null for an aggregate storage cube.
        /// </summary>
        public string CalcAverageMember { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssOutlineAttributeSettings)} {{ {nameof(PrefixSuffixValue)} = {PrefixSuffixValue}, {nameof(PrefixSuffixSeparator)} = {PrefixSuffixSeparator}, {nameof(PrefixSuffixFormat)} = {PrefixSuffixFormat}, {nameof(TrueMemberName)} = {TrueMemberName}, {nameof(FalseMemberName)} = {FalseMemberName}, {nameof(DateMemberNames)} = {DateMemberNames}, {nameof(NumericRangesRepresent)} = {NumericRangesRepresent}, {nameof(CalcDimensionName)} = {CalcDimensionName}, {nameof(CalcSumMember)} = {CalcSumMember}, {nameof(CalcCountMember)} = {CalcCountMember}, {nameof(CalcMinimumMember)} = {CalcMinimumMember}, {nameof(CalcMaximumMember)} = {CalcMaximumMember}, {nameof(CalcAverageMember)} = {CalcAverageMember} }}";
    }
}
