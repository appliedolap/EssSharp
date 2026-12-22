using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;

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
        public bool Supports( EssFeature feature ) => SupportsAsync(feature).GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task<bool> SupportsAsync( EssFeature feature, CancellationToken cancellationToken = default ) =>
            FeatureSupport.SupportsAsync(feature, cancellationToken);

        #endregion

        #region IEssServer Server-Wide Settings

        /// <inheritdoc />
        /// <returns>An <see cref="IEssCentralizedUrl"/> object.</returns>
        public IEssCentralizedUrl CreateCentralizedUrl( string name, string url ) => CreateCentralizedUrlAsync(name, url).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssCentralizedUrl"/> object.</returns>
        public async Task<IEssCentralizedUrl> CreateCentralizedUrlAsync( string name, string url, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(name) )
                throw new ArgumentException($"A name is required to create an {nameof(EssCentralizedUrl)}.", nameof(name));

            if ( string.IsNullOrWhiteSpace(url) )
                throw new ArgumentException($"A URL is required to create an {nameof(EssCentralizedUrl)}.", nameof(url));

            try
            {
                var entry = new CentralizedURL(name: name, value: url);

                await GetApi<CentralizedURLApi>().CentralizedUrlAddHostSingleURLAsync(entry, 0, cancellationToken).ConfigureAwait(false);

                return new EssCentralizedUrl(entry, this);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create the centralized URL ""{name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssServerProperty"/> object.</returns>
        public IEssServerProperty CreateProperty( string name, string value ) => CreatePropertyAsync(name, value).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssServerProperty"/> object.</returns>
        public async Task<IEssServerProperty> CreatePropertyAsync( string name, string value, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(name) )
                throw new ArgumentException($"A name is required to create an {nameof(EssServerProperty)}.", nameof(name));

            if ( value is null )
                throw new ArgumentNullException(nameof(value), $"A value is required to create an {nameof(EssServerProperty)}.");

            try
            {
                var response = await GetApi<PropertiesApi>().PropertiesAddPropertyAsync(new PropertyEntry(name: name, value: value), 0, cancellationToken).ConfigureAwait(false);

                return new EssServerProperty(new PropertyEntry(name: name, value: response?.Value ?? value), this);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create the server property ""{name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssReadOnlyCluster"/> object.</returns>
        public IEssReadOnlyCluster CreateReadOnlyCluster( string name, IEnumerable<EssReadOnlyClusterNode> nodes, string description = null ) =>
            CreateReadOnlyClusterAsync(name, nodes, description).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssReadOnlyCluster"/> object.</returns>
        public async Task<IEssReadOnlyCluster> CreateReadOnlyClusterAsync( string name, IEnumerable<EssReadOnlyClusterNode> nodes, string description = null, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(name) )
                throw new ArgumentException($"A name is required to create an {nameof(EssReadOnlyCluster)}.", nameof(name));

            var items = nodes.ToClusterNodes(name);

            try
            {
                var cluster = new ROCluster(name: name, desc: description ?? string.Empty, items: items);

                await GetApi<ROClusterApi>().ROClusterCreateROClusterAsync(cluster, 0, cancellationToken).ConfigureAwait(false);

                return new EssReadOnlyCluster(cluster, this);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create the read-only cluster ""{name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void DeleteFileScannerSettings() => DeleteFileScannerSettingsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task DeleteFileScannerSettingsAsync( CancellationToken cancellationToken = default ) =>
            SendAsync(() => GetApi<FileScannerApi>().FileScannerDeleteAsync(0, cancellationToken), "delete the file scanner settings");

        /// <inheritdoc />
        public void DeleteImapSettings() => DeleteImapSettingsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task DeleteImapSettingsAsync( CancellationToken cancellationToken = default ) =>
            SendAsync(() => GetApi<EmailApi>().EmailDeleteIMAPDetailsAsync(0, cancellationToken), "delete the IMAP settings");

        /// <inheritdoc />
        public void DeletePerformanceFiles() => DeletePerformanceFilesAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task DeletePerformanceFilesAsync( CancellationToken cancellationToken = default ) =>
            SendAsync(() => GetApi<PerformanceAnalyzerApi>().PerformanceDeleteallAsync(0, cancellationToken), "delete the performance files");

        /// <inheritdoc />
        public void DeleteSmtpSettings() => DeleteSmtpSettingsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task DeleteSmtpSettingsAsync( CancellationToken cancellationToken = default ) =>
            SendAsync(() => GetApi<EmailApi>().EmailDeleteSMTPDetailsAsync(0, cancellationToken), "delete the SMTP settings");

        /// <inheritdoc />
        /// <returns>A stream of the zip file.</returns>
        public Stream DownloadPerformanceFiles() => DownloadPerformanceFilesAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A stream of the zip file.</returns>
        public Task<Stream> DownloadPerformanceFilesAsync( CancellationToken cancellationToken = default ) =>
            ReadAsync(() => GetApi<PerformanceAnalyzerApi>().PerformanceDownloadallAsync(0, cancellationToken), "download the performance files");

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssCentralizedUrl"/> objects.</returns>
        public List<IEssCentralizedUrl> GetCentralizedUrls( bool includeLocalServer = false ) => GetCentralizedUrlsAsync(includeLocalServer).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssCentralizedUrl"/> objects.</returns>
        public async Task<List<IEssCentralizedUrl>> GetCentralizedUrlsAsync( bool includeLocalServer = false, CancellationToken cancellationToken = default )
        {
            // The filter "none" lists every entry, the server's own among them.
            var response = await ReadAsync(() => GetApi<CentralizedURLApi>().CentraliazedurlGetSingleURLListAsync(includeLocalServer ? "none" : null, 0, cancellationToken), "get the centralized URLs").ConfigureAwait(false);

            return response.Items?.Select(entry => (IEssCentralizedUrl) new EssCentralizedUrl(entry, this)).ToList() ?? new List<IEssCentralizedUrl>();
        }

        /// <inheritdoc />
        /// <returns>The object storage settings, or null when the server has none.</returns>
        public EssCloudStorageSettings GetCloudStorageSettings() => GetCloudStorageSettingsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>The object storage settings, or null when the server has none.</returns>
        public async Task<EssCloudStorageSettings> GetCloudStorageSettingsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                // The specification gives the answer no content, so the generated operation discards it; it is read from the raw answer.
                var response = await GetApi<ObjectStorageConfigurationApi>().CloudStorageGetConfigWithHttpInfoAsync(0, cancellationToken).ConfigureAwait(false);

                return response?.RawContent.ToCloudStorageSettings();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the object storage settings of ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssLogHandlerSettings"/> objects.</returns>
        public List<EssLogHandlerSettings> GetDiagnosticLogSettings() => GetDiagnosticLogSettingsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssLogHandlerSettings"/> objects.</returns>
        public async Task<List<EssLogHandlerSettings>> GetDiagnosticLogSettingsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                // The specification gives the answer no content, so the generated operation discards it; it is read from the raw answer.
                var response = await GetApi<PlatformServiceSettingsApi>().GetodllogsettingsWithHttpInfoAsync(0, cancellationToken).ConfigureAwait(false);

                if ( string.IsNullOrWhiteSpace(response?.RawContent) )
                    throw new Exception("Received an empty or invalid response.");

                var handlers = (JObject.Parse(response.RawContent)["items"] as JArray)?.ToObject<List<ODLLogHandlerSetting>>();

                return handlers?.Select(handler => handler.ToEssSettings()).ToList() ?? new List<EssLogHandlerSettings>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the diagnostic log settings of ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>The addresses of the e-mail settings, by name.</returns>
        public Dictionary<string, Uri> GetEmailLinks() => GetEmailLinksAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>The addresses of the e-mail settings, by name.</returns>
        public async Task<Dictionary<string, Uri>> GetEmailLinksAsync( CancellationToken cancellationToken = default ) =>
            (await ReadAsync(() => GetApi<EmailApi>().EmailGetEmailLinksAsync(0, cancellationToken), "get the e-mail links").ConfigureAwait(false)).Links.ToLinkDictionary();

        /// <inheritdoc />
        /// <returns>An <see cref="EssFileScannerSettings"/> object.</returns>
        public EssFileScannerSettings GetFileScannerSettings() => GetFileScannerSettingsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssFileScannerSettings"/> object.</returns>
        public async Task<EssFileScannerSettings> GetFileScannerSettingsAsync( CancellationToken cancellationToken = default ) =>
            (await ReadAsync(() => GetApi<FileScannerApi>().FileScannerGetAsync(0, cancellationToken), "get the file scanner settings").ConfigureAwait(false)).ToEssSettings();

        /// <inheritdoc />
        /// <returns>The IMAP settings, or null when the server has none.</returns>
        public EssEmailServerSettings GetImapSettings() => GetImapSettingsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>The IMAP settings, or null when the server has none.</returns>
        public Task<EssEmailServerSettings> GetImapSettingsAsync( CancellationToken cancellationToken = default ) =>
            GetEmailServerSettingsAsync(() => GetApi<EmailApi>().EmailGetIMAPServerDetailAsync(0, cancellationToken), "get the IMAP settings");

        /// <inheritdoc />
        /// <returns>An <see cref="EssMaintenanceSettings"/> object.</returns>
        public EssMaintenanceSettings GetMaintenanceSettings() => GetMaintenanceSettingsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssMaintenanceSettings"/> object.</returns>
        public async Task<EssMaintenanceSettings> GetMaintenanceSettingsAsync( CancellationToken cancellationToken = default )
        {
            return await ReadAsync(async () =>
                (await GetApi<PlatformServiceSettingsApi>().PSMSettingsGetSystemMaintenanceLimitsAsync(0, cancellationToken).ConfigureAwait(false) as JObject)?.ToMaintenanceSettings(),
                "get the maintenance settings").ConfigureAwait(false);
        }

        /// <inheritdoc />
        /// <returns>An <see cref="EssPerformanceAnalyzerSettings"/> object.</returns>
        public EssPerformanceAnalyzerSettings GetPerformanceAnalyzerSettings() => GetPerformanceAnalyzerSettingsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssPerformanceAnalyzerSettings"/> object.</returns>
        public async Task<EssPerformanceAnalyzerSettings> GetPerformanceAnalyzerSettingsAsync( CancellationToken cancellationToken = default ) =>
            (await ReadAsync(() => GetApi<PerformanceAnalyzerApi>().PerformanceGetConfigAsync(0, cancellationToken), "get the Performance Analyzer settings").ConfigureAwait(false)).ToEssSettings();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssPerformanceFile"/> objects.</returns>
        public List<IEssPerformanceFile> GetPerformanceFiles() => GetPerformanceFilesAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssPerformanceFile"/> objects.</returns>
        public async Task<List<IEssPerformanceFile>> GetPerformanceFilesAsync( CancellationToken cancellationToken = default )
        {
            var response = await ReadAsync(() => GetApi<PerformanceAnalyzerApi>().PerformanceGetFilesAsync(0, cancellationToken), "get the performance files").ConfigureAwait(false);

            return response.Items?.Select(file => (IEssPerformanceFile) new EssPerformanceFile(file, this)).ToList() ?? new List<IEssPerformanceFile>();
        }

        /// <inheritdoc />
        /// <returns>The addresses of the groups of platform settings, by name.</returns>
        public Dictionary<string, Uri> GetPlatformSettingsLinks() => GetPlatformSettingsLinksAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>The addresses of the groups of platform settings, by name.</returns>
        public async Task<Dictionary<string, Uri>> GetPlatformSettingsLinksAsync( CancellationToken cancellationToken = default ) =>
            (await ReadAsync(() => GetApi<PlatformServiceSettingsApi>().PSMSettingsGetAllAsync(0, cancellationToken), "get the platform settings links").ConfigureAwait(false)).Links.ToLinkDictionary();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssServerProperty"/> objects.</returns>
        public List<IEssServerProperty> GetProperties() => GetPropertiesAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssServerProperty"/> objects.</returns>
        public async Task<List<IEssServerProperty>> GetPropertiesAsync( CancellationToken cancellationToken = default )
        {
            var response = await ReadAsync(() => GetApi<PropertiesApi>().PropertiesGetPropertiesAsync(0, cancellationToken), "get the server properties").ConfigureAwait(false);

            return response.Items?.Select(property => (IEssServerProperty) new EssServerProperty(property, this)).ToList() ?? new List<IEssServerProperty>();
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssServerProperty"/> object.</returns>
        public IEssServerProperty GetProperty( string name ) => GetPropertyAsync(name).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssServerProperty"/> object.</returns>
        public async Task<IEssServerProperty> GetPropertyAsync( string name, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(name) )
                throw new ArgumentException($"A name is required to get an {nameof(EssServerProperty)}.", nameof(name));

            var property = await ReadAsync(() => GetApi<PropertiesApi>().PropertiesGetPropertyAsync(name, 0, cancellationToken), $@"get the server property ""{name}""").ConfigureAwait(false);

            return new EssServerProperty(property, this);
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssReadOnlyCluster"/> object.</returns>
        public IEssReadOnlyCluster GetReadOnlyCluster( string name ) => GetReadOnlyClusterAsync(name).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssReadOnlyCluster"/> object.</returns>
        public async Task<IEssReadOnlyCluster> GetReadOnlyClusterAsync( string name, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(name) )
                throw new ArgumentException($"A name is required to get an {nameof(EssReadOnlyCluster)}.", nameof(name));

            var cluster = await ReadAsync(async () =>
            {
                var answer = await GetApi<ROClusterApi>().ROClusterGetROClusterAsync(name, 0, cancellationToken).ConfigureAwait(false);

                return string.IsNullOrWhiteSpace(answer?.Name) ? null : answer;
            }, $@"get the read-only cluster ""{name}""").ConfigureAwait(false);

            return new EssReadOnlyCluster(cluster, this);
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssReadOnlyCluster"/> objects.</returns>
        public List<IEssReadOnlyCluster> GetReadOnlyClusters() => GetReadOnlyClustersAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssReadOnlyCluster"/> objects.</returns>
        public async Task<List<IEssReadOnlyCluster>> GetReadOnlyClustersAsync( CancellationToken cancellationToken = default )
        {
            var clusters = await ReadAsync(async () =>
            {
                var answer = await GetApi<ROClusterApi>().ROClusterGetClusterListAsync(0, cancellationToken).ConfigureAwait(false) as JObject;

                return answer is null ? null : (answer["items"] as JArray)?.ToObject<List<ROCluster>>() ?? new List<ROCluster>();
            }, "get the read-only clusters").ConfigureAwait(false);

            return clusters.Select(cluster => (IEssReadOnlyCluster) new EssReadOnlyCluster(cluster, this)).ToList();
        }

        /// <inheritdoc />
        /// <returns>The SMTP settings, or null when the server has none.</returns>
        public EssEmailServerSettings GetSmtpSettings() => GetSmtpSettingsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>The SMTP settings, or null when the server has none.</returns>
        public Task<EssEmailServerSettings> GetSmtpSettingsAsync( CancellationToken cancellationToken = default ) =>
            GetEmailServerSettingsAsync(() => GetApi<EmailApi>().EmailGetSMTPServerDetailAsync(0, cancellationToken), "get the SMTP settings");

        /// <inheritdoc />
        public void SetCloudStorageSettings( EssCloudStorageSettings settings ) => SetCloudStorageSettingsAsync(settings).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task SetCloudStorageSettingsAsync( EssCloudStorageSettings settings, CancellationToken cancellationToken = default )
        {
            if ( settings is null )
                throw new ArgumentNullException(nameof(settings), "Settings are required to save the object storage settings.");

            await SendAsync(() => GetApi<ObjectStorageConfigurationApi>().CloudStorageCreateOrUpdateConfigAsync(settings.ToModelObject(), 0, cancellationToken), "save the object storage settings").ConfigureAwait(false);
        }

        /// <inheritdoc />
        public void SetDiagnosticLogSettings( IEnumerable<EssLogHandlerSettings> handlers ) => SetDiagnosticLogSettingsAsync(handlers).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task SetDiagnosticLogSettingsAsync( IEnumerable<EssLogHandlerSettings> handlers, CancellationToken cancellationToken = default )
        {
            if ( handlers is null )
                throw new ArgumentNullException(nameof(handlers), "Handlers are required to change the diagnostic log settings.");

            var list = handlers.ToList();

            if ( list.Count == 0 || list.Any(handler => string.IsNullOrWhiteSpace(handler?.HandlerName)) )
                throw new ArgumentException("At least one handler, each with a name, is required to change the diagnostic log settings.", nameof(handlers));

            await SendAsync(() => GetApi<PlatformServiceSettingsApi>().SetodllogsettingsAsync(list.Select(handler => handler.ToModelObject()).ToList(), 0, cancellationToken), "change the diagnostic log settings").ConfigureAwait(false);
        }

        /// <inheritdoc />
        public void SetFileScannerSettings( EssFileScannerSettings settings ) => SetFileScannerSettingsAsync(settings).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task SetFileScannerSettingsAsync( EssFileScannerSettings settings, CancellationToken cancellationToken = default )
        {
            if ( settings is null )
                throw new ArgumentNullException(nameof(settings), "Settings are required to save the file scanner settings.");

            if ( settings.Enabled is null )
                throw new ArgumentException($"{nameof(EssFileScannerSettings.Enabled)} has to be set to save the file scanner settings.", nameof(settings));

            await SendAsync(() => GetApi<FileScannerApi>().FileScannerSetAsync(settings.ToModelObject(), 0, cancellationToken), "save the file scanner settings").ConfigureAwait(false);
        }

        /// <inheritdoc />
        public void SetImapSettings( EssEmailServerSettings settings ) => SetImapSettingsAsync(settings).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task SetImapSettingsAsync( EssEmailServerSettings settings, CancellationToken cancellationToken = default )
        {
            if ( settings is null )
                throw new ArgumentNullException(nameof(settings), "Settings are required to save the IMAP settings.");

            await SendAsync(() => GetApi<EmailApi>().EmailAddIMAPDetailsAsync(settings.ToModelObject(), 0, cancellationToken), "save the IMAP settings").ConfigureAwait(false);
        }

        /// <inheritdoc />
        public void SetPerformanceAnalyzerSettings( EssPerformanceAnalyzerSettings settings ) => SetPerformanceAnalyzerSettingsAsync(settings).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task SetPerformanceAnalyzerSettingsAsync( EssPerformanceAnalyzerSettings settings, CancellationToken cancellationToken = default )
        {
            if ( settings is null )
                throw new ArgumentNullException(nameof(settings), "Settings are required to change the Performance Analyzer settings.");

            if ( settings.Enabled is null )
                throw new ArgumentException($"{nameof(EssPerformanceAnalyzerSettings.Enabled)} has to be set to change the Performance Analyzer settings.", nameof(settings));

            await SendAsync(() => GetApi<PerformanceAnalyzerApi>().PerformanceSetConfigAsync(settings.ToModelObject(), 0, cancellationToken), "change the Performance Analyzer settings").ConfigureAwait(false);
        }

        /// <inheritdoc />
        public void SetSmtpSettings( EssEmailServerSettings settings ) => SetSmtpSettingsAsync(settings).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task SetSmtpSettingsAsync( EssEmailServerSettings settings, CancellationToken cancellationToken = default )
        {
            if ( settings is null )
                throw new ArgumentNullException(nameof(settings), "Settings are required to save the SMTP settings.");

            await SendAsync(() => GetApi<EmailApi>().EmailAddSMTPDetailsAsync(settings.ToModelObject(), 0, cancellationToken), "save the SMTP settings").ConfigureAwait(false);
        }

        /// <inheritdoc />
        public void TestCloudStorageSettings( EssCloudStorageSettings settings ) => TestCloudStorageSettingsAsync(settings).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task TestCloudStorageSettingsAsync( EssCloudStorageSettings settings, CancellationToken cancellationToken = default )
        {
            if ( settings is null )
                throw new ArgumentNullException(nameof(settings), "Settings are required to test the object storage settings.");

            await SendAsync(() => GetApi<ObjectStorageConfigurationApi>().CloudStorageTestConfigAsync(settings.ToModelObject(), 0, cancellationToken), "test the object storage settings").ConfigureAwait(false);
        }

        /// <inheritdoc />
        public void UpdateProperties( IDictionary<string, string> values ) => UpdatePropertiesAsync(values).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task UpdatePropertiesAsync( IDictionary<string, string> values, CancellationToken cancellationToken = default )
        {
            if ( values is null )
                throw new ArgumentNullException(nameof(values), "Values are required to update server properties.");

            if ( values.Count == 0 || values.Any(pair => string.IsNullOrWhiteSpace(pair.Key) || pair.Value is null) )
                throw new ArgumentException("At least one value, each with the name of a property and not null, is required to update server properties.", nameof(values));

            var body = values.Select(pair => new PropertyEntry(name: pair.Key, value: pair.Value)).ToList();

            await SendAsync(() => GetApi<PropertiesApi>().PropertiesSetPropertiesAsync(body, 0, cancellationToken), "update the server properties").ConfigureAwait(false);
        }

        /// <inheritdoc />
        public void ValidateFileScannerSettings( EssFileScannerSettings settings ) => ValidateFileScannerSettingsAsync(settings).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task ValidateFileScannerSettingsAsync( EssFileScannerSettings settings, CancellationToken cancellationToken = default )
        {
            if ( settings is null )
                throw new ArgumentNullException(nameof(settings), "Settings are required to validate the file scanner settings.");

            if ( settings.Enabled is null )
                throw new ArgumentException($"{nameof(EssFileScannerSettings.Enabled)} has to be set to validate the file scanner settings.", nameof(settings));

            await SendAsync(() => GetApi<FileScannerApi>().FileScannerValidateAsync(settings.ToModelObject(), 0, cancellationToken), "validate the file scanner settings").ConfigureAwait(false);
        }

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

        /// <summary>
        /// Asynchronously sends a request that changes or checks a server-wide setting.
        /// </summary>
        /// <param name="request">Sends the request.</param>
        /// <param name="what">What the request does, for the message of an exception.</param>
        private async Task SendAsync( Func<Task> request, string what )
        {
            try
            {
                await request().ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to {what} of ""{Name}"". {e.Message}", e);
            }
        }

        /// <summary>
        /// Asynchronously reads a server-wide setting, which fails when the server answers with nothing.
        /// </summary>
        /// <typeparam name="T">The type of the answer.</typeparam>
        /// <param name="request">Sends the request.</param>
        /// <param name="what">What the request does, for the message of an exception.</param>
        private async Task<T> ReadAsync<T>( Func<Task<T>> request, string what ) where T : class
        {
            try
            {
                return await request().ConfigureAwait(false) ?? throw new Exception("Received an empty or invalid response.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to {what} of ""{Name}"". {e.Message}", e);
            }
        }

        /// <summary>
        /// Asynchronously reads the settings of an e-mail server, which the server answers with HTTP 404 when it has none.
        /// </summary>
        /// <param name="request">Sends the request.</param>
        /// <param name="what">What the request does, for the message of an exception.</param>
        private async Task<EssEmailServerSettings> GetEmailServerSettingsAsync( Func<Task<ServerConfiguration>> request, string what )
        {
            try
            {
                var settings = await request().ConfigureAwait(false) ?? throw new Exception("Received an empty or invalid response.");

                return settings.ToEssSettings();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e ) when ( EssFeatureSupport.GetStatusCode(e) == HttpStatusCode.NotFound )
            {
                return null;
            }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to {what} of ""{Name}"". {e.Message}", e);
            }
        }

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
