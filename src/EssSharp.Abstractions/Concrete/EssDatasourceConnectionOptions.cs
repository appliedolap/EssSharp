using System;

namespace EssSharp
{
    /// <summary>
    /// Describes a connection, to make one, to test one that is not made yet, or to change one. The server takes the whole of it, so a
    /// connection that is changed keeps nothing of what these options carry that they leave out. They do not carry all that a connection has
    /// (see <see cref="IEssDatasourceConnection.Update(EssDatasourceConnectionOptions)"/>).
    /// </summary>
    public class EssDatasourceConnectionOptions
    {
        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="EssDatasourceConnectionOptions"/> class.
        /// </summary>
        public EssDatasourceConnectionOptions() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="EssDatasourceConnectionOptions"/> class.
        /// </summary>
        /// <param name="name">The name of the connection.</param>
        /// <param name="type">The type of the connection.</param>
        /// <param name="subtype">(optional) The subtype of the connection. The server decides it for a connection to files or to Essbase, whatever it is given.</param>
        /// <exception cref="ArgumentNullException">The name is null.</exception>
        public EssDatasourceConnectionOptions( string name, EssDatasourceConnectionType type, EssDatasourceConnectionSubtype subtype = EssDatasourceConnectionSubtype.UNKNOWN )
        {
            Name = name ??
                throw new ArgumentNullException(nameof(name), $"The name of a connection is required to create an {nameof(EssDatasourceConnectionOptions)}.");

            Type    = type;
            Subtype = subtype;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the name of the connection.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the type of the connection.
        /// </summary>
        public EssDatasourceConnectionType Type { get; set; }

        /// <summary>
        /// Gets or sets the subtype of the connection, or <see cref="EssDatasourceConnectionSubtype.UNKNOWN"/> to leave it to the server. The server decides
        /// the subtype of a connection to files or to Essbase, whatever it is given.
        /// </summary>
        public EssDatasourceConnectionSubtype Subtype { get; set; }

        /// <summary>
        /// Gets or sets the description of the connection.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Gets or sets the path of a connection of files, which is a folder of the catalog, such as <c>/shared</c>.
        /// </summary>
        public string Path { get; set; }

        /// <summary>
        /// Gets or sets the host of the server that the connection reaches.
        /// </summary>
        public string Host { get; set; }

        /// <summary>
        /// Gets or sets the port of the server that the connection reaches, or 0 for none.
        /// </summary>
        public int Port { get; set; }

        /// <summary>
        /// Gets or sets the user that the connection signs in as.
        /// </summary>
        public string User { get; set; }

        /// <summary>
        /// Gets or sets the password of the user. The server keeps it, and a connection that is read in the usual way has none.
        /// </summary>
        public string Password { get; set; }

        /// <summary>
        /// Gets or sets the token that the connection signs in with.
        /// </summary>
        public string Token { get; set; }

        /// <summary>
        /// Gets or sets the system identifier of a database.
        /// </summary>
        public string Sid { get; set; }

        /// <summary>
        /// Gets or sets the service of a database.
        /// </summary>
        public string Service { get; set; }

        /// <summary>
        /// Gets or sets the schema of a database.
        /// </summary>
        public string Schema { get; set; }

        /// <summary>
        /// Gets or sets the URL of a database, which the driver reads.
        /// </summary>
        public string DbURL { get; set; }

        /// <summary>
        /// Gets or sets the driver of a database.
        /// </summary>
        public string DbDriver { get; set; }

        /// <summary>
        /// Gets or sets the path of the wallet that a database is signed in to with.
        /// </summary>
        public string WalletPath { get; set; }

        /// <summary>
        /// Gets or sets whether the wallet is the one that the server keeps for the connection.
        /// </summary>
        public bool RepoWallet { get; set; }

        #endregion

        #region System.Object Overrides

        /// <inheritdoc />
        /// <remarks>Gives no password.</remarks>
        public override string ToString() => $@"{nameof(EssDatasourceConnectionOptions)} {{ Name = {Name}, Type = {Type}, Subtype = {Subtype} }}";

        #endregion
    }
}
