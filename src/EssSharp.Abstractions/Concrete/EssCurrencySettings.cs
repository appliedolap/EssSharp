namespace EssSharp
{
    /// <summary>
    /// How an amount is converted with the rate of a currency cube.
    /// </summary>
    public enum EssCurrencyConversionType
    {
        /// <summary>
        /// The amount is divided by the rate.
        /// </summary>
        Division,

        /// <summary>
        /// The amount is multiplied by the rate.
        /// </summary>
        Multiplication
    }

    /// <summary>
    /// The currency settings of a cube. A property left null is not sent when the settings are set.
    /// </summary>
    public class EssCurrencySettings
    {
        /// <summary>
        /// The name of the category member, if there is one.
        /// </summary>
        public string CategoryMemberName { get; set; }

        /// <summary>
        /// How amounts are converted.
        /// </summary>
        public EssCurrencyConversionType? ConversionType { get; set; }

        /// <summary>
        /// The name of the member that says what kind of rate to convert with. Empty when there is none.
        /// </summary>
        public string ConversionTypeMemberName { get; set; }

        /// <summary>
        /// The name of the country member, such as the market dimension. Empty when there is none.
        /// </summary>
        public string CountryMemberName { get; set; }

        /// <summary>
        /// The name of the currency cube of the same application that holds the rates. Empty when the cube has none.
        /// </summary>
        public string CurrencyDatabase { get; set; }

        /// <summary>
        /// The name of the partition member. Empty when there is none.
        /// </summary>
        public string PartitionMemberName { get; set; }

        /// <summary>
        /// The name of the time member, such as the year dimension. Empty when there is none.
        /// </summary>
        public string TimeMemberName { get; set; }

        /// <inheritdoc />
        public override string ToString() => $"{nameof(EssCurrencySettings)} {{ {nameof(CurrencyDatabase)} = {CurrencyDatabase}, {nameof(ConversionType)} = {ConversionType} }}";
    }
}
