using System.Collections.Generic;

namespace EssSharp
{
    /// <summary />
    public interface IEssDatasourceQueryInfo
    {
        #region Properties

        /// <summary>
        /// Returns or sets the delimiter for the query results.
        /// </summary>
        string Delimiter { get; set; }

        /// <summary>
        /// Returns or sets the values for the parameters of the datasources that the query reads, by the name of the parameter.
        /// </summary>
        /// <remarks>The server takes one value for each parameter, so each list holds one. A parameter that is left out, or that has an empty list, takes its default,
        /// and the server ignores a name that no parameter has.</remarks>
        Dictionary<string, List<string>> Parameters { get; set; }

        /// <summary>
        /// Returns or sets the query.
        /// </summary>
        string Query { get; set; }

        #endregion
    }
}
