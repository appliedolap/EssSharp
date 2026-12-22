using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;
using System;
using System.IO;

using Microsoft.Extensions.Logging;

namespace EssSharp
{
    /// <summary />
    public interface IEssServer : IEssObject, IDisposable, IAsyncDisposable
    {
        #region Public Properties

        /// <summary>
        /// An <see cref="ILogger"/> responsible for logging information about <see cref="EssSharp" /> operations. 
        /// </summary>
        public ILogger Logger { get; set; }

        #endregion

        #region Public Methods

        /// <summary>
        /// Creates a new Application and database with the given name and options
        /// </summary>
        /// <param name="applicationName" />
        /// <param name="cubeName" />
        /// <param name="options">Options for creating a Database.</param>
        public IEssApplication CreateApplication( string applicationName, string cubeName, EssDatabaseCreationOptions options = null );

        /// <summary>
        /// Asynchronously creates a new Application and database with the given name and options
        /// </summary>
        /// <param name="applicationName" />
        /// <param name="cubeName" />
        /// <param name="options">Options for creating a Database.</param>
        /// <param name="cancellationToken" />
        public Task<IEssApplication> CreateApplicationAsync( string applicationName, string cubeName, EssDatabaseCreationOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a new application (and cube) from an existing server file.
        /// </summary>
        /// <param name="applicationName" />
        /// <param name="cubeName" />
        /// <param name="options">Job options for creating an application from a workbook.</param>
        public IEssApplication CreateApplicationFromLcm( string applicationName, string cubeName, EssJobImportLcmOptions options );

        /// <summary>
        /// Asynchronously creates a new application (and cube) from an existing server file.
        /// </summary>
        /// <param name="applicationName" />
        /// <param name="cubeName" />
        /// <param name="options">Job options for creating an application from a workbook.</param>
        /// <param name="cancellationToken" />
        public Task<IEssApplication> CreateApplicationFromLcmAsync( string applicationName, string cubeName, EssJobImportLcmOptions options, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a new application (and cube) from a local workbook file path.
        /// </summary>
        /// <param name="applicationName" />
        /// <param name="cubeName" />
        /// <param name="localWorkbookPath" />
        /// <param name="options">Job options for creating an application from a workbook.</param>
        public IEssApplication CreateApplicationFromLcm( string applicationName, string cubeName, string localWorkbookPath, EssJobImportLcmOptions options = null );

        /// <summary>
        /// Asynchronously creates a new application (and cube) from a local workbook file path.
        /// </summary>
        /// <param name="applicationName" />
        /// <param name="cubeName" />
        /// <param name="localWorkbookPath" />
        /// <param name="options">Job options for creating an application from a workbook.</param>
        /// <param name="cancellationToken" />
        public Task<IEssApplication> CreateApplicationFromLcmAsync( string applicationName, string cubeName, string localWorkbookPath, EssJobImportLcmOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a new application (and cube) from a workbook stream.
        /// </summary>
        /// <param name="applicationName" />
        /// <param name="cubeName" />
        /// <param name="stream" />
        /// <param name="options">Job options for creating an application from a workbook.</param>
        public IEssApplication CreateApplicationFromLcm( string applicationName, string cubeName, Stream stream, EssJobImportLcmOptions options = null );

        /// <summary>
        /// Asynchronously creates a new application (and cube) from a workbook stream.
        /// </summary>
        /// <param name="applicationName" />
        /// <param name="cubeName" />
        /// <param name="stream">Workbook stream</param>
        /// <param name="options">Job options for creating an application from a workbook.</param>
        /// <param name="cancellationToken" />
        public Task<IEssApplication> CreateApplicationFromLcmAsync( string applicationName, string cubeName, Stream stream, EssJobImportLcmOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a new application (and cube) from an existing server file.
        /// </summary>
        /// <param name="applicationName" />
        /// <param name="cubeName" />
        /// <param name="options">Job options for creating an application from a workbook.</param>
        public IEssApplication CreateApplicationFromWorkbook( string applicationName, string cubeName, EssJobImportExcelOptions options );

        /// <summary>
        /// Asynchronously creates a new application (and cube) from an existing server file.
        /// </summary>
        /// <param name="applicationName" />
        /// <param name="cubeName" />
        /// <param name="options">Job options for creating an application from a workbook.</param>
        /// <param name="cancellationToken" />
        public Task<IEssApplication> CreateApplicationFromWorkbookAsync( string applicationName, string cubeName, EssJobImportExcelOptions options, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a new application (and cube) from a local workbook file path.
        /// </summary>
        /// <param name="applicationName" />
        /// <param name="cubeName" />
        /// <param name="localWorkbookPath" />
        /// <param name="options">Job options for creating an application from a workbook.</param>
        public IEssApplication CreateApplicationFromWorkbook( string applicationName, string cubeName, string localWorkbookPath, EssJobImportExcelOptions options = null );

        /// <summary>
        /// Asynchronously creates a new application (and cube) from a local workbook file path.
        /// </summary>
        /// <param name="applicationName" />
        /// <param name="cubeName" />
        /// <param name="localWorkbookPath" />
        /// <param name="options">Job options for creating an application from a workbook.</param>
        /// <param name="cancellationToken" />
        public Task<IEssApplication> CreateApplicationFromWorkbookAsync( string applicationName, string cubeName, string localWorkbookPath, EssJobImportExcelOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a new application (and cube) from a workbook stream.
        /// </summary>
        /// <param name="applicationName" />
        /// <param name="cubeName" />
        /// <param name="stream" />
        /// <param name="options">Job options for creating an application from a workbook.</param>
        public IEssApplication CreateApplicationFromWorkbook( string applicationName, string cubeName, Stream stream, EssJobImportExcelOptions options = null );

        /// <summary>
        /// Asynchronously creates a new application (and cube) from a workbook stream.
        /// </summary>
        /// <param name="applicationName" />
        /// <param name="cubeName" />
        /// <param name="stream">Workbook stream</param>
        /// <param name="options">Job options for creating an application from a workbook.</param>
        /// <param name="cancellationToken" />
        public Task<IEssApplication> CreateApplicationFromWorkbookAsync( string applicationName, string cubeName, Stream stream, EssJobImportExcelOptions options = null, CancellationToken cancellationToken = default );
        
        /// <summary>
        /// Create a new group.
        /// </summary>
        /// <param name="name"></param>
        /// <param name="role"></param>
        /// <param name="description"></param>
        /// <returns></returns>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        public IEssGroup CreateGroup( string name, EssServerRole role = EssServerRole.User, string description = null );

        /// <summary>
        /// Asynchronously create a new group.
        /// </summary>
        /// <param name="name"></param>
        /// <param name="role"></param>
        /// <param name="description"></param>
        /// <param name="cancellationToken"></param>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        public Task<IEssGroup> CreateGroupAsync( string name, EssServerRole role = EssServerRole.User, string description = null, CancellationToken cancellationToken = default );
        
        /// <summary>
        /// Creates a new (unstarted) job on the server.
        /// </summary>
        /// <param name="options">Job options.</param>
        public IEssJob CreateJob( IEssJobOptions options );

        /// <summary>
        /// Creates a new user on the server.
        /// </summary>
        /// <param name="options">Options for creating a new user.</param>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        public IEssUser CreateUser( EssUserCreationOptions options );

        /// <summary>
        /// Asynchronously creates a new user on the server.
        /// </summary>
        /// <param name="options">Options for creating a new user.</param>
        /// <param name="cancellationToken" />
        /// <returns></returns>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        public Task<IEssUser> CreateUserAsync( EssUserCreationOptions options, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a new server variable.
        /// </summary>
        /// <param name="name" />
        /// <param name="value" />
        public IEssServerVariable CreateVariable( string name, string value );

        /// <summary>
        /// Asynchronously create a new server variable.
        /// </summary>
        /// <param name="name" />
        /// <param name="value" />
        /// <param name="cancellationToken"></param>
        public Task<IEssServerVariable> CreateVariableAsync( string name, string value, CancellationToken cancellationToken = default );

        /// <summary>
        /// Deletes several groups from the server in one call.
        /// </summary>
        /// <param name="names">The names of the groups to delete.</param>
        /// <returns>What the server reported for each group. The server answers successfully even when it cannot delete some of them, such as one that does not exist or one the connected user may not delete, so check each result.</returns>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>Service administrator privilege is required. For any other user the call does not fail: the server reports each one as not deleted, with a message that says why, so check each result.</remarks>
        public List<EssBulkResult> DeleteGroups( IEnumerable<string> names );

        /// <summary>
        /// Asynchronously deletes several groups from the server in one call.
        /// </summary>
        /// <param name="names">The names of the groups to delete.</param>
        /// <param name="cancellationToken" />
        /// <returns>What the server reported for each group. The server answers successfully even when it cannot delete some of them, such as one that does not exist or one the connected user may not delete, so check each result.</returns>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>Service administrator privilege is required. For any other user the call does not fail: the server reports each one as not deleted, with a message that says why, so check each result.</remarks>
        public Task<List<EssBulkResult>> DeleteGroupsAsync( IEnumerable<string> names, CancellationToken cancellationToken = default );

        /// <summary>
        /// Deletes several users from the server in one call.
        /// </summary>
        /// <param name="ids">The IDs of the users to delete.</param>
        /// <returns>What the server reported for each user. The server answers successfully even when it cannot delete some of them, such as one that does not exist or one the connected user may not delete, so check each result.</returns>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>Service administrator privilege is required. For any other user the call does not fail: the server reports each one as not deleted, with a message that says why, so check each result.</remarks>
        public List<EssBulkResult> DeleteUsers( IEnumerable<string> ids );

        /// <summary>
        /// Asynchronously deletes several users from the server in one call.
        /// </summary>
        /// <param name="ids">The IDs of the users to delete.</param>
        /// <param name="cancellationToken" />
        /// <returns>What the server reported for each user. The server answers successfully even when it cannot delete some of them, such as one that does not exist or one the connected user may not delete, so check each result.</returns>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>Service administrator privilege is required. For any other user the call does not fail: the server reports each one as not deleted, with a message that says why, so check each result.</remarks>
        public Task<List<EssBulkResult>> DeleteUsersAsync( IEnumerable<string> ids, CancellationToken cancellationToken = default );

        /// <summary>
        /// Exports all the groups on the server as CSV, with the columns <c>name,description,role,groups</c>. The server leaves the descriptions out,
        /// and exports every group whatever filter it is given, so there is none. An import replaces a group's description with the file's, so
        /// importing this file unchanged clears every description.
        /// </summary>
        /// <returns>A stream of the CSV, which the caller disposes.</returns>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>Service administrator privilege is required. The server refuses any other user with a "not authorized" error, which this throws as an exception.</remarks>
        public Stream ExportGroups();

        /// <summary>
        /// Asynchronously exports all the groups on the server as CSV, with the columns <c>name,description,role,groups</c>. The server leaves the
        /// descriptions out, and exports every group whatever filter it is given, so there is none. An import replaces a group's description with
        /// the file's, so importing this file unchanged clears every description.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>A stream of the CSV, which the caller disposes.</returns>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>Service administrator privilege is required. The server refuses any other user with a "not authorized" error, which this throws as an exception.</remarks>
        public Task<Stream> ExportGroupsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Exports all the users on the server as CSV, with the columns <c>id,name,email,password,role,groups</c>. The password column is empty. The
        /// server exports every user whatever filter it is given, so there is none.
        /// </summary>
        /// <returns>A stream of the CSV, which the caller disposes.</returns>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>Service administrator privilege is required. The server refuses any other user with a "not authorized" error, which this throws as an exception.</remarks>
        public Stream ExportUsers();

        /// <summary>
        /// Asynchronously exports all the users on the server as CSV, with the columns <c>id,name,email,password,role,groups</c>. The password column
        /// is empty. The server exports every user whatever filter it is given, so there is none.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>A stream of the CSV, which the caller disposes.</returns>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>Service administrator privilege is required. The server refuses any other user with a "not authorized" error, which this throws as an exception.</remarks>
        public Task<Stream> ExportUsersAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns a specified datasource connection as an <see cref="IEssDatasourceConnection"/>.
        /// </summary>
        /// <param name="connectionName" />
        public IEssDatasourceConnection GetConnection( string connectionName );

        /// <summary>
        /// Asynchronously returns a specified datasource connection as an <see cref="IEssDatasourceConnection"/>.
        /// </summary>
        /// <param name="connectionName" />
        /// <param name="cancellationToken" />
        public Task<IEssDatasourceConnection> GetConnectionAsync( string connectionName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns a list of datasource connections as <see cref="IEssDatasourceConnection"/> objects.
        /// </summary>
        public List<IEssDatasourceConnection> GetConnections();

        /// <summary>
        /// Asynchronously returns a list of datasource connections as <see cref="IEssDatasourceConnection"/> objects
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<List<IEssDatasourceConnection>> GetConnectionsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Return a specified data source as an <see cref="IEssDatasource"/> object.
        /// </summary>
        /// <param name="datasourceName" />
        public IEssDatasource GetDatasource( string datasourceName );

        /// <summary>
        /// Asynchronously returns a specified data source as an <see cref="IEssDatasource"/> object.
        /// </summary>
        /// <param name="datasourceName" />
        /// <param name="cancellationToken" />
        public Task<IEssDatasource> GetDatasourceAsync( string datasourceName, CancellationToken cancellationToken = default );

        /// <summary>
        /// returns a list of <see cref="IEssDatasource"/> objects.
        /// </summary>
        public List<IEssDatasource> GetDatasources();

        /// <summary>
        /// Asynchronously returns a list of <see cref="IEssDatasource"/> objects.
        /// </summary>
        /// <param name="cancellationToken"></param>
        public Task<List<IEssDatasource>> GetDatasourcesAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns a specified server file as an <see cref="IEssFile"/> object.
        /// </summary>
        /// <param name="path"></param>
        public IEssFile GetFile(string path);

        /// <summary>
        /// Asynchronously returns a specified server file as an <see cref="IEssFile"/> object.
        /// </summary>
        /// <param name="path" />
        /// <param name="cancellationToken" />
        public Task<IEssFile> GetFileAsync(string path, CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns a server folder as an <see cref="IEssFolder"/> object.
        /// </summary>
        /// <param name="path" />
        public IEssFolder GetFolder( string path );

        /// <summary>
        /// Asynchronously returns a server folder as an <see cref="IEssFolder"/> object.
        /// </summary>
        /// <param name="path" />
        /// <param name="cancellationToken" />
        public Task<IEssFolder> GetFolderAsync( string path, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns a list of <see cref="IEssFile"/> objects for this server available to the connected user.
        /// </summary>
        public List<IEssFolder> GetFolders();

        /// <summary>
        /// Asynchronously gets the list of <see cref="IEssFile"/> objects for this server available to the connected user.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<List<IEssFolder>> GetFoldersAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns a specified group as an <see cref="IEssGroup"/>.
        /// </summary>
        /// <param name="name" />
        public IEssGroup GetGroup( string name );

        /// <summary>
        /// Asynchronously Returns a specified group as an <see cref="IEssGroup"/>.
        /// </summary>
        /// <param name="name" />
        /// <param name="cancellationToken" />
        public Task<IEssGroup> GetGroupAsync( string name, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns a list of <see cref="IEssGroup"/> objects.
        /// </summary>
        public List<IEssGroup> GetGroups();

        /// <summary>
        /// Asynchronously returns a list of <see cref="IEssGroup"/> objects.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<List<IEssGroup>> GetGroupsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the groups whose names match a filter, as <see cref="IEssGroup"/> objects.
        /// </summary>
        /// <param name="filter">A name pattern, where * matches any characters. A name without a * matches that group alone.</param>
        /// <param name="limit">The most groups to return. Null or negative means no maximum. The server ignores a limit, so EssSharp applies it.</param>
        public List<IEssGroup> GetGroups( string filter, int? limit = null );

        /// <summary>
        /// Asynchronously returns the groups whose names match a filter, as <see cref="IEssGroup"/> objects.
        /// </summary>
        /// <param name="filter">A name pattern, where * matches any characters. A name without a * matches that group alone.</param>
        /// <param name="limit">The most groups to return. Null or negative means no maximum. The server ignores a limit, so EssSharp applies it.</param>
        /// <param name="cancellationToken" />
        public Task<List<IEssGroup>> GetGroupsAsync( string filter, int? limit = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns a about information of this server as an <see cref="IEssAbout"/>.
        /// </summary>
        public IEssAbout GetAbout();

        /// <summary>
        /// Asynchronously returns the about information of this server as an <see cref="IEssAbout"/>.
        /// </summary>
        public Task<IEssAbout> GetAboutAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns where this server's users and groups come from, as the server reports in its instance details.
        /// </summary>
        /// <remarks>
        /// The instance details are read once and cached for the server, with the flags <see cref="Supports(EssFeature)"/>
        /// reads. A server that does not answer for its instance details is <see cref="EssSecurityMode.Unknown"/>.
        /// </remarks>
        public EssSecurityMode GetSecurityMode();

        /// <summary>
        /// Asynchronously returns where this server's users and groups come from, as the server reports in its instance
        /// details.
        /// </summary>
        /// <remarks>
        /// The instance details are read once and cached for the server, with the flags <see cref="Supports(EssFeature)"/>
        /// reads. A server that does not answer for its instance details is <see cref="EssSecurityMode.Unknown"/>.
        /// </remarks>
        public Task<EssSecurityMode> GetSecurityModeAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns a about information of this server as an <see cref="IEssAbout"/>.
        /// </summary>
        public IEssAboutInstance GetAboutInstance();

        /// <summary>
        /// Asynchronously returns a about information of this server as an <see cref="IEssAbout"/>.
        /// </summary>
        public Task<IEssAboutInstance> GetAboutInstanceAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns an application with the given name as an <see cref="IEssApplication"/>.
        /// </summary>
        /// <param name="applicationName" />
        public IEssApplication GetApplication( string applicationName );

        /// <summary>
        /// Asynchronously Returns an application with the given name as an <see cref="IEssApplication"/>.
        /// </summary>
        /// <param name="applicationName" />
        /// <param name="cancellationToken" />
        public Task<IEssApplication> GetApplicationAsync( string applicationName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns a list of <see cref="IEssApplication"/> objects for this server available to the connected user.
        /// </summary>
        public List<IEssApplication> GetApplications();

        /// <summary>
        /// Returns a list of <see cref="IEssApplication"/> objects for this server available to the connected user.
        /// </summary>
        /// <param name="applicationsLimit">The maximum number of applications to return.</param>
        public List<IEssApplication> GetApplications( int applicationsLimit );

        /// <summary>
        /// Asynchronously returns a list of <see cref="IEssApplication"/> objects for this server available to the connected user.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<List<IEssApplication>> GetApplicationsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Asynchronously Returns a list of <see cref="IEssApplication"/> objects for this server available to the connected user.
        /// </summary>
        /// <param name="applicationsLimit">The maximum number of applications to return.</param>
        /// <param name="cancellationToken" />
        public Task<List<IEssApplication>> GetApplicationsAsync( int applicationsLimit, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the default <see cref="EssGridPreferences" /> returned by the server.
        /// </summary>
        public EssGridPreferences GetDefaultGridPreferences();

        /// <summary>
        /// Asynchronously gets the defauls <see cref="EssGridPreferences" /> returned by the server.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<EssGridPreferences> GetDefaultGridPreferencesAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns a list of jobs for this server available to the connected user.
        /// </summary>
        public List<IEssJob> GetJobs();

        /// <summary>
        /// Returns a list of <see cref="IEssJob"/> objects for this server available to the connected user.
        /// </summary>
        /// <param name="jobsLimit">The maximum number of jobs to return.</param>
        public List<IEssJob> GetJobs( long jobsLimit );

        /// <summary>
        /// Asynchronously returns a list of <see cref="IEssJob"/> objects for this server available to the connected user.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<List<IEssJob>> GetJobsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Asynchronously returns a list of <see cref="IEssJob"/> objects for this server available to the connected user.
        /// </summary>
        /// <param name="jobsLimit">The maximum number of jobs to return.</param>
        /// <param name="cancellationToken" />
        public Task<List<IEssJob>> GetJobsAsync( long jobsLimit, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the user with the given ID as an <see cref="IEssUser"/>.
        /// </summary>
        /// <param name="id" />
        public IEssUser GetUser( string id );

        /// <summary>
        /// Asynchronously returns the user with the given ID as an <see cref="IEssUser"/>.
        /// </summary>
        /// <param name="id" />
        /// <param name="cancellationToken" />
        public Task<IEssUser> GetUserAsync( string id, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the home folder for the current user as a list of <see cref="IEssFolder"/> objects.
        /// </summary>
        public IEssFolder GetUserHomeFolder();

        /// <summary>
        /// Asynchronously returns the home folder for the current user as a list of <see cref="IEssFolder"/> objects..
        /// </summary>
        public Task<IEssFolder> GetUserHomeFolderAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns a user session from the server for the configured user as an <see cref="IEssUserSession"/>.
        /// </summary>
        /// <param name="includeToken">Whether to capture a session token.</param>
        /// <param name="includeGroups">Whether to capture the user's groups.</param>
        public IEssUserSession GetUserSession( bool includeToken = true, bool includeGroups = true );

        /// <summary>
        /// Asynchronously gets a user session from the server for the configured user as an <see cref="IEssUserSession"/>.
        /// </summary>
        /// <param name="includeToken">Whether to capture a session token.</param>
        /// <param name="includeGroups">Whether to capture the user's groups.</param>
        /// <param name="cancellationToken" />
        public Task<IEssUserSession> GetUserSessionAsync( bool includeToken = true, bool includeGroups = true, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the shared folder for the current user as an <see cref="IEssFolder"/>.
        /// </summary>
        public IEssFolder GetUserSharedFolder();

        /// <summary>
        /// Asynchronously returns the shared folder for the current user as an <see cref="IEssFolder"/>.
        /// </summary>
        public Task<IEssFolder> GetUserSharedFolderAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns a list of all users for this server as <see cref="IEssUser"/> objects.
        /// </summary>
        public List<IEssUser> GetUsers();

        /// <summary>
        /// Asynchronously returns a list of all users for this server as <see cref="IEssUser"/> objects.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<List<IEssUser>> GetUsersAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the users whose IDs match a filter, as <see cref="IEssUser"/> objects.
        /// </summary>
        /// <param name="filter">An ID pattern, where * matches any characters. An ID without a * matches that user alone.</param>
        /// <param name="limit">The most users to return. Null or negative means no maximum. The server ignores a limit, so EssSharp applies it.</param>
        public List<IEssUser> GetUsers( string filter, int? limit = null );

        /// <summary>
        /// Asynchronously returns the users whose IDs match a filter, as <see cref="IEssUser"/> objects.
        /// </summary>
        /// <param name="filter">An ID pattern, where * matches any characters. An ID without a * matches that user alone.</param>
        /// <param name="limit">The most users to return. Null or negative means no maximum. The server ignores a limit, so EssSharp applies it.</param>
        /// <param name="cancellationToken" />
        public Task<List<IEssUser>> GetUsersAsync( string filter, int? limit = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the server-scoped variable of the given name as an <see cref="IEssServerVariable"/> object.
        /// </summary>
        /// <param name="name">The name of the variable. The server matches it without regard to case.</param>
        /// <exception cref="ArgumentException">The name is null, empty or whitespace.</exception>
        /// <remarks>The server answers HTTP 400, rather than 404, for a variable that does not exist, and this throws.</remarks>
        /// <returns>The variable of the name, at the scope of the server.</returns>
        public IEssServerVariable GetVariable( string name );

        /// <summary>
        /// Asynchronously gets the server-scoped variable of the given name as an <see cref="IEssServerVariable"/> object.
        /// </summary>
        /// <param name="name">The name of the variable. The server matches it without regard to case.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException">The name is null, empty or whitespace.</exception>
        /// <remarks>The server answers HTTP 400, rather than 404, for a variable that does not exist, and this throws.</remarks>
        /// <returns>The variable of the name, at the scope of the server.</returns>
        public Task<IEssServerVariable> GetVariableAsync( string name, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns a list of server-scoped variables available to the connected user as <see cref="IEssServerVariable"/> objects.
        /// </summary>
        public List<IEssServerVariable> GetVariables();

        /// <summary>
        /// Asynchronously gets the list of server-scoped variables available to the connected user as <see cref="IEssServerVariable"/> objects..
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<List<IEssServerVariable>> GetVariablesAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the service roles that users and groups hold directly, as <see cref="EssServiceRoleAssignment"/> objects.
        /// A user or group that holds no service role is not returned.
        /// </summary>
        /// <param name="idPattern">A user ID or group name pattern, where * matches any characters. Null matches every user and group.</param>
        /// <param name="type">Whether to return the roles of users, of groups, or of both.</param>
        /// <param name="roles">The roles to return. Null or empty returns every role.</param>
        /// <exception cref="NotSupportedException">The server does not support service role provisioning (<see cref="EssFeature.ServiceRoleProvisioning"/>).</exception>
        /// <remarks>Works on a server in Identity Cloud mode, where <see cref="GetUsers()"/> and <see cref="GetGroups()"/> do not.</remarks>
        public List<EssServiceRoleAssignment> GetServiceRoleAssignments( string idPattern = null, EssPermissionType type = EssPermissionType.All, EssServerRole[] roles = null );

        /// <summary>
        /// Asynchronously returns the service roles that users and groups hold directly, as <see cref="EssServiceRoleAssignment"/> objects.
        /// A user or group that holds no service role is not returned.
        /// </summary>
        /// <param name="idPattern">A user ID or group name pattern, where * matches any characters. Null matches every user and group.</param>
        /// <param name="type">Whether to return the roles of users, of groups, or of both.</param>
        /// <param name="roles">The roles to return. Null or empty returns every role.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="NotSupportedException">The server does not support service role provisioning (<see cref="EssFeature.ServiceRoleProvisioning"/>).</exception>
        /// <remarks>Works on a server in Identity Cloud mode, where <see cref="GetUsersAsync(CancellationToken)"/> and <see cref="GetGroupsAsync(CancellationToken)"/> do not.</remarks>
        public Task<List<EssServiceRoleAssignment>> GetServiceRoleAssignmentsAsync( string idPattern = null, EssPermissionType type = EssPermissionType.All, EssServerRole[] roles = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns a list of server sessions available to the connected user as <see cref="IEssSession"/> objects.
        /// </summary>
        public List<IEssSession> GetSessions();

        /// <summary>
        /// Asynchronously returns the list of server sessions available to the connected user as <see cref="IEssSession"/> objects.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<List<IEssSession>> GetSessionsAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns a list of server URLs available to the connected user as <see cref="IEssUrl"/>.
        /// </summary>
        public List<IEssUrl> GetURLs();

        /// <summary>
        /// Asynchronously returns a list of server URLs available to the connected user as <see cref="IEssUrl"/> objects.
        /// </summary>
        public Task<List<IEssUrl>> GetURLsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns a list of server utilities available to the connected user as <see cref="IEssUtility"/> objects.
        /// </summary>
        public List<IEssUtility> GetUtilities();

        /// <summary>
        /// Asynchronously returns a list of server utilities available to the connected user as <see cref="IEssUtility"/> objects..
        /// </summary>
        public Task<List<IEssUtility>> GetUtilitiesAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Imports groups from CSV, with the columns <c>name,description,role,groups</c>. A group that exists is edited and one that does not is
        /// created; several groups in one cell are quoted and separated by commas. An edit replaces the group's description, role and groups with
        /// the file's. An export from <see cref="ExportGroups()"/> leaves every description blank, so importing one unchanged clears them: fill them
        /// in first.
        /// </summary>
        /// <param name="csv">A stream of the CSV, including its header line.</param>
        /// <returns>What the server reported for each group. The server answers successfully even when it cannot import some of them, such as one with a role that does not exist, so check each result.</returns>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>Service administrator privilege is required. The server refuses any other user with a "not authorized" error, which this throws as an exception.</remarks>
        public List<EssBulkResult> ImportGroups( Stream csv );

        /// <summary>
        /// Asynchronously imports groups from CSV, with the columns <c>name,description,role,groups</c>. A group that exists is edited and one that
        /// does not is created; several groups in one cell are quoted and separated by commas. An edit replaces the group's description, role and
        /// groups with the file's. An export from <see cref="ExportGroupsAsync(CancellationToken)"/> leaves every description blank, so importing
        /// one unchanged clears them: fill them in first.
        /// </summary>
        /// <param name="csv">A stream of the CSV, including its header line.</param>
        /// <param name="cancellationToken" />
        /// <returns>What the server reported for each group. The server answers successfully even when it cannot import some of them, such as one with a role that does not exist, so check each result.</returns>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>Service administrator privilege is required. The server refuses any other user with a "not authorized" error, which this throws as an exception.</remarks>
        public Task<List<EssBulkResult>> ImportGroupsAsync( Stream csv, CancellationToken cancellationToken = default );

        /// <summary>
        /// Imports users from CSV, with the columns <c>id,name,email,password,role,groups</c>, such as an export from <see cref="ExportUsers()"/>
        /// with the passwords filled in. A user that exists is edited and one that does not is created; several groups in one cell are quoted and
        /// separated by commas.
        /// </summary>
        /// <param name="csv">A stream of the CSV, including its header line.</param>
        /// <returns>What the server reported for each user. The server answers successfully even when it cannot import some of them, such as one with a role that does not exist, so check each result.</returns>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>Service administrator privilege is required. The server refuses any other user with a "not authorized" error, which this throws as an exception.</remarks>
        public List<EssBulkResult> ImportUsers( Stream csv );

        /// <summary>
        /// Asynchronously imports users from CSV, with the columns <c>id,name,email,password,role,groups</c>, such as an export from
        /// <see cref="ExportUsersAsync(CancellationToken)"/> with the passwords filled in. A user that exists is edited and one that
        /// does not is created; several groups in one cell are quoted and separated by commas.
        /// </summary>
        /// <param name="csv">A stream of the CSV, including its header line.</param>
        /// <param name="cancellationToken" />
        /// <returns>What the server reported for each user. The server answers successfully even when it cannot import some of them, such as one with a role that does not exist, so check each result.</returns>
        /// <exception cref="NotSupportedException">The server does not support managing users and groups (<see cref="EssFeature.UserGroupManagement"/>).</exception>
        /// <remarks>Service administrator privilege is required. The server refuses any other user with a "not authorized" error, which this throws as an exception.</remarks>
        public Task<List<EssBulkResult>> ImportUsersAsync( Stream csv, CancellationToken cancellationToken = default );

        /// <summary>
        /// Kills the active sessions on the server, optionally only those of the given application, cube, and/or user.
        /// </summary>
        /// <param name="applicationName">The application whose sessions to kill, or null for sessions of any application.</param>
        /// <param name="cubeName">The cube whose sessions to kill, or null for sessions of any cube.</param>
        /// <param name="userId">The user whose sessions to kill, or null for sessions of any user.</param>
        /// <param name="disconnect">Whether to log the sessions off. When false, only the requests running in them are killed.</param>
        /// <remarks>Administrative privilege is required in order to perform this operation.</remarks>
        public void KillSessions( string applicationName = null, string cubeName = null, string userId = null, bool disconnect = false );

        /// <summary>
        /// Asynchronously kills the active sessions on the server, optionally only those of the given application, cube, and/or user.
        /// </summary>
        /// <param name="applicationName">The application whose sessions to kill, or null for sessions of any application.</param>
        /// <param name="cubeName">The cube whose sessions to kill, or null for sessions of any cube.</param>
        /// <param name="userId">The user whose sessions to kill, or null for sessions of any user.</param>
        /// <param name="disconnect">Whether to log the sessions off. When false, only the requests running in them are killed.</param>
        /// <param name="cancellationToken" />
        /// <remarks>Administrative privilege is required in order to perform this operation.</remarks>
        public Task KillSessionsAsync( string applicationName = null, string cubeName = null, string userId = null, bool disconnect = false, CancellationToken cancellationToken = default );

        /// <summary>
        /// Signs into the server and returns a user session for the connected user as an <see cref="IEssUserSession"/> object.
        /// </summary>
        /// <param name="includeGroups" />
        /// <param name="includeToken" />
        public IEssUserSession SignIn( bool includeToken = false, bool includeGroups = false );

        /// <summary>
        /// Asynchronously signs into the server and returns a user session for the connected user as an <see cref="IEssUserSession"/> object.
        /// </summary>
        /// <param name="includeGroups" />
        /// <param name="includeToken" />
        /// <param name="cancellationToken" />
        public Task<IEssUserSession> SignInAsync( bool includeToken = false, bool includeGroups = false, CancellationToken cancellationToken = default );

        /// <summary>
        /// Signs out of the server.
        /// </summary>
        /// <param name="allSessions">Whether to sign out all sessions associated with the <see cref="IEssServer"/> instance.</param>
        /// <remarks>
        /// Essbase splits off a second session behind a session's first grid request, and signing out does not end it; it
        /// stays open until the server's idle timeout. EssSharp keeps grid requests on the sessions that have already crossed
        /// into the grid, so grid work leaves one such session per session it runs grid requests on at once.
        /// </remarks>
        public void SignOut( bool allSessions = false );

        /// <summary>
        /// Asynchronously signs out of the server.
        /// </summary>
        /// <param name="allSessions">Whether to sign out all sessions associated with the <see cref="IEssServer"/> instance.</param>
        /// <param name="cancellationToken" />
        /// <remarks>
        /// Essbase splits off a second session behind a session's first grid request, and signing out does not end it; it
        /// stays open until the server's idle timeout. EssSharp keeps grid requests on the sessions that have already crossed
        /// into the grid, so grid work leaves one such session per session it runs grid requests on at once.
        /// </remarks>
        public Task SignOutAsync( bool allSessions = false, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the links by which the server serves its own log files: those of each type of server, or, for a type that is
        /// given, those of that type.
        /// </summary>
        /// <param name="serverType">(optional) The type of server, as the links of the types name it.</param>
        public List<EssLink> GetLogLinks( string serverType = null );

        /// <summary>
        /// Asynchronously gets the links by which the server serves its own log files: those of each type of server, or, for a
        /// type that is given, those of that type.
        /// </summary>
        /// <param name="serverType">(optional) The type of server, as the links of the types name it.</param>
        /// <param name="cancellationToken" />
        public Task<List<EssLink>> GetLogLinksAsync( string serverType = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Downloads every log file of a type of server, as a zip archive.
        /// </summary>
        /// <param name="serverType">The type of server, as <see cref="GetLogLinks"/> names it.</param>
        public Stream DownloadLogFiles( string serverType );

        /// <summary>
        /// Asynchronously downloads every log file of a type of server, as a zip archive.
        /// </summary>
        /// <param name="serverType">The type of server, as <see cref="GetLogLinksAsync"/> names it.</param>
        /// <param name="cancellationToken" />
        public Task<Stream> DownloadLogFilesAsync( string serverType, CancellationToken cancellationToken = default );

        /// <summary>
        /// Downloads the latest log file of a type of server.
        /// </summary>
        /// <param name="serverType">The type of server, as <see cref="GetLogLinks"/> names it.</param>
        public Stream DownloadLatestLogFile( string serverType );

        /// <summary>
        /// Asynchronously downloads the latest log file of a type of server.
        /// </summary>
        /// <param name="serverType">The type of server, as <see cref="GetLogLinksAsync"/> names it.</param>
        /// <param name="cancellationToken" />
        public Task<Stream> DownloadLatestLogFileAsync( string serverType, CancellationToken cancellationToken = default );

        /// <summary>
        /// Downloads the server's log records that pass a filter.
        /// </summary>
        /// <param name="filter">(optional) Which records to return.</param>
        /// <exception cref="ArgumentOutOfRangeException">The filter's <see cref="EssServerLogFilter.Tail"/> is less than 1.</exception>
        public Stream DownloadFilteredLogs( EssServerLogFilter filter = null );

        /// <summary>
        /// Asynchronously downloads the server's log records that pass a filter.
        /// </summary>
        /// <param name="filter">(optional) Which records to return.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentOutOfRangeException">The filter's <see cref="EssServerLogFilter.Tail"/> is less than 1.</exception>
        public Task<Stream> DownloadFilteredLogsAsync( EssServerLogFilter filter = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the links that the server gives for the preferences of the connected user.
        /// </summary>
        /// <returns>The links, of which the server gives an administrator one to the grid preferences and another user none.</returns>
        public List<EssLink> GetPreferenceLinks();

        /// <summary>
        /// Asynchronously gets the links that the server gives for the preferences of the connected user.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>The links, of which the server gives an administrator one to the grid preferences and another user none.</returns>
        public Task<List<EssLink>> GetPreferenceLinksAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets how much room the data of each block storage cube takes on the server.
        /// </summary>
        public List<EssDatabaseSize> GetDatabaseSizes();

        /// <summary>
        /// Asynchronously gets how much room the data of each block storage cube takes on the server.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<List<EssDatabaseSize>> GetDatabaseSizesAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the server's configuration, as text.
        /// </summary>
        /// <remarks>Essbase 26.1.0.0.0 in a container does not serve this, and answers HTTP 404, which this throws.</remarks>
        public string GetEssbaseConfiguration();

        /// <summary>
        /// Asynchronously gets the server's configuration, as text.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <remarks>Essbase 26.1.0.0.0 in a container does not serve this, and answers HTTP 404, which this throws.</remarks>
        public Task<string> GetEssbaseConfigurationAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the roles that users and groups can be given.
        /// </summary>
        /// <param name="type">The type of role to get, or null for both.</param>
        public List<EssRoleSet> GetRoles( EssRoleType? type = null );

        /// <summary>
        /// Asynchronously gets the roles that users and groups can be given.
        /// </summary>
        /// <param name="type">The type of role to get, or null for both.</param>
        /// <param name="cancellationToken" />
        public Task<List<EssRoleSet>> GetRolesAsync( EssRoleType? type = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets how many of a user's jobs succeeded, failed or are running.
        /// </summary>
        /// <param name="userId">The ID of the user, in the case that the server has it.</param>
        /// <remarks>
        /// Another user's statistics are refused to a user who is not an administrator. A user that does not exist has none, as
        /// does an ID in another case than the server's when an administrator asks.
        /// </remarks>
        public EssJobStatistics GetJobStatistics( string userId );

        /// <summary>
        /// Asynchronously gets how many of a user's jobs succeeded, failed or are running.
        /// </summary>
        /// <param name="userId">The ID of the user, in the case that the server has it.</param>
        /// <param name="cancellationToken" />
        /// <remarks>
        /// Another user's statistics are refused to a user who is not an administrator. A user that does not exist has none, as
        /// does an ID in another case than the server's when an administrator asks.
        /// </remarks>
        public Task<EssJobStatistics> GetJobStatisticsAsync( string userId, CancellationToken cancellationToken = default );

        /// <summary>
        /// Deletes the records of jobs on the whole server that match the options. This cannot be undone.
        /// </summary>
        /// <param name="options">Which records to delete. At least one property must be set.</param>
        /// <remarks>No purge was tried against a server, so how the server combines several options is not verified.</remarks>
        /// <exception cref="ArgumentException">No property is set, a name is blank, a cube name is given without an application name, or only one of the start and the end of a range is given.</exception>
        public void PurgeJobs( EssJobPurgeOptions options );

        /// <summary>
        /// Asynchronously deletes the records of jobs on the whole server that match the options. This cannot be undone.
        /// </summary>
        /// <param name="options">Which records to delete. At least one property must be set.</param>
        /// <param name="cancellationToken" />
        /// <remarks>No purge was tried against a server, so how the server combines several options is not verified.</remarks>
        /// <exception cref="ArgumentException">No property is set, a name is blank, a cube name is given without an application name, or only one of the start and the end of a range is given.</exception>
        public Task PurgeJobsAsync( EssJobPurgeOptions options, CancellationToken cancellationToken = default );

        /// <summary>
        /// Changes the password of the connected user, and connects with the new password from then on.
        /// </summary>
        /// <param name="currentPassword">The password that the user has.</param>
        /// <param name="newPassword">The password that the user is to have.</param>
        /// <remarks>The server refuses a password of fewer than 8 characters. Other connections of the user keep the old password.</remarks>
        public void ChangePassword( string currentPassword, string newPassword );

        /// <summary>
        /// Asynchronously changes the password of the connected user, and connects with the new password from then on.
        /// </summary>
        /// <param name="currentPassword">The password that the user has.</param>
        /// <param name="newPassword">The password that the user is to have.</param>
        /// <param name="cancellationToken" />
        /// <remarks>The server refuses a password of fewer than 8 characters. Other connections of the user keep the old password.</remarks>
        public Task ChangePasswordAsync( string currentPassword, string newPassword, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns whether the server supports the given <see cref="EssFeature"/>.
        /// </summary>
        /// <param name="feature">The feature to check.</param>
        /// <remarks>
        /// The answer comes from the operations the server declares in the specification it serves and, for a feature that
        /// a deployment switches on or off, from the flags the server reports in its instance details; both are read once
        /// and cached. A feature whose flag is reported false, or not reported at all, is not supported. When the server
        /// does not serve its specification or report its instance details, that source is not used, and a feature is
        /// reported as supported until a member that needs it has thrown a <see cref="NotSupportedException"/>.
        /// </remarks>
        public bool Supports( EssFeature feature );

        /// <summary>
        /// Asynchronously returns whether the server supports the given <see cref="EssFeature"/>.
        /// </summary>
        /// <param name="feature">The feature to check.</param>
        /// <param name="cancellationToken" />
        /// <remarks>
        /// The answer comes from the operations the server declares in the specification it serves and, for a feature that
        /// a deployment switches on or off, from the flags the server reports in its instance details; both are read once
        /// and cached. A feature whose flag is reported false, or not reported at all, is not supported. When the server
        /// does not serve its specification or report its instance details, that source is not used, and a feature is
        /// reported as supported until a member that needs it has thrown a <see cref="NotSupportedException"/>.
        /// </remarks>
        public Task<bool> SupportsAsync( EssFeature feature, CancellationToken cancellationToken = default );

        #endregion
    }
}
