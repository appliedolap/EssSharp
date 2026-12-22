using System.Collections.Generic;

namespace EssSharp
{
    /// <summary>
    /// What the server reads of an application workbook.
    /// </summary>
    public class EssWorkbookDataFormat
    {
        /// <summary />
        /// <param name="dataFormat">The format of the workbook's data.</param>
        /// <param name="applicationName">The name of the application.</param>
        /// <param name="cubeName">The name of the cube.</param>
        /// <param name="sheetNames">The names of the sheets, if the server gives them.</param>
        public EssWorkbookDataFormat( string dataFormat, string applicationName, string cubeName, List<string> sheetNames = null )
        {
            DataFormat      = dataFormat;
            ApplicationName = applicationName;
            CubeName        = cubeName;
            SheetNames      = sheetNames ?? new List<string>();
        }

        /// <summary>
        /// The format of the workbook's data: "structured" for an application workbook, or "unstructured" for a tabular one.
        /// </summary>
        public string DataFormat { get; }

        /// <summary>
        /// The name of the application that the workbook would make.
        /// </summary>
        public string ApplicationName { get; }

        /// <summary>
        /// The name of the cube that the workbook would make.
        /// </summary>
        public string CubeName { get; }

        /// <summary>
        /// The names of the sheets, which the server gives for a tabular workbook only.
        /// </summary>
        public List<string> SheetNames { get; }
    }
}
