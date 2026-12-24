using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary />
    public interface IEssApplication : IEssObject
    {
        #region Properties

        /// <summary>
        /// Returns the server that contains this application.
        /// </summary>
        /// <returns>The server that contains this application.</returns>
        IEssServer Server { get; }

        #endregion

        #region Methods

        /// <summary>
        /// Create a new cube on an Application
        /// </summary>
        /// <param name="cubeName" />
        /// <param name="options">Options for creating a cube.</param>
        public IEssCube CreateCube( string cubeName, EssDatabaseCreationOptions options = null );

        /// <summary>
        /// Create a new cube on an Application
        /// </summary>
        /// <param name="cubeName" />
        /// <param name="options">Options for creating a cube</param>
        /// <param name="cancellationToken" />
        public Task<IEssCube> CreateCubeAsync( string cubeName, EssDatabaseCreationOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a new cube (and application) from an existing server file.
        /// </summary>
        /// <param name="cubeName" />
        /// <param name="options">Options for creating a cube from a workbook.</param>
        public IEssCube CreateCubeFromLcm( string cubeName, EssJobImportLcmOptions options );

        /// <summary>
        /// Asynchronously creates a new cube (and application) from a server file.
        /// </summary>
        /// <param name="cubeName" />
        /// <param name="options">Options for creating a cube from a Lcm.</param>
        /// <param name="cancellationToken" />
        public Task<IEssCube> CreateCubeFromLcmAsync( string cubeName, EssJobImportLcmOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a new cube (and application) from a local Lcm file path.
        /// </summary>
        /// <param name="cubeName" />
        /// <param name="localWorkbookPath">Local path to workbook.</param>
        /// <param name="options">Options for creating a cube from a workbook.</param>
        public IEssCube CreateCubeFromLcm( string cubeName, string localLcmPath, EssJobImportLcmOptions options = null );

        /// <summary>
        /// Asynchronously creates a new cube (and application) from a local Lcm file path.
        /// </summary>
        /// <param name="cubeName" />
        /// <param name="localLcmPath">Local path to Lcm.</param>
        /// <param name="options">Options for creating a cube from a Lcm.</param>
        /// <param name="cancellationToken" />
        public Task<IEssCube> CreateCubeFromLcmAsync( string cubeName, string localLcmPath, EssJobImportLcmOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a new cube (and application) from a Lcm stream.
        /// </summary>
        /// <param name="cubeName" />
        /// <param name="stream">Lcm stream.</param>
        /// <param name="options">Options for creating a cube from a Lcm.</param>
        public IEssCube CreateCubeFromLcm( string cubeName, Stream stream, EssJobImportLcmOptions options = null );

        /// <summary>
        /// Asynchronously creates a new cube (and application) from a Lcm stream.
        /// </summary>
        /// <param name="cubeName" />
        /// <param name="stream">Lcm stream.</param>
        /// <param name="options">Options for creating a cube from a Lcm.</param>
        /// <param name="cancellationToken" />
        public Task<IEssCube> CreateCubeFromLcmAsync( string cubeName, Stream stream, EssJobImportLcmOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a new cube (and application) from an existing server file.
        /// </summary>
        /// <param name="cubeName" />
        /// <param name="options">Options for creating a cube from a workbook.</param>
        public IEssCube CreateCubeFromWorkbook( string cubeName, EssJobImportExcelOptions options );

        /// <summary>
        /// Asynchronously creates a new cube (and application) from a server file.
        /// </summary>
        /// <param name="cubeName" />
        /// <param name="options">Options for creating a cube from a workbook.</param>
        /// <param name="cancellationToken" />
        public Task<IEssCube> CreateCubeFromWorkbookAsync( string cubeName, EssJobImportExcelOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a new cube (and application) from a local workbook file path.
        /// </summary>
        /// <param name="cubeName" />
        /// <param name="localWorkbookPath">Local path to workbook.</param>
        /// <param name="options">Options for creating a cube from a workbook.</param>
        public IEssCube CreateCubeFromWorkbook( string cubeName, string localWorkbookPath, EssJobImportExcelOptions options = null );

        /// <summary>
        /// Asynchronously creates a new cube (and application) from a local workbook file path.
        /// </summary>
        /// <param name="cubeName" />
        /// <param name="localWorkbookPath">Local path to workbook.</param>
        /// <param name="options">Options for creating a cube from a workbook.</param>
        /// <param name="cancellationToken" />
        public Task<IEssCube> CreateCubeFromWorkbookAsync( string cubeName, string localWorkbookPath, EssJobImportExcelOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a new cube (and application) from a workbook stream.
        /// </summary>
        /// <param name="cubeName" />
        /// <param name="stream">Workbook stream.</param>
        /// <param name="options">Options for creating a cube from a workbook.</param>
        public IEssCube CreateCubeFromWorkbook( string cubeName, Stream stream, EssJobImportExcelOptions options = null );

        /// <summary>
        /// Asynchronously creates a new cube (and application) from a workbook stream.
        /// </summary>
        /// <param name="cubeName" />
        /// <param name="stream">Workbook stream.</param>
        /// <param name="options">Options for creating a cube from a workbook.</param>
        /// <param name="cancellationToken" />
        public Task<IEssCube> CreateCubeFromWorkbookAsync( string cubeName, Stream stream, EssJobImportExcelOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Create an application variable.
        /// </summary>
        /// <param name="varName" />
        /// <param name="value" />
        public IEssApplicationVariable CreateApplicationVariable( string varName, string value );

        /// <summary>
        /// Asynchronously create an application variable.
        /// </summary>
        /// <param name="varName" />
        /// <param name="value" />
        /// <param name="cancellationToken" />
        public Task<IEssApplicationVariable> CreateApplicationVariableAsync( string varName, string value, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a configuration of the application, which makes one of its settings.
        /// </summary>
        /// <param name="key">The key of the setting. Give a setting made for a single cube the cube's name, as in <c>QUERYRESULTLIMIT Basic</c>.</param>
        /// <param name="value">The value of the setting.</param>
        /// <exception cref="ArgumentException">The key is null, empty, or has nothing but whitespace and control characters.</exception>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        /// <remarks>
        /// The server refuses a key that is not one of the settings an application can have, which <see cref="GetConfigurationKeys(string, bool?)"/>
        /// lists, and a configuration the application has already. It does not check the value of every setting: it stored MAYBE for
        /// <c>IGNORECONSTANTS</c>, which is written <c>TRUE | FALSE</c>, and refused a run of letters for <c>MAX_RESPONSE_GRID_SIZE</c>,
        /// which takes a number. It drops the whitespace around a key and a value, and stores a value of non-ASCII characters as given. A
        /// value is one word. The server splits one of several at its first
        /// whitespace and takes the first word for part of the key, so a key of <c>QUERYRESULTLIMIT</c> and a value of <c>Basic 100000</c>
        /// are stored as the key <c>QUERYRESULTLIMIT Basic</c> and the value <c>100000</c>, and the server then answers HTTP 400, which this
        /// throws, or answers with a value that is not the one it stored. Name the cube in the key instead.
        /// </remarks>
        /// <returns>The configuration that was created, with the value the server stored.</returns>
        public IEssApplicationConfiguration CreateConfiguration( string key, string value );

        /// <summary>
        /// Asynchronously creates a configuration of the application, which makes one of its settings.
        /// </summary>
        /// <param name="key">The key of the setting. Give a setting made for a single cube the cube's name, as in <c>QUERYRESULTLIMIT Basic</c>.</param>
        /// <param name="value">The value of the setting.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException">The key is null, empty, or has nothing but whitespace and control characters.</exception>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        /// <remarks>
        /// The server refuses a key that is not one of the settings an application can have, which <see cref="GetConfigurationKeysAsync(string, bool?, CancellationToken)"/>
        /// lists, and a configuration the application has already. It does not check the value of every setting: it stored MAYBE for
        /// <c>IGNORECONSTANTS</c>, which is written <c>TRUE | FALSE</c>, and refused a run of letters for <c>MAX_RESPONSE_GRID_SIZE</c>,
        /// which takes a number. It drops the whitespace around a key and a value, and stores a value of non-ASCII characters as given. A
        /// value is one word. The server splits one of several at its first
        /// whitespace and takes the first word for part of the key, so a key of <c>QUERYRESULTLIMIT</c> and a value of <c>Basic 100000</c>
        /// are stored as the key <c>QUERYRESULTLIMIT Basic</c> and the value <c>100000</c>, and the server then answers HTTP 400, which this
        /// throws, or answers with a value that is not the one it stored. Name the cube in the key instead.
        /// </remarks>
        /// <returns>The configuration that was created, with the value the server stored.</returns>
        public Task<IEssApplicationConfiguration> CreateConfigurationAsync( string key, string value, CancellationToken cancellationToken = default );

        /// <summary>
        /// Add user permissions to an application.
        /// </summary>
        /// <param name="id"> Group or User ID.</param>
        /// <param name="applicationRole" />
        /// <returns></returns>
        public IEssApplicationPermission CreatePermissions( string id, EssApplicationRole applicationRole );

        /// <summary>
        /// Asynchronously add user permissions to an application. 
        /// </summary>
        /// <param name="id">Group or User ID.</param>
        /// <param name="applicationRole">User permission level.</param>
        /// <param name="isGroup">If creating a group permission, true.</param>
        /// <param name="cancellationToken"></param>
        public Task<IEssApplicationPermission> CreatePermissionsAsync( string id, EssApplicationRole applicationRole, bool isGroup = false, CancellationToken cancellationToken = default );

        /// <summary>
        /// Delete cube from applicaton.
        /// </summary>
        /// <param name="cubeName"></param>
        public void DeleteCube( string cubeName );

        /// <summary>
        /// Asyncronously delete cube from application.
        /// </summary>
        /// <param name="cubeName"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public Task DeleteCubeAsync( string cubeName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Downloads the latest log file for this application.
        /// </summary>
        public Stream DownloadLatestLogFile();

        /// <summary>
        /// Asynchronously downloads the latest log file for this application.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<Stream> DownloadLatestLogFileAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Downloads the latest log file for this application.
        /// </summary>
        public string DownloadLatestLogFileString();

        /// <summary>
        /// Asynchronously downloads the latest log file for this application.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<string> DownloadLatestLogFileStringAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Edits the values of several of the application's configurations, in one request.
        /// </summary>
        /// <param name="values">The new value of each configuration, by its key.</param>
        /// <returns>The configurations as edited, in the order given.</returns>
        /// <exception cref="ArgumentNullException">The values are null.</exception>
        /// <exception cref="ArgumentException">A key is null, empty, or has nothing but whitespace and control characters, or a value is null. Nothing is edited.</exception>
        /// <remarks>
        /// This is not all or nothing. The server edits the configurations in the order given and stops at the first it refuses, so those
        /// before it stay edited and those after it are not, and the exception says which it refused. It refuses a configuration the
        /// application does not have: an edit never adds one. It drops the whitespace around a value. A value is one word, and what the
        /// server does with one of several is described at <see cref="IEssApplicationConfiguration.Edit(string)"/>. Nothing is sent when
        /// there are no values.
        /// </remarks>
        public List<IEssApplicationConfiguration> EditConfigurations( IEnumerable<KeyValuePair<string, string>> values );

        /// <summary>
        /// Asynchronously edits the values of several of the application's configurations, in one request.
        /// </summary>
        /// <param name="values">The new value of each configuration, by its key.</param>
        /// <param name="cancellationToken" />
        /// <returns>The configurations as edited, in the order given.</returns>
        /// <exception cref="ArgumentNullException">The values are null.</exception>
        /// <exception cref="ArgumentException">A key is null, empty, or has nothing but whitespace and control characters, or a value is null. Nothing is edited.</exception>
        /// <remarks>
        /// This is not all or nothing. The server edits the configurations in the order given and stops at the first it refuses, so those
        /// before it stay edited and those after it are not, and the exception says which it refused. It refuses a configuration the
        /// application does not have: an edit never adds one. It drops the whitespace around a value. A value is one word, and what the
        /// server does with one of several is described at <see cref="IEssApplicationConfiguration.Edit(string)"/>. Nothing is sent when
        /// there are no values.
        /// </remarks>
        public Task<List<IEssApplicationConfiguration>> EditConfigurationsAsync( IEnumerable<KeyValuePair<string, string>> values, CancellationToken cancellationToken = default );

        /// <summary>
        /// 
        /// </summary>
        /// <param name="cubeName"></param>
        /// <param name="options"></param>
        /// <returns></returns>
        public Stream ExportCubeToLcm( string cubeName, EssJobExportLcmOptions options = null );

        /// <summary>
        /// 
        /// </summary>
        /// <param name="cubeName"></param>
        /// <param name="options"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public Task<Stream> ExportCubeToLcmAsync( string cubeName, EssJobExportLcmOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Exports a cube to an excel workbook.
        /// </summary>
        /// <param name="cubeName" />
        /// <param name="options">Options for exporting excel to workbook.</param>
        public Stream ExportCubeToWorkbook( string cubeName, EssJobExportExcelOptions options = null );

        /// <summary>
        /// Asynchronously Exports a cube to an excel workbook
        /// </summary>
        /// <param name="cubeName" />
        /// <param name="options">Options for exporting excel to workbook.</param>
        /// <param name="cancellationToken" />
        public Task<Stream> ExportCubeToWorkbookAsync( string cubeName, EssJobExportExcelOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a connection of the application.
        /// </summary>
        /// <param name="options">The options of the connection.</param>
        /// <returns>The connection that was made, read from the server by the name that it keeps it by.</returns>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        /// <exception cref="ArgumentException">The name is blank, the type is <see cref="EssDatasourceConnectionType.UNKNOWN"/> or not one of its enumeration, or the subtype is not one of its enumeration.</exception>
        /// <exception cref="Exception">The server refused the request.</exception>
        /// <remarks>The server trims the name, and refuses one that has a dot, a slash, a question mark, a quote or a semicolon, or another connection's name of the application. A
        /// connection of an application may have the name of a connection of the server, which the datasources of the server use. The datasources of an application use the
        /// connections of the server and not those of the application. The server connects a connection to a database to make it, and refuses one that it cannot reach with the
        /// message of the database, but it does not connect the others.</remarks>
        public IEssApplicationDatasourceConnection CreateConnection( EssDatasourceConnectionOptions options );

        /// <summary>
        /// Asynchronously creates a connection of the application.
        /// </summary>
        /// <param name="options">The options of the connection.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        /// <returns>The connection that was made, read from the server by the name that it keeps it by.</returns>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        /// <exception cref="ArgumentException">The name is blank, the type is <see cref="EssDatasourceConnectionType.UNKNOWN"/> or not one of its enumeration, or the subtype is not one of its enumeration.</exception>
        /// <exception cref="Exception">The server refused the request.</exception>
        /// <remarks>The server trims the name, and refuses one that has a dot, a slash, a question mark, a quote or a semicolon, or another connection's name of the application. A
        /// connection of an application may have the name of a connection of the server, which the datasources of the server use. The datasources of an application use the
        /// connections of the server and not those of the application. The server connects a connection to a database to make it, and refuses one that it cannot reach with the
        /// message of the database, but it does not connect the others.</remarks>
        public Task<IEssApplicationDatasourceConnection> CreateConnectionAsync( EssDatasourceConnectionOptions options, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a datasource of the application.
        /// </summary>
        /// <param name="options">The options of the datasource, which names a connection of the server.</param>
        /// <returns>The datasource that was made, read from the server by the name that it keeps it by.</returns>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        /// <exception cref="ArgumentException">The name or the name of the connection is blank, the type is <see cref="EssDatasourceType.UNKNOWN"/> or not one of <see cref="EssDatasourceType"/>, or a column or a parameter
        /// is null, has no name, or has a type that is not one of <see cref="EssDatasourceColumnType"/>.</exception>
        /// <exception cref="Exception">The server refused the request.</exception>
        /// <remarks>The datasource is the application's and not the server's, so the datasources of the server do not list it. The server refuses a datasource that names a connection that the
        /// server does not have, even when the application has one of that name, that has no columns, or, if it is of files, has no header row of 0 or 1.</remarks>
        public IEssApplicationDatasource CreateDatasource( EssDatasourceOptions options );

        /// <summary>
        /// Asynchronously creates a datasource of the application.
        /// </summary>
        /// <param name="options">The options of the datasource, which names a connection of the server.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        /// <returns>The datasource that was made, read from the server by the name that it keeps it by.</returns>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        /// <exception cref="ArgumentException">The name or the name of the connection is blank, the type is <see cref="EssDatasourceType.UNKNOWN"/> or not one of <see cref="EssDatasourceType"/>, or a column or a parameter
        /// is null, has no name, or has a type that is not one of <see cref="EssDatasourceColumnType"/>.</exception>
        /// <exception cref="Exception">The server refused the request.</exception>
        /// <remarks>The datasource is the application's and not the server's, so the datasources of the server do not list it. The server refuses a datasource that names a connection that the
        /// server does not have, even when the application has one of that name, that has no columns, or, if it is of files, has no header row of 0 or 1.</remarks>
        public Task<IEssApplicationDatasource> CreateDatasourceAsync( EssDatasourceOptions options, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the specified Application datasource connection.
        /// </summary>
        /// <param name="appConnectionName" />
        public IEssApplicationDatasourceConnection GetConnection( string appConnectionName );

        /// <summary>
        /// Asynchronously gets the specified Application datasource connection.
        /// </summary>
        /// <param name="appConnectionName" />
        /// <param name="cancellationToken" />
        public Task<IEssApplicationDatasourceConnection> GetConnectionAsync( string appConnectionName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets a list of application datasource connections.
        /// </summary>
        public List<IEssApplicationDatasourceConnection> GetConnections();

        /// <summary>
        /// Asynchronously gets a list of application datasource connections.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<List<IEssApplicationDatasourceConnection>> GetConnectionsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the datasource of the application with the given name.
        /// </summary>
        /// <param name="datasourceName">The name of the datasource.</param>
        /// <exception cref="Exception">The server refused the request, as it does for a datasource that is not there.</exception>
        public IEssApplicationDatasource GetDatasource( string datasourceName );

        /// <summary>
        /// Asynchronously gets the datasource of the application with the given name.
        /// </summary>
        /// <param name="datasourceName">The name of the datasource.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        /// <exception cref="Exception">The server refused the request, as it does for a datasource that is not there.</exception>
        public Task<IEssApplicationDatasource> GetDatasourceAsync( string datasourceName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the datasources of the application, which are not those of the server.
        /// </summary>
        /// <exception cref="Exception">The server refused the request.</exception>
        public List<IEssApplicationDatasource> GetDatasources();

        /// <summary>
        /// Asynchronously gets the datasources of the application, which are not those of the server.
        /// </summary>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        /// <exception cref="Exception">The server refused the request.</exception>
        public Task<List<IEssApplicationDatasource>> GetDatasourcesAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Tests a connection of the application that is not made yet, or the changes to one, without saving it.
        /// </summary>
        /// <param name="options">The options of the connection.</param>
        /// <param name="validateName">True to have the server refuse a name that a connection of the application has already.</param>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        /// <exception cref="ArgumentException">The name is blank, the type is <see cref="EssDatasourceConnectionType.UNKNOWN"/> or not one of its enumeration, or the subtype is not one of its enumeration.</exception>
        /// <exception cref="Exception">The server refused the connection, with its message of why, such as that a path does not exist.</exception>
        /// <remarks>The server tests a connection to files by looking for its path in the catalog, such as <c>/shared</c>, and the others by connecting. It makes nothing.</remarks>
        public void TestConnection( EssDatasourceConnectionOptions options, bool validateName = false );

        /// <summary>
        /// Asynchronously tests a connection of the application that is not made yet, or the changes to one, without saving it.
        /// </summary>
        /// <param name="options">The options of the connection.</param>
        /// <param name="validateName">True to have the server refuse a name that a connection of the application has already.</param>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        /// <exception cref="ArgumentException">The name is blank, the type is <see cref="EssDatasourceConnectionType.UNKNOWN"/> or not one of its enumeration, or the subtype is not one of its enumeration.</exception>
        /// <exception cref="Exception">The server refused the connection, with its message of why, such as that a path does not exist.</exception>
        /// <remarks>The server tests a connection to files by looking for its path in the catalog, such as <c>/shared</c>, and the others by connecting. It makes nothing.</remarks>
        public Task TestConnectionAsync( EssDatasourceConnectionOptions options, bool validateName = false, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the cube with the given name.
        /// </summary>
        /// <param name="cubeName" />
        public IEssCube GetCube( string cubeName );

        /// <summary>
        /// Asynchronously gets the cube with the given name.
        /// </summary>
        /// <param name="cubeName" />
        /// <param name="cancellationToken" />
        public Task<IEssCube> GetCubeAsync( string cubeName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the list of cubes for this application available to the currently connected user.
        /// </summary>
        public List<IEssCube> GetCubes();

        /// <summary>
        /// Asynchronously gets the list of cubes for this application available to the currently connected user.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<List<IEssCube>> GetCubesAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the configuration of the given key from the application.
        /// </summary>
        /// <param name="key">The key of the configuration, which the server matches without regard to case. Give a setting made for a single cube the cube's name, as in <c>CALCCACHE Basic</c>.</param>
        /// <exception cref="ArgumentException">The key is null, empty, or has nothing but whitespace and control characters.</exception>
        /// <remarks>
        /// The server answers HTTP 400, rather than 404, for a configuration the application does not have, and this throws. For a setting
        /// that takes a cube's name, a key without it was answered with a value that was not configured, so give the key as
        /// <see cref="GetConfigurations"/> lists it.
        /// </remarks>
        /// <returns>The configuration of the key.</returns>
        public IEssApplicationConfiguration GetConfiguration( string key );

        /// <summary>
        /// Asynchronously gets the configuration of the given key from the application.
        /// </summary>
        /// <param name="key">The key of the configuration, which the server matches without regard to case. Give a setting made for a single cube the cube's name, as in <c>CALCCACHE Basic</c>.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException">The key is null, empty, or has nothing but whitespace and control characters.</exception>
        /// <remarks>
        /// The server answers HTTP 400, rather than 404, for a configuration the application does not have, and this throws. For a setting
        /// that takes a cube's name, a key without it was answered with a value that was not configured, so give the key as
        /// <see cref="GetConfigurationsAsync"/> lists it.
        /// </remarks>
        /// <returns>The configuration of the key.</returns>
        public Task<IEssApplicationConfiguration> GetConfigurationAsync( string key, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the settings an application can be configured with, as the server describes them.
        /// </summary>
        /// <param name="key">(optional) The key of a setting to get. The server matches it whole, without regard to case, so part of a key finds nothing.</param>
        /// <param name="configured">(optional) True to get only the settings the application has configured, false to get only the others, null to get all.</param>
        /// <remarks>
        /// Whether an entry is configured is not told by the entry: the server marks every one as not configured. Ask for the configured
        /// settings to know which they are.
        /// </remarks>
        /// <returns>The settings an application can have, each with its key, description, syntax and an example.</returns>
        public List<EssApplicationConfigurationKey> GetConfigurationKeys( string key = null, bool? configured = null );

        /// <summary>
        /// Asynchronously gets the settings an application can be configured with, as the server describes them.
        /// </summary>
        /// <param name="key">(optional) The key of a setting to get. The server matches it whole, without regard to case, so part of a key finds nothing.</param>
        /// <param name="configured">(optional) True to get only the settings the application has configured, false to get only the others, null to get all.</param>
        /// <param name="cancellationToken" />
        /// <remarks>
        /// Whether an entry is configured is not told by the entry: the server marks every one as not configured. Ask for the configured
        /// settings to know which they are.
        /// </remarks>
        /// <returns>The settings an application can have, each with its key, description, syntax and an example.</returns>
        public Task<List<EssApplicationConfigurationKey>> GetConfigurationKeysAsync( string key = null, bool? configured = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns a list of configurations for this application
        /// </summary>
        public List<IEssApplicationConfiguration> GetConfigurations();

        /// <summary>
        /// Asynchronously returns a list of configurations for this application
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<List<IEssApplicationConfiguration>> GetConfigurationsAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Get list of user permissions on an application.
        /// </summary>
        /// <param name="filter">Filter by user or group ID.</param>
        /// <param name="roles">Filter by role.</param>
        /// <param name="includeInheritence" />
        public List<IEssApplicationPermission> GetPermissions( EssPermissionType filter = EssPermissionType.All, EssApplicationRole[] roles = null, bool includeInheritence = true );

        /// <summary>
        /// Asynchronously get list of user permissions on application.
        /// </summary>
        /// <param name="filter">Filter by user or group ID.</param>
        /// <param name="roles">Filter by role.</param>
        /// <param name="includeInheritence" />
        /// <param name="cancellationToken" />
        public Task<List<IEssApplicationPermission>> GetPermissionsAsync( EssPermissionType filter = EssPermissionType.All, EssApplicationRole[] roles = null, bool includeInheritence = true, CancellationToken cancellationToken = default );

        /// <summary>
        /// Get permissions for a specified user.
        /// </summary>
        /// <param name="id" />
        /// <param name="isGroup">If creating a group permission, true.</param>
        public IEssApplicationPermission GetPermission( string id, bool isGroup = false );

        /// <summary>
        /// Asynchronously get Permissions for a specified user.
        /// </summary>
        /// <param name="id" />
        /// <param name="isGroup">If creating a group permission, true.</param>
        /// <param name="cancellationToken" />
        public Task<IEssApplicationPermission> GetPermissionAsync( string id, bool group = false, CancellationToken cancellationToken = default );

        /// <summary>
        /// Updates a specified users permissions on an application.
        /// </summary>
        /// <param name="userId" />
        /// <param name="newApplicationRole" />
        /// <param name="isGroup">If creating a group permission, true.</param>
        public IEssApplicationPermission UpdatePermissions( string userId, EssApplicationRole newApplicationRole, bool isGroup = false );

        /// <summary>
        /// Asynchronously updates a specified users permissions on an application.
        /// </summary>
        /// <param name="userId" />
        /// <param name="newApplicationRole" />
        /// <param name="isGroup">If creating a group permission, true.</param>
        /// <param name="cancellationToken" />
        public Task<IEssApplicationPermission> UpdatePermissionsAsync( string userId, EssApplicationRole newApplicationRole, bool group = false, CancellationToken cancellationToken = default );

        /// <summary>
        /// Updates a specified users permissions on an application.
        /// </summary>
        /// <param name="essPermission" />
        /// <param name="newApplicationRole" />
        /// <param name="isGroup">If creating a group permission, true.</param>
        public IEssApplicationPermission UpdatePermissions( IEssApplicationPermission essPermission, EssApplicationRole newApplicationRole, bool isGroup = false );

        /// <summary>
        /// Asynchronously updates a specified users permissions on an application.
        /// </summary>
        /// <param name="essPermission" />
        /// <param name="newApplicationRole" />
        /// <param name="isGroup">If creating a group permission, true.</param>
        /// <param name="cancellationToken" />
        public Task<IEssApplicationPermission> UpdatePermissionsAsync( IEssApplicationPermission essPermission, EssApplicationRole newApplicationRole, bool isGroup = false, CancellationToken cancellationToken = default );
        
        /// <summary>
        /// Gets the application-scoped variable of the given name. A variable of one of the application's cubes is not found here.
        /// </summary>
        /// <param name="name">The name of the variable. The server matches it without regard to case.</param>
        /// <exception cref="ArgumentException">The name is null, empty or whitespace.</exception>
        /// <remarks>The server answers HTTP 400, rather than 404, for a variable that does not exist, and this throws.</remarks>
        /// <returns>The variable of the name, at the scope of the application.</returns>
        public IEssApplicationVariable GetVariable( string name );

        /// <summary>
        /// Asynchronously gets the application-scoped variable of the given name. A variable of one of the application's cubes is not found here.
        /// </summary>
        /// <param name="name">The name of the variable. The server matches it without regard to case.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException">The name is null, empty or whitespace.</exception>
        /// <remarks>The server answers HTTP 400, rather than 404, for a variable that does not exist, and this throws.</remarks>
        /// <returns>The variable of the name, at the scope of the application.</returns>
        public Task<IEssApplicationVariable> GetVariableAsync( string name, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the list of application-scoped variables available to the connected user.
        /// </summary>
        /// <param name="includeDatabaseVariables">Whether to include database variables in the list of variables.</param>
        public List<IEssApplicationVariable> GetVariables( bool includeDatabaseVariables = false );

        /// <summary>
        /// Asynchronously gets the list of application-scoped variables available to the connected user.
        /// </summary>
        /// <param name="includeDatabaseVariables">Whether to include database variables in the list of variables.</param>
        /// <param name="cancellationToken" />
        public Task<List<IEssApplicationVariable>> GetVariablesAsync( bool includeDatabaseVariables = false, CancellationToken cancellationToken = default );

        /// <summary>
        /// Copy The Application.
        /// </summary>
        public void Copy( string copyName );

        /// <summary>
        /// Copy the application.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <param name="copyName" />
        public Task CopyAsync( string copyName, CancellationToken cancellationToken = default );


        /// <summary>
        /// Deletes The Application.
        /// </summary>
        public void Delete();

        /// <summary>
        /// Delete the application.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task DeleteAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Renames the application. The application then has the new name.
        /// </summary>
        /// <param name="newName">The new name of the application.</param>
        /// <exception cref="ArgumentException">The new name is null, empty, or has nothing but whitespace and control characters.</exception>
        /// <remarks>
        /// The server refuses a name that another application already uses, without regard to case. It drops the space, and every control
        /// character before it in the ASCII table, from both ends of a name, and the application takes the name without them. It refuses a
        /// control character inside a name. Renaming can change the status of the application's cubes, which cube objects already held do not
        /// see until they are read again.
        /// </remarks>
        public void Rename( string newName );

        /// <summary>
        /// Asynchronously renames the application. The application then has the new name.
        /// </summary>
        /// <param name="newName">The new name of the application.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException">The new name is null, empty, or has nothing but whitespace and control characters.</exception>
        /// <remarks>
        /// The server refuses a name that another application already uses, without regard to case. It drops the space, and every control
        /// character before it in the ASCII table, from both ends of a name, and the application takes the name without them. It refuses a
        /// control character inside a name. Renaming can change the status of the application's cubes, which cube objects already held do not
        /// see until they are read again.
        /// </remarks>
        public Task RenameAsync( string newName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Start The Application.
        /// </summary>
        public void Start();

        /// <summary>
        /// Asynchronously starts the application.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task StartAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Stop The Application.
        /// </summary>
        public void Stop();

        /// <summary>
        /// Asynchronously stops the application.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task StopAsync( CancellationToken cancellationToken = default );

        #endregion

        #region Properties

        /// <summary>
        /// Returns the date and time the application was created.
        /// </summary>
        public DateTime CreatedDate { get; }

        /// <summary>
        /// Returns the date and time the application was last modified.
        /// </summary>
        public DateTime ModifiedDate { get; }

        /// <summary>
        /// Returns the status of the application.
        /// </summary>
        public EssApplicationStatus Status { get; }

        #endregion
    }

    /// <summary>
    /// Fluent extensions for <see cref="EssSharp" />.
    /// </summary>
    public static partial class FluentExtensions
    {
        /// <summary>
        /// Asynchronously gets the cube with the given name.
        /// </summary>
        /// <param name="applicationTask" />
        /// <param name="cubeName" />
        /// <param name="cancellationToken" />
        public static async Task<IEssCube> GetCubeAsync( this Task<IEssApplication> applicationTask, string cubeName, CancellationToken cancellationToken = default ) =>
            await (await applicationTask.ConfigureAwait(false)).GetCubeAsync(cubeName, cancellationToken).ConfigureAwait(false);
    }
}
