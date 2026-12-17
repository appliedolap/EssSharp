using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data.Common;
using System.IO;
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
        public void DeleteConnection();

        /// <summary>
        /// Delete a connection
        /// </summary>
        /// <param name="cancellationToken"></param>
        public Task DeleteConnectionAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the connections of the server that depend on this one, such as an AI connection that uses a connection to a database.
        /// </summary>
        /// <exception cref="NotSupportedException">This is a connection of an application, of which the server does not tell the dependents.</exception>
        /// <exception cref="Exception">The server refused the request.</exception>
        /// <remarks>The server gives no connection for a name that is not a connection, as it does for a connection that nothing depends on.</remarks>
        public List<IEssDatasourceConnection> GetDependentConnections();

        /// <summary>
        /// Asynchronously gets the connections of the server that depend on this one, such as an AI connection that uses a connection to a database.
        /// </summary>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        /// <exception cref="NotSupportedException">This is a connection of an application, of which the server does not tell the dependents.</exception>
        /// <exception cref="Exception">The server refused the request.</exception>
        /// <remarks>The server gives no connection for a name that is not a connection, as it does for a connection that nothing depends on.</remarks>
        public Task<List<IEssDatasourceConnection>> GetDependentConnectionsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Changes the connection to what the options describe, and updates the properties of this object to what the server answers.
        /// </summary>
        /// <param name="options">The options of the connection. They stand for the whole connection, so a property of <see cref="EssDatasourceConnectionOptions"/> that they leave
        /// out is cleared, and they may leave out the name or give the name of this connection.</param>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        /// <exception cref="ArgumentException">The options give another name than that of this connection, or a type that is <see cref="EssDatasourceConnectionType.UNKNOWN"/> or not one of its enumeration, or a subtype that is not one of its enumeration.</exception>
        /// <exception cref="Exception">The server refused the request.</exception>
        /// <remarks>The server ignores the name of the options, so it never renames a connection. It replaces the whole of the connection. For a connection that is not there
        /// any longer, because another request deleted it, the server makes it again. The options carry only some of what a connection has. A connection to files keeps no
        /// timeout of a transfer, region, URL or other property that the options leave out, for the server never keeps them for such a connection, so nothing is lost of those. The
        /// connections of the AI that the server makes have properties that the options cannot give (the credentials of their chat and vector models, the models, the region and the
        /// like), which were not probed, so do not change one with the options.</remarks>
        public void Update( EssDatasourceConnectionOptions options );

        /// <summary>
        /// Asynchronously changes the connection to what the options describe, and updates the properties of this object to what the server answers.
        /// </summary>
        /// <param name="options">The options of the connection. They stand for the whole connection, so a property of <see cref="EssDatasourceConnectionOptions"/> that they leave
        /// out is cleared, and they may leave out the name or give the name of this connection.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        /// <exception cref="ArgumentException">The options give another name than that of this connection, or a type that is <see cref="EssDatasourceConnectionType.UNKNOWN"/> or not one of its enumeration, or a subtype that is not one of its enumeration.</exception>
        /// <exception cref="Exception">The server refused the request.</exception>
        /// <remarks>The server ignores the name of the options, so it never renames a connection. It replaces the whole of the connection. For a connection that is not there
        /// any longer, because another request deleted it, the server makes it again. The options carry only some of what a connection has. A connection to files keeps no
        /// timeout of a transfer, region, URL or other property that the options leave out, for the server never keeps them for such a connection, so nothing is lost of those. The
        /// connections of the AI that the server makes have properties that the options cannot give (the credentials of their chat and vector models, the models, the region and the
        /// like), which were not probed, so do not change one with the options.</remarks>
        public Task UpdateAsync( EssDatasourceConnectionOptions options, CancellationToken cancellationToken = default );

        /// <summary>
        /// Uploads the wallet file of the connection, such as the wallet that signs in to an Oracle Autonomous Data Warehouse.
        /// </summary>
        /// <param name="wallet">The stream of the wallet file, which is read to its end.</param>
        /// <returns>The path that the server keeps the wallet at.</returns>
        /// <exception cref="ArgumentNullException">The stream is null.</exception>
        /// <exception cref="Exception">The server refused the request.</exception>
        /// <remarks>The server keeps what it is sent as the file wallet.zip, without reading it, and so takes any file. It keeps a wallet by the name of the connection
        /// whether the connection is there or not, and deletes it when it deletes the connection.</remarks>
        public string UploadWallet( Stream wallet );

        /// <summary>
        /// Asynchronously uploads the wallet file of the connection, such as the wallet that signs in to an Oracle Autonomous Data Warehouse.
        /// </summary>
        /// <param name="wallet">The stream of the wallet file, which is read to its end.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        /// <returns>The path that the server keeps the wallet at.</returns>
        /// <exception cref="ArgumentNullException">The stream is null.</exception>
        /// <exception cref="Exception">The server refused the request.</exception>
        /// <remarks>The server keeps what it is sent as the file wallet.zip, without reading it, and so takes any file. It keeps a wallet by the name of the connection
        /// whether the connection is there or not, and deletes it when it deletes the connection.</remarks>
        public Task<string> UploadWalletAsync( Stream wallet, CancellationToken cancellationToken = default );

    }
}
