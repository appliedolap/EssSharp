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
    public class EssDatasourceConnection : EssObject, IEssDatasourceConnection
    {
        #region Private Data

        private readonly EssServer  _server;
        private          Connection _connection;

        #endregion

        #region Constructors

        /// <summary />
        internal EssDatasourceConnection( Connection connection, EssServer server ) : base(server?.Configuration, server?.Client)
        {
            _connection = connection ?? 
                throw new ArgumentNullException(nameof(connection), $"An API model {nameof(connection)} is required to create an {nameof(EssDatasourceConnection)}.");

            _server = server ??
                throw new ArgumentNullException(nameof(server), $"An {nameof(EssServer)} {nameof(server)} is required to create an {nameof(EssDatasourceConnection)}.");
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name  => _connection?.Name;

        /// <inheritdoc />
        public override EssType Type => EssType.DatasourceConnection;

        #endregion

        #region IEssDatasourceConnection Properties

        /// <inheritdoc />
        public IEssServer Server => _server;

        /// <inheritdoc />
        public EssDatasourceConnectionType ConnectionType => ConnectionExtensions.FromModel(_connection?.Type, EssDatasourceConnectionType.UNKNOWN);

        /// <inheritdoc />
        public EssDatasourceConnectionSubtype ConnectionSubtype => ConnectionExtensions.FromModel(_connection?.Subtype, EssDatasourceConnectionSubtype.UNKNOWN);

        /// <inheritdoc />
        public string Description { get =>_connection.Description; set => _connection.Description = value; }

        /// <inheritdoc />
        public string Path { get => _connection.Path; }

        /// <inheritdoc />
        public bool Catalog { get => _connection.Catalog; }

        /// <inheritdoc />
        public string Host { get => _connection.Host; }

        /// <inheritdoc />
        public int Port { get => _connection.Port; }

        /// <inheritdoc />
        public string User { get => _connection.User; }

        ///// <inheritdoc />
        //public string Password { get => _connection.Password; protected set => _connection.Password = value; }

        /// <inheritdoc />
        public bool Encrypted { get => _connection.Encrypted; }

        /// <inheritdoc />
        public string Token { get => _connection.Token; }
            
        /// <inheritdoc />
        public string Sid { get => _connection.Sid; }

        /// <inheritdoc />
        public string Service { get => _connection.Service; }
            
        /// <inheritdoc />
        public string Schema { get => _connection.Schema; }

        /// <inheritdoc />
        public string DbURL {  get => _connection.DbURL; }

        /// <inheritdoc />
        public string DbDriver { get => _connection.DbDriver; }

        /// <inheritdoc />
        public string DatasourceName { get => _connection.Datasource; }

        /// <inheritdoc />
        public string WalletPath { get => _connection.WalletPath; }

        /// <inheritdoc />
        public bool RepoWallet { get => _connection.RepoWallet;   }

        /// <inheritdoc />
        public int MinPoolSize { get => _connection.MinPoolSize; }

        /// <inheritdoc />
        public int MaxPoolSize { get => _connection.MaxPoolSize; }

        #endregion

        #region IEssDatasourceConnection Methods

        /// <inheritdoc />
        public virtual void TestConnection() => TestConnectionAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public virtual async Task TestConnectionAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<GlobalConnectionsApi>();
                await api.GlobalConnectionsTestConnectionExistingAsync( Name, 0, cancellationToken ).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch
            {
                throw;
            }
        }

        /// <inheritdoc />
        public virtual void DeleteConnection() => DeleteConnectionAsync().GetAwaiter().GetResult();


        /// <inheritdoc />
        public virtual async Task DeleteConnectionAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<GlobalConnectionsApi>();
                await api.GlobalConnectionsDeleteConnectionAsync(Name, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch
            {
                throw;
            }
        }

        /// <inheritdoc />
        public virtual List<IEssDatasourceConnection> GetDependentConnections() => GetDependentConnectionsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public virtual async Task<List<IEssDatasourceConnection>> GetDependentConnectionsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api   = GetApi<GlobalConnectionsApi>();
                var names = await api.GlobalConnectionsDependantconnectionsAsync(Name, 0, cancellationToken).ConfigureAwait(false) ?? new List<string>();

                var connections = new List<IEssDatasourceConnection>();

                foreach ( var name in names )
                    connections.Add(await _server.GetConnectionAsync(name, cancellationToken).ConfigureAwait(false));

                return connections;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the connections that depend on connection ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Update( EssDatasourceConnectionOptions options ) => UpdateAsync(options).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task UpdateAsync( EssDatasourceConnectionOptions options, CancellationToken cancellationToken = default )
        {
            var body = options.ToConnection("change", Name);

            try
            {
                if ( await RequestUpdateAsync(body, cancellationToken).ConfigureAwait(false) is not { } updated )
                    throw new Exception("Received an empty or invalid response.");

                // The server answers the connection as it keeps it. The connection keeps what it was if the server refuses.
                _connection = updated;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to change connection ""{Name}""{Scope}. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public string UploadWallet( Stream wallet ) => UploadWalletAsync(wallet).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<string> UploadWalletAsync( Stream wallet, CancellationToken cancellationToken = default )
        {
            if ( wallet is null )
                throw new ArgumentNullException(nameof(wallet), "A stream of the wallet file is required to upload the wallet of a connection.");

            try
            {
                if ( await RequestWalletAsync(wallet, cancellationToken).ConfigureAwait(false) is not { } location )
                    throw new Exception("Received an empty or invalid response.");

                return location.Path;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to upload the wallet of connection ""{Name}""{Scope}. {e.Message}", e);
            }
        }

        #endregion

        #region Requests

        /// <summary>
        /// Gives where the connection is, for the message of an exception that names it: nothing for a connection of the server.
        /// </summary>
        protected virtual string Scope => string.Empty;

        /// <summary>
        /// Asks the server to replace the connection with the body, and gives the connection that the server answers.
        /// </summary>
        /// <param name="body">The connection.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        protected virtual Task<Connection> RequestUpdateAsync( Connection body, CancellationToken cancellationToken ) =>
            GetApi<GlobalConnectionsApi>().GlobalConnectionsUpdateConnectionAsync(Name, body, 0, cancellationToken);

        /// <summary>
        /// Asks the server to keep the stream as the wallet of the connection, and gives where it keeps it.
        /// </summary>
        /// <param name="wallet">The wallet file.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        protected virtual Task<WalletLocation> RequestWalletAsync( Stream wallet, CancellationToken cancellationToken ) =>
            GetApi<GlobalConnectionsApi>().GlobalConnectionsWalletsAsync(Name, wallet, 0, cancellationToken);

        #endregion
    }
}
