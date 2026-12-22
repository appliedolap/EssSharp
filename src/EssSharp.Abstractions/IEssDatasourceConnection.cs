using System;
using System.Collections.ObjectModel;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary />
    public interface IEssDatasourceConnection : IEssObject
    {
        /// <summary>
        /// Returns the server that contains this job.
        /// </summary>
        public IEssServer Server { get; }

        /// <summary>
        /// Returns the Connection Type.
        /// </summary>
        public EssDatasourceConnectionType ConnectionType { get; }

        /// <summary>
        /// Returns the Connection Subtype.
        /// </summary>
        public EssDatasourceConnectionSubtype ConnectionSubtype { get; }

        /// <summary>
        /// Returns Description.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Returns the Path.
        /// </summary>
        public string Path {get; }

        /// <summary>
        /// Returns the folder path.
        /// </summary>
        public bool Catalog { get; }

        /// <summary>
        /// Returns the host.
        /// </summary>
        public string Host { get; }

        /// <summary>
        /// Returns the port.
        /// </summary>
        public int Port { get; }

        /// <summary>
        /// Returns the user.
        /// </summary>
        public string User { get; }

        /// <summary>
        /// Returns 
        /// </summary>
        //public string Password { get; }

        /// <summary>
        /// Returns true if password is encrypted.
        /// </summary>
        public bool Encrypted { get; }

        /// <summary>
        /// Returns the token.
        /// </summary>
        public string Token { get; }

        /// <summary>
        ///
        /// </summary>
        public string Sid { get; }

        /// <summary>
        /// 
        /// </summary>
        public string Service { get; }

        /// <summary>
        /// Returns the schema.
        /// </summary>
        public string Schema { get; }

        /// <summary>
        /// Returns the cube URL.
        /// </summary>
        public string DbURL { get; }

        /// <summary>
        /// Returns the cube driver.
        /// </summary>
        public string DbDriver { get; }

        /// <summary>
        /// Returns the Datasource name.
        /// </summary>
        public string DatasourceName { get; }

        /// <summary>
        /// Returns the wallet path.
        /// </summary>
        public string WalletPath { get; }

        /// <summary>
        /// 
        /// </summary>
        public bool RepoWallet { get; }

        /// <summary>
        /// Returns the minimum pool size.
        /// </summary>
        public int MinPoolSize { get; }

        /// <summary>
        /// Returns the maximum pool size.
        /// </summary>
        public int MaxPoolSize { get; }

        /// <summary>
        /// Tests the connection
        /// </summary>
        public void TestConnection();

        /// <summary>
        /// Tests the connection
        /// </summary>
        /// <param name="cancellationToken"></param>
        public Task TestConnectionAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Delete a connection
        /// </summary>
        /// <remarks>Deleting an AI connection also drops the database credentials that it names, even when another connection names them.</remarks>
        public void DeleteConnection();

        /// <summary>
        /// Delete a connection
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <remarks>Deleting an AI connection also drops the database credentials that it names, even when another connection names them.</remarks>
        public Task DeleteConnectionAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates, in the database of this connection, the credential with which it calls a chat model.
        /// </summary>
        /// <param name="credentialName">The name of the credential.</param>
        /// <param name="credential">The signing key and the chat model.</param>
        /// <remarks>The connection is one to a database. The library has no member that lists or reads a credential, as the server's OpenAPI document has no request that does.
        /// The server drops the credentials that an AI connection names when that connection is deleted, even when another connection names them.</remarks>
        /// <exception cref="ArgumentNullException">The credential is null.</exception>
        /// <exception cref="ArgumentException">The name, or a property of the credential, is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400): it checks the key, and asks the chat model, before it keeps the credential.</exception>
        /// <exception cref="NotSupportedException">The connection is a connection of an application, or the server does not provide the endpoint (it answered with HTTP 404 or 405).</exception>
        public void CreateAiChatCredential( string credentialName, EssAiChatCredential credential );

        /// <summary>
        /// Asynchronously creates, in the database of this connection, the credential with which it calls a chat model.
        /// </summary>
        /// <param name="credentialName">The name of the credential.</param>
        /// <param name="credential">The signing key and the chat model.</param>
        /// <param name="cancellationToken" />
        /// <remarks>The connection is one to a database. The library has no member that lists or reads a credential, as the server's OpenAPI document has no request that does.
        /// The server drops the credentials that an AI connection names when that connection is deleted, even when another connection names them.</remarks>
        /// <exception cref="ArgumentNullException">The credential is null.</exception>
        /// <exception cref="ArgumentException">The name, or a property of the credential, is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400): it checks the key, and asks the chat model, before it keeps the credential.</exception>
        /// <exception cref="NotSupportedException">The connection is a connection of an application, or the server does not provide the endpoint (it answered with HTTP 404 or 405).</exception>
        public Task CreateAiChatCredentialAsync( string credentialName, EssAiChatCredential credential, CancellationToken cancellationToken = default );

        /// <summary>
        /// Deletes a chat credential from the database of this connection.
        /// </summary>
        /// <param name="credentialName">The name of the credential.</param>
        /// <exception cref="ArgumentException">The name is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), for example a name that the database has no credential of.</exception>
        /// <exception cref="NotSupportedException">The connection is a connection of an application, or the server does not provide the endpoint (it answered with HTTP 404 or 405).</exception>
        public void DeleteAiChatCredential( string credentialName );

        /// <summary>
        /// Asynchronously deletes a chat credential from the database of this connection.
        /// </summary>
        /// <param name="credentialName">The name of the credential.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException">The name is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), for example a name that the database has no credential of.</exception>
        /// <exception cref="NotSupportedException">The connection is a connection of an application, or the server does not provide the endpoint (it answered with HTTP 404 or 405).</exception>
        public Task DeleteAiChatCredentialAsync( string credentialName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates, in the database of this connection, the credential with which it calls an embedding model.
        /// </summary>
        /// <param name="credentialName">The name of the credential.</param>
        /// <param name="credential">The signing key and the embedding model.</param>
        /// <remarks>The connection is one to a database. The library has no member that lists or reads a credential, as the server's OpenAPI document has no request that does.
        /// The server drops the credentials that an AI connection names when that connection is deleted, even when another connection names them.</remarks>
        /// <exception cref="ArgumentNullException">The credential is null.</exception>
        /// <exception cref="ArgumentException">The name, or a property of the credential, is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), for example a name that the database has a credential of.</exception>
        /// <exception cref="NotSupportedException">The connection is a connection of an application, or the server does not provide the endpoint (it answered with HTTP 404 or 405).</exception>
        public void CreateAiVectorCredential( string credentialName, EssAiVectorCredential credential );

        /// <summary>
        /// Asynchronously creates, in the database of this connection, the credential with which it calls an embedding model.
        /// </summary>
        /// <param name="credentialName">The name of the credential.</param>
        /// <param name="credential">The signing key and the embedding model.</param>
        /// <param name="cancellationToken" />
        /// <remarks>The connection is one to a database. The library has no member that lists or reads a credential, as the server's OpenAPI document has no request that does.
        /// The server drops the credentials that an AI connection names when that connection is deleted, even when another connection names them.</remarks>
        /// <exception cref="ArgumentNullException">The credential is null.</exception>
        /// <exception cref="ArgumentException">The name, or a property of the credential, is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), for example a name that the database has a credential of.</exception>
        /// <exception cref="NotSupportedException">The connection is a connection of an application, or the server does not provide the endpoint (it answered with HTTP 404 or 405).</exception>
        public Task CreateAiVectorCredentialAsync( string credentialName, EssAiVectorCredential credential, CancellationToken cancellationToken = default );

        /// <summary>
        /// Deletes a vector credential from the database of this connection.
        /// </summary>
        /// <param name="credentialName">The name of the credential.</param>
        /// <exception cref="ArgumentException">The name is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), for example a name that the database has no credential of.</exception>
        /// <exception cref="NotSupportedException">The connection is a connection of an application, or the server does not provide the endpoint (it answered with HTTP 404 or 405).</exception>
        public void DeleteAiVectorCredential( string credentialName );

        /// <summary>
        /// Asynchronously deletes a vector credential from the database of this connection.
        /// </summary>
        /// <param name="credentialName">The name of the credential.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException">The name is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), for example a name that the database has no credential of.</exception>
        /// <exception cref="NotSupportedException">The connection is a connection of an application, or the server does not provide the endpoint (it answered with HTTP 404 or 405).</exception>
        public Task DeleteAiVectorCredentialAsync( string credentialName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a chat profile for this AI connection.
        /// </summary>
        /// <param name="profileName">The name of the profile.</param>
        /// <param name="description">The description, or null to send none.</param>
        /// <exception cref="ArgumentException">The name is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), for example a name that has a profile.</exception>
        /// <exception cref="NotSupportedException">The connection is a connection of an application, or the server does not provide the endpoint (it answered with HTTP 404 or 405).</exception>
        public void CreateAiChatProfile( string profileName, string description = null );

        /// <summary>
        /// Asynchronously creates a chat profile for this AI connection.
        /// </summary>
        /// <param name="profileName">The name of the profile.</param>
        /// <param name="description">The description, or null to send none.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException">The name is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), for example a name that has a profile.</exception>
        /// <exception cref="NotSupportedException">The connection is a connection of an application, or the server does not provide the endpoint (it answered with HTTP 404 or 405).</exception>
        public Task CreateAiChatProfileAsync( string profileName, string description = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Drops a chat profile of this AI connection.
        /// </summary>
        /// <param name="profileName">The name of the profile.</param>
        /// <exception cref="ArgumentException">The name is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), for example a profile that does not exist.</exception>
        /// <exception cref="NotSupportedException">The connection is a connection of an application, or the server does not provide the endpoint (it answered with HTTP 404 or 405).</exception>
        public void DeleteAiChatProfile( string profileName );

        /// <summary>
        /// Asynchronously drops a chat profile of this AI connection.
        /// </summary>
        /// <param name="profileName">The name of the profile.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException">The name is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), for example a profile that does not exist.</exception>
        /// <exception cref="NotSupportedException">The connection is a connection of an application, or the server does not provide the endpoint (it answered with HTTP 404 or 405).</exception>
        public Task DeleteAiChatProfileAsync( string profileName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Starts the job that builds the vector index of this AI connection, and waits for it to finish.
        /// </summary>
        /// <returns>The job as it finished, whether it succeeded or not; <see cref="IEssJob.ThrowIfFailed"/> throws when it failed.</returns>
        /// <remarks>The server takes the names of the index, of its chat profile and of its document directory from the settings of the connection. The job fails
        /// unless the <c>/shared</c> directory of the server's file catalog is mapped to object storage.</remarks>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), does not report the job that it started, or the job cannot be followed.</exception>
        /// <exception cref="NotSupportedException">The connection is a connection of an application, or the server does not provide the endpoint (it answered with HTTP 404 or 405).</exception>
        public IEssJob CreateAiVectorIndex();

        /// <summary>
        /// Asynchronously starts the job that builds the vector index of this AI connection, and waits for it to finish.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>The job as it finished, whether it succeeded or not; <see cref="IEssJob.ThrowIfFailed"/> throws when it failed.</returns>
        /// <remarks>The server takes the names of the index, of its chat profile and of its document directory from the settings of the connection. The job fails
        /// unless the <c>/shared</c> directory of the server's file catalog is mapped to object storage.</remarks>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), does not report the job that it started, or the job cannot be followed.</exception>
        /// <exception cref="NotSupportedException">The connection is a connection of an application, or the server does not provide the endpoint (it answered with HTTP 404 or 405).</exception>
        public Task<IEssJob> CreateAiVectorIndexAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Starts the job that drops the vector index of this AI connection, and waits for it to finish.
        /// </summary>
        /// <returns>The job as it finished, whether it succeeded or not; <see cref="IEssJob.ThrowIfFailed"/> throws when it failed.</returns>
        /// <remarks>The server can leave this job in progress without end, so give the asynchronous method a cancellation token that ends the wait.</remarks>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), does not report the job that it started, or the job cannot be followed.</exception>
        /// <exception cref="NotSupportedException">The connection is a connection of an application, or the server does not provide the endpoint (it answered with HTTP 404 or 405).</exception>
        public IEssJob DeleteAiVectorIndex();

        /// <summary>
        /// Asynchronously starts the job that drops the vector index of this AI connection, and waits for it to finish.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>The job as it finished, whether it succeeded or not; <see cref="IEssJob.ThrowIfFailed"/> throws when it failed.</returns>
        /// <remarks>The server can leave this job in progress without end, so give the asynchronous method a cancellation token that ends the wait.</remarks>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), does not report the job that it started, or the job cannot be followed.</exception>
        /// <exception cref="NotSupportedException">The connection is a connection of an application, or the server does not provide the endpoint (it answered with HTTP 404 or 405).</exception>
        public Task<IEssJob> DeleteAiVectorIndexAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Asks a question about the documents of a vector index of this AI connection.
        /// </summary>
        /// <param name="vectorIndexName">The name of the vector index.</param>
        /// <param name="profileName">The AI chat profile name.</param>
        /// <param name="documentDirectory">The name of the directory that holds the document files.</param>
        /// <param name="prompt">The question.</param>
        /// <param name="startNewConversation">Whether the question starts a new conversation under the profile name (the default), rather than continuing one.</param>
        /// <returns>The server's answer. The server's OpenAPI document does not describe the answer, so it is returned as the server sent it.</returns>
        /// <remarks>A question that starts a conversation makes a chat profile of the profile name, which stays even when the question fails.</remarks>
        /// <exception cref="ArgumentException">A name, the directory or the prompt is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), for example a vector index that does not exist.</exception>
        /// <exception cref="NotSupportedException">The connection is a connection of an application, or the server does not provide the endpoint (it answered with HTTP 404 or 405).</exception>
        public string NarrateAiVectorIndex( string vectorIndexName, string profileName, string documentDirectory, string prompt, bool startNewConversation = true );

        /// <summary>
        /// Asynchronously asks a question about the documents of a vector index of this AI connection.
        /// </summary>
        /// <param name="vectorIndexName">The name of the vector index.</param>
        /// <param name="profileName">The AI chat profile name.</param>
        /// <param name="documentDirectory">The name of the directory that holds the document files.</param>
        /// <param name="prompt">The question.</param>
        /// <param name="startNewConversation">Whether the question starts a new conversation under the profile name (the default), rather than continuing one.</param>
        /// <param name="cancellationToken" />
        /// <returns>The server's answer. The server's OpenAPI document does not describe the answer, so it is returned as the server sent it.</returns>
        /// <remarks>A question that starts a conversation makes a chat profile of the profile name, which stays even when the question fails.</remarks>
        /// <exception cref="ArgumentException">A name, the directory or the prompt is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), for example a vector index that does not exist.</exception>
        /// <exception cref="NotSupportedException">The connection is a connection of an application, or the server does not provide the endpoint (it answered with HTTP 404 or 405).</exception>
        public Task<string> NarrateAiVectorIndexAsync( string vectorIndexName, string profileName, string documentDirectory, string prompt, bool startNewConversation = true, CancellationToken cancellationToken = default );

    }
}
