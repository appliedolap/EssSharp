using System;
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
        private readonly Connection _connection;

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
        public EssDatasourceConnectionType ConnectionType => Enum.IsDefined(typeof(EssDatasourceConnectionType), (EssDatasourceConnectionType) _connection.Type) ? (EssDatasourceConnectionType) _connection.Type : EssDatasourceConnectionType.UNKNOWN;

        /// <inheritdoc />
        public EssDatasourceConnectionSubtype ConnectionSubtype => Enum.IsDefined(typeof(EssDatasourceConnectionSubtype), (EssDatasourceConnectionSubtype) _connection?.Subtype) ? (EssDatasourceConnectionSubtype)_connection.Subtype : EssDatasourceConnectionSubtype.UNKNOWN;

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
        public int MaxPoolSize { get => _connection.MinPoolSize;  }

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
        public void CreateAiChatCredential( string credentialName, EssAiChatCredential credential ) => CreateAiChatCredentialAsync(credentialName, credential).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task CreateAiChatCredentialAsync( string credentialName, EssAiChatCredential credential, CancellationToken cancellationToken = default )
        {
            RequireServerConnection();

            if ( string.IsNullOrWhiteSpace(credentialName) )
                throw new ArgumentException("A credential name is required to create a chat credential.", nameof(credentialName));

            if ( credential is null )
                throw new ArgumentNullException(nameof(credential), "A credential is required to create a chat credential.");

            if ( string.IsNullOrWhiteSpace(credential.UserOcid) )
                throw new ArgumentException("A chat credential requires a UserOcid.", nameof(credential));

            if ( string.IsNullOrWhiteSpace(credential.TenancyOcid) )
                throw new ArgumentException("A chat credential requires a TenancyOcid.", nameof(credential));

            if ( string.IsNullOrWhiteSpace(credential.CompartmentOcid) )
                throw new ArgumentException("A chat credential requires a CompartmentOcid.", nameof(credential));

            if ( string.IsNullOrWhiteSpace(credential.PrivateKey) )
                throw new ArgumentException("A chat credential requires a PrivateKey.", nameof(credential));

            if ( string.IsNullOrWhiteSpace(credential.Fingerprint) )
                throw new ArgumentException("A chat credential requires a Fingerprint.", nameof(credential));

            if ( string.IsNullOrWhiteSpace(credential.ChatModel) )
                throw new ArgumentException("A chat credential requires a ChatModel.", nameof(credential));

            try
            {
                var api  = GetApi<AIApi>();
                var body = new OCIChatCredentialSigningKeyDTO(
                    userOcid:        credential.UserOcid,
                    tenancyOcid:     credential.TenancyOcid,
                    privateKey:      credential.PrivateKey,
                    fingerprint:     credential.Fingerprint,
                    chatModel:       credential.ChatModel,
                    compartmentOcid: credential.CompartmentOcid);

                await api.AICreateOCIChatCredentialUsingSingingKeyAsync(Name, credentialName, body, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw EssAiRequests.Failure(e, $@"Unable to create the chat credential ""{credentialName}"" with connection ""{Name}"".");
            }
        }

        /// <inheritdoc />
        public void DeleteAiChatCredential( string credentialName ) => DeleteAiChatCredentialAsync(credentialName).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task DeleteAiChatCredentialAsync( string credentialName, CancellationToken cancellationToken = default )
        {
            RequireServerConnection();

            if ( string.IsNullOrWhiteSpace(credentialName) )
                throw new ArgumentException("A credential name is required to delete a chat credential.", nameof(credentialName));

            try
            {
                var api = GetApi<AIApi>();
                await api.AIDropOCIChatCredentialAsync(Name, credentialName, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw EssAiRequests.Failure(e, $@"Unable to delete the chat credential ""{credentialName}"" of connection ""{Name}"".");
            }
        }

        /// <inheritdoc />
        public void CreateAiVectorCredential( string credentialName, EssAiVectorCredential credential ) => CreateAiVectorCredentialAsync(credentialName, credential).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task CreateAiVectorCredentialAsync( string credentialName, EssAiVectorCredential credential, CancellationToken cancellationToken = default )
        {
            RequireServerConnection();

            if ( string.IsNullOrWhiteSpace(credentialName) )
                throw new ArgumentException("A credential name is required to create a vector credential.", nameof(credentialName));

            if ( credential is null )
                throw new ArgumentNullException(nameof(credential), "A credential is required to create a vector credential.");

            if ( string.IsNullOrWhiteSpace(credential.UserOcid) )
                throw new ArgumentException("A vector credential requires a UserOcid.", nameof(credential));

            if ( string.IsNullOrWhiteSpace(credential.TenancyOcid) )
                throw new ArgumentException("A vector credential requires a TenancyOcid.", nameof(credential));

            if ( string.IsNullOrWhiteSpace(credential.CompartmentOcid) )
                throw new ArgumentException("A vector credential requires a CompartmentOcid.", nameof(credential));

            if ( string.IsNullOrWhiteSpace(credential.PrivateKey) )
                throw new ArgumentException("A vector credential requires a PrivateKey.", nameof(credential));

            if ( string.IsNullOrWhiteSpace(credential.Fingerprint) )
                throw new ArgumentException("A vector credential requires a Fingerprint.", nameof(credential));

            if ( string.IsNullOrWhiteSpace(credential.Url) )
                throw new ArgumentException("A vector credential requires a Url.", nameof(credential));

            if ( string.IsNullOrWhiteSpace(credential.EmbedModel) )
                throw new ArgumentException("A vector credential requires an EmbedModel.", nameof(credential));

            try
            {
                var api  = GetApi<AIApi>();
                var body = new OCIVectorCredentialDTO(
                    userOcid:        credential.UserOcid,
                    tenancyOcid:     credential.TenancyOcid,
                    compartmentOcid: credential.CompartmentOcid,
                    privateKey:      credential.PrivateKey,
                    fingerprint:     credential.Fingerprint,
                    url:             credential.Url,
                    embedModel:      credential.EmbedModel);

                await api.AICreateOCIVectorCredentialAsync(Name, credentialName, body, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw EssAiRequests.Failure(e, $@"Unable to create the vector credential ""{credentialName}"" with connection ""{Name}"".");
            }
        }

        /// <inheritdoc />
        public void DeleteAiVectorCredential( string credentialName ) => DeleteAiVectorCredentialAsync(credentialName).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task DeleteAiVectorCredentialAsync( string credentialName, CancellationToken cancellationToken = default )
        {
            RequireServerConnection();

            if ( string.IsNullOrWhiteSpace(credentialName) )
                throw new ArgumentException("A credential name is required to delete a vector credential.", nameof(credentialName));

            try
            {
                var api = GetApi<AIApi>();
                await api.AIDropOCIVectorCredentialAsync(Name, credentialName, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw EssAiRequests.Failure(e, $@"Unable to delete the vector credential ""{credentialName}"" of connection ""{Name}"".");
            }
        }

        /// <inheritdoc />
        public void CreateAiChatProfile( string profileName, string description = null ) => CreateAiChatProfileAsync(profileName, description).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task CreateAiChatProfileAsync( string profileName, string description = null, CancellationToken cancellationToken = default )
        {
            RequireServerConnection();

            if ( string.IsNullOrWhiteSpace(profileName) )
                throw new ArgumentException("A profile name is required to create a chat profile.", nameof(profileName));

            try
            {
                var api = GetApi<AIApi>();
                await api.AICreateOCIChatProfileAsync(Name, profileName, description, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw EssAiRequests.Failure(e, $@"Unable to create the chat profile ""{profileName}"" for connection ""{Name}"".");
            }
        }

        /// <inheritdoc />
        public void DeleteAiChatProfile( string profileName ) => DeleteAiChatProfileAsync(profileName).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task DeleteAiChatProfileAsync( string profileName, CancellationToken cancellationToken = default )
        {
            RequireServerConnection();

            if ( string.IsNullOrWhiteSpace(profileName) )
                throw new ArgumentException("A profile name is required to delete a chat profile.", nameof(profileName));

            try
            {
                var api = GetApi<AIApi>();
                await api.AIDropOCIChatProfileAsync(Name, profileName, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw EssAiRequests.Failure(e, $@"Unable to delete the chat profile ""{profileName}"" of connection ""{Name}"".");
            }
        }

        /// <inheritdoc />
        public IEssJob CreateAiVectorIndex() => CreateAiVectorIndexAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<IEssJob> CreateAiVectorIndexAsync( CancellationToken cancellationToken = default )
        {
            RequireServerConnection();

            try
            {
                var api      = GetApi<AIApi>();
                var response = await api.AICreateVectorIndexJobWithHttpInfoAsync(Name, 0, cancellationToken).ConfigureAwait(false);

                return await EssAiRequests.WaitForJobAsync(response, _server, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw EssAiRequests.Failure(e, $@"Unable to build the vector index of connection ""{Name}"".");
            }
        }

        /// <inheritdoc />
        public IEssJob DeleteAiVectorIndex() => DeleteAiVectorIndexAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<IEssJob> DeleteAiVectorIndexAsync( CancellationToken cancellationToken = default )
        {
            RequireServerConnection();

            try
            {
                var api      = GetApi<AIApi>();
                var response = await api.AIDropVectorIndexJobWithHttpInfoAsync(Name, 0, cancellationToken).ConfigureAwait(false);

                return await EssAiRequests.WaitForJobAsync(response, _server, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw EssAiRequests.Failure(e, $@"Unable to drop the vector index of connection ""{Name}"".");
            }
        }

        /// <inheritdoc />
        public string NarrateAiVectorIndex( string vectorIndexName, string profileName, string documentDirectory, string prompt, bool startNewConversation = true ) => NarrateAiVectorIndexAsync(vectorIndexName, profileName, documentDirectory, prompt, startNewConversation).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<string> NarrateAiVectorIndexAsync( string vectorIndexName, string profileName, string documentDirectory, string prompt, bool startNewConversation = true, CancellationToken cancellationToken = default )
        {
            RequireServerConnection();

            if ( string.IsNullOrWhiteSpace(vectorIndexName) )
                throw new ArgumentException("A vector index name is required to ask about its documents.", nameof(vectorIndexName));

            if ( string.IsNullOrWhiteSpace(profileName) )
                throw new ArgumentException("An AI chat profile name is required to ask about documents.", nameof(profileName));

            if ( string.IsNullOrWhiteSpace(documentDirectory) )
                throw new ArgumentException("A document directory is required to ask about documents.", nameof(documentDirectory));

            if ( string.IsNullOrWhiteSpace(prompt) )
                throw new ArgumentException("A prompt is required to ask about documents.", nameof(prompt));

            try
            {
                var api      = GetApi<AIApi>();
                var response = await api.AINarrateVectorIndexWithHttpInfoAsync(
                    aiConnectionName:  Name,
                    vectorIndexName:   vectorIndexName,
                    profileName:       profileName,
                    docDirName:        documentDirectory,
                    prompt:            prompt,
                    isConvStart:       startNewConversation,
                    cancellationToken: cancellationToken).ConfigureAwait(false);

                return EssAiRequests.ReadText(response);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw EssAiRequests.Failure(e, $@"Unable to ask about the vector index ""{vectorIndexName}"" of connection ""{Name}"".");
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Refuses the AI members on a connection of an application: their requests name a connection of the server, so they would
        /// reach whatever connection of the server has the same name.
        /// </summary>
        private void RequireServerConnection()
        {
            if ( this is EssApplicationDatasourceConnection )
                throw new NotSupportedException($@"""{Name}"" is a connection of an application, and the AI members are for a connection of the server.");
        }

        #endregion
    }
}
