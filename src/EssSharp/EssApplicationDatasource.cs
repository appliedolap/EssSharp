using System;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary />
    public class EssApplicationDatasource : EssDatasource, IEssApplicationDatasource
    {
        #region Private Data

        private readonly EssApplication _application;

        #endregion

        #region Constructors

        /// <summary />
        internal EssApplicationDatasource( Datasource datasource, EssApplication application ) : base(datasource, application?.Server as EssServer)
        {
            _application = application ??
                throw new ArgumentNullException(nameof(application), $"An {nameof(EssServer)} {nameof(application)} is required to create an {nameof(EssApplicationDatasource)}.");
        }

        #endregion

        #region IEssApplicationDatasource Members 

        /// <inheritdoc />
        public IEssApplication Application => _application;

        /// <inheritdoc />
        /// <exception cref="NotSupportedException">The server has no delimited stream for the datasources of an application.</exception>
        public override Task<System.IO.Stream> QueryDelimitedStreamAsync( IEssDatasourceQueryInfo queryInfo, bool includeHeaders = false, bool metadataOnly = false, CancellationToken cancellationToken = default ) =>
            Task.FromException<System.IO.Stream>(new NotSupportedException($@"The server has no delimited stream for datasource ""{Name}"" of application ""{_application.Name}"", only for the datasources of the server."));

        #endregion 

        #region Requests

        /// <inheritdoc />
        protected override string Scope => $@" of application ""{_application.Name}""";

        /// <inheritdoc />
        protected override Task RequestDeleteAsync( CancellationToken cancellationToken ) =>
            GetApi<ApplicationDatasourcesApi>().ApplicationDatasourcesDeleteDatasourceAsync(_application.Name, Name, 0, cancellationToken);

        /// <inheritdoc />
        protected override Task<Datasource> RequestUpdateAsync( Datasource body, CancellationToken cancellationToken ) =>
            GetApi<ApplicationDatasourcesApi>().ApplicationDatasourcesUpdateDatasourceAsync(_application.Name, Name, body, 0, cancellationToken);

        /// <inheritdoc />
        protected override Task<ApiResponse<object>> RequestStreamAsync( DatasourceQueryInfo body, bool includeHeaders, bool metadataOnly, CancellationToken cancellationToken ) =>
            GetApi<ApplicationDatasourcesApi>().ApplicationDatasourcesGetDataStreamWithHttpInfoAsync(_application.Name, includeHeaders, metadataOnly, body, 0, cancellationToken);

        #endregion

        #region System.Object Overrides

        /// <inheritdoc />
        /// <remarks>Provides the name of this datasource in the following format:<br />
        /// <b>&lt;application&gt;.&lt;datasource&gt;</b>.</remarks>
        public override string ToString() => $@"{_application?.Name}.{Name}".Trim('.');

        #endregion
    }
}
