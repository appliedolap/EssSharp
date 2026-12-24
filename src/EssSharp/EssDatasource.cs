using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary />
    public class EssDatasource : EssObject, IEssDatasource
    {
        #region Private Data

        private readonly EssServer  _server;
        private          Datasource _datasource;

        #endregion

        #region Constructors

        /// <summary />
        internal EssDatasource( Datasource datasource, EssServer server ) : base(server?.Configuration, server?.Client)
        {
            _datasource = datasource ?? 
                throw new ArgumentNullException(nameof(datasource), $"An API model {nameof(datasource)} is required to create an {nameof(EssDatasource)}.");

            _server = server ??
                throw new ArgumentNullException(nameof(server), $"An {nameof(EssServer)} {nameof(server)} is required to create an {nameof(EssDatasource)}.");
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name  => _datasource?.Name;

        /// <inheritdoc />
        public override EssType Type => EssType.Datasource;

        #endregion
        
        #region IEssDatasource Members 

        /// <inheritdoc />
        public IEssServer Server => _server;

        /// <inheritdoc />
        public string ConnectionName => _datasource?.Connection;

        /// <inheritdoc />
        public EssDatasourceType DatasourceType => _datasource is null ? EssDatasourceType.UNKNOWN : ConnectionExtensions.FromModel(_datasource.Type, EssDatasourceType.UNKNOWN);

        /// <inheritdoc />
        public string Description => _datasource?.Description;

        /// <inheritdoc />
        public string QueryText => _datasource?.Query;

        /// <inheritdoc />
        public string Delimiter => _datasource?.Delimiter;

        /// <inheritdoc />
        public int? HeaderRow => (int?) _datasource?.HeaderRow;

        /// <inheritdoc />
        public long StartRow => _datasource?.StartRow ?? 0;

        /// <inheritdoc />
        public long EndRow => _datasource?.EndRow ?? 0;

        /// <inheritdoc />
        public string Sheet => _datasource?.Sheet;

        /// <inheritdoc />
        public string SourceApplicationName => _datasource?.Application;

        /// <inheritdoc />
        public string SourceCubeName => _datasource?.Cube;

        /// <inheritdoc />
        public List<EssDatasourceColumn> Columns => _datasource?.Columns.ToEssSharpColumns() ?? new List<EssDatasourceColumn>();

        /// <inheritdoc />
        public List<EssDatasourceQueryParameter> QueryParameters => _datasource?.QueryParameters.ToEssSharpQueryParameters() ?? new List<EssDatasourceQueryParameter>();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssDatasourceConnection"/>.</returns>
        public IEssDatasourceConnection GetConnection() => GetConnectionAsync()?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssDatasourceConnection"/>.</returns>
        public async Task<IEssDatasourceConnection> GetConnectionAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<GlobalConnectionsApi>();
                if ( await api.GlobalConnectionsGetConnectionDetailsAsync(connectionName: _datasource?.Connection, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } connection )
                    throw new Exception("Cannot get datasource connection.");

                return new EssDatasourceConnection(connection, Server as EssServer);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e ) 
            {
                throw new Exception($@"Unable get connection for ""{Name}"" datasource. {e.Message}", e);
            }
        }
        
        /// <inheritdoc />
        /// <returns>A <see cref="string"/>.</returns>
        public string Query( IEssDatasourceQueryInfo queryInfo ) => QueryAsync(queryInfo)?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A <see cref="string"/>.</returns>
        public async Task<string> QueryAsync( IEssDatasourceQueryInfo queryInfo, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<GlobalDatasourcesApi>();
                var results = await api.GlobalDatasourcesGetResultsAsync(body: new DatasourceQueryInfo(queryInfo.Query, queryInfo.Delimiter, ToQueryParameters(queryInfo)), cancellationToken: cancellationToken).ConfigureAwait(false);

                string streamId = null;

                if (Uri.TryCreate(results?.Links?.FirstOrDefault()?.Href?.TrimEnd('/'), UriKind.RelativeOrAbsolute, out Uri streamUri) )
                    streamId = streamUri?.Segments?.Last();

                if ( string.IsNullOrEmpty(streamId) )
                    throw new Exception("Unable to capture a valid stream ID.");

                if ( await api.GlobalDatasourcesGetDataWithHttpInfoAsync(streamId: streamId, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } response )
                    throw new Exception("Received an empty or invalid response.");

                return response.RawContent;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e ) 
            {
                throw new Exception($@"Unable to query the ""{Name}"" datasource. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Delete() => DeleteAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task DeleteAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                await RequestDeleteAsync(cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to delete datasource ""{Name}""{Scope}. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Update( EssDatasourceOptions options ) => UpdateAsync(options).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task UpdateAsync( EssDatasourceOptions options, CancellationToken cancellationToken = default )
        {
            var body = options.ToDatasource("change", Name);

            try
            {
                if ( await RequestUpdateAsync(body, cancellationToken).ConfigureAwait(false) is not { } updated )
                    throw new Exception("Received an empty or invalid response.");

                // The server answers the datasource as it keeps it, by the name of the path. This object keeps what it was if the server refuses.
                if ( string.IsNullOrEmpty(updated.Name) )
                    updated.Name = Name;

                _datasource = updated;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to change datasource ""{Name}""{Scope}. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public Stream QueryStream( IEssDatasourceQueryInfo queryInfo, bool includeHeaders = false, bool metadataOnly = false ) =>
            QueryStreamAsync(queryInfo, includeHeaders, metadataOnly).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<Stream> QueryStreamAsync( IEssDatasourceQueryInfo queryInfo, bool includeHeaders = false, bool metadataOnly = false, CancellationToken cancellationToken = default )
        {
            var body = ToQueryBody(queryInfo, delimited: false);

            try
            {
                var response = await RequestStreamAsync(body, includeHeaders, metadataOnly, cancellationToken).ConfigureAwait(false);

                return ToStream(response);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to stream the query of datasource ""{Name}""{Scope}. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public Stream QueryDelimitedStream( IEssDatasourceQueryInfo queryInfo, bool includeHeaders = false, bool metadataOnly = false ) =>
            QueryDelimitedStreamAsync(queryInfo, includeHeaders, metadataOnly).GetAwaiter().GetResult();

        /// <inheritdoc />
        public virtual async Task<Stream> QueryDelimitedStreamAsync( IEssDatasourceQueryInfo queryInfo, bool includeHeaders = false, bool metadataOnly = false, CancellationToken cancellationToken = default )
        {
            var body = ToQueryBody(queryInfo, delimited: true);

            try
            {
                var response = await RequestDelimitedStreamAsync(body, includeHeaders, metadataOnly, cancellationToken).ConfigureAwait(false);

                return ToStream(response);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to stream the delimited query of datasource ""{Name}""{Scope}. {e.Message}", e);
            }
        }

        #endregion

        #region Requests

        /// <summary>
        /// Gives where the datasource is, for the message of an exception that names it: nothing for a datasource of the server.
        /// </summary>
        protected virtual string Scope => string.Empty;

        /// <summary>
        /// Asks the server to delete the datasource.
        /// </summary>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        protected virtual Task RequestDeleteAsync( CancellationToken cancellationToken ) =>
            GetApi<GlobalDatasourcesApi>().GlobalDatasourcesDeleteDatasourceAsync(Name, 0, cancellationToken);

        /// <summary>
        /// Asks the server to replace the datasource with the body, and gives the datasource that the server answers.
        /// </summary>
        /// <param name="body">The datasource.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        protected virtual Task<Datasource> RequestUpdateAsync( Datasource body, CancellationToken cancellationToken ) =>
            GetApi<GlobalDatasourcesApi>().GlobalDatasourcesUpdateDatasourceAsync(Name, body, 0, cancellationToken);

        /// <summary>
        /// Asks the server to run the query and to stream the records as comma separated values.
        /// </summary>
        /// <param name="body">The query.</param>
        /// <param name="includeHeaders">True to have the names of the columns first.</param>
        /// <param name="metadataOnly">True to have only the names of the columns.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        protected virtual Task<ApiResponse<object>> RequestStreamAsync( DatasourceQueryInfo body, bool includeHeaders, bool metadataOnly, CancellationToken cancellationToken ) =>
            GetApi<GlobalDatasourcesApi>().GlobalDatasourcesGetDataStreamWithHttpInfoAsync(includeHeaders, metadataOnly, body, 0, cancellationToken);

        /// <summary>
        /// Asks the server to run the query and to stream the records with its own separators.
        /// </summary>
        /// <param name="body">The query.</param>
        /// <param name="includeHeaders">True to have the names of the columns first.</param>
        /// <param name="metadataOnly">True to have only the names of the columns.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        protected virtual Task<ApiResponse<object>> RequestDelimitedStreamAsync( DatasourceQueryInfo body, bool includeHeaders, bool metadataOnly, CancellationToken cancellationToken ) =>
            GetApi<GlobalDatasourcesApi>().GlobalDatasourcesGetDelimitedDataStreamWithHttpInfoAsync(includeHeaders, metadataOnly, body, 0, cancellationToken);

        /// <summary>
        /// Gives the body that the server takes for a query.
        /// </summary>
        /// <param name="queryInfo">The query.</param>
        /// <param name="delimited">True if the server is to separate the values with its own separators, which accepts a delimiter of one character only.</param>
        private static DatasourceQueryInfo ToQueryBody( IEssDatasourceQueryInfo queryInfo, bool delimited )
        {
            if ( queryInfo is null )
                throw new ArgumentNullException(nameof(queryInfo), "Query information is required to stream the query of a datasource.");

            if ( string.IsNullOrWhiteSpace(queryInfo.Query) )
                throw new ArgumentException("A query is required to stream the query of a datasource.", nameof(queryInfo));

            // The server streams its own separators and refuses a delimiter of more than one character, so only the delimited stream may ask for one.
            return new DatasourceQueryInfo(queryInfo.Query, delimited ? queryInfo.Delimiter : null, ToQueryParameters(queryInfo));
        }

        /// <summary>
        /// Gives the parameters of a query as the server takes them, the value of each by its name, or null if no parameter has a value.
        /// </summary>
        /// <param name="queryInfo">The query.</param>
        /// <exception cref="ArgumentException">A parameter has more than one value.</exception>
        private static Dictionary<string, object> ToQueryParameters( IEssDatasourceQueryInfo queryInfo )
        {
            var values = new Dictionary<string, object>();

            foreach ( var parameter in queryInfo.Parameters ?? new Dictionary<string, List<string>>() )
            {
                if ( parameter.Value is not { Count: > 0 } )
                    continue;

                // The server takes one value for a parameter, and fails to run a query that it is given a list for.
                if ( parameter.Value.Count > 1 )
                    throw new ArgumentException($@"The server takes one value for each parameter of a query, but parameter ""{parameter.Key}"" has {parameter.Value.Count}.", nameof(queryInfo));

                values[parameter.Key] = parameter.Value[0];
            }

            return values.Count > 0 ? values : null;
        }

        /// <summary>
        /// Gives the text that the server answered as a stream, or throws for the text that the server answers when it fails to run the query.
        /// </summary>
        /// <param name="response">The answer of the server.</param>
        private static Stream ToStream( ApiResponse<object> response )
        {
            if ( response is null )
                throw new Exception("Received an empty or invalid response.");

            var text = response.RawContent ?? string.Empty;

            // The server answers with a success when it fails to run the query, and puts the failure where the records would be.
            if ( text.StartsWith("Failed to stream", StringComparison.Ordinal) )
                throw new Exception(text.Trim());

            return new MemoryStream(new UTF8Encoding(false).GetBytes(text), writable: false);
        }

        #endregion

        #region System.Object Overrides

        /// <inheritdoc />
        /// <remarks>Provides the name of this datasource in the following format:<br />
        /// <b>&lt;datasource&gt;</b>.</remarks>
        public override string ToString() => $@"{_datasource?.Name}";

        #endregion
    }
}
