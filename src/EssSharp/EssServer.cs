using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary />
    public class EssServer : EssObject, IEssServer
    {
        #region Private Data

        private const string _defaultRestApiPath = "/rest/v1";
        private const int    _maxApplications    = 100;
        private const long   _maxJobs            = 100;

        private readonly string _server;

        private bool              _disposed;
        private EssFeatureSupport _featureSupport;

        #endregion

        #region Constructors

        /// <summary />
        internal EssServer( Configuration configuration, ApiClient client ) : base(configuration, client) 
        {
            if ( configuration is null )
                throw new ArgumentNullException(paramName: nameof(configuration), message: "A client configuration is required.");

            if (  configuration is not { BasePath: { Length: > 0 } basePath } || !Uri.TryCreate(basePath, UriKind.Absolute, out _) )
                throw new ArgumentException(paramName: nameof(configuration), message: "A fully qualified server REST endpoint must be set on the configuration.");

            int defaultRestApiPathIndex = basePath.ToLowerInvariant().LastIndexOf(_defaultRestApiPath, StringComparison.Ordinal);

            if ( defaultRestApiPathIndex >= 0 )
                _server = basePath.Substring(0, defaultRestApiPathIndex);
        }

        /// <summary />
        /// <param name="server" />
        /// <param name="oauthToken" />
        public EssServer( string server, string oauthToken )
        {
            _server = server?.TrimEnd('/') ?? string.Empty;

            var basePath = _server;

            // If necessary, append the default REST API path.
            if ( !_server.EndsWith(_defaultRestApiPath, StringComparison.OrdinalIgnoreCase) )
                basePath = $"{_server}{_defaultRestApiPath}";

            if ( !Uri.TryCreate(basePath, UriKind.Absolute, out _) )
                throw new ArgumentException("A fully qualified server URL is required.", nameof(server));

            if ( string.IsNullOrEmpty(oauthToken) )
                throw new ArgumentException("An OAuth2 access token is required.", nameof(oauthToken));

            Client = new ApiClient(basePath);
            Configuration = new Configuration()
            {
                BasePath = basePath,
                AccessToken = oauthToken,
                Timeout = TimeSpan.FromMilliseconds(int.MaxValue),
                UserAgent = $"{nameof(EssSharp)}/{typeof(EssServer).Assembly.GetName().Version}"
            };
        }

        /// <summary />
        /// <param name="server"></param>
        /// <param name="username"></param>
        /// <param name="password"></param>
        public EssServer( string server, string username, string password )
        {
            _server = server?.TrimEnd('/') ?? string.Empty;

            var basePath = _server;

            // If necessary, append the default REST API path.
            if ( !_server.EndsWith(_defaultRestApiPath, StringComparison.OrdinalIgnoreCase) )
                basePath = $"{_server}{_defaultRestApiPath}";

            if ( !Uri.TryCreate(basePath, UriKind.Absolute, out _) )
                throw new ArgumentException("A fully qualified server URL is required.", nameof(server));

            if ( string.IsNullOrEmpty(username) )
                throw new ArgumentException("A username is required.", nameof(username));

            Client        = new ApiClient(basePath);
            Configuration = new Configuration()
            {
                BasePath  = basePath,
                Username  = username,
                Password  = password,
                Timeout   = TimeSpan.FromMilliseconds(int.MaxValue),
                UserAgent = $"{nameof(EssSharp)}/{typeof(EssServer).Assembly.GetName().Version}"
            };
        }

        #endregion

        #region Private Properties

        /// <summary />
        private EssGridPreferences DefaultGridPreferences { get; set; } = null;

        #endregion

        #region Internal Properties

        /// <summary>
        /// Answers whether this server supports an <see cref="EssFeature"/>, and recognizes the failures that mean it does not.
        /// </summary>
        internal EssFeatureSupport FeatureSupport => LazyInitializer.EnsureInitialized(ref _featureSupport, () => new EssFeatureSupport(this));

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name => _server;

        /// <inheritdoc />
        public override EssType Type => EssType.Server;

        #endregion

        #region IEssServer Members

        /// <inheritdoc />
        public ILogger Logger
        {
            get => Configuration?.Logger;
            set
            {
                if ( Configuration is { } )
                    Configuration.Logger = value;
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssApplication"/> object.</returns>
        public IEssApplication CreateApplication( string applicationName, string cubeName, EssDatabaseCreationOptions options = null ) => CreateApplicationAsync(applicationName, cubeName, options).GetAwaiter().GetResult();
        
        /// <inheritdoc />
        /// <returns>An<see cref="IEssApplication"/> object.</returns>
        public async Task<IEssApplication> CreateApplicationAsync(string applicationName, string cubeName, EssDatabaseCreationOptions options = null, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(applicationName) )
                throw new ArgumentException($"An application name is required to create an {nameof(EssApplication)}.", nameof(applicationName));

            if ( string.IsNullOrWhiteSpace(cubeName) )
                throw new ArgumentException($"An cube name is required to create an {nameof(EssCube)}.", nameof(cubeName));

            try
            {
                options ??= new EssDatabaseCreationOptions();
                var createApp = new CreateApplication(applicationName: applicationName, databaseName: cubeName, allowDuplicates: options.AllowDuplicates, enableScenario: options.EnableScenarios, databaseType: options.DatabaseType.ToString());
                
                var api = GetApi<ApplicationsApi>();
                await api.ApplicationsCreateApplicationsAsync(body: createApp, cancellationToken: cancellationToken).ConfigureAwait(false);

                // Return the newly created application.
                return await GetApplicationAsync(applicationName).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create the application ""{applicationName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssApplication"/> object.</returns>
        public IEssApplication CreateApplicationFromLcm( string applicationName, string cubeName, EssJobImportLcmOptions options ) =>
            CreateApplicationFromLcmAsync(applicationName, cubeName, options, CancellationToken.None).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssApplication"/> object.</returns>
        public Task<IEssApplication> CreateApplicationFromLcmAsync( string applicationName, string cubeName, EssJobImportLcmOptions options, CancellationToken cancellationToken = default ) =>
            CreateApplicationFromLcmAsync(applicationName, cubeName, options, null, cancellationToken);

        /// <inheritdoc />
        /// <returns>An <see cref="IEssApplication"/> object.</returns> 
        public IEssApplication CreateApplicationFromLcm( string applicationName, string cubeName, string localLcmPath, EssJobImportLcmOptions options = null ) =>
            CreateApplicationFromLcmAsync(applicationName, cubeName, localLcmPath, options).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssApplication"/> object.</returns>
        public async Task<IEssApplication> CreateApplicationFromLcmAsync( string applicationName, string cubeName, string localLcmPath, EssJobImportLcmOptions options = null, CancellationToken cancellationToken = default )
        {
            try
            {
                if ( !File.Exists(localLcmPath) )
                    throw new FileNotFoundException("Unable to find the workbook file at the given local path.", localLcmPath);

                using var stream = new FileStream(localLcmPath, FileMode.Open, FileAccess.Read);
                return await CreateApplicationFromLcmAsync(applicationName, cubeName, options, stream).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create the application ""{applicationName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssApplication"/> object.</returns>
        public IEssApplication CreateApplicationFromLcm( string applicationName, string cubeName, Stream stream, EssJobImportLcmOptions options = null ) =>
            CreateApplicationFromLcmAsync(applicationName, cubeName, options, stream).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssApplication"/> object.</returns>
        public Task<IEssApplication> CreateApplicationFromLcmAsync( string applicationName, string cubeName, Stream stream, EssJobImportLcmOptions options = null, CancellationToken cancellationToken = default ) =>
            CreateApplicationFromLcmAsync(applicationName, cubeName, options, stream, cancellationToken);

        /// <inheritdoc />
        /// <returns>An <see cref="IEssApplication"/> object.</returns>
        internal IEssApplication CreateApplicationFromWorkbook( string applicationName, string cubeName, EssJobImportLcmOptions options = null, Stream stream = null ) =>
            CreateApplicationFromLcmAsync(applicationName, cubeName, options, stream).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssApplication"/> object.</returns>
        internal async Task<IEssApplication> CreateApplicationFromLcmAsync( string applicationName, string cubeName, EssJobImportLcmOptions options = null, Stream stream = null, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(applicationName) )
                throw new ArgumentException($"An application name is required to create an an {nameof(EssApplication)} from a workbook.", nameof(applicationName));

            if ( string.IsNullOrWhiteSpace(cubeName) )
                throw new ArgumentException($"A cube name is required to create an an {nameof(EssApplication)} from a workbook.", nameof(cubeName));

            if ( stream is null && string.IsNullOrEmpty(options?.ZipFileName) )
                throw new ArgumentException($"A local path, stream, or server file is required to create an {nameof(EssApplication)} from a workbook.");

            try
            {
                // Construct new options if none were given.
                options ??= new EssJobImportLcmOptions();

                if ( options.ZipFileName is null )
                {
                    var catalogLcmFolder = await GetFolderAsync("/users/admin/", cancellationToken).ConfigureAwait(false);

                    var importExcelFile = string.IsNullOrEmpty(options.ZipFileName) ?
                    await catalogLcmFolder.UploadFileAsync(stream, $@"{Path.GetFileNameWithoutExtension(Path.GetRandomFileName())}.zip", true, cancellationToken).ConfigureAwait(false) :
                    await catalogLcmFolder.GetFileAsync(options.ZipFileName).ConfigureAwait(false);

                    options.ZipFileName = importExcelFile.Name;
                    options.TargetApplicationName ??= applicationName;
                }

                // Set the application and cube names for the job.
                options.ApplicationName = applicationName;
                options.CubeName = cubeName;

                // Execute the import job and throw an exception if the job failed.
                (await CreateJob(options).ExecuteAsync(cancellationToken).ConfigureAwait(false)).ThrowIfFailed();

                // Return the corresponding application.
                return await GetApplicationAsync(applicationName: applicationName, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create the application ""{applicationName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssApplication"/> object.</returns>
        public IEssApplication CreateApplicationFromWorkbook( string applicationName, string cubeName, EssJobImportExcelOptions options ) => 
            CreateApplicationFromWorkbookAsync(applicationName, cubeName, options, CancellationToken.None).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssApplication"/> object.</returns>
        public Task<IEssApplication> CreateApplicationFromWorkbookAsync( string applicationName, string cubeName, EssJobImportExcelOptions options, CancellationToken cancellationToken = default ) =>
            CreateApplicationFromWorkbookAsync(applicationName, cubeName, options, null, cancellationToken);

        /// <inheritdoc />
        /// <returns>An <see cref="IEssApplication"/> object.</returns>
        public IEssApplication CreateApplicationFromWorkbook( string applicationName, string cubeName, string localWorkbookPath, EssJobImportExcelOptions options = null ) => 
            CreateApplicationFromWorkbookAsync(applicationName, cubeName, localWorkbookPath, options).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssApplication"/> object.</returns>
        public async Task<IEssApplication> CreateApplicationFromWorkbookAsync( string applicationName, string cubeName, string localWorkbookPath, EssJobImportExcelOptions options = null, CancellationToken cancellationToken = default )
        {
            try
            {
                if ( !File.Exists(localWorkbookPath) )
                    throw new FileNotFoundException("Unable to find the workbook file at the given local path.", localWorkbookPath);

                using var stream = new FileStream(localWorkbookPath, FileMode.Open, FileAccess.Read);
                return await CreateApplicationFromWorkbookAsync(applicationName, cubeName, options, stream).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create the application ""{applicationName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssApplication"/> object.</returns>
        public IEssApplication CreateApplicationFromWorkbook( string applicationName, string cubeName, Stream stream, EssJobImportExcelOptions options = null ) =>
            CreateApplicationFromWorkbookAsync(applicationName, cubeName, options, stream).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssApplication"/> object.</returns>
        public Task<IEssApplication> CreateApplicationFromWorkbookAsync( string applicationName, string cubeName, Stream stream, EssJobImportExcelOptions options = null, CancellationToken cancellationToken = default ) =>
            CreateApplicationFromWorkbookAsync(applicationName, cubeName, options, stream, cancellationToken);

        /// <inheritdoc />
        /// <returns>An <see cref="IEssApplication"/> object.</returns>
        internal IEssApplication CreateApplicationFromWorkbook( string applicationName, string cubeName, EssJobImportExcelOptions options = null, Stream stream = null ) =>
            CreateApplicationFromWorkbookAsync(applicationName, cubeName, options, stream).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssApplication"/> object.</returns>
        internal async Task<IEssApplication> CreateApplicationFromWorkbookAsync( string applicationName, string cubeName, EssJobImportExcelOptions options = null, Stream stream = null, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(applicationName) )
                throw new ArgumentException($"An application name is required to create an an {nameof(EssApplication)} from a workbook.", nameof(applicationName));

            if ( string.IsNullOrWhiteSpace(cubeName) )
                throw new ArgumentException($"A cube name is required to create an an {nameof(EssApplication)} from a workbook.", nameof(cubeName));

            if ( stream is null && (string.IsNullOrEmpty(options?.CatalogExcelPath) || string.IsNullOrEmpty(options?.ImportExcelFilename)) )
                throw new ArgumentException($"A local path, stream, or server file is required to create an {nameof(EssApplication)} from a workbook.");

            try
            {
                // Construct new options if none were given.
                options ??= new EssJobImportExcelOptions();

                var catalogExcelFolder = string.IsNullOrEmpty(options.CatalogExcelPath) ?
                    await GetUserHomeFolderAsync(cancellationToken).ConfigureAwait(false) :
                    await GetFolderAsync(options.CatalogExcelPath, cancellationToken).ConfigureAwait(false);

                var importExcelFile = string.IsNullOrEmpty(options.ImportExcelFilename) ?
                    await catalogExcelFolder.UploadFileAsync(stream, $@"{Path.GetFileNameWithoutExtension(Path.GetRandomFileName())}.xlsx", true, cancellationToken).ConfigureAwait(false) :
                    await catalogExcelFolder.GetFileAsync(options.ImportExcelFilename).ConfigureAwait(false);

                // Set the CatalogExcelPath and ImportExcelFilename.
                options.CatalogExcelPath    = catalogExcelFolder.FullPath;
                options.ImportExcelFilename = importExcelFile.Name;

                // Set the BuildOption if it's not already set.
                if ( options.BuildOption is null )
                {
                    options.BuildOption = EssBuildOption.NONE;

                    try
                    {
                        if ( await GetApplicationAsync(applicationName, cancellationToken).ConfigureAwait(false) is { } )
                            options.BuildOption = EssBuildOption.RETAINALLDATA;
                    }
                    catch ( OperationCanceledException ) { throw; }
                    catch { /* The application does not exist. */ }
                }

                // Set the application and cube names for the job.
                options.ApplicationName = applicationName;
                options.CubeName        = cubeName;

                // Execute the import job and throw an exception if the job failed.
                (await CreateJob(options).ExecuteAsync(cancellationToken).ConfigureAwait(false)).ThrowIfFailed();

                // If the options are configured to do so, attempt to delete the imported Excel file.
                // The server doesn't respect the "deleteExcelOnSuccess" parameter.
                if ( options.DeleteExcelOnSuccess is true )
                    try { await importExcelFile.DeleteAsync(cancellationToken).ConfigureAwait(false); } catch { }

                // Return the corresponding application.
                return await GetApplicationAsync(applicationName: applicationName, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create the application ""{applicationName}"". {e.Message}", e);
            }
        }
        
        /// <inheritdoc />
        /// <returns>An <see cref="IEssGroup"/> object.</returns>
        public IEssGroup CreateGroup( string groupName, EssServerRole role = EssServerRole.User, string description = null ) => CreateGroupAsync(groupName, role, description).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssGroup"/> object.</returns>
        public async Task<IEssGroup> CreateGroupAsync( string groupName, EssServerRole role = EssServerRole.User, string description = null, CancellationToken cancellationToken = default )
        {
            if (string.IsNullOrEmpty(groupName))
                throw new ArgumentException("Name is required to create a new group.");

            var api = GetApi<GroupsApi>();

            var body = new GroupBean()
            {
                Name = groupName,
                Role = role.EssServerRoleToString(),
                Description = description
            };

            return await RequestUsersAndGroupsAsync(async () =>
            {
                if ( await api.GroupsAddAsync(body: body, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } group )
                    throw new Exception("cannot create new group.");

                return new EssGroup(group, this) as IEssGroup;
            }, $@"Unable to create group {groupName} on server ""{Name}"".", cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        /// <returns> An <see cref="IEssJob"/> object.</returns>
        public IEssJob CreateJob( IEssJobOptions options ) => new EssJob(options, this);

        /// <inheritdoc />
        /// <returns>An <see cref="IEssUser"/></returns>
        public IEssUser CreateUser( EssUserCreationOptions options ) => CreateUserAsync( options ).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssUser"/></returns>
        public async Task<IEssUser> CreateUserAsync( EssUserCreationOptions options, CancellationToken cancellationToken = default )
        {
            var api = GetApi<UsersApi>();

            return await RequestUsersAndGroupsAsync(async () =>
            {
                if ( await api.UsersAddAsync(body: options.ToUserBean(), cancellationToken: cancellationToken).ConfigureAwait(false) is not { } user )
                    throw new Exception($@"Cannot create new user.");

                return new EssUser(user, this) as IEssUser;
            }, $@"Unable to create user {options.ID} on server ""{Name}"".", cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        /// <returns> An <see cref="IEssServerVariable"/> object.</returns>
        public IEssServerVariable CreateVariable( string name, string value ) => CreateVariableAsync( name, value ).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns> An <see cref="IEssServerVariable"/> object.</returns>
        public async Task<IEssServerVariable> CreateVariableAsync( string name, string value, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(name) )
                throw new ArgumentException($"A variable name is required to create an {nameof(EssApplication)}.", nameof(name));

            if ( string.IsNullOrWhiteSpace(value) )
                throw new ArgumentException($"A value is required to create an {nameof(EssCube)}.", nameof(value));

            try
            {
                var variableInfo = new Variable(name: name, value: value);

                var api = GetApi<ServerVariablesApi>();
                if ( await api.VariablesCreateServerVariableAsync(body: variableInfo, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } variable )
                    throw new Exception("Cannot create new server variable.");

                return new EssServerVariable(variable, this);
            }
            catch ( OperationCanceledException ) { throw; }
            catch (Exception e)
            {
                throw new Exception($@"Unable to create the server variable ""{name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssBulkResult"/> objects, one for each group.</returns>
        public List<EssBulkResult> DeleteGroups( IEnumerable<string> names ) => DeleteGroupsAsync(names).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssBulkResult"/> objects, one for each group.</returns>
        public async Task<List<EssBulkResult>> DeleteGroupsAsync( IEnumerable<string> names, CancellationToken cancellationToken = default )
        {
            using var file = names.ToLineFile("group name");

            if ( file.Length == 0 )
                return new List<EssBulkResult>();

            var api = GetApi<GroupsApi>();

            var response = await RequestUsersAndGroupsAsync(
                () => api.UsersDeleteGroupsWithHttpInfoAsync(file, cancellationToken: cancellationToken),
                $@"Unable to delete the groups on ""{Name}"".",
                cancellationToken).ConfigureAwait(false);

            return response?.Data.ToEssBulkResults(hasStatus: false) ?? new List<EssBulkResult>();
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssBulkResult"/> objects, one for each user.</returns>
        public List<EssBulkResult> DeleteUsers( IEnumerable<string> ids ) => DeleteUsersAsync(ids).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssBulkResult"/> objects, one for each user.</returns>
        public async Task<List<EssBulkResult>> DeleteUsersAsync( IEnumerable<string> ids, CancellationToken cancellationToken = default )
        {
            using var file = ids.ToLineFile("user ID");

            if ( file.Length == 0 )
                return new List<EssBulkResult>();

            var api = GetApi<UsersApi>();

            var response = await RequestUsersAndGroupsAsync(
                () => api.UsersDeleteUsersWithHttpInfoAsync(file, cancellationToken: cancellationToken),
                $@"Unable to delete the users on ""{Name}"".",
                cancellationToken).ConfigureAwait(false);

            return response?.Data.ToEssBulkResults(hasStatus: false) ?? new List<EssBulkResult>();
        }

        /// <inheritdoc />
        /// <returns>A <see cref="Stream"/> of CSV.</returns>
        public Stream ExportGroups() => ExportGroupsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A <see cref="Stream"/> of CSV.</returns>
        public async Task<Stream> ExportGroupsAsync( CancellationToken cancellationToken = default )
        {
            var api = GetApi<GroupsApi>();

            var response = await RequestUsersAndGroupsAsync(
                () => api.GroupsExportWithHttpInfoAsync(cancellationToken: cancellationToken),
                $@"Unable to export the groups on ""{Name}"".",
                cancellationToken).ConfigureAwait(false);

            return new MemoryStream(response?.Data ?? Array.Empty<byte>());
        }

        /// <inheritdoc />
        /// <returns>A <see cref="Stream"/> of CSV.</returns>
        public Stream ExportUsers() => ExportUsersAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A <see cref="Stream"/> of CSV.</returns>
        public async Task<Stream> ExportUsersAsync( CancellationToken cancellationToken = default )
        {
            var api = GetApi<UsersApi>();

            var response = await RequestUsersAndGroupsAsync(
                () => api.UsersExportWithHttpInfoAsync(cancellationToken: cancellationToken),
                $@"Unable to export the users on ""{Name}"".",
                cancellationToken).ConfigureAwait(false);

            return new MemoryStream(response?.Data ?? Array.Empty<byte>());
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssAbout"/> object.</returns>
        public IEssAbout GetAbout() => GetAboutAsync()?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssAbout"/> object.</returns>
        public async Task<IEssAbout> GetAboutAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<AboutEssbaseApi>();
                var about = await api.AboutGetAboutAsync(0, cancellationToken).ConfigureAwait(false) ?? new About();

                return new EssAbout(about);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception )
            {
                throw;
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssAboutInstance"/> object.</returns>
        public IEssAboutInstance GetAboutInstance() => GetAboutInstanceAsync()?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssAboutInstance"/> object.</returns>
        public async Task<IEssAboutInstance> GetAboutInstanceAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<AboutEssbaseApi>();
                var aboutInstance = await api.AboutGetInstanceDetailsAsync(0, cancellationToken).ConfigureAwait(false) ?? new AboutInstance();

                return new EssAboutInstance(aboutInstance);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception )
            {
                throw;
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssApplication"/> object.</returns>
        public IEssApplication GetApplication( string applicationName ) => GetApplicationAsync(applicationName)?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssApplication"/> object.</returns>
        public async Task<IEssApplication> GetApplicationAsync( string applicationName, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(applicationName) )
                throw new ArgumentException($"An application name is required to get an {nameof(EssApplication)}.", nameof(applicationName));

            try
            {
                var api = GetApi<ApplicationsApi>();

                if ( await api.ApplicationsGetApplicationAsync(applicationName, null, 0, cancellationToken).ConfigureAwait(false) is { } application )
                    return new EssApplication(application, this);

                throw new Exception("Received an empty or invalid response.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the application ""{applicationName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssApplication"/> objects.</returns>
        /// <remarks>The number of returned applications is limited to the value of <see cref="_maxApplications"/>.</remarks>
        public List<IEssApplication> GetApplications() => GetApplicationsAsync(_maxApplications)?.GetAwaiter().GetResult() ?? new List<IEssApplication>();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssApplication"/> objects.</returns>
        /// <remarks>The number of returned applications is limited to the value of <paramref name="applicationsLimit"/>.</remarks>
        public List<IEssApplication> GetApplications( int applicationsLimit ) => GetApplicationsAsync(applicationsLimit)?.GetAwaiter().GetResult() ?? new List<IEssApplication>();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssApplication"/> objects.</returns>
        /// <remarks>The number of returned applications is limited to the value of <see cref="_maxApplications"/>.</remarks>
        public Task<List<IEssApplication>> GetApplicationsAsync( CancellationToken cancellationToken = default ) => GetApplicationsAsync(_maxApplications, cancellationToken);

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssApplication"/> objects.</returns>
        /// <remarks>The number of returned applications is limited to the value of <paramref name="applicationsLimit"/>.</remarks>
        public async Task<List<IEssApplication>> GetApplicationsAsync( int applicationsLimit, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ApplicationsApi>();
                var applications = await api.ApplicationsGetApplicationsAsync(limit: applicationsLimit, cancellationToken: cancellationToken).ConfigureAwait(false);

                return applications?.ToEssSharpList(this) ?? new List<IEssApplication>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception )
            {
                throw;
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssDatasourceConnection"/> object.</returns>
        public IEssDatasourceConnection GetConnection( string connectionName ) => GetConnectionAsync(connectionName).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssDatasourceConnection"/> object.</returns>
        public async Task<IEssDatasourceConnection> GetConnectionAsync( string connectionName, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<GlobalConnectionsApi>();
                if ( await api.GlobalConnectionsGetConnectionDetailsAsync(connectionName: connectionName, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } connection12 )
                    throw new Exception($@"Connection cannot be found.");

                return new EssDatasourceConnection(connection12, this);
            }
            catch ( OperationCanceledException ) { throw; }
            catch (Exception e)
            {
                throw new Exception($@"Unable to find connection with name: ""{this}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssDatasourceConnection"/> objects.</returns>
        public List<IEssDatasourceConnection> GetConnections() => GetConnectionsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssDatasourceConnection"/> objects.</returns>
        public async Task<List<IEssDatasourceConnection>> GetConnectionsAsync( CancellationToken cancellationToken = default )
        {

            try
            {
                var api = GetApi<GlobalConnectionsApi>();
                if ( await api.GlobalConnectionsGetConnectionsAsync(cancellationToken: cancellationToken).ConfigureAwait(false) is not { } connections )
                    throw new Exception("Connections cannot be found.");

                var connectionsList = new List<IEssDatasourceConnection>();

                foreach (var connection in connections.Items )
                {
                    connectionsList.Add(GetConnection(connection.Name));
                }

                return connectionsList;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to find connections list on ""{this}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssDatasource"/> object.</returns>
        public IEssDatasource GetDatasource( string datasourceName ) => GetDatasourceAsync( datasourceName ).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssDatasource"/> object.</returns>
        public async Task<IEssDatasource> GetDatasourceAsync (string datasourceName , CancellationToken cancellationToken = default)
        {
            try
            {
                var api = GetApi<GlobalDatasourcesApi>();

                if ( await api.GlobalDatasourcesGetDatasourceDetailsAsync(datasourceName, 0, cancellationToken).ConfigureAwait(false) is { } datasource )
                    return new EssDatasource(datasource, this);

                throw new Exception("Received an empty or invalid response.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the datasource ""{datasourceName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssDatasource"/> objects.</returns>
        public List<IEssDatasource> GetDatasources() => GetDatasourcesAsync()?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssDatasource"/> objects.</returns>
        public async Task<List<IEssDatasource>> GetDatasourcesAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<GlobalDatasourcesApi>();
                var dataSource = await api.GlobalDatasourcesGetDatasourcesAsync(null, null, 0, cancellationToken).ConfigureAwait(false);

                return dataSource?.ToEssSharpList(this) ?? new List<IEssDatasource>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch 
            {
                throw;
            }
        }

        /// <inheritdoc />
        public EssGridPreferences GetDefaultGridPreferences() => GetDefaultGridPreferencesAsync()?.GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<EssGridPreferences> GetDefaultGridPreferencesAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                // Return the default grid preferences if they've already been captured.
                if ( DefaultGridPreferences is not null )
                    return DefaultGridPreferences.Clone() as EssGridPreferences;

                // Otherwise, build a configuration that will use basic authentication but retain the new session.
                var config = new Configuration()
                {
                    ApplyCookies           = false,
                    RetainCookies          = true,
                    // Apply the base configuration settings.
                    BasePath               = Configuration.BasePath,
                    MaxDegreeOfParallelism = Configuration.MaxDegreeOfParallelism,
                    AccessToken            = Configuration.AccessToken,
                    Username               = Configuration.Username,
                    Password               = Configuration.Password,
                    Timeout                = Configuration.Timeout,
                    UserAgent              = Configuration.UserAgent,
                };

                var api = ApiFactory.GetApiAndClient<GridPreferencesApi>(configuration: config, client: Client).Api;

                if ( await api.GridPreferencesGetAsync(cancellationToken: cancellationToken).ConfigureAwait(false) is { } preferences )
                    return (DefaultGridPreferences = preferences.ToEssGridPreferences()).Clone() as EssGridPreferences;

                throw new Exception("Received an empty or invalid response.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the default grid preferences for the server. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="EssFile"/> object.</returns>
        public IEssFile GetFile(string path) => GetFileAsync(path)?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssFile"/> object.</returns>
        public async Task<IEssFile> GetFileAsync(string path, CancellationToken cancellationToken = default)
        {
            try
            {
                // Trim leading and trailing slashes from the given folder path.
                if ( string.IsNullOrEmpty(path = path?.Trim('/')) )
                    throw new ArgumentException("A file path is required.", nameof(path));

                var api = GetApi<FilesApi>();
                var files = default(FileCollectionResponse);

                // Split the given folder path into components and capture the last component as the folder name to filter on.
                var pathComponents = path.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                var fileName = pathComponents?.LastOrDefault();

                // If we have one or fewer path components, we're looking for a root file.
                if (pathComponents?.Length <= 1)
                {
                    files = await api.FilesListFilesAsync(path: @"/", filter: fileName, recursive: false, cancellationToken: cancellationToken).ConfigureAwait(false);
                }
                // Otherwise, we're looking for a nested file.
                else
                {
                    // Build the search path from all but the last path component.
                    var searchPath = string.Join(@"/", pathComponents.Take(pathComponents.Length - 1));
                    files = await api.FilesListFilesAsync(path: searchPath, filter: fileName, recursive: false, cancellationToken: cancellationToken).ConfigureAwait(false);
                }

                // If the given file path was found, return it.
                foreach ( var file in files?.ToEssSharpList<IEssFile>(this) ?? new List<IEssFile>() )
                    if ( string.Equals(fileName, file.Name, StringComparison.OrdinalIgnoreCase) )
                        return file;

                throw new Exception("File not found.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                if ( !string.IsNullOrEmpty(path) )
                    throw new Exception($@"Unable to get the file ""/{path}"". {e.Message}", e);
                else
                    throw new Exception($@"Unable to get the file. {e.Message}", e); 
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFolder"/> object.</returns>
        public IEssFolder GetFolder( string path ) => GetFolderAsync(path)?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFolder"/> object.</returns>
        public async Task<IEssFolder> GetFolderAsync( string path, CancellationToken cancellationToken = default )
        {
            // Trim leading and trailing slashes from the given folder path.
            if ( string.IsNullOrEmpty(path = path?.Trim('/')) )
                throw new ArgumentException("A folder path is required.", nameof(path));

            try
            {
                var api = GetApi<FilesApi>();
                var files = default(FileCollectionResponse);

                // Split the given folder path into components and capture the last component as the folder name to filter on.
                var pathComponents = path.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                var folderName = pathComponents?.LastOrDefault();

                // If we have one or fewer path components, we're looking for a root folder.
                if ( pathComponents?.Length <= 1 )
                {
                    files = await api.FilesListRootFoldersAsync(folderName, false, 0, cancellationToken).ConfigureAwait(false);
                }
                // Otherwise, we're looking for a nested folder.
                else
                {
                    // Build the search path from all but the last path component.
                    var searchPath = string.Join(@"/", pathComponents.Take(pathComponents.Length - 1));
                    files = await api.FilesListFilesAsync(path: searchPath, type: "folder", filter: folderName, recursive: false, cancellationToken: cancellationToken).ConfigureAwait(false);
                }

                // If the given folder path was found, return it.
                foreach ( var folder in files?.ToEssSharpList<IEssFolder>(this) ?? new List<IEssFolder>() )
                    if ( string.Equals(folderName, folder.Name, StringComparison.OrdinalIgnoreCase) )
                        return folder;

                throw new Exception("Folder not found.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch (Exception e)
            {
                throw new Exception($@"Unable to get the folder ""/{path}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A List of <see cref="IEssFolder"/> objects.</returns>
        public List<IEssFolder> GetFolders() => GetFoldersAsync()?.GetAwaiter().GetResult() ?? new List<IEssFolder>();

        /// <inheritdoc />
        /// <returns>A List of <see cref="IEssFolder"/> objects.</returns>
        public async Task<List<IEssFolder>> GetFoldersAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<FilesApi>();
                var files = await api.FilesListRootFoldersAsync(null, false).ConfigureAwait(false);

                return files?.ToEssSharpList<IEssFolder>(this) ?? new List<IEssFolder>();

            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception )
            {
                throw;
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssGroup"/> object.</returns>
        public IEssGroup GetGroup( string name ) => GetGroupAsync(name).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssGroup"/> object.</returns>
        public async Task<IEssGroup> GetGroupAsync( string name, CancellationToken cancellationToken = default )
        {
            try
            {
                // Get the group by name rather than search the groups: a search matches a name's prefix, and a server in
                // Identity Cloud mode refuses to list its groups but finds one by name.
                var api = GetApi<GroupsApi>();

                if ( await api.GroupsGetAsync(name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } group )
                    throw new Exception($@"Cannot get group {name}.");

                return new EssGroup(group, this);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the group ""{name}"" on ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssGroup"/> objects.</returns>
        public List<IEssGroup> GetGroups() => GetGroupsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssGroup"/> objects.</returns>
        public Task<List<IEssGroup>> GetGroupsAsync(CancellationToken cancellationToken = default ) => GetGroupsAsync(filter: null, limit: null, cancellationToken);

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssGroup"/> objects.</returns>
        public List<IEssGroup> GetGroups( string filter, int? limit = null ) => GetGroupsAsync(filter, limit).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssGroup"/> objects.</returns>
        public async Task<List<IEssGroup>> GetGroupsAsync( string filter, int? limit = null, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<GroupsApi>();
                if ( await api.GroupsSearchAsync(filter: filter, limit: limit, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } groups )
                    throw new Exception("Groups not found.");

                // The server ignores the limit.
                return (groups?.ToEssSharpList(this) ?? new List<IEssGroup>()).Limit(limit);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                if ( await FeatureSupport.GetNotSupportedExceptionAsync(EssFeature.UserGroupManagement, e, cancellationToken).ConfigureAwait(false) is { } notSupportedException )
                    throw notSupportedException;

                throw new Exception($@"Unable to get the groups on ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssJob"/> objects.</returns>
        /// <remarks>The number of returned jobs is limited to the value of <see cref="_maxJobs"/>.</remarks>
        public List<IEssJob> GetJobs() => GetJobsAsync(_maxJobs)?.GetAwaiter().GetResult() ?? new List<IEssJob>();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssJob"/> objects.</returns>
        /// <remarks>The number of returned jobs is limited to the value of <paramref name="jobsLimit"/>.</remarks>
        public List<IEssJob> GetJobs( long jobsLimit ) => GetJobsAsync(jobsLimit)?.GetAwaiter().GetResult() ?? new List<IEssJob>();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssJob"/> objects.</returns>
        /// <remarks>The number of returned jobs is limited to the value of <see cref="_maxJobs"/>.</remarks>
        public Task<List<IEssJob>> GetJobsAsync( CancellationToken cancellationToken = default ) => GetJobsAsync(_maxJobs, cancellationToken);

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssJob"/> objects.</returns>
        /// <remarks>The number of returned jobs is limited to the value of <paramref name="jobsLimit"/>.</remarks>
        public async Task<List<IEssJob>> GetJobsAsync( long jobsLimit, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<JobsApi>();
                var jobs = await api.JobsGetAllJobRecordsAsync(orderBy: "job_ID:desc", limit: jobsLimit, systemjobs: false, cancellationToken: cancellationToken).ConfigureAwait(false);

                return jobs?.ToEssSharpList(this) ?? new List<IEssJob>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception )
            {
                throw;
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssServiceRoleAssignment"/> objects.</returns>
        public List<EssServiceRoleAssignment> GetServiceRoleAssignments( string idPattern = null, EssPermissionType type = EssPermissionType.All, EssServerRole[] roles = null ) =>
            GetServiceRoleAssignmentsAsync(idPattern, type, roles).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssServiceRoleAssignment"/> objects.</returns>
        public async Task<List<EssServiceRoleAssignment>> GetServiceRoleAssignmentsAsync( string idPattern = null, EssPermissionType type = EssPermissionType.All, EssServerRole[] roles = null, CancellationToken cancellationToken = default )
        {
            var roleNames   = roles is { Length: > 0 } ? string.Join(",", roles.Select(role => role.ToServiceRoleName())) : null;
            var api         = GetApi<ServiceRoleProvisioningApi>();
            var assignments = new List<EssServiceRoleAssignment>();

            // The server's answer does not say whether an item is a user or a group, so ask for each kind apart.
            foreach (var kind in type == EssPermissionType.All ? new[] { EssPermissionType.User, EssPermissionType.Group } : new[] { type })
            {
                var items = await RequestAsync(EssFeature.ServiceRoleProvisioning,
                    () => api.ServiceRoleProvisioningSearchProvisionAsync(id: idPattern, role: roleNames, filter: kind == EssPermissionType.Group ? "group" : "user", cancellationToken: cancellationToken),
                    $@"Unable to get the service roles on ""{Name}"".", cancellationToken).ConfigureAwait(false);

                if (items?.Items is { } found)
                    assignments.AddRange(found.Where(item => item is not null).Select(item => new EssServiceRoleAssignment(item.Id, kind, item.Role.ToEssServerRole())));
            }

            return assignments;
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssSession"/> objects.</returns>
        public List<IEssSession> GetSessions() => GetSessionsAsync()?.GetAwaiter().GetResult() ?? new List<IEssSession>();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssSession"/> objects.</returns>
        public async Task<List<IEssSession>> GetSessionsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<SessionsApi>();
                var sessions = await api.SessionsGetAllActiveSessionsAsync(null, null, null, 0, cancellationToken).ConfigureAwait(false);

                return sessions?.ToEssSharpList(this) ?? new List<IEssSession>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception )
            {
                throw;
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssUrl" /> objects.</returns>
        public List<IEssUrl> GetURLs() => GetURLsAsync()?.GetAwaiter().GetResult() ?? new List<IEssUrl>();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssUrl" /> objects.</returns>
        public async Task<List<IEssUrl>> GetURLsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<URLsApi>();
                var urls = await api.URLsGetAsync(0, cancellationToken).ConfigureAwait(false);

                return urls?.ToEssSharpList(this) ?? new List<IEssUrl>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception )
            {
                throw;
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssUser"/> object</returns>
        public IEssUser GetUser( string id ) => GetUserAsync( id ).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssUser"/> object</returns>
        public async Task<IEssUser> GetUserAsync( string id, CancellationToken cancellationToken = default )
        {
            try
            {
                // Get the user by ID rather than list the users: a server in Identity Cloud mode refuses to list its users
                // but finds one by ID.
                var api = GetApi<UsersApi>();

                if ( await api.UsersGetAsync(id, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } user )
                    throw new Exception($@"Cannot get user {id}.");

                return new EssUser(user, this);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the user ""{id}"" on ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFolder"/> object.</returns>
        public IEssFolder GetUserHomeFolder() => GetUserHomeFolderAsync()?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFolder"/> object.</returns>
        public async Task<IEssFolder> GetUserHomeFolderAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<FilesApi>();

                // Get the home path for the current user.
                if ( await api.FilesGetUserHomePathAsync(cancellationToken: cancellationToken).ConfigureAwait(false) is not { Length: > 0 } homePath )
                    throw new Exception("Could not resolve the user home path.");

                // Get the folder that corresponds to the obtained home path.
                return await GetFolderAsync(homePath).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                if ( !string.IsNullOrWhiteSpace(Configuration?.Username) )
                    throw new Exception($@"Unable to get the home folder for user ""{Configuration.Username}"". {e.Message}", e);
                else
                    throw new Exception($"Unable to get the user home folder. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssUserSession"/> object.</returns>
        public IEssUserSession GetUserSession( bool includeToken = true, bool includeGroups = true ) => GetUserSessionAsync(includeToken, includeGroups)?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssUserSession"/> object.</returns>
        public async Task<IEssUserSession> GetUserSessionAsync( bool includeToken = true, bool includeGroups = true, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<UserSessionApi>();
                if ( await api.UserSessionGetSessionAsync(includeToken, includeGroups, 0, cancellationToken).ConfigureAwait(false) is { } userSession )
                    return new EssUserSession(userSession);

                throw new Exception("Received an empty or invalid response.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                if ( !string.IsNullOrWhiteSpace(Configuration?.Username) )
                    throw new Exception($@"Unable to create a new session for user ""{Configuration.Username}"". {e.Message}", e);
                else
                    throw new Exception($"Unable to create a new session. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFolder"/> object.</returns>
        public IEssFolder GetUserSharedFolder() => GetUserSharedFolderAsync()?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFolder"/> object.</returns>
        public async Task<IEssFolder> GetUserSharedFolderAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<FilesApi>();

                // Get the shared path for the current user.
                if ( await api.FilesGetSharedPathAsync(cancellationToken: cancellationToken).ConfigureAwait(false) is not { Length: > 0 } homePath )
                    throw new Exception("Could not resolve the user shared path.");

                // Return the folder that corresponds to the obtained shared path.
                return await GetFolderAsync(homePath).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                if ( !string.IsNullOrWhiteSpace(Configuration?.Username) )
                    throw new Exception($@"Unable to get the shared folder for user ""{Configuration.Username}"". {e.Message}", e);
                else
                    throw new Exception($"Unable to get the user shared folder. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssUser"/> objects.</returns>
        public List<IEssUser> GetUsers() => GetUsersAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssUser"/> objects.</returns>
        public Task<List<IEssUser>> GetUsersAsync( CancellationToken cancellationToken = default ) => GetUsersAsync(filter: null, limit: null, cancellationToken);

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssUser"/> objects.</returns>
        public List<IEssUser> GetUsers( string filter, int? limit = null ) => GetUsersAsync(filter, limit).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssUser"/> objects.</returns>
        public async Task<List<IEssUser>> GetUsersAsync( string filter, int? limit = null, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<UsersApi>();
                if ( await api.UsersSearchAsync(filter: filter, limit: limit, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } userList )
                    throw new Exception("No users were found.");

                // The server ignores the limit.
                return (userList?.ToEssSharpList(this) ?? new List<IEssUser>()).Limit(limit);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                if ( await FeatureSupport.GetNotSupportedExceptionAsync(EssFeature.UserGroupManagement, e, cancellationToken).ConfigureAwait(false) is { } notSupportedException )
                    throw notSupportedException;

                throw new Exception($@"Unable to get the users on ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssUtility"/> objects.</returns>
        public List<IEssUtility> GetUtilities() => GetUtilitiesAsync()?.GetAwaiter().GetResult() ?? new List<IEssUtility>();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssUtility"/> objects.</returns>
        public async Task<List<IEssUtility>> GetUtilitiesAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<TemplatesAndUtilitiesApi>();
                var utilities = await api.ResourcesGetUtilitiesAsync(0, cancellationToken).ConfigureAwait(false);

                return utilities?.ToEssSharpList(this) ?? new List<IEssUtility>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception )
            {
                throw;
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssServerVariable"/> object.</returns>
        public IEssServerVariable GetVariable( string name ) => GetVariableAsync(name).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssServerVariable"/> object.</returns>
        public async Task<IEssServerVariable> GetVariableAsync( string name, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(name) )
                throw new ArgumentException($"A variable name is required to get an {nameof(EssServerVariable)}.", nameof(name));

            try
            {
                var api = GetApi<ServerVariablesApi>();

                if ( await api.VariablesGetServerVariableAsync(name, 0, cancellationToken).ConfigureAwait(false) is { } variable )
                    return new EssServerVariable(variable, this);

                throw new Exception("Received an empty or invalid response.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the server variable ""{name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssServerVariable" /> objects.</returns>
        public List<IEssServerVariable> GetVariables() => GetVariablesAsync()?.GetAwaiter().GetResult() ?? new List<IEssServerVariable>();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssServerVariable" /> objects.</returns>
        public async Task<List<IEssServerVariable>> GetVariablesAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                // Setting getAllVariables to true would mean we get everything, including app and cube variables (qualified with app and cube names).
                // TODO: Enhance API to support getting all variables via the server.
                bool getAllVariables = false;

                var api = GetApi<ServerVariablesApi>();
                var variables = await api.VariablesListServerVariablesAsync(getAllVariables.ToString().ToLowerInvariant(), cancellationToken: cancellationToken).ConfigureAwait(false);

                return variables?.ToEssSharpList<IEssServerVariable>(this) ?? new List<IEssServerVariable>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception )
            {
                throw;
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssBulkResult"/> objects, one for each group in the CSV.</returns>
        public List<EssBulkResult> ImportGroups( Stream csv ) => ImportGroupsAsync(csv).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssBulkResult"/> objects, one for each group in the CSV.</returns>
        public async Task<List<EssBulkResult>> ImportGroupsAsync( Stream csv, CancellationToken cancellationToken = default )
        {
            if ( csv is null )
                throw new ArgumentNullException(nameof(csv), "A stream of CSV is required to import groups.");

            var api = GetApi<GroupsApi>();

            var response = await RequestUsersAndGroupsAsync(
                () => api.GroupsImportWithHttpInfoAsync(csv, cancellationToken: cancellationToken),
                $@"Unable to import groups to ""{Name}"".",
                cancellationToken).ConfigureAwait(false);

            return response?.Data.ToEssBulkResults(hasStatus: true) ?? new List<EssBulkResult>();
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssBulkResult"/> objects, one for each user in the CSV.</returns>
        public List<EssBulkResult> ImportUsers( Stream csv ) => ImportUsersAsync(csv).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssBulkResult"/> objects, one for each user in the CSV.</returns>
        public async Task<List<EssBulkResult>> ImportUsersAsync( Stream csv, CancellationToken cancellationToken = default )
        {
            if ( csv is null )
                throw new ArgumentNullException(nameof(csv), "A stream of CSV is required to import users.");

            var api = GetApi<UsersApi>();

            var response = await RequestUsersAndGroupsAsync(
                () => api.UsersImportWithHttpInfoAsync(csv, cancellationToken: cancellationToken),
                $@"Unable to import users to ""{Name}"".",
                cancellationToken).ConfigureAwait(false);

            return response?.Data.ToEssBulkResults(hasStatus: true) ?? new List<EssBulkResult>();
        }

        /// <inheritdoc />
        public void KillSessions( string applicationName = null, string cubeName = null, string userId = null, bool disconnect = false ) =>
            KillSessionsAsync(applicationName, cubeName, userId, disconnect).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task KillSessionsAsync( string applicationName = null, string cubeName = null, string userId = null, bool disconnect = false, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<SessionsApi>();
                await api.SessionsDeleteAllActiveSessionsAsync(applicationName, cubeName, userId, disconnect, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to kill the active sessions on ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssUserSession"/> object, optionally containing a session token and group membership information.</returns>
        public IEssUserSession SignIn( bool includeToken = false, bool includeGroups = false ) => SignInAsync(includeToken, includeGroups).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssUserSession"/> object, optionally containing a session token and group membership information.</returns>
        public Task<IEssUserSession> SignInAsync( bool includeToken = false, bool includeGroups = false, CancellationToken cancellationToken = default ) => GetUserSessionAsync(includeToken, includeGroups, cancellationToken);

        /// <inheritdoc />
        public void SignOut( bool allSessions = false ) => SignOutAsync(allSessions).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task SignOutAsync( bool allSessions = false, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<UserSessionApi>();

                // Sign out of the sessions the client holds: one, or all of them. With none held there is nothing to sign
                // out of, and a logout without a session would only log in to a new session to end it.
                while (!Client.SessionCookies.IsEmpty)
                {
                    await api.UserSessionSignoffAsync(cancellationToken: cancellationToken).ConfigureAwait(false);

                    if (!allSessions)
                        break;
                }
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                if ( !string.IsNullOrWhiteSpace(Configuration?.Username) )
                    throw new Exception($@"Unable to sign out of the current session for user ""{Configuration.Username}"". {e.Message}", e);
                else
                    throw new Exception($@"Unable to sign out of the current session. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public EssSecurityMode GetSecurityMode() => GetSecurityModeAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task<EssSecurityMode> GetSecurityModeAsync( CancellationToken cancellationToken = default ) =>
            FeatureSupport.GetSecurityModeAsync(cancellationToken);

        /// <inheritdoc />
        public List<EssLink> GetLogLinks( string serverType = null ) => GetLogLinksAsync(serverType).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<List<EssLink>> GetLogLinksAsync( string serverType = null, CancellationToken cancellationToken = default )
        {
            if ( serverType is not null && string.IsNullOrWhiteSpace(serverType) )
                throw new ArgumentException("A type of server to get the log links of is not blank.", nameof(serverType));

            try
            {
                var api = GetApi<ServerLogsApi>();

                var links = serverType is null
                    ? await api.ServerLogsGetServerLogLinksAsync(0, cancellationToken).ConfigureAwait(false)
                    : await api.ServerLogsDownloadServerLogFilesAsync(serverType, 0, cancellationToken).ConfigureAwait(false);

                return LinkExtensions.ReadLinks(links);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the server's log links. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public Stream DownloadLogFiles( string serverType ) => DownloadLogFilesAsync(serverType).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<Stream> DownloadLogFilesAsync( string serverType, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(serverType) )
                throw new ArgumentException("A type of server is required to download its log files.", nameof(serverType));

            try
            {
                var api = GetApi<ServerLogsApi>();

                return await api.ServerLogsDownloadAllLogFilesAsync(serverType, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to download the log files of server type ""{serverType}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public Stream DownloadLatestLogFile( string serverType ) => DownloadLatestLogFileAsync(serverType).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<Stream> DownloadLatestLogFileAsync( string serverType, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(serverType) )
                throw new ArgumentException("A type of server is required to download its latest log file.", nameof(serverType));

            try
            {
                var api = GetApi<ServerLogsApi>();

                return await api.ServerLogsDownloadLatestLogFileAsync(serverType, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to download the latest log file of server type ""{serverType}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public Stream DownloadFilteredLogs( EssServerLogFilter filter = null ) => DownloadFilteredLogsAsync(filter).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<Stream> DownloadFilteredLogsAsync( EssServerLogFilter filter = null, CancellationToken cancellationToken = default )
        {
            if ( filter?.Tail is < 1 )
                throw new ArgumentOutOfRangeException(nameof(filter), filter.Tail, "A number of log records to return must be at least 1.");

            try
            {
                var api = GetApi<ServerLogsApi>();

                return await api.ServerLogsStreamAsync(
                    msgtype:           filter?.MessageTypes,
                    user:              filter?.UserId,
                    after:             filter?.After?.ToUnixTimeMilliseconds(),
                    before:            filter?.Before?.ToUnixTimeMilliseconds(),
                    tail:              filter?.Tail,
                    filetype:          filter?.FileTypes,
                    application:       filter?.ApplicationNames,
                    contains:          filter?.Contains,
                    details:           filter?.IncludeDetails,
                    cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to download the server's filtered logs. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public List<EssLink> GetPreferenceLinks() => GetPreferenceLinksAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<List<EssLink>> GetPreferenceLinksAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<PreferencesApi>();

                var response = await api.PreferencesGetWithHttpInfoAsync(0, cancellationToken).ConfigureAwait(false);

                return LinkExtensions.ReadLinks(response?.Data);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the preference links. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public List<EssDatabaseSize> GetDatabaseSizes() => GetDatabaseSizesAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<List<EssDatabaseSize>> GetDatabaseSizesAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DatabaseSizeStatisticsApi>();

                if ( await api.DatabaseSizeStatisticsGetDBSizesAsync(0, cancellationToken).ConfigureAwait(false) is not { } sizes )
                    throw new Exception("Received an empty or invalid response.");

                return sizes.Items?.Select(size => new EssDatabaseSize(size.Name, size.PageSize, size.IndexSize)).ToList() ?? new List<EssDatabaseSize>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the database sizes. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public string GetEssbaseConfiguration() => GetEssbaseConfigurationAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<string> GetEssbaseConfigurationAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<EssbaseConfigurationApi>();

                return await api.EssbaseConfigurationGetAsync(0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the server's configuration. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public List<EssRoleSet> GetRoles( EssRoleType? type = null ) => GetRolesAsync(type).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<List<EssRoleSet>> GetRolesAsync( EssRoleType? type = null, CancellationToken cancellationToken = default )
        {
            if ( type is { } given && !Enum.IsDefined(typeof(EssRoleType), given) )
                throw new ArgumentOutOfRangeException(nameof(type), type, "The type of role is not known.");

            try
            {
                var api = GetApi<RolesApi>();

                if ( await api.RolesGetRolesAsync(type?.ToString().ToLowerInvariant(), 0, cancellationToken).ConfigureAwait(false) is not { } roles )
                    throw new Exception("Received an empty or invalid response.");

                return roles.Items?.Select(set => new EssRoleSet((EssRoleType)Enum.Parse(typeof(EssRoleType), set.Type, ignoreCase: true), set.Roles, set.DefaultRole)).ToList() ?? new List<EssRoleSet>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the roles. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public EssJobStatistics GetJobStatistics( string userId ) => GetJobStatisticsAsync(userId).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<EssJobStatistics> GetJobStatisticsAsync( string userId, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(userId) )
                throw new ArgumentException("A user ID is required to get job statistics.", nameof(userId));

            try
            {
                var api = GetApi<JobsApi>();

                if ( await api.JobsGetJobStatisticsAsync(userId, 0, cancellationToken).ConfigureAwait(false) is not { } statistics )
                    throw new Exception("Received an empty or invalid response.");

                return new EssJobStatistics(statistics.SuccesCt, statistics.ErrCt, statistics.WarningCt, statistics.RunningCt);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the job statistics of user ""{userId}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void PurgeJobs( EssJobPurgeOptions options ) => PurgeJobsAsync(options).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task PurgeJobsAsync( EssJobPurgeOptions options, CancellationToken cancellationToken = default )
        {
            if ( options is null )
                throw new ArgumentNullException(nameof(options), "Options are required to purge jobs.");

            var application = options.ApplicationName;
            var cube        = options.CubeName;
            var jobType     = options.JobType?.ToModelEnum().ToMemberValue();

            // A purge cannot be undone, so nothing is left out of it, or left to the server to make sense of.
            if ( application is not null && string.IsNullOrWhiteSpace(application) )
                throw new ArgumentException("The application name is blank. Leave it null to name no application.", nameof(options));

            if ( cube is not null && string.IsNullOrWhiteSpace(cube) )
                throw new ArgumentException("The cube name is blank. Leave it null to name no cube.", nameof(options));

            if ( cube is not null && application is null )
                throw new ArgumentException("A cube name needs the name of its application.", nameof(options));

            if ( options.From is null != options.To is null )
                throw new ArgumentException("The start and the end of a range of time are given together.", nameof(options));

            int? status = options.Status switch
            {
                null                               => null,
                EssJobStatus.InProgress            => 100,
                EssJobStatus.Completed             => 200,
                EssJobStatus.CompletedWithWarnings => 300,
                EssJobStatus.Failed                => 400,
                _                                  => throw new ArgumentException($@"Jobs cannot be purged by the status {options.Status}.", nameof(options))
            };

            // A purge that names nothing would be left to the server to read, which might take it for every job.
            if ( options.OlderThan is null && options.From is null && options.To is null && application is null && cube is null && jobType is null && status is null )
                throw new ArgumentException("At least one option is required to purge jobs.", nameof(options));

            try
            {
                var api = GetApi<JobsApi>();

                await api.JobsPurgeAsync(options.OlderThan?.ToUnixTimeMilliseconds(), options.From?.ToUnixTimeMilliseconds(), options.To?.ToUnixTimeMilliseconds(),
                    application, cube, jobType, status, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to purge jobs. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void ChangePassword( string currentPassword, string newPassword ) => ChangePasswordAsync(currentPassword, newPassword).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task ChangePasswordAsync( string currentPassword, string newPassword, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(currentPassword) )
                throw new ArgumentException("The current password is required to change a password.", nameof(currentPassword));

            if ( string.IsNullOrWhiteSpace(newPassword) )
                throw new ArgumentException("A new password is required to change a password.", nameof(newPassword));

            try
            {
                var api = GetApi<UserSessionApi>();

                await api.UserSessionResetPasswordAsync(new ResetPasswordBean(oldPassword: currentPassword, newPassword: newPassword), 0, cancellationToken).ConfigureAwait(false);

                // The objects of this server share its configuration, so they all sign in with the new password from here.
                if ( string.Equals(Configuration.Password, currentPassword, StringComparison.Ordinal) )
                    Configuration.Password = newPassword;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to change the password of user ""{Configuration.Username}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public bool Supports( EssFeature feature ) => SupportsAsync(feature).GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task<bool> SupportsAsync( EssFeature feature, CancellationToken cancellationToken = default ) =>
            FeatureSupport.SupportsAsync(feature, cancellationToken);

        #endregion

        #region Private Methods

        /// <summary>
        /// Asynchronously sends a request that needs the users and groups of the server, and turns a failure that shows the server
        /// holds none (or cannot manage them) into a <see cref="NotSupportedException"/>.
        /// </summary>
        /// <typeparam name="T">The type of the response.</typeparam>
        /// <param name="request">Sends the request.</param>
        /// <param name="failure">The sentence that begins the message of any other failure.</param>
        /// <param name="cancellationToken" />
        private Task<T> RequestUsersAndGroupsAsync<T>( Func<Task<T>> request, string failure, CancellationToken cancellationToken ) =>
            RequestAsync(EssFeature.UserGroupManagement, request, failure, cancellationToken);

        #endregion

        #region Internal Methods

        /// <summary>
        /// Asynchronously sends a request that needs the given <paramref name="feature"/>, and turns a failure that shows the server
        /// does not support it into a <see cref="NotSupportedException"/>.
        /// </summary>
        /// <typeparam name="T">The type of the response.</typeparam>
        /// <param name="feature">The feature the request needs.</param>
        /// <param name="request">Sends the request.</param>
        /// <param name="failure">The sentence that begins the message of any other failure.</param>
        /// <param name="cancellationToken" />
        internal async Task<T> RequestAsync<T>( EssFeature feature, Func<Task<T>> request, string failure, CancellationToken cancellationToken )
        {
            try
            {
                return await request().ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                if ( await FeatureSupport.GetNotSupportedExceptionAsync(feature, e, cancellationToken).ConfigureAwait(false) is { } notSupportedException )
                    throw notSupportedException;

                throw new Exception($"{failure} {e.Message}", e);
            }
        }

        /// <summary>
        /// Asynchronously returns the service role the given user or group holds directly, or null when it holds none.
        /// </summary>
        /// <param name="id">The ID of the user, or the name of the group.</param>
        /// <param name="type">Whether <paramref name="id"/> names a user or a group.</param>
        /// <param name="cancellationToken" />
        internal Task<EssServerRole?> GetServiceRoleAsync( string id, EssPermissionType type, CancellationToken cancellationToken )
        {
            var api = GetApi<ServiceRoleProvisioningApi>();

            return RequestAsync(EssFeature.ServiceRoleProvisioning, async () =>
            {
                try
                {
                    var provision = await api.ServiceRoleProvisioningGetProvisionAsync(id: id, group: type == EssPermissionType.Group, cancellationToken: cancellationToken).ConfigureAwait(false);

                    return string.IsNullOrEmpty(provision?.Role) ? null : (EssServerRole?)provision.Role.ToEssServerRole();
                }
                catch (Exception e) when (EssFeatureSupport.GetStatusCode(e) == HttpStatusCode.NotFound)
                {
                    // The server answers 404 for a user or group that holds no service role, as it does for a server that lacks the feature.
                    if (await FeatureSupport.GetNotSupportedExceptionAsync(EssFeature.ServiceRoleProvisioning, e, cancellationToken).ConfigureAwait(false) is { } notSupportedException)
                        throw notSupportedException;

                    return null;
                }
            }, $@"Unable to get the service role of {type.ToString().ToLowerInvariant()} ""{id}"".", cancellationToken);
        }

        /// <summary>
        /// Asynchronously removes the service role the given user or group holds directly.
        /// </summary>
        /// <param name="id">The ID of the user, or the name of the group.</param>
        /// <param name="type">Whether <paramref name="id"/> names a user or a group.</param>
        /// <param name="cancellationToken" />
        internal Task RemoveServiceRoleAsync( string id, EssPermissionType type, CancellationToken cancellationToken )
        {
            var api = GetApi<ServiceRoleProvisioningApi>();

            return RequestAsync<object>(EssFeature.ServiceRoleProvisioning, async () =>
            {
                await api.ServiceRoleProvisioningDeprovisionAsync(id: id, group: type == EssPermissionType.Group, cancellationToken: cancellationToken).ConfigureAwait(false);

                return null;
            }, $@"Unable to remove the service role of {type.ToString().ToLowerInvariant()} ""{id}"".", cancellationToken);
        }

        /// <summary>
        /// Asynchronously gives the given user or group the given service role, in place of any it holds directly.
        /// </summary>
        /// <param name="id">The ID of the user, or the name of the group.</param>
        /// <param name="type">Whether <paramref name="id"/> names a user or a group.</param>
        /// <param name="role">The service role.</param>
        /// <param name="cancellationToken" />
        internal Task SetServiceRoleAsync( string id, EssPermissionType type, EssServerRole role, CancellationToken cancellationToken )
        {
            var body = new UserGroupProvisionInfo()
            {
                Id    = id,
                Role  = role.ToServiceRoleName(),
                Group = type == EssPermissionType.Group
            };

            var api = GetApi<ServiceRoleProvisioningApi>();

            return RequestAsync<object>(EssFeature.ServiceRoleProvisioning, async () =>
            {
                await api.ServiceRoleProvisioningProvisionAsync(id: id, body: body, cancellationToken: cancellationToken).ConfigureAwait(false);

                return null;
            }, $@"Unable to give {type.ToString().ToLowerInvariant()} ""{id}"" the {role} service role.", cancellationToken);
        }

        /// <summary>
        /// Logs off all active sessions for the given <paramref name="username"/> (including sessions with active requests).
        /// </summary>
        /// <param name="username">The user whose sessions to kill.</param>
        /// <remarks>Administrative privilege is required in order to perform this operation.</remarks>
        internal void KillSessionsForUser( string username ) => KillSessionsForUserAsync(username).GetAwaiter().GetResult();

        /// <summary>
        /// Asynchronously logs off all active sessions for the given <paramref name="username"/> (including sessions with active requests).
        /// </summary>
        /// <param name="username">The user whose sessions to kill.</param>
        /// <param name="cancellationToken" />
        /// <remarks>Administrative privilege is required in order to perform this operation.</remarks>
        internal Task KillSessionsForUserAsync( string username, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrEmpty(username) )
                throw new ArgumentNullException(nameof(username), $"A {nameof(username)} is required to kill active sessions.");

            return KillSessionsAsync(userId: username, disconnect: true, cancellationToken: cancellationToken);
        }

        #endregion

        #region IDisposable/IDisposableAsync Members

        /// <summary />
        /// <param name="disposing" />
        protected virtual void Dispose( bool disposing ) => DisposeAsync(disposing).GetAwaiter().GetResult();

        /// <summary />
        /// <param name="disposing" />
        /// <param name="cancellationToken" />
        protected virtual async Task DisposeAsync( bool disposing, CancellationToken cancellationToken = default )
        {
            if ( !_disposed )
            {
                if ( disposing )
                {
                    // Attempt to sign out of the server.
                    try { await SignOutAsync(allSessions: false, cancellationToken).ConfigureAwait(false); } catch { }
                }

                _disposed = true;
            }
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            await DisposeAsync(disposing: true).ConfigureAwait(false);
            GC.SuppressFinalize(this);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }

        #endregion
    }
}
