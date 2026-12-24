using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary />
    public class EssApplicationDatasourceConnection : EssDatasourceConnection, IEssApplicationDatasourceConnection
    {
        #region Private Data

        private readonly EssApplication _application;

        #endregion

        #region Constructors

        /// <summary />
        internal EssApplicationDatasourceConnection( Connection connection, EssApplication application ) : base(connection, application?.Server as EssServer)
        {
            _application = application ??
                throw new ArgumentNullException(nameof(application), $"An {nameof(EssServer)} {nameof(application)} is required to create an {nameof(EssApplicationDatasourceConnection)}.");
        }

        #endregion

        #region IEssApplicationDatasourceConnection Properties

        /// <inheritdoc />
        public IEssApplication Application => _application;

        #endregion

        #region IEssDatasourceConnection Override Methods

        /// <inheritdoc />
        public override void DeleteConnection() => DeleteConnectionAsync()?.GetAwaiter().GetResult();

        /// <inheritdoc />
        public override async Task DeleteConnectionAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ApplicationConnectionsApi>();
                await api.ApplicationConnectionsDeleteConnectionAsync(Application.Name, Name, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch
            {
                throw;
            }
        }

        /// <inheritdoc />
        public override void TestConnection() => TestConnectionAsync()?.GetAwaiter().GetResult();

        /// <inheritdoc />
        public override async Task TestConnectionAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ApplicationConnectionsApi>();
                await api.ApplicationConnectionsTestConnectionExistingAsync(Application.Name, Name, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch
            {
                throw;
            }
        }

        /// <inheritdoc />
        /// <exception cref="NotSupportedException">The server does not tell the dependents of a connection of an application.</exception>
        public override List<IEssDatasourceConnection> GetDependentConnections() =>
            throw new NotSupportedException(NoDependents);

        /// <inheritdoc />
        /// <exception cref="NotSupportedException">The server does not tell the dependents of a connection of an application.</exception>
        public override Task<List<IEssDatasourceConnection>> GetDependentConnectionsAsync( CancellationToken cancellationToken = default ) =>
            Task.FromException<List<IEssDatasourceConnection>>(new NotSupportedException(NoDependents));

        #endregion

        #region Requests

        /// <summary>
        /// The message of the exception for the dependents of a connection of an application.
        /// </summary>
        private string NoDependents => $@"The server does not tell the connections that depend on connection ""{Name}"" of application ""{_application.Name}"", only those that depend on a connection of the server.";

        /// <inheritdoc />
        protected override string Scope => $@" of application ""{_application.Name}""";

        /// <inheritdoc />
        protected override Task<Connection> RequestUpdateAsync( Connection body, CancellationToken cancellationToken ) =>
            GetApi<ApplicationConnectionsApi>().ApplicationConnectionsUpdateConnectionAsync(_application.Name, Name, body, 0, cancellationToken);

        /// <inheritdoc />
        protected override Task<WalletLocation> RequestWalletAsync( Stream wallet, CancellationToken cancellationToken ) =>
            GetApi<ApplicationConnectionsApi>().ApplicationConnectionsWalletsAsync(_application.Name, Name, wallet, 0, cancellationToken);

        #endregion
    }
}
