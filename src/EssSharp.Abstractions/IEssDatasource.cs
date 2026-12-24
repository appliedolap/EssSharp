
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Threading;

namespace EssSharp
{
    /// <summary />
    public interface IEssDatasource : IEssObject
    {
        /// <summary>
        /// Returns the server that contains this job.
        /// </summary>
        public IEssServer Server { get; }

        /// <summary>
        /// Returns the name of the Connection
        /// </summary>
        public string ConnectionName { get; }

        /// <summary>
        /// Returns the Datasource type
        /// </summary>
        public EssDatasourceType DatasourceType { get; }

        /// <summary>
        /// Returns the description of the datasource.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Returns the text of the query of the datasource, or null for a datasource that has none.
        /// </summary>
        public string QueryText { get; }

        /// <summary>
        /// Returns the delimiter of a datasource of delimited files, such as <c>Comma</c> or <c>;</c>.
        /// </summary>
        public string Delimiter { get; }

        /// <summary>
        /// Returns the row of the header of a datasource of files, 0 for none, or null for a datasource that has none.
        /// </summary>
        public int? HeaderRow { get; }

        /// <summary>
        /// Returns the row of a file that the data starts at, or 0 for a datasource that has none.
        /// </summary>
        public long StartRow { get; }

        /// <summary>
        /// Returns the row of a file that the data ends at, or 0 for a datasource that has none.
        /// </summary>
        public long EndRow { get; }

        /// <summary>
        /// Returns the sheet of a datasource of workbooks, or null for a datasource that has none.
        /// </summary>
        public string Sheet { get; }

        /// <summary>
        /// Returns the name of the application of the cube that a datasource of a cube reads, or null for a datasource that has none.
        /// </summary>
        public string SourceApplicationName { get; }

        /// <summary>
        /// Returns the name of the cube that a datasource of a cube reads, or null for a datasource that has none.
        /// </summary>
        public string SourceCubeName { get; }

        /// <summary>
        /// Returns the columns of the datasource.
        /// </summary>
        /// <remarks>The datasources that <see cref="IEssServer.GetDatasources"/> and <see cref="IEssApplication.GetDatasources"/> give carry only what the server lists for a
        /// datasource, which is its name, connection and type. Its other properties, such as this one, are empty until it is read with
        /// <see cref="IEssServer.GetDatasource(string)"/> or <see cref="IEssApplication.GetDatasource(string)"/>. That includes the parameters of its query, which the server lists
        /// as none for a datasource that has some.</remarks>
        public List<EssDatasourceColumn> Columns { get; }

        /// <summary>
        /// Returns the parameters of the query of the datasource.
        /// </summary>
        public List<EssDatasourceQueryParameter> QueryParameters { get; }

        /// <summary>
        /// Gets the associated connection.
        /// </summary>
        public IEssDatasourceConnection GetConnection();

        /// <summary>
        /// Asynchronously gets the associated connection.
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public Task<IEssDatasourceConnection> GetConnectionAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Queries the datasource.
        /// </summary>
        /// <param name="queryInfo">Information for querying a datasource.</param>
        /// <exception cref="Exception">The query was not run, or a parameter has more than one value.</exception>
        public string Query( IEssDatasourceQueryInfo queryInfo );

        /// <summary>
        /// Asynchronously queries the datasource.
        /// </summary>
        /// <param name="queryInfo">Information for querying a datasource.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        /// <exception cref="Exception">The query was not run, or a parameter has more than one value.</exception>
        public Task<string> QueryAsync( IEssDatasourceQueryInfo queryInfo, CancellationToken cancellationToken = default );

        /// <summary>
        /// Deletes the datasource.
        /// </summary>
        /// <exception cref="Exception">The server refused the request, as it does for a datasource that is not there.</exception>
        public void Delete();

        /// <summary>
        /// Asynchronously deletes the datasource.
        /// </summary>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        /// <exception cref="Exception">The server refused the request, as it does for a datasource that is not there.</exception>
        public Task DeleteAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Changes the datasource to what the options describe, and updates the properties of this object to what the server answers.
        /// </summary>
        /// <param name="options">The options of the datasource. They stand for the whole datasource, so a property of <see cref="EssDatasourceOptions"/> that they leave out is
        /// cleared, and they may leave out the name or give the name of this datasource.</param>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        /// <exception cref="ArgumentException">The options give another name than that of this datasource, name no connection, or have a type that is <see cref="EssDatasourceType.UNKNOWN"/> or not one of
        /// <see cref="EssDatasourceType"/>, or a column or a parameter that is null, has no name, or has a type that is not one of <see cref="EssDatasourceColumnType"/>.</exception>
        /// <exception cref="Exception">The server refused the request.</exception>
        /// <remarks>The server ignores the name of the options, so it never renames a datasource. It replaces the whole of the datasource, refuses one that names no connection
        /// or a connection that is not there, and refuses a datasource that has no columns. For a datasource that is not there any longer, because another request deleted it,
        /// the server makes it again. The options carry only some of what a datasource has: not the widths of its columns or its headers, and not whether it skips hidden rows or
        /// ignores records with errors. The server keeps the last two of a datasource of files for no request, so nothing is lost of those, but the others were not probed.</remarks>
        public void Update( EssDatasourceOptions options );

        /// <summary>
        /// Asynchronously changes the datasource to what the options describe, and updates the properties of this object to what the server answers.
        /// </summary>
        /// <param name="options">The options of the datasource. They stand for the whole datasource, so a property of <see cref="EssDatasourceOptions"/> that they leave out is
        /// cleared, and they may leave out the name or give the name of this datasource.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        /// <exception cref="ArgumentException">The options give another name than that of this datasource, name no connection, or have a type that is <see cref="EssDatasourceType.UNKNOWN"/> or not one of
        /// <see cref="EssDatasourceType"/>, or a column or a parameter that is null, has no name, or has a type that is not one of <see cref="EssDatasourceColumnType"/>.</exception>
        /// <exception cref="Exception">The server refused the request.</exception>
        /// <remarks>The server ignores the name of the options, so it never renames a datasource. It replaces the whole of the datasource, refuses one that names no connection
        /// or a connection that is not there, and refuses a datasource that has no columns. For a datasource that is not there any longer, because another request deleted it,
        /// the server makes it again. The options carry only some of what a datasource has: not the widths of its columns or its headers, and not whether it skips hidden rows or
        /// ignores records with errors. The server keeps the last two of a datasource of files for no request, so nothing is lost of those, but the others were not probed.</remarks>
        public Task UpdateAsync( EssDatasourceOptions options, CancellationToken cancellationToken = default );

        /// <summary>
        /// Queries the datasources and gives the records as comma separated values.
        /// </summary>
        /// <param name="queryInfo">The query, which names the datasource or datasources it reads, as <c>SELECT STATE FROM datasource</c> does. Its parameters are sent, and its delimiter is not.</param>
        /// <param name="includeHeaders">True to have the first record be the names of the columns.</param>
        /// <param name="metadataOnly">True to have no record but the names of the columns.</param>
        /// <returns>A <see cref="Stream"/> of the text that the server answers, which is read in full before the stream is given, so all of the records are held in memory.</returns>
        /// <exception cref="ArgumentNullException">The query information is null.</exception>
        /// <exception cref="ArgumentException">The query is blank, or a parameter has more than one value.</exception>
        /// <exception cref="Exception">The server refused the request, or answered that it failed to run the query.</exception>
        /// <remarks>The server quotes every value and separates the values with commas, whatever delimiter the query information has. It answers a query that it fails to run
        /// with a success and the text "Failed to stream...", which is an exception here. For a datasource of the server the query reads the datasources of the server by their names.
        /// For a datasource of an application it reads the datasources of the application by the name of the application and of the datasource, as <c>SELECT STATE FROM application.datasource</c>
        /// does, and the datasources of the server by their names.</remarks>
        public Stream QueryStream( IEssDatasourceQueryInfo queryInfo, bool includeHeaders = false, bool metadataOnly = false );

        /// <summary>
        /// Asynchronously queries the datasources and gives the records as comma separated values.
        /// </summary>
        /// <param name="queryInfo">The query, which names the datasource or datasources it reads, as <c>SELECT STATE FROM datasource</c> does. Its parameters are sent, and its delimiter is not.</param>
        /// <param name="includeHeaders">True to have the first record be the names of the columns.</param>
        /// <param name="metadataOnly">True to have no record but the names of the columns.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        /// <returns>A <see cref="Stream"/> of the text that the server answers, which is read in full before the stream is given, so all of the records are held in memory.</returns>
        /// <exception cref="ArgumentNullException">The query information is null.</exception>
        /// <exception cref="ArgumentException">The query is blank, or a parameter has more than one value.</exception>
        /// <exception cref="Exception">The server refused the request, or answered that it failed to run the query.</exception>
        /// <remarks>The server quotes every value and separates the values with commas, whatever delimiter the query information has. It answers a query that it fails to run
        /// with a success and the text "Failed to stream...", which is an exception here. For a datasource of the server the query reads the datasources of the server by their names.
        /// For a datasource of an application it reads the datasources of the application by the name of the application and of the datasource, as <c>SELECT STATE FROM application.datasource</c>
        /// does, and the datasources of the server by their names.</remarks>
        public Task<Stream> QueryStreamAsync( IEssDatasourceQueryInfo queryInfo, bool includeHeaders = false, bool metadataOnly = false, CancellationToken cancellationToken = default );

        /// <summary>
        /// Queries the datasources of the server and gives the records with the separators of the server in place of commas and lines.
        /// </summary>
        /// <param name="queryInfo">The query, which names the datasource or datasources it reads. Its parameters are sent, and so is its delimiter when it has one.</param>
        /// <param name="includeHeaders">True to have the first record be the names of the columns.</param>
        /// <param name="metadataOnly">True to have no record but the names of the columns.</param>
        /// <returns>A <see cref="Stream"/> of the text that the server answers.</returns>
        /// <exception cref="ArgumentNullException">The query information is null.</exception>
        /// <exception cref="ArgumentException">The query is blank, or a parameter has more than one value.</exception>
        /// <exception cref="NotSupportedException">This is a datasource of an application, for which the server has no such request.</exception>
        /// <exception cref="Exception">The server refused the request, or answered that it failed to run the query.</exception>
        /// <remarks>The server separates the values with <c>!+-</c> and ends each record with <c>&lt;ESS-EOL&gt;</c>, without quotes and whatever delimiter the query information has,
        /// which it refuses when it is longer than one character. It answers a query that it fails to run with a success and the text "Failed to stream...", which is an exception here.</remarks>
        public Stream QueryDelimitedStream( IEssDatasourceQueryInfo queryInfo, bool includeHeaders = false, bool metadataOnly = false );

        /// <summary>
        /// Asynchronously queries the datasources of the server and gives the records with the separators of the server in place of commas and lines.
        /// </summary>
        /// <param name="queryInfo">The query, which names the datasource or datasources it reads. Its parameters are sent, and so is its delimiter when it has one.</param>
        /// <param name="includeHeaders">True to have the first record be the names of the columns.</param>
        /// <param name="metadataOnly">True to have no record but the names of the columns.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        /// <returns>A <see cref="Stream"/> of the text that the server answers.</returns>
        /// <exception cref="ArgumentNullException">The query information is null.</exception>
        /// <exception cref="ArgumentException">The query is blank, or a parameter has more than one value.</exception>
        /// <exception cref="NotSupportedException">This is a datasource of an application, for which the server has no such request.</exception>
        /// <exception cref="Exception">The server refused the request, or answered that it failed to run the query.</exception>
        /// <remarks>The server separates the values with <c>!+-</c> and ends each record with <c>&lt;ESS-EOL&gt;</c>, without quotes and whatever delimiter the query information has,
        /// which it refuses when it is longer than one character. It answers a query that it fails to run with a success and the text "Failed to stream...", which is an exception here.</remarks>
        public Task<Stream> QueryDelimitedStreamAsync( IEssDatasourceQueryInfo queryInfo, bool includeHeaders = false, bool metadataOnly = false, CancellationToken cancellationToken = default );
    }

    /// <summary>
    /// Fluent extensions for <see cref="EssSharp" />.
    /// </summary>
    public static partial class FluentExtensions
    {
        /// <summary>
        /// Asynchronously executes the datasource query and returns the records.
        /// </summary>
        /// <param name="datasourceTask" />
        /// <param name="queryInfo" />
        /// <param name="cancellationToken" />
        public static async Task<string> QueryAsync( this Task<IEssDatasource> datasourceTask, IEssDatasourceQueryInfo queryInfo, CancellationToken cancellationToken = default ) =>
            await (await datasourceTask.ConfigureAwait(false)).QueryAsync(queryInfo, cancellationToken).ConfigureAwait(false);
    }
}
