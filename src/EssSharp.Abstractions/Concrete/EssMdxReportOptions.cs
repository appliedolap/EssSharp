namespace EssSharp
{
    /// <summary>
    /// Describes what is saved with the MDX of a report of a cube, to make one or to change one. The server takes the whole report, so a report that is changed
    /// keeps nothing of what these options carry that they leave out.
    /// </summary>
    public class EssMdxReportOptions
    {
        /// <summary>
        /// The description of the report.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// The preferences that are saved with the report, which the server uses when it runs it. The server keeps <see cref="EssQueryPreferences.Dataless"/>,
        /// <see cref="EssQueryPreferences.HideRestrictedData"/>, <see cref="EssQueryPreferences.CellAttributes"/>, <see cref="EssQueryPreferences.FormatString"/>,
        /// <see cref="EssQueryPreferences.FormatValues"/>, <see cref="EssQueryPreferences.MeaninglessCells"/>, <see cref="EssQueryPreferences.TextList"/>,
        /// <see cref="EssQueryPreferences.UrlDrillThrough"/>, <see cref="EssQueryPreferences.MemberIdentifier"/> and <see cref="EssQueryPreferences.AliasTable"/>.
        /// The others lay out the answer for the caller (see <see cref="IEssMdxReport.GetReport(string, EssQueryPreferences)"/>), or apply to other kinds of query,
        /// and are not saved. When this is null, no preferences are saved with the report.
        /// </summary>
        public EssQueryPreferences Preferences { get; set; }

        /// <summary>
        /// The question in natural language that the MDX was written from. The server calls a report that has one (a question that is not empty) AI generated.
        /// </summary>
        public string NaturalLanguageQuery { get; set; }
    }
}
