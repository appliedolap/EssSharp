using System;
using System.Collections.Generic;

namespace EssSharp
{
    /// <summary>
    /// Describes a datasource, to make one or to change one. The server takes the whole of it, so a datasource that is changed
    /// keeps nothing of what these options carry that they leave out. They do not carry all that a datasource has (see <see cref="IEssDatasource.Update(EssDatasourceOptions)"/>).
    /// </summary>
    public class EssDatasourceOptions
    {
        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="EssDatasourceOptions"/> class.
        /// </summary>
        public EssDatasourceOptions() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="EssDatasourceOptions"/> class.
        /// </summary>
        /// <param name="name">The name of the datasource.</param>
        /// <param name="connectionName">The name of the connection that the datasource reads. A datasource of an application reads a connection of the server.</param>
        /// <param name="type">The type of the datasource.</param>
        /// <exception cref="ArgumentNullException">The name or the name of the connection is null.</exception>
        public EssDatasourceOptions( string name, string connectionName, EssDatasourceType type )
        {
            Name = name ??
                throw new ArgumentNullException(nameof(name), $"The name of a datasource is required to create an {nameof(EssDatasourceOptions)}.");

            ConnectionName = connectionName ??
                throw new ArgumentNullException(nameof(connectionName), $"The name of a connection is required to create an {nameof(EssDatasourceOptions)}.");

            Type = type;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the name of the datasource.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the name of the connection that the datasource reads.
        /// </summary>
        public string ConnectionName { get; set; }

        /// <summary>
        /// Gets or sets the type of the datasource.
        /// </summary>
        public EssDatasourceType Type { get; set; }

        /// <summary>
        /// Gets or sets the description of the datasource.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Gets or sets the text of the query of the datasource, such as the SQL of a datasource of a database or the MDX of a datasource of a cube.
        /// </summary>
        public string QueryText { get; set; }

        /// <summary>
        /// Gets or sets the delimiter of a datasource of delimited files, such as <c>;</c>. The server gives <c>Comma</c> to a datasource made without one.
        /// </summary>
        public string Delimiter { get; set; }

        /// <summary>
        /// Gets or sets the row of the header of a datasource of files, which is 0 for none or 1. The server refuses a datasource of files without one.
        /// </summary>
        public int? HeaderRow { get; set; }

        /// <summary>
        /// Gets or sets the row of a file that the data starts at, from 1. The server gives 1 to a datasource made without one.
        /// </summary>
        public long? StartRow { get; set; }

        /// <summary>
        /// Gets or sets the row of a file that the data ends at.
        /// </summary>
        public long? EndRow { get; set; }

        /// <summary>
        /// Gets or sets the sheet of a datasource of workbooks.
        /// </summary>
        public string Sheet { get; set; }

        /// <summary>
        /// Gets or sets the name of the application of the cube that a datasource of a cube reads.
        /// </summary>
        public string ApplicationName { get; set; }

        /// <summary>
        /// Gets or sets the name of the cube that a datasource of a cube reads.
        /// </summary>
        public string CubeName { get; set; }

        /// <summary>
        /// Gets or sets the columns of the datasource. The server refuses a datasource that has none.
        /// </summary>
        public List<EssDatasourceColumn> Columns { get; set; } = new List<EssDatasourceColumn>();

        /// <summary>
        /// Gets or sets the parameters of the query of the datasource.
        /// </summary>
        public List<EssDatasourceQueryParameter> QueryParameters { get; set; } = new List<EssDatasourceQueryParameter>();

        #endregion

        #region System.Object Overrides

        /// <inheritdoc />
        public override string ToString() => $@"{nameof(EssDatasourceOptions)} {{ Name = {Name}, ConnectionName = {ConnectionName}, Type = {Type} }}";

        #endregion
    }
}
