using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;
using static System.Net.WebRequestMethods;

namespace EssSharp
{
    /// <summary />
    public class EssApplication : EssObject, IEssApplication
    {
        #region Private Data

        private readonly EssServer   _server;
        private readonly Application _application;

        #endregion

        #region Constructors

        /// <summary />
        internal EssApplication( Application application, EssServer server ) : base(server?.Configuration, server?.Client)
        {
            _application = application ?? 
                throw new ArgumentNullException(nameof(application), $"An API model {nameof(application)} is required to create an {nameof(EssApplication)}.");

            _server = server ??
                throw new ArgumentNullException(nameof(server), $"An {nameof(EssServer)} {nameof(server)} is required to create an {nameof(EssApplication)}.");
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string  Name => _application.Name;

        /// <inheritdoc />
        public override EssType Type => EssType.Application;

        #endregion

        #region IEssApplication Properties

        /// <inheritdoc />
        public DateTime CreatedDate => DateTimeOffset.FromUnixTimeMilliseconds(_application.CreationTime).DateTime;

        /// <inheritdoc />
        public DateTime ModifiedDate => DateTimeOffset.FromUnixTimeMilliseconds(_application.ModifiedTime).DateTime;

        /// <inheritdoc />
        public IEssServer Server => _server;

        /// <inheritdoc />
        public EssApplicationStatus Status => _application.Status.ToEssSharpStatus();

        #endregion

        #region IEssApplication Methods

        /// <inheritdoc />
        /// <returns>An <see cref="EssCube"/> object.</returns>
        public IEssCube CreateCube(string cubeName, EssDatabaseCreationOptions options = null ) => CreateCubeAsync(cubeName, options).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssCube"/> object.</returns>
        public async Task<IEssCube> CreateCubeAsync( string cubeName, EssDatabaseCreationOptions options = null, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(cubeName) )
                throw new ArgumentException($"A cube name is required to create an {nameof(EssCube)}.", nameof(cubeName));

            try
            {
                options ??= new EssDatabaseCreationOptions();
                var createApp = new CreateApplication(applicationName: Name, databaseName: cubeName, allowDuplicates: options.AllowDuplicates, enableScenario: options.EnableScenarios, databaseType: options.DatabaseType.ToString());

                var api = GetApi<ApplicationsApi>();
                await api.ApplicationsCreateApplicationsAsync(body: createApp, cancellationToken: cancellationToken).ConfigureAwait(false);

                // Return the newly created application.
                return await GetCubeAsync(cubeName, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create the cube ""{cubeName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="EssCube"/> object.</returns>
        public IEssCube CreateCubeFromLcm( string cubeName, EssJobImportLcmOptions options ) =>
            CreateCubeFromLcmAsync(cubeName, options, CancellationToken.None).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssCube"/> object.</returns>
        public Task<IEssCube> CreateCubeFromLcmAsync( string cubeName, EssJobImportLcmOptions options, CancellationToken cancellationToken = default ) =>
            CreateCubeFromLcmAsync(cubeName, options, null, cancellationToken);

        /// <inheritdoc />
        /// <returns> An <see cref="EssCube"/> object. </returns>
        public IEssCube CreateCubeFromLcm( string cubeName, string localWorkbookPath, EssJobImportLcmOptions options = null ) =>
            CreateCubeFromLcmAsync(cubeName, localWorkbookPath, options).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssCube"/> object.</returns>
        public async Task<IEssCube> CreateCubeFromLcmAsync( string cubeName, string localLcmPath, EssJobImportLcmOptions options = null, CancellationToken cancellationToken = default )
        {
            try
            {
                if ( !System.IO.File.Exists(localLcmPath) )
                    throw new FileNotFoundException("Unable to find the workbook file at the given local path.", localLcmPath);

                using var stream = new FileStream(localLcmPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                return await CreateCubeFromLcmAsync(cubeName, options, stream, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create the cube ""{cubeName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="EssCube"/> object.</returns>
        public IEssCube CreateCubeFromLcm( string cubeName, Stream stream, EssJobImportLcmOptions options = null ) =>
            CreateCubeFromLcmAsync(cubeName, options, stream).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssCube"/> object.</returns>
        public Task<IEssCube> CreateCubeFromLcmAsync( string cubeName, Stream stream, EssJobImportLcmOptions options = null, CancellationToken cancellationToken = default ) =>
            CreateCubeFromLcmAsync(cubeName, options, stream, cancellationToken);

        /// <inheritdoc />
        /// <returns>An <see cref="EssCube"/> object.</returns>
        internal IEssCube CreateCubeFromLcm( string cubeName, EssJobImportLcmOptions options = null, Stream stream = null ) =>
            CreateCubeFromLcmAsync(cubeName, options, stream).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssCube"/> object.</returns>
        internal async Task<IEssCube> CreateCubeFromLcmAsync( string cubeName, EssJobImportLcmOptions options = null, Stream stream = null, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(cubeName) )
                throw new ArgumentException($"A cube name is required to create an an {nameof(EssCube)} from a workbook.", nameof(cubeName));

            if ( stream is null && string.IsNullOrEmpty(options?.ZipFileName) )
                throw new ArgumentException($"A local path, stream, or server file is required to create an {nameof(EssCube)} from a workbook.");

            try
            {
                // Create the cube via the server's create application from workbook method.
                await Server.CreateApplicationFromLcmAsync(Name, cubeName, stream, options, cancellationToken).ConfigureAwait(false);
                // Return the cube.
                return await GetCubeAsync(cubeName, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create the cube ""{cubeName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="EssCube"/> object.</returns>
        public IEssCube CreateCubeFromWorkbook( string cubeName, EssJobImportExcelOptions options ) =>
            CreateCubeFromWorkbookAsync(cubeName, options, CancellationToken.None).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssCube"/> object.</returns>
        public Task<IEssCube> CreateCubeFromWorkbookAsync( string cubeName, EssJobImportExcelOptions options, CancellationToken cancellationToken = default ) =>
            CreateCubeFromWorkbookAsync(cubeName, options, null, cancellationToken);

        /// <inheritdoc />
        /// <returns> An <see cref="EssCube"/> object. </returns>
        public IEssCube CreateCubeFromWorkbook( string cubeName, string localWorkbookPath, EssJobImportExcelOptions options = null ) => 
            CreateCubeFromWorkbookAsync( cubeName, localWorkbookPath, options ).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssCube"/> object.</returns>
        public async Task<IEssCube> CreateCubeFromWorkbookAsync( string cubeName, string localWorkbookPath, EssJobImportExcelOptions options = null, CancellationToken cancellationToken = default )
        {
            try
            {
                if ( !System.IO.File.Exists(localWorkbookPath) )
                    throw new FileNotFoundException("Unable to find the workbook file at the given local path.", localWorkbookPath);

                using var stream = new FileStream(localWorkbookPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                return await CreateCubeFromWorkbookAsync(cubeName, options, stream, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create the cube ""{cubeName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="EssCube"/> object.</returns>
        public IEssCube CreateCubeFromWorkbook( string cubeName, Stream stream, EssJobImportExcelOptions options = null ) =>
            CreateCubeFromWorkbookAsync(cubeName, options, stream).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssCube"/> object.</returns>
        public Task<IEssCube> CreateCubeFromWorkbookAsync( string cubeName, Stream stream, EssJobImportExcelOptions options = null, CancellationToken cancellationToken = default ) =>
            CreateCubeFromWorkbookAsync(cubeName, options, stream, cancellationToken);
   
        /// <inheritdoc />
        /// <returns>An <see cref="EssCube"/> object.</returns>
        internal IEssCube CreateCubeFromWorkbook( string cubeName, EssJobImportExcelOptions options = null, Stream stream = null ) =>
            CreateCubeFromWorkbookAsync(cubeName, options, stream).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssCube"/> object.</returns>
        internal async Task<IEssCube> CreateCubeFromWorkbookAsync( string cubeName, EssJobImportExcelOptions options = null, Stream stream = null, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(cubeName) )
                throw new ArgumentException($"A cube name is required to create an an {nameof(EssCube)} from a workbook.", nameof(cubeName));

            if ( stream is null && (string.IsNullOrEmpty(options?.CatalogExcelPath) || string.IsNullOrEmpty(options?.ImportExcelFilename)) )
                throw new ArgumentException($"A local path, stream, or server file is required to create an {nameof(EssCube)} from a workbook.");

            try
            {
                // Create the cube via the server's create application from workbook method.
                await Server.CreateApplicationFromWorkbookAsync(Name, cubeName, stream, options, cancellationToken).ConfigureAwait(false);
                // Return the cube.
                return await GetCubeAsync(cubeName, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create the cube ""{cubeName}"". {e.Message}", e);
            }
        }
        
        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationPermission"/> object.</returns>
        public IEssApplicationPermission CreatePermissions( string id, EssApplicationRole applicationRole ) => CreatePermissionsAsync(id, applicationRole).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationPermission"/> object.</returns>
        public async Task<IEssApplicationPermission> CreatePermissionsAsync( string id, EssApplicationRole applicationRole, bool group = false, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ApplicationRoleProvisioningApi>();

                var options = new UserGroupProvisionInfo()
                {
                    Id = id,
                    Role = applicationRole.ToString(),
                    Group = group
                };

                await api.ApplicationRoleProvisioningProvisionAsync(app: Name, id: id, body: options, cancellationToken: cancellationToken).ConfigureAwait(false);

                return await GetPermissionAsync(id, group, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to give permissions for user ""{id}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>Returns an <see cref="EssApplicationVariable"/> object.</returns>
        public IEssApplicationVariable CreateApplicationVariable( string varName, string value ) => CreateApplicationVariableAsync( varName, value ).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>Returns an <see cref="EssApplicationVariable"/> object.</returns>
        public async Task<IEssApplicationVariable> CreateApplicationVariableAsync( string name, string value, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(name) )
                throw new ArgumentException($"A variable name is required to create an {nameof(EssApplication)}.", nameof(name));

            if ( string.IsNullOrWhiteSpace(value) )
                throw new ArgumentException($"A value is required to create an {nameof(EssCube)}.", nameof(value));
            try
            {
                var variableInfo = new Variable(name: name, value: value);
                var api = GetApi<VariablesApi>();
                if ( await api.VariablesCreateAppVariableAsync(applicationName: Name, body: variableInfo, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } variable )
                    throw new Exception("Could not create application variable.");

                return new EssApplicationVariable(variable, this);
            }
            catch ( OperationCanceledException ) { throw; }
            catch (Exception e )
            {
                throw new Exception($@"Unable to create application variable ""{name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationConfiguration"/> object.</returns>
        public IEssApplicationConfiguration CreateConfiguration( string key, string value ) => CreateConfigurationAsync(key, value).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationConfiguration"/> object.</returns>
        public async Task<IEssApplicationConfiguration> CreateConfigurationAsync( string key, string value, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(key) )
                throw new ArgumentException($"A key is required to create an {nameof(EssApplicationConfiguration)}.", nameof(key));

            if ( value is null )
                throw new ArgumentNullException(nameof(value), $@"A value is required to create the configuration ""{key}"".");

            // The server drops the whitespace around a key, so the key is as the server will have it.
            key = key.ToServerName(nameof(key));

            try
            {
                if ( await GetApi<ApplicationConfigurationApi>().ApplicationConfigurationAddConfigurationAsync(Name, new ApplicationConfigEntry(key: key, value: value), 0, cancellationToken).ConfigureAwait(false) is not { } configuration )
                    throw new Exception("Received an empty or invalid response.");

                return new EssApplicationConfiguration(this, WithKey(configuration, key));
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create the configuration ""{key}"" of application ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Copy( string copyName ) => CopyAsync(copyName)?.GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task CopyAsync( string copyName, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ApplicationsApi>();
                var copy = new CopyRenameBean(_application.Name, copyName);
                await api.ApplicationsCopyApplicationAsync(copy, 0, cancellationToken).ConfigureAwait(false); ;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception )
            {
                throw;
            }
        }

        /// <inheritdoc />
        public void Delete() => DeleteAsync()?.GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task DeleteAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ApplicationsApi>();
                await api.ApplicationsDeleteApplicationAsync(_application.Name, 0, cancellationToken).ConfigureAwait(false); ;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception )
            {
                throw;
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplication"/> object.</returns>
        public IEssApplication CreateShadowCopy( string shadowName, bool hidden = false, int waitForUpdatesInSeconds = 0 ) => CreateShadowCopyAsync(shadowName, hidden, waitForUpdatesInSeconds).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplication"/> object.</returns>
        public async Task<IEssApplication> CreateShadowCopyAsync( string shadowName, bool hidden = false, int waitForUpdatesInSeconds = 0, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(shadowName) )
                throw new ArgumentException($"A name is required to make a shadow copy of an {nameof(EssApplication)}.", nameof(shadowName));

            if ( waitForUpdatesInSeconds < 0 )
                throw new ArgumentOutOfRangeException(nameof(waitForUpdatesInSeconds), waitForUpdatesInSeconds, "The wait cannot be negative.");

            // The name the server has for the copy is the name the copy is then read by, so the name is as the server will have it.
            shadowName = shadowName.ToServerName(nameof(shadowName));

            try
            {
                var body = new ShadowCopyBean(primaryAppName: Name, shadowAppName: shadowName, hideShadow: hidden, waitForOngoingUpdatesInSecs: waitForUpdatesInSeconds);

                await GetApi<ApplicationsApi>().ApplicationsCreateShadowApplicationAsync(body, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to make the shadow copy ""{shadowName}"" of application ""{Name}"". {e.Message}", e);
            }

            try
            {
                return await _server.GetApplicationAsync(shadowName, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"The shadow copy ""{shadowName}"" of application ""{Name}"" was made, but it could not be read. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Decrypt() => DecryptAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task DecryptAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var response = await GetApi<ApplicationsApi>().ApplicationDecryptWithHttpInfoAsync(Name, 0, cancellationToken).ConfigureAwait(false);

                ThrowIfRefused(response?.RawContent);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to decrypt application ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void DeleteCube( string cubeName ) => DeleteCubeAsync(cubeName)?.GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task DeleteCubeAsync( string cubeName, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ApplicationsApi>();

                await api.ApplicationsDeleteDatabaseAsync(applicationName: Name, databaseName: cubeName, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to delete cube ""{cubeName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Encrypt( string vaultId, string masterKeyId ) => EncryptAsync(vaultId, masterKeyId).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task EncryptAsync( string vaultId, string masterKeyId, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(vaultId) )
                throw new ArgumentException($"A vault identifier is required to encrypt an {nameof(EssApplication)}.", nameof(vaultId));

            if ( string.IsNullOrWhiteSpace(masterKeyId) )
                throw new ArgumentException($"A master key identifier is required to encrypt an {nameof(EssApplication)}.", nameof(masterKeyId));

            try
            {
                // OCID, a key held in a vault, is the only type of encryption the server documents.
                var body     = new AppEncryption(type: "OCID", vaultId: vaultId, masterKeyId: masterKeyId);
                var response = await GetApi<ApplicationsApi>().ApplicationEncryptWithHttpInfoAsync(Name, body, 0, cancellationToken).ConfigureAwait(false);

                ThrowIfRefused(response?.RawContent);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to encrypt application ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A <see cref="Stream"/>.</returns>
        public Stream DownloadLatestLogFile() => DownloadLatestLogFileAsync()?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A <see cref="Stream"/>.</returns>
        public async Task<Stream> DownloadLatestLogFileAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ApplicationLogsApi>();
                var fileStream = await api.ApplicationLogsDownloadLatestLogFileAsync(_application.Name, 0, cancellationToken).ConfigureAwait(false);

                return fileStream;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception )
            {
                throw;
            }
        }

        /// <inheritdoc />
        /// <returns>A <see cref="String"/>.</returns>
        public string DownloadLatestLogFileString() => DownloadLatestLogFileStringAsync()?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A <see cref="String"/>.</returns>
        public async Task<string> DownloadLatestLogFileStringAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ApplicationLogsApi>();
                var fileContent = await api.ApplicationLogsDownloadLatestLogFileContentAsync(_application.Name, 0, cancellationToken).ConfigureAwait(false);

                return fileContent;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception )
            {
                throw;
            }
        }
        /// <inheritdoc />
        /// <returns>A list of <see cref="EssApplicationConfiguration"/> objects.</returns>
        public List<IEssApplicationConfiguration> EditConfigurations( IEnumerable<KeyValuePair<string, string>> values ) => EditConfigurationsAsync(values).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssApplicationConfiguration"/> objects.</returns>
        public async Task<List<IEssApplicationConfiguration>> EditConfigurationsAsync( IEnumerable<KeyValuePair<string, string>> values, CancellationToken cancellationToken = default )
        {
            if ( values is null )
                throw new ArgumentNullException(nameof(values), $"Values are required to edit the configurations of an {nameof(EssApplication)}.");

            // The server edits what it is given in order, and what it has edited before it refuses one stays edited, so what it would refuse
            // for want of a key or a value is refused here, before any is sent.
            var entries = values.Select(value =>
            {
                if ( string.IsNullOrWhiteSpace(value.Key) )
                    throw new ArgumentException("A key is required to edit a configuration.", nameof(values));

                if ( value.Value is null )
                    throw new ArgumentException($@"A value is required to edit the configuration ""{value.Key}"".", nameof(values));

                return new ApplicationConfigEntry(key: value.Key.ToServerName(nameof(values)), value: value.Value);
            }).ToList();

            if ( entries.Count == 0 )
                return new List<IEssApplicationConfiguration>();

            try
            {
                var edited = await GetApi<ApplicationConfigurationApi>().ApplicationConfigurationSetConfigurationsListAsync(Name, entries, 0, cancellationToken).ConfigureAwait(false);

                return edited?.Where(entry => entry is not null).Select(entry => new EssApplicationConfiguration(this, entry) as IEssApplicationConfiguration).ToList() ?? new List<IEssApplicationConfiguration>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to edit the configurations of application ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns></returns>
        public Stream ExportCubeToLcm( string cubeName, EssJobExportLcmOptions options = null ) => ExportCubeToLcmAsync(cubeName, options).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns></returns>
        public async Task<Stream> ExportCubeToLcmAsync( string cubeName, EssJobExportLcmOptions options = null, CancellationToken cancellationToken = default )
        {
            try
            {
                // Construct new options if none were given.
                options ??= new EssJobExportLcmOptions();

                // Assign the application and cube name to the given options.
                options.ApplicationName = Name;
                options.CubeName = cubeName;

                // Execute the export job and throw an exception if the job failed.
                var job = (await Server.CreateJob(options).ExecuteAsync(cancellationToken).ConfigureAwait(false)).ThrowIfFailed();

                // Return the workbook file stream.
                return await Server.GetFileAsync($@"{(await Server.GetUserHomeFolderAsync().ConfigureAwait(false)).FullPath}/{options.ZipFileName}", cancellationToken).DownloadAsync(cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to export the cube ""{Name}"" to LCM. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A <see cref="Stream"/>.</returns>
        public Stream ExportCubeToWorkbook( string cubeName, EssJobExportExcelOptions options = null ) => ExportCubeToWorkbookAsync(cubeName, options).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A <see cref="Stream"/>.</returns>
        public async Task<Stream> ExportCubeToWorkbookAsync( string cubeName, EssJobExportExcelOptions options = null, CancellationToken cancellationToken = default )
        {
            try
            {
                // Construct new options if none were given.
                options ??= new EssJobExportExcelOptions();

                // Assign the application and cube name to the given options.
                options.ApplicationName = Name;
                options.CubeName = cubeName;

                // Execute the export job and throw an exception if the job failed.
                var job = (await Server.CreateJob(options).ExecuteAsync(cancellationToken).ConfigureAwait(false)).ThrowIfFailed();

                // Capture the metadata file path from the server.
                if ( !job.JobOutputInfo.TryGetValue("metadataFile", out var path) || path is null )
                    throw new Exception("Failed to get the workbook file details.");

                // Return the workbook file stream.
                return await Server.GetFileAsync(path.ToString(), cancellationToken).DownloadAsync(cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to export the cube ""{Name}"" to an application workbook. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A <see cref="Stream"/>.</returns>
        public Stream ExportProvisioningReport() => ExportProvisioningReportAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A <see cref="Stream"/>.</returns>
        public async Task<Stream> ExportProvisioningReportAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                return await GetApi<ApplicationsApi>().ApplicationsGetApplicationProvisionReportAsync(Name, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the provisioning report of application ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void ForceDelete() => ForceDeleteAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task ForceDeleteAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                await GetApi<ApplicationsApi>().ApplicationsDropShadowApplicationAsync(Name, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to delete application ""{Name}"" with force. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationDatasourceConnection"/> object.</returns>
        public IEssApplicationDatasourceConnection GetConnection( string appConnectionName ) => GetConnectionAsync(appConnectionName).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationDatasourceConnection"/> object.</returns>
        public async Task<IEssApplicationDatasourceConnection> GetConnectionAsync( string appConnectionName, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ApplicationConnectionsApi>();
                if ( await api.ApplicationConnectionsGetConnectionDetailsAsync(applicationName: Name, connectionName: appConnectionName, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } applicationConnection )
                    throw new Exception($@"Application connection cannot be found.");

                return new EssApplicationDatasourceConnection(applicationConnection, this);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to find application connection with name: ""{this}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssApplicationDatasourceConnection"/> objects.</returns>
        public List<IEssApplicationDatasourceConnection> GetConnections() => GetConnectionsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssApplicationDatasourceConnection"/> objects.</returns>
        public async Task<List<IEssApplicationDatasourceConnection>> GetConnectionsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ApplicationConnectionsApi>();
                if ( await api.ApplicationConnectionsGetConnectionsAsync(applicationName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } connections )
                    throw new Exception("Application connections cannot be found.");

                var connectionsList = new List<IEssApplicationDatasourceConnection>();

                foreach ( var connection in connections.Items )
                {
                    connectionsList.Add(GetConnection(connection.Name));
                }

                return connectionsList;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to find application connections list on ""{this}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="EssCube"/> object.</returns>
        public IEssCube GetCube( string cubeName ) => GetCubeAsync(cubeName)?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssCube"/> object.</returns>
        public async Task<IEssCube> GetCubeAsync( string cubeName, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(cubeName) )
                throw new ArgumentException($"A cube name is required to get an {nameof(EssCube)}.", nameof(cubeName));

            try
            {
                var api = GetApi<ApplicationsApi>();

                if ( await api.ApplicationsGetCubeAsync(_application.Name, cubeName, 0, cancellationToken).ConfigureAwait(false) is not Cube cube )
                    throw new Exception("Received an empty or invalid response.");

                return new EssCube(cube, this);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the cube ""{cubeName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssCube" /> objects under this application.</returns>
        public List<IEssCube> GetCubes() => GetCubesAsync()?.GetAwaiter().GetResult() ?? new List<IEssCube>();

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssCube" /> objects under this application.</returns>
        public async Task<List<IEssCube>> GetCubesAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ApplicationsApi>();
                var cubes = await api.ApplicationsGetCubesAsync(applicationName: _application.Name, cancellationToken: cancellationToken).ConfigureAwait(false);

                return cubes?.ToEssSharpList(this) ?? new List<IEssCube>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception )
            {
                throw;
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationConfiguration"/> object.</returns>
        public IEssApplicationConfiguration GetConfiguration( string key ) => GetConfigurationAsync(key).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationConfiguration"/> object.</returns>
        public async Task<IEssApplicationConfiguration> GetConfigurationAsync( string key, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(key) )
                throw new ArgumentException($"A key is required to get an {nameof(EssApplicationConfiguration)}.", nameof(key));

            // The server drops the whitespace around a key, so the key is as the server will have it.
            key = key.ToServerName(nameof(key));

            try
            {
                if ( await GetApi<ApplicationConfigurationApi>().ApplicationConfigurationGetConfigurationAsync(Name, key, 0, cancellationToken).ConfigureAwait(false) is not { } configuration )
                    throw new Exception("Received an empty or invalid response.");

                return new EssApplicationConfiguration(this, WithKey(configuration, key));
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the configuration ""{key}"" of application ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssApplicationConfigurationKey"/> objects.</returns>
        public List<EssApplicationConfigurationKey> GetConfigurationKeys( string key = null, bool? configured = null ) => GetConfigurationKeysAsync(key, configured).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssApplicationConfigurationKey"/> objects.</returns>
        public async Task<List<EssApplicationConfigurationKey>> GetConfigurationKeysAsync( string key = null, bool? configured = null, CancellationToken cancellationToken = default )
        {
            try
            {
                var keys = await GetApi<ApplicationConfigurationApi>().ApplicationConfigurationGetConfigurationKeysAsync(Name, key, configured?.ToString().ToLowerInvariant(), 0, cancellationToken).ConfigureAwait(false);

                return keys?.Items?.Where(entry => entry is not null).Select(entry => new EssApplicationConfigurationKey(entry.Key, entry.Description, entry.Syntax, entry.Example)).ToList() ?? new List<EssApplicationConfigurationKey>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the configuration keys of application ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssApplicationConfiguration" /> objects under this application.</returns>
        public List<IEssApplicationConfiguration> GetConfigurations() => GetConfigurationsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssApplicationConfiguration" /> objects under this application.</returns>
        public async Task<List<IEssApplicationConfiguration>> GetConfigurationsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ApplicationConfigurationApi>();
                var configurationList = await api.ApplicationConfigurationGetConfigurationsAsync(Name, cancellationToken: cancellationToken).ConfigureAwait(false);

                return configurationList?.ToEssSharpList(this) ?? new List<IEssApplicationConfiguration>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the configurations of application ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationEncryption"/> object.</returns>
        public EssApplicationEncryption GetEncryption() => GetEncryptionAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationEncryption"/> object.</returns>
        public async Task<EssApplicationEncryption> GetEncryptionAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                if ( await GetApi<ApplicationsApi>().ApplicationAppSupportedEncryptionMethodsAsync(Name, 0, cancellationToken).ConfigureAwait(false) is not { } encryption )
                    throw new Exception("Received an empty or invalid response.");

                return new EssApplicationEncryption(encryption.EncryptionMode, encryption.AvailableTypes);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the encryption of application ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssApplicationPermission"/> objects.</returns>
        public List<IEssApplicationPermission> GetPermissions( EssPermissionType filter = EssPermissionType.All, EssApplicationRole[] roles = null, bool includeInheritence = true ) => GetPermissionsAsync( filter, roles, includeInheritence ).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="EssApplicationPermission"/> objects.</returns>
        public async Task<List<IEssApplicationPermission>> GetPermissionsAsync( EssPermissionType filter = EssPermissionType.All, EssApplicationRole[] roles = null, bool includeInheritence = true, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ApplicationRoleProvisioningApi>();

                // Include all application roles by default.
                roles ??= new[] { EssApplicationRole.All };

                if ( await api.ApplicationRoleProvisioningSearchProvisionAsync(app: Name, filter: filter.ToString().ToLowerInvariant(), role: string.Join(", ", roles).ToLowerInvariant(), inherited: includeInheritence, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } permissionsList )
                    throw new Exception("Unable to get provision list.");

                return permissionsList?.ToEssSharpList(this) ?? new List<IEssApplicationPermission>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get permissions for application ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationPermission"/> object.</returns>
        public IEssApplicationPermission GetPermission( string id, bool isGroup = false ) => GetPermissionAsync(id, isGroup).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationPermission"/> object.</returns>
        public async Task<IEssApplicationPermission> GetPermissionAsync( string id, bool isGroup = false, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ApplicationRoleProvisioningApi>();

                if ( await api.ApplicationRoleProvisioningGetProvisionAsync(app: Name, id: id, group: isGroup, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } permissions )
                    throw new Exception("Unable to get provision list.");

                return new EssApplicationPermission(permissions, this);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get permissions for application ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationPermission"/> object.</returns>
        public IEssApplicationPermission UpdatePermissions( string id, EssApplicationRole newApplicationRole, bool isGroup = false ) => UpdatePermissionsAsync(id, newApplicationRole, isGroup).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationPermission"/> object.</returns>
        public async Task<IEssApplicationPermission> UpdatePermissionsAsync( string id, EssApplicationRole newApplicationRole, bool isGroup = false, CancellationToken cancellationToken = default ) =>
            await UpdatePermissionsAsync(await GetPermissionAsync(id), newApplicationRole, isGroup, cancellationToken).ConfigureAwait(false);

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationPermission"/> object.</returns>
        public IEssApplicationPermission UpdatePermissions( IEssApplicationPermission essPermission, EssApplicationRole newApplicationRole, bool isGroup = false ) => UpdatePermissionsAsync(essPermission, newApplicationRole, isGroup).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationPermission"/> object.</returns>
        public async Task<IEssApplicationPermission> UpdatePermissionsAsync( IEssApplicationPermission essPermission, EssApplicationRole newApplicationRole, bool isGroup = false, CancellationToken cancellationToken = default ) => 
            await essPermission.UpdatePermissionsAsync( newApplicationRole, isGroup, cancellationToken).ConfigureAwait(false);

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationVariable"/> object.</returns>
        public IEssApplicationVariable GetVariable( string name ) => GetVariableAsync(name).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationVariable"/> object.</returns>
        public async Task<IEssApplicationVariable> GetVariableAsync( string name, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(name) )
                throw new ArgumentException($"A variable name is required to get an {nameof(EssApplicationVariable)}.", nameof(name));

            try
            {
                var api = GetApi<VariablesApi>();

                if ( await api.VariablesGetAppVariableAsync(Name, name, 0, cancellationToken).ConfigureAwait(false) is { } variable )
                    return new EssApplicationVariable(variable, this);

                throw new Exception("Received an empty or invalid response.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the variable ""{name}"" of application ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationVariable"/> object.</returns>
        public List<IEssApplicationVariable> GetVariables( bool includeDatabaseVariables = false ) => GetVariablesAsync(includeDatabaseVariables).GetAwaiter().GetResult() ?? new List<IEssApplicationVariable>();

        /// <inheritdoc />
        /// <returns>An <see cref="EssApplicationVariable"/> object.</returns>
        public async Task<List<IEssApplicationVariable>> GetVariablesAsync( bool includeDatabaseVariables = false, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<VariablesApi>();
                var variables = await api.VariablesListAppVariablesAsync(applicationName: _application.Name, includeDatabaseVariables: false, cancellationToken: cancellationToken).ConfigureAwait(false);

                return variables?.ToEssSharpList<IEssApplicationVariable>(this) ?? new List<IEssApplicationVariable>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get variables for application ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void PromoteShadowCopy( string shadowName, int timeoutInSeconds = 60 ) => PromoteShadowCopyAsync(shadowName, timeoutInSeconds).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task PromoteShadowCopyAsync( string shadowName, int timeoutInSeconds = 60, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(shadowName) )
                throw new ArgumentException($"The name of a shadow copy is required to promote it over an {nameof(EssApplication)}.", nameof(shadowName));

            if ( timeoutInSeconds < 0 )
                throw new ArgumentOutOfRangeException(nameof(timeoutInSeconds), timeoutInSeconds, "The timeout cannot be negative.");

            shadowName = shadowName.ToServerName(nameof(shadowName));

            try
            {
                var body = new ShadowPromoteBean(shadowAppName: shadowName, primaryAppName: Name, timeoutToForceUnloadApp: timeoutInSeconds);

                await GetApi<ApplicationsApi>().ApplicationsPromoteShadowApplicationAsync(body, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to promote ""{shadowName}"" over application ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Rename( string newName ) => RenameAsync(newName).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task RenameAsync( string newName, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(newName) )
                throw new ArgumentException($"A new name is required to rename an {nameof(EssApplication)}.", nameof(newName));

            // The name the server has for the application is the name the application takes, so the name is as the server will have it.
            newName = newName.ToServerName(nameof(newName));

            try
            {
                await GetApi<ApplicationsApi>().ApplicationsRenameApplicationAsync(new CopyRenameBean(from: Name, to: newName), 0, cancellationToken).ConfigureAwait(false);

                // The server has renamed the application, so this application is the one of the new name. Its cubes name it through this object.
                _application.Name = newName;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to rename application ""{Name}"" to ""{newName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Start() => StartAsync()?.GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task StartAsync( CancellationToken cancellationToken = default ) => PerformOperationAsync(ApplicationAction.Start, cancellationToken);

        /// <inheritdoc />
        public void Stop() => StopAsync()?.GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task StopAsync( CancellationToken cancellationToken = default ) => PerformOperationAsync(ApplicationAction.Stop, cancellationToken);

        #endregion

        #region Private Methods

        /// <summary />
        private enum ApplicationAction { Start, Stop }

        /// <summary>
        /// Returns the given configuration of the server, with the given key if the server's answer has none.
        /// </summary>
        /// <param name="configuration">The configuration of the server's answer.</param>
        /// <param name="key">The key the configuration was asked for by.</param>
        private static ApplicationConfigEntry WithKey( ApplicationConfigEntry configuration, string key )
        {
            if ( string.IsNullOrEmpty(configuration.Key) )
                configuration.Key = key;

            return configuration;
        }

        /// <summary>
        /// Throws what the server says when it refuses to encrypt or decrypt: it answers HTTP 200, and says in the body, as a text, that
        /// it did not.
        /// </summary>
        /// <param name="answer">The body of the server's answer.</param>
        private static void ThrowIfRefused( string answer )
        {
            if ( answer is null || answer.IndexOf("ErrorMessage", StringComparison.OrdinalIgnoreCase) < 0 )
                return;

            var message = Regex.Match(answer, @"ErrorMessage\s*:\s*(?<message>.*?)\s*,\s*ErrorCode", RegexOptions.IgnoreCase | RegexOptions.Singleline);

            throw new Exception(message.Success ? message.Groups["message"].Value : answer.Trim());
        }

        /// <summary />
        /// <param name="action" />
        /// <param name="cancellationToken" />
        private async Task PerformOperationAsync( ApplicationAction action, CancellationToken cancellationToken )
        {
            try
            {
                var api = GetApi<ApplicationsApi>();
                await api.ApplicationsPerformOperationAsync(_application.Name, action.ToString(), 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to perform the requested operation ""{action}"". {e.Message}", e);
            }
        }

        #endregion
    }
}
