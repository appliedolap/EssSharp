using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Client;
using EssSharp;
using EssSharp.Model;

using Newtonsoft.Json.Linq;

namespace EssSharp
{
    /// <summary />
    public class EssCube : EssObject, IEssCube
    {
        #region Private Data

        private readonly EssApplication _application;
        private readonly Cube           _cube;

        #endregion

        #region Constructors

        /// <summary />
        internal EssCube( Cube cube, EssApplication application ) : base(application?.Configuration, application?.Client)
        {
            _cube = cube ??
                throw new ArgumentNullException(nameof(cube), $"An API model {nameof(cube)} is required to create an {nameof(EssCube)}.");

            _application = application ??
                throw new ArgumentNullException(nameof(application), $"An {nameof(EssApplication)} {nameof(application)} is required to create an {nameof(EssCube)}.");
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name => _cube?.Name;

        /// <inheritdoc />
        public override EssType Type => EssType.Cube;

        #endregion

        #region IEssCube Properties

        /// <inheritdoc />
        public IEssApplication Application => _application;

        /// <inheritdoc />
        public EssCubeType CubeType => _cube.Type.HasValue && Enum.IsDefined(typeof(EssCubeType), (int)_cube.Type) ? (EssCubeType)_cube.Type : EssCubeType.Unknown;

        /// <inheritdoc />
        public List<IEssDimension> Dimensions { get; set; } = new List<IEssDimension>();

        /// <inheritdoc />
        public EssApplicationStatus Status => _cube.Status.ToEssSharpStatus();

        #endregion

        #region IEssCube Methods

        /// <inheritdoc />
        /// <returns>What the server reported of the batch.</returns>
        public EssOutlineEditResult AddMembers( IEnumerable<EssMemberCreationOptions> members, EssRestructureOption? restructureOption = null ) =>
            AddMembersAsync(members, restructureOption).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>What the server reported of the batch.</returns>
        /// <remarks>
        /// The members are sent as one batch outline edit, which the server saves as it makes it. The server writes a log for the
        /// batch, one entry to a line, and the result is read from that log (see <see cref="EssBatchOutlineEditResult"/>).
        /// <list type="bullet">
        /// <item>A member given no previous sibling is its parent's first child.</item>
        /// <item>The restructure option is sent only when one is given. With none, the server keeps the data the cube holds: seen on Essbase
        /// 26.1 for a member added to a sparse dimension and to a dense one, and deleted again, with and without
        /// <see cref="EssRestructureOption.PRESERVE_ALL_DATA"/>.</item>
        /// <item>The server answers an edit it cannot make, such as one under a parent the outline lacks, with success, and says so in
        /// its log. That is thrown as an <see cref="EssOutlineEditException"/>. The edits before it were made and saved.</item>
        /// <item>The server's totals are checked against the members sent. Members it neither added nor explained with a warning are
        /// thrown the same way, since it skipped them without saying so.</item>
        /// <item>A batch that would leave the outline invalid, such as a label-only member with no children, is refused with a bad
        /// request, and none of it is applied. That is thrown as an <see cref="EssOutlineEditException"/> whose result says nothing was
        /// applied, and whose inner exception is the server's.</item>
        /// </list>
        /// </remarks>
        public async Task<EssOutlineEditResult> AddMembersAsync( IEnumerable<EssMemberCreationOptions> members, EssRestructureOption? restructureOption = null, CancellationToken cancellationToken = default )
        {
            if (members is null)
                throw new ArgumentNullException(nameof(members), "Members are required to add them to a cube.");

            var memberList = members.ToList();

            if (memberList.Any(member => member is null))
                throw new ArgumentException("A member to add cannot be null.", nameof(members));

            // Check each member before the server sees any, so that a mistake in the last does not leave the first added.
            var actions = memberList.Select(member => member.ToAddMemberAction(nameof(members))).ToList();

            _ = restructureOption?.ToBatchRestructureOption();

            try
            {
                return actions.Count == 0 ? new EssOutlineEditResult() : await EditOutlineAsync(actions, restructureOption, membersToAdd: actions.Count, membersToDelete: 0, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { throw; }
            catch (EssOutlineEditException e)
            {
                throw new EssOutlineEditException($@"Unable to add members to cube ""{Name}"". {e.Message}", e.Result, e);
            }
            catch (Exception e)
            {
                throw new Exception($@"Unable to add members to cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public IEssJob BuildDimensionOnCube( EssJobBuildDimensionOptions options ) => BuildDimensionOnCubeAsync(options).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<IEssJob> BuildDimensionOnCubeAsync( EssJobBuildDimensionOptions options, CancellationToken cancellationToken = default )
        {
            try
            {
                // Check that EssJobBuildDimensionOptions is not null
                if ( options is null )
                    throw new ArgumentException($"{nameof(EssJobBuildDimensionOptions)} is required to build dimension to a {nameof(EssCube)}.");

                // Add Application and Cube name to options
                options.ApplicationName = Application.Name;
                options.CubeName = Name;
                IEssFolder folder = null;

                // If the rule list is null...
                if ( options.Rule is null )
                {
                    if ( !File.Exists(options.LocalRuleFilePath) && options.LocalRuleFileStream is null )
                    {
                        options.Rule = new List<string>() { "" };
                    }
                    else
                    {
                        folder = await Application.Server.GetFolderAsync($@"/applications/{Application.Name}/{Name}").ConfigureAwait(false);
                        var ruleFile = File.Exists(options.LocalRuleFilePath) ?
                            await folder.UploadFileAsync(path: options.LocalRuleFilePath, overwrite: true, cancellationToken: cancellationToken).ConfigureAwait(false) :
                            await folder.UploadFileAsync(stream: options.LocalRuleFileStream, overwrite: true, cancellationToken: cancellationToken).ConfigureAwait(false);

                        options.Rule = new List<string>() { $@"catalog{ruleFile.FullPath}" };
                    }
                }

                // If the data list is null or empty...
                if ( options.File?.Any() != true )
                {
                    if ( File.Exists(options.LocalDataFilePath) || options.LocalDataFileStream is not null )
                    {
                        folder = await Application.Server.GetFolderAsync($@"/applications/{Application.Name}/{Name}").ConfigureAwait(false);
                        var dataFile = File.Exists(options.LocalDataFilePath) ?
                            await folder.UploadFileAsync(path: options.LocalDataFilePath, overwrite: true, cancellationToken: cancellationToken).ConfigureAwait(false) :
                            await folder.UploadFileAsync(stream: options.LocalDataFileStream, overwrite: true, cancellationToken: cancellationToken).ConfigureAwait(false);

                        options.File = new List<string>() { $@"catalog{dataFile.FullPath}" };
                    }

                    if ( options.Rule is null)
                        throw new FileNotFoundException("Unable to find the data file at the given local path.", options.LocalDataFilePath);
                }

                // Check that options.File OR options.Rule is not null - If there is no data file, there needs to be a rule file.
                if ( options.File?.Any() != true && options.Rule?.Any() != true )
                    throw new Exception($"A server file is required to load data to {Name}.");
                
                
                // create and execute the Load Data job
                return (await Application.Server.CreateJob(options).ExecuteAsync(cancellationToken).ConfigureAwait(false)).ThrowIfFailed();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to build dimension on cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void ClearDataFromCube( EssJobClearDataOptions options = null ) => ClearDataFromCubeAsync(options).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task ClearDataFromCubeAsync( EssJobClearDataOptions options = null, CancellationToken cancellationToken = default )
        {
            try
            {
                options ??= new EssJobClearDataOptions();

                options.ApplicationName = Application.Name;
                options.CubeName = Name;

                var job = (await Application.Server.CreateJob(options).ExecuteAsync(cancellationToken).ConfigureAwait(false)).ThrowIfFailed();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to clear data from cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void ClearAiQueryConversation( string profileName ) => ClearAiQueryConversationAsync(profileName).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task ClearAiQueryConversationAsync( string profileName, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(profileName) )
                throw new ArgumentException("An AI chat profile name is required to clear a conversation.", nameof(profileName));

            try
            {
                var api = GetApi<AIApi>();
                await api.AIDeleteConversationHistoryAsync(Application.Name, Name, profileName, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                if ( IsAiQueryUnsupported(e) )
                    throw CreateAiQueryNotSupportedException(e);

                throw new Exception($@"Unable to clear the AI query conversation for cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Copy( string copyName, string applicationName = null ) => CopyAsync(copyName, applicationName).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task CopyAsync( string copyName, string applicationName = null, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(copyName) )
                throw new ArgumentException($"A name is required to copy an {nameof(EssCube)}.", nameof(copyName));

            try
            {
                // The cube is named as the application in the path knows it. The destination is this cube's application unless another is given.
                var body = new CubeCopy(from: Name, to: new To(database: copyName, application: string.IsNullOrWhiteSpace(applicationName) ? _application.Name : applicationName));

                await GetApi<ApplicationsApi>().ApplicationsCopyDatabaseAsync(_application.Name, body, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to copy cube ""{Name}"" to ""{copyName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>an <see cref="IEssCubeVariable"/> object.</returns>
        public IEssCubeVariable CreateCubeVariable( string name, string value ) => CreateCubeVariableAsync(name, value).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>an <see cref="IEssCubeVariable"/> object.</returns>
        public async Task<IEssCubeVariable> CreateCubeVariableAsync( string name, string value, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(name) )
                throw new ArgumentException($"A variable name is required to create an {nameof(EssCubeVariable)}.", nameof(name));

            if ( string.IsNullOrWhiteSpace(value) )
                throw new ArgumentException($"A value is required to create an {nameof(EssCubeVariable)}.", nameof(value));
            try
            {
                var variableInfo = new Variable(name: name, value: value);
                var api = GetApi<VariablesApi>();
                if ( await api.VariablesCreateVariableAsync(applicationName: _application.Name, databaseName: Name, body: variableInfo, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } variable )
                    throw new Exception("Could not create cube variable.");

                return new EssCubeVariable(variable, this);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create cube variable ""{name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssSmartList"/> object.</returns>
        public IEssSmartList CreateSmartList( string name, IEnumerable<EssSmartListEntry> entries, string missingName, string outOfRangeName ) =>
            CreateSmartListAsync(name, entries, missingName, outOfRangeName).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssSmartList"/> object.</returns>
        public async Task<IEssSmartList> CreateSmartListAsync( string name, IEnumerable<EssSmartListEntry> entries, string missingName, string outOfRangeName, CancellationToken cancellationToken = default )
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException($"A name is required to create an {nameof(EssSmartList)}.", nameof(name));

            if (entries is null)
                throw new ArgumentNullException(nameof(entries), $"Entries are required to create an {nameof(EssSmartList)}.");

            try
            {
                var entryList = entries.ToList();

                var action = new JObject
                {
                    [@"smartListAdd"] = new JObject
                    {
                        [@"smartListName"] = name,
                        [@"smartlistitem"] = new JObject
                        {
                            [@"smartListMissingName"]    = missingName,
                            [@"smartListOutOfRangeName"] = outOfRangeName,
                            [@"smartlistIDTextPair"]     = new JArray(entryList.Select(entry => new JObject
                            {
                                [@"smartListID"]   = entry.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                                [@"smartListText"] = entry.Text
                            }))
                        }
                    }
                };

                // The server only warns when the outline already has a smart list of the name, and leaves that list as it is.
                await EditSmartListsAsync(action, warningsAreFailures: true, cancellationToken).ConfigureAwait(false);

                return new EssSmartList(name, missingName, outOfRangeName, entryList, this);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception e)
            {
                throw new Exception($@"Unable to create smart list ""{name}"". {e.Message}", e);
            }
        }
        /// <inheritdoc />
        /// <returns>An <see cref="IEssLockObject"/> object.</returns>
        public IEssLockObject CreateLockObject( EssLockOptions lockOptions ) => CreateLockObjectAsync(lockOptions).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns><see cref="IEssLockObject"/></returns>
        public async Task<IEssLockObject> CreateLockObjectAsync( EssLockOptions lockOptions, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<LocksApi>();

                if ( await api.LocksLockObjectAsync(applicationName: Application.Name, databaseName: Name, lockOptions.ToLockObject(), cancellationToken: cancellationToken).ConfigureAwait(false) is not { } lockObject )
                    throw new Exception($@"Unable to lock object {lockOptions.LockObjectName}.");

                return new EssLockObject(lockObject, this);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to lock object {lockOptions.LockObjectName} on cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssScript"/> object of the specified type <typeparam name="T" />.</returns>
        public T CreateScript<T>( string name, string content = null, bool saveToCube = true ) where T : class, IEssScript => CreateScriptAsync<T>(name, content, saveToCube).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssScript"/> object of type <typeparamref name="T"/>.</returns>
        public async Task<T> CreateScriptAsync<T>( string name, string content = null, bool saveToCube = true, CancellationToken cancellationToken = default ) where T : class, IEssScript 
        {
            // Throw if a specific type of IEssScript is not given.
            if ( typeof(T) == typeof(IEssScript) )
                throw new ArgumentException($"A specific type of {nameof(IEssScript)} must be given.", "T");

            // Get the script type associated with the given IEssScript interface.
            var scriptType = Extensions.GetScriptType<T>();

            if ( string.IsNullOrWhiteSpace(name) )
                throw new ArgumentException($"A script name is required to create a new {scriptType} script.", nameof(name));

            // If a script name with an extension was given...
            if ( Path.HasExtension(name) )
            {
                // ...and the extension is appropriate for the given script type
                bool hasAppropriateExtension = Path.GetExtension(name)?.ToLowerInvariant() switch
                {
                    ".csc" => scriptType is EssScriptType.Calc,
                    ".rep" => scriptType is EssScriptType.Report,
                    ".mdx" => scriptType is EssScriptType.MDX,
                    ".msh" => scriptType is EssScriptType.MaxL,
                    _      => false
                };

                // Strip an appropriate extension for the given script type.
                if ( hasAppropriateExtension )
                    name = Path.GetFileNameWithoutExtension(name);
            }

            try
            {
                // Create a new specific IEssScript of the given type with the given name and content.
                var script = Extensions.CreateScript<T>(new Script() { Name = name, Content = content }, this);

                // Save the script to the server if necessary.
                if ( saveToCube )
                {
                    // If a script with the given name already exists, throw an exception.
                    if ( await script.ExistsAsync(cancellationToken).ConfigureAwait(false) )
                        throw new Exception("A script with the given name already exists.");

                    // Save the new script to the server.
                    await script.SaveAsync(cancellationToken).ConfigureAwait(false);
                }

                // Return the newly saved script.
                return script;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create {scriptType} script ""{name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Delete() => DeleteAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task DeleteAsync( CancellationToken cancellationToken = default ) => _application.DeleteCubeAsync(Name, cancellationToken);

        /// <inheritdoc />
        /// <returns>What the server reported of the batch.</returns>
        public EssOutlineEditResult DeleteMembers( IEnumerable<string> memberNames, EssRestructureOption? restructureOption = null ) =>
            DeleteMembersAsync(memberNames, restructureOption).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>What the server reported of the batch.</returns>
        /// <remarks>
        /// The names are sent as one batch outline edit, which the server saves as it makes it, and the result is read from the
        /// server's log as <see cref="AddMembersAsync"/> describes. The restructure option is sent only when one is given. With none,
        /// the server keeps the data of the members that remain: seen on Essbase 26.1 for a member added to a sparse dimension and to a
        /// dense one, and deleted again.
        /// <list type="bullet">
        /// <item>The server deletes a member's descendants with it, so it refuses as missing a member named after one of its
        /// ancestors, though the deletions before it were made.</item>
        /// <item>The server deletes a whole dimension, without a warning, when given its top member. The names are checked against
        /// the cube's dimensions first, which takes one more request, and the name of a dimension is refused. A name that differs
        /// from a dimension's only in case is refused unless the outline's members are case-sensitive, which is read with
        /// <see cref="GetOutlineSettingsAsync"/> only for such a name.</item>
        /// </list>
        /// </remarks>
        public async Task<EssOutlineEditResult> DeleteMembersAsync( IEnumerable<string> memberNames, EssRestructureOption? restructureOption = null, CancellationToken cancellationToken = default )
        {
            if (memberNames is null)
                throw new ArgumentNullException(nameof(memberNames), "Member names are required to delete members from a cube.");

            var nameList = memberNames.ToList();

            if (nameList.Any(string.IsNullOrWhiteSpace))
                throw new ArgumentException("A name is required to delete a member.", nameof(memberNames));

            _ = restructureOption?.ToBatchRestructureOption();

            try
            {
                // The server deletes a dimension, without a warning, when given its top member, and a member-level call must not do that. It
                // resolves the member as written in brackets too, and qualified, so the name is read in each of those forms.
                if (nameList.Count > 0)
                {
                    var dimensions = (await GetDimensionsAsync(cancellationToken).ConfigureAwait(false)).Select(dimension => dimension.Name).ToList();
                    var candidates = nameList.Select(name => name.ToDimensionCandidate()).Where(candidate => candidate is not null).ToList();
                    var dimension  = dimensions.FirstOrDefault(name => candidates.Contains(name, StringComparer.Ordinal));

                    // A name that matches a dimension only when case is ignored is the dimension, unless the outline's members are
                    // case-sensitive. The outline's settings are read only for such a name.
                    if (dimension is null &&
                        dimensions.FirstOrDefault(name => candidates.Contains(name, StringComparer.OrdinalIgnoreCase)) is { } inexact &&
                        !(await GetOutlineSettingsAsync(cancellationToken).ConfigureAwait(false)).CaseSensitiveMembers)
                        dimension = inexact;

                    if (dimension is not null)
                        throw new ArgumentException($@"""{dimension}"" is a dimension of cube ""{Name}"", and deleting its top member would delete the dimension. DeleteMembers deletes members only.", nameof(memberNames));
                }

                // The server refuses a member the batch has already deleted, so a member named twice is sent once. The names are compared as
                // they are given: an outline can tell East from east, and one that cannot refuses the second name, which is loud.
                var actions = nameList.Distinct(StringComparer.Ordinal).Select(name => new JObject { [@"mbrDelete"] = new JObject { [@"thisMbr"] = name } }).ToList();

                return actions.Count == 0 ? new EssOutlineEditResult() : await EditOutlineAsync(actions, restructureOption, membersToAdd: 0, membersToDelete: actions.Count, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { throw; }
            catch (ArgumentException) { throw; }
            catch (EssOutlineEditException e)
            {
                throw new EssOutlineEditException($@"Unable to delete members from cube ""{Name}"". {e.Message}", e.Result, e);
            }
            catch (Exception e)
            {
                throw new Exception($@"Unable to delete members from cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void ExecuteScript( EssJobScriptOptions options ) => ExecuteScriptAsync( options ).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task ExecuteScriptAsync( EssJobScriptOptions options, CancellationToken cancellationToken = default )
        {
            try
            {
                if (options is null ) 
                    throw new ArgumentNullException($@"{nameof(EssJobScriptOptions)} initialized with a script name or {nameof(IEssScript)} is a required parameter.");

                options.ApplicationName = Application.Name;
                options.CubeName = Name;

                (await Application.Server.CreateJob(options).ExecuteAsync().ConfigureAwait(false)).ThrowIfFailed();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to load data to cube ""{Name}"". {e.Message}", e);
            }

        }

        /// <inheritdoc />
        /// <returns>An <see cref="EssQueryReport" /> object.</returns>
        public EssQueryReport ExecuteReportQuery( string query, EssQueryPreferences preferences = null ) => ExecuteReportQueryAsync(query, preferences).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssQueryReport" /> object.</returns>
        public Task<EssQueryReport> ExecuteReportQueryAsync( string query, EssQueryPreferences preferences = null, CancellationToken cancellationToken = default ) =>
            new EssReportScript(new Script() { Content = query }, this).GetReportAsync(preferences, cancellationToken);

        /// <inheritdoc />
        /// <returns>An <see cref="EssQueryReport" /> object.</returns>
        public EssQueryReport ExecuteMdxQuery(string query, EssQueryPreferences preferences = null) => ExecuteMdxQueryAsync(query, preferences).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssQueryReport" /> object.</returns>
        public Task<EssQueryReport> ExecuteMdxQueryAsync( string query, EssQueryPreferences preferences = null, CancellationToken cancellationToken = default ) => 
            new EssMdxScript(new Script() { Content = query }, this).GetReportAsync(preferences, cancellationToken);

        /// <inheritdoc />
        public EssAiQueryExecutionResult ExecuteNaturalLanguageQuery( string query, string profileName, EssAiQueryOptions options = null ) =>
            ExecuteNaturalLanguageQueryAsync(query, profileName, options).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<EssAiQueryExecutionResult> ExecuteNaturalLanguageQueryAsync( string query, string profileName, EssAiQueryOptions options = null, CancellationToken cancellationToken = default )
        {
            // Generating the MDX checks the arguments and reports its own failures, so none of that is wrapped again here.
            var generatedQuery = await GenerateMdxFromNaturalLanguageAsync(query, profileName, options, cancellationToken).ConfigureAwait(false);

            try
            {
                var grid = await new EssMdxScript(new Script { Content = generatedQuery.Mdx }, this)
                    .GetGridAsync(cancellationToken)
                    .ConfigureAwait(false);

                return new EssAiQueryExecutionResult
                {
                    Query = generatedQuery,
                    Grid  = grid
                };
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( NotSupportedException ) { throw; }
            catch ( Exception e )
            {
                // Generated MDX often fails to run, and the caller has no other way to see what was run, so say so.
                var exception = new Exception($@"Unable to execute the MDX that AI generated for cube ""{Name}"". {e.Message} The generated MDX was: {generatedQuery.Mdx}", e);
                exception.Data["Mdx"] = generatedQuery.Mdx;

                throw exception;
            }
        }

        /// <inheritdoc />
        /// <returns></returns>
        public Stream ExportToLcm( EssJobExportLcmOptions options = null ) => ExportToLcmAsync(options).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns></returns>
        public Task<Stream> ExportToLcmAsync( EssJobExportLcmOptions options = null, CancellationToken cancellationToken = default ) =>
            Application.ExportCubeToLcmAsync(Name, options, cancellationToken);

        /// <inheritdoc />
        /// <returns>A <see cref="Stream"/> of the outline XML.</returns>
        public Stream ExportOutlineToXml( EssOutlineXmlExportOptions options = null ) => ExportOutlineToXmlAsync(options).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A <see cref="Stream"/> of the outline XML.</returns>
        public async Task<Stream> ExportOutlineToXmlAsync( EssOutlineXmlExportOptions options = null, CancellationToken cancellationToken = default )
        {
            try
            {
                var api  = GetApi<OutlineViewerApi>();
                var body = (options ?? new EssOutlineXmlExportOptions()).ToExportOptions();

                if (await api.OutlineGetOutlineXMLAsync(app: Application.Name, cube: Name, body: body, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } outlineXml)
                    throw new Exception("The server returned no outline XML.");

                return outlineXml;
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception e)
            {
                throw new Exception($@"Unable to export the outline of cube ""{Name}"" to XML. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A <see cref="Stream"/>.</returns>
        public Stream ExportCubeToWorkbook( EssJobExportExcelOptions options = null ) => ExportCubeToWorkbookAsync( options ).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A <see cref="Stream"/>.</returns>
        public Task<Stream> ExportCubeToWorkbookAsync( EssJobExportExcelOptions options = null, CancellationToken cancellationToken = default ) => 
            Application.ExportCubeToWorkbookAsync(Name, options, cancellationToken);

        /// <inheritdoc />
        public void ExportQueryTracking( string fileName ) => ExportQueryTrackingAsync(fileName).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task ExportQueryTrackingAsync( string fileName, CancellationToken cancellationToken = default )
        {
            RequireQueryTrackingFileName(fileName);

            try
            {
                await GetApi<DatabaseSettingsAndStatisticsApi>().DatabaseSettingsStatisticsExportQueryDataAsync(Application.Name, Name, new QueryTrackingInputs(fileName), 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to export the query tracking of cube ""{Name}"" to ""{fileName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public EssAiQueryResult GenerateMdxFromNaturalLanguage( string query, string profileName, EssAiQueryOptions options = null ) =>
            GenerateMdxFromNaturalLanguageAsync(query, profileName, options).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<EssAiQueryResult> GenerateMdxFromNaturalLanguageAsync( string query, string profileName, EssAiQueryOptions options = null, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(query) )
                throw new ArgumentException("A natural-language query is required to generate MDX.", nameof(query));

            if ( string.IsNullOrWhiteSpace(profileName) )
                throw new ArgumentException("An AI chat profile name is required to generate MDX.", nameof(profileName));

            options ??= new EssAiQueryOptions();

            try
            {
                var api = GetApi<AIApi>();
                var response = await api.AIMDXGeneratorWithHttpInfoAsync(
                    applicationName:       Application.Name,
                    databaseName:          Name,
                    profileName:           profileName,
                    isConvStart:           options.StartNewConversation,
                    nlq:                   query,
                    includeAttributesInNlq: options.IncludeAttributes,
                    prompt:                options.Prompt,
                    cancellationToken:     cancellationToken).ConfigureAwait(false);

                return EssAiQueryResponseParser.ToQueryResult(response, query, profileName);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                if ( IsAiQueryUnsupported(e) )
                    throw CreateAiQueryNotSupportedException(e);

                throw new Exception($@"Unable to generate an AI query for cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A <see cref="string"/>.</returns>
        public string GetActiveAlias() => GetActiveAliasAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A <see cref="string"/>.</returns>
        public async Task<string> GetActiveAliasAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ApplicationsApi>();

                if ( await api.ApplicationsGetActiveAliasAsync(applicationName: Application.Name, databaseName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } activeAlias )
                    throw new Exception("Could not get active alias.");

                return activeAlias;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get Active Alias for cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public List<string> GetAiQuerySamples() => GetAiQuerySamplesAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<List<string>> GetAiQuerySamplesAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<AIApi>();
                var response = await api.AIListSampleQueriesWithHttpInfoAsync(Application.Name, Name, 0, cancellationToken).ConfigureAwait(false);
                return EssAiQueryResponseParser.ToSampleQueries(response);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                if ( IsAiQueryUnsupported(e) )
                    throw CreateAiQueryNotSupportedException(e);

                throw new Exception($@"Unable to get AI query samples for cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="string"/>.</returns>
        public List<string> GetAliases() => GetAliasesAsync().GetAwaiter().GetResult();

        /// <inherit />
        /// <returns>A list of <see cref="string"/>.</returns>
        public async Task<List<string>> GetAliasesAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ApplicationsApi>();

                if ( await api.ApplicationsGetAliasesAsync(applicationName: Application.Name, databaseName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } aliasList )
                    throw new Exception("Could not get list of aliases.");

                return aliasList?.Items;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get Active Alias for cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssGrid"/> object.</returns>
        public IEssGrid GetDefaultGrid( bool reset = true ) => GetDefaultGridAsync(reset).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssGrid"/> object.</returns>
        public async Task<IEssGrid> GetDefaultGridAsync( bool reset = true, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<GridApi>();

                if ( await api.GridGetDefaultAsync(applicationName: Application.Name, databaseName: Name, reset: reset, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } grid )
                    throw new Exception("Cannot get default grid.");

                return new EssGrid(grid, this);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get default grid of cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssDimension"/> objects.</returns>
        public List<IEssDimension> GetDimensions() => GetDimensionsAsync()?.GetAwaiter().GetResult() ?? new List<IEssDimension>();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssDimension"/> objects.</returns>
        public async Task<List<IEssDimension>> GetDimensionsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DimensionsApi>();
                var dimensions = await api.DimensionsListDimensionsAsync(_application?.Name, _cube?.Name, 0, cancellationToken).ConfigureAwait(false);

                return Dimensions = dimensions?.ToEssSharpList(this) ?? new List<IEssDimension>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch (Exception)
            {
                throw;
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssDrillthroughReport"/> object.</returns>
        public IEssDrillthroughReport GetDrillthroughReport( string reportName, bool getDetails = false ) => GetDrillthroughReportAsync(reportName, getDetails)?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssDrillthroughReport"/> object.</returns>
        public async Task<IEssDrillthroughReport> GetDrillthroughReportAsync( string reportName, bool getDetails = false, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(reportName) )
                throw new ArgumentException($"A report name is required to get an {nameof(EssDrillthroughReport)}.", nameof(reportName));

            try
            {
                if ( (await GetDrillthroughReportsAsync(false, cancellationToken).ConfigureAwait(false)).FirstOrDefault(dtr => string.Equals(dtr?.Name, reportName, StringComparison.OrdinalIgnoreCase)) is not { } report )
                    throw new Exception($@"The given {nameof(reportName)} could not be found.");

                if ( getDetails )
                    await report.GetDetailsAsync(cancellationToken).ConfigureAwait(false);

                return report;
            }
            catch ( OperationCanceledException ) { throw; }
            catch (Exception e)
            {
                throw new Exception($@"Unable to get the report ""{reportName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssDrillthroughReport"/> objects.</returns>
        public List<IEssDrillthroughReport> GetDrillthroughReports( bool getDetails = false ) => GetDrillthroughReportsAsync(getDetails)?.GetAwaiter().GetResult() ?? new List<IEssDrillthroughReport>();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssDrillthroughReport"/> objects.</returns>
        public async Task<List<IEssDrillthroughReport>> GetDrillthroughReportsAsync( bool getDetails = false, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DrillThroughReportsApi>();
                var reports = (await api.DrillThroughReportsGetReportsAsync(applicationName: _application?.Name, databaseName: _cube?.Name, cancellationToken: cancellationToken).ConfigureAwait(false))?
                    .ToEssSharpList(this) ?? new List<IEssDrillthroughReport>();

                if ( getDetails )
                {
                    foreach ( var report in reports )
                        await report.GetDetailsAsync(cancellationToken).ConfigureAwait(false);
                }

                return reports;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception )
            {
                throw;
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFile"/> object.</returns>
        public IEssFile GetFile( string fileName ) => GetFileAsync( fileName ).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFile"/> object.</returns>
        public async Task<IEssFile> GetFileAsync( string fileName, CancellationToken cancellationToken = default )
        {
            try
            {
                foreach ( var file in await GetFilesAsync().ConfigureAwait(false) )
                {
                    if ( string.Equals(file.Name, fileName, StringComparison.OrdinalIgnoreCase) )
                        return file;
                }

                throw new Exception($@"Unable to get file {fileName}.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get file {fileName} from ""application/{Application.Name}/{Name}"" from cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssFile"/> objects.</returns>
        public List<IEssFile> GetFiles() => GetFilesAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssFile"/> objects.</returns>
        public async Task<List<IEssFile>> GetFilesAsync( CancellationToken cancellationToken = default)
        {
            try
            {
                return await (await GetFolderAsync(cancellationToken).ConfigureAwait(false)).GetFilesAsync(cancellationToken: cancellationToken) ??
                    throw new Exception($@"Unable to get files.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get files from ""application/{Application.Name}/{Name}"" from cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFolder"/> object.</returns>
        public IEssFolder GetFolder() => GetFolderAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFolder"/> object.</returns>
        public async Task<IEssFolder> GetFolderAsync( CancellationToken cancellationToken = default)
        {
            try
            {
                return await Application.Server.GetFolderAsync($@"applications/{Application.Name}/{Name}", cancellationToken).ConfigureAwait(false) ??
                    throw new Exception($@"Unable to retrieve folder ""application/{Application.Name}/{Name}"".");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get folder from cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns></returns>
        public IEssGrid GetGrid() =>
            new EssGrid(this);

        /// <inheritdoc />
        public IEssLayout GetGridLayout( IEssGrid layout ) => GetGridLayoutAsync( layout ).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// 
        /// TODO: Take out of IEssGrid or IEssCube? this is redundant if you have a IEssGrid object already. 
        /// 
        /// change to GetDefaultLayout and use this with no params
        /// => (await GetDefaultGridAsync()).GetLayoutAsync() ??
        /// 
        public Task<IEssLayout> GetGridLayoutAsync( IEssGrid layout, CancellationToken cancellationToken = default ) =>
            layout.GetGridLayoutAsync(cancellationToken: cancellationToken);

        /// <inheritdoc />
        /// <returns>An <see cref="IEssLockObject"/> object.</returns>
        public IEssLockObject GetLockedObject( string name ) => GetLockedObjectAsync( name ).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssLockObject"/> object.</returns>
        public async Task<IEssLockObject> GetLockedObjectAsync( string name, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<LocksApi>();

                foreach ( var lockObject in await GetLockedObjectsAsync( cancellationToken ).ConfigureAwait(false) )
                {
                    if ( String.Equals(name, lockObject.Name, StringComparison.OrdinalIgnoreCase ) )
                        return lockObject; 
                }
                
                throw new Exception($@"Could not get locked object {name}.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get locked objects from cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssLockObject"/> objects.</returns>
        public List<IEssLockObject> GetLockedObjects( ) => GetLockedObjectsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssLockObject"/> objects.</returns>
        public async Task<List<IEssLockObject>> GetLockedObjectsAsync(CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<LocksApi>();

                if ( await api.LocksGetLockedObjectsAsync(applicationName: Application.Name, databaseName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } lockObjects )
                    throw new Exception("Cannot get locked objects.");

                return lockObjects.ToEssSharpList(this) ?? new List<IEssLockObject>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get locked objects from cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns></returns>
        public IEssMember GetMember( string uniqueName, EssMemberFields? fields = null ) => GetMemberAsync(uniqueName, fields).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns></returns>
        public async Task<IEssMember> GetMemberAsync( string uniqueName, EssMemberFields? fields = null, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<OutlineViewerApi>();

                // If fields are given, add the ones the returned members' derived properties need (WithRequiredFields).
                fields = fields.WithRequiredFields();

                if ( await api.OutlineGetMemberInfoAsync(app: _application?.Name, _cube?.Name, memberUniqueName: uniqueName, fields: fields?.ToDelimitedString(), cancellationToken: cancellationToken).ConfigureAwait(false) is not { } member )
                    throw new Exception("Cannot get member.");

                return new EssMember(member, this);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get member ""{uniqueName}"" from cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public (bool result, IEssMember member) TryGetMember( string uniqueName, EssMemberFields? fields = null) => TryGetMemberAsync(uniqueName, fields).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<(bool result, IEssMember member)> TryGetMemberAsync( string uniqueName, EssMemberFields? fields = null, CancellationToken cancellationToken = default )
        {
            try
            {
                return (true, await GetMemberAsync(uniqueName, fields, cancellationToken).ConfigureAwait(false));
            }
            catch ( Exception e )
            {
                // Return false if the member does not exist.
                if ( e?.GetBaseException() is WebException { Response: WebExceptionRestResponse { StatusCode: HttpStatusCode.BadRequest } } )
                    return (false, null);

                // Otherwise, throw.
                throw;
            }
        }
        
        /// <inheritdoc />
        /// <returns>A List of <see cref="IEssMember"/> objects.</returns>
        public List<IEssMember> GetDimensionMembers( EssMemberFields? fields = null ) => GetDimensionMembersAsync(fields).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A List of <see cref="IEssMember"/> objects.</returns>
        public async Task<List<IEssMember>> GetDimensionMembersAsync( EssMemberFields? fields = null, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<OutlineViewerApi>();

                // If fields are given, add the ones the returned members' derived properties need (WithRequiredFields).
                fields = fields.WithRequiredFields();

                if ( await api.OutlineGetMembersAsync(app: Application.Name, cube: Name, fields: fields?.ToDelimitedString()).ConfigureAwait(false) is not { } children )
                    throw new Exception("Cannot get children.");

                return children.ToEssSharpList(this) ?? new List<IEssMember>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"{e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns></returns>
        public List<IEssMember> GetMembers( string parentUniqueName = null, EssMemberFields? fields = null, int limit = 50 ) => GetMembersAsync(parentUniqueName, fields, limit).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns></returns>
        public async Task<List<IEssMember>> GetMembersAsync( string parentUniqueName = null, EssMemberFields? fields = null, int limit = 50, CancellationToken cancellationTokenn = default )
        {
            try
            {
                var api = GetApi<OutlineViewerApi>();

                // If fields are given, add the ones the returned members' derived properties need (WithRequiredFields).
                fields = fields.WithRequiredFields();

                if ( await api.OutlineGetMembersAsync(app: _application?.Name, _cube?.Name, parent: parentUniqueName, fields: fields?.ToDelimitedString(), limit: limit, cancellationToken: cancellationTokenn).ConfigureAwait(false) is not { } membersList )
                    throw new Exception("Cannot get Members.");

                return membersList.ToEssSharpList(this) ?? new List<IEssMember>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get members from cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A List of <see cref="IEssMember"/> objects.</returns>
        public List<IEssMember> GetDynamicTimeSeriesMembers( EssMemberFields? fields = null ) => GetDynamicTimeSeriesMembersAsync(fields).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A List of <see cref="IEssMember"/> objects.</returns>
        public async Task<List<IEssMember>> GetDynamicTimeSeriesMembersAsync( EssMemberFields? fields = null, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<OutlineViewerApi>();

                // If fields are given, add the ones the returned members' derived properties need (WithRequiredFields).
                fields = fields.WithRequiredFields();

                if ( await api.OutlineGetDynamicTimeSeriesMemberInfoAsync(app: Application?.Name, cube: Name, fields: fields?.ToDelimitedString(), cancellationToken: cancellationToken).ConfigureAwait(false) is not { } dtsMembers ) //.ConfigureAwait(false) is not { } ancestor )
                    throw new Exception("Cannot get Dynamic Time Series members.");

                return dtsMembers?.ToEssSharpList(this) ?? new List<IEssMember>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get list of Dynamic Time Series members from cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns></returns>
        public List<IEssMember> GetMembersByGeneration( string dimensionName, int generationNumber, EssMemberFields? fields = null, int limit = 50 ) => GetMembersByGenerationAsync(dimensionName, generationNumber, fields, limit).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns></returns>
        public async Task<List<IEssMember>> GetMembersByGenerationAsync( string dimensionName, int generationNumber, EssMemberFields? fields = null, int limit = 50, CancellationToken cancellationToken = default )
        {
            try
            {   
                return (await (await GetMemberAsync(dimensionName, fields, cancellationToken).ConfigureAwait(false))
                    .GetDescendantsAsync()).Where(mem => mem.GenerationNumber == generationNumber).ToList(); 
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"{e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns></returns>
        public List<IEssMember> GetMembersByLevel( string dimensionName, int levelNumber, EssMemberFields? fields = null, int limit = 50 ) => GetMembersByLevelAsync(dimensionName, levelNumber, fields, limit).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns></returns>
        public async Task<List<IEssMember>> GetMembersByLevelAsync( string dimensionName, int levelNumber, EssMemberFields? fields = null, int limit = 50, CancellationToken cancellationToken = default )
        {
            try
            {
                return (await GetMemberAsync(dimensionName, fields, cancellationToken)
                                .GetDescendantsAsync(fields, cancellationToken))
                                .Where(mem => mem.LevelNumber == levelNumber)
                                .ToList();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"{e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns></returns>
        public List<IEssMember> GetMembersSearched( string search = null, string dimensionName = null, string aliasName = null, bool isCaseSensitive = false, EssMemberSearchType searchType = EssMemberSearchType.search, EssMemberSearchOptions searchOptions = EssMemberSearchOptions.membersOnly, EssMemberFields? fields = null, int limit = 50 ) => GetMembersSearchedAsync(search, dimensionName, aliasName, isCaseSensitive, searchType, searchOptions, fields, limit).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns></returns>
        public async Task<List<IEssMember>> GetMembersSearchedAsync( string search = null, string dimensionName = null, string aliasName = null, bool isCaseSensitive = false, EssMemberSearchType searchType = EssMemberSearchType.search, EssMemberSearchOptions searchOptions = EssMemberSearchOptions.membersOnly, EssMemberFields? fields = null, int limit = 50, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<OutlineViewerApi>();

                if ( searchOptions == EssMemberSearchOptions.membersOnly )
                {
                    var matchWholeWord = searchType == EssMemberSearchType.search;

                    if ( await api.OutlineGetMembersAsync(app: _application?.Name, _cube?.Name, keyword: search, matchWholeWord: matchWholeWord, fields: fields?.ToDelimitedString(), limit: limit, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } members)
                        throw new Exception("Cannot get Members.");

                    return members.ToEssSharpList(this) ?? new List<IEssMember>();
                }

                // If fields are given, add the ones the returned members' derived properties need (WithRequiredFields).
                fields = fields.WithRequiredFields();

                if (searchType == EssMemberSearchType.wildSearch)
                    search = $@"*{search?.Trim('*')}*";

                if ( isCaseSensitive )
                    searchOptions |= EssMemberSearchOptions.forceCaseSensitive;

                if ( await api.OutlineGetMembersSelectedAsync(app: _application?.Name, cube: _cube?.Name, queryType: searchType.ToString().ToUpperInvariant(), queryOptions: searchOptions.ToDelimitedString(), search: search, dimensionName: dimensionName, aliasName: aliasName, fields: fields?.ToDelimitedString(), limit: limit, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } membersList )
                    throw new Exception("Cannot get Members.");

                return membersList.ToEssSharpList(this) ?? new List<IEssMember>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get members from cube ""{Name}"". {e.Message}", e);
            }
        }

        /*
        /// <inheritdoc />
        /// <returns></returns>
        public List<IEssMember> GetMembersSearched( string keyword, bool matchWholeWord = false, EssMemberFields? fields = null, int limit = 50 ) => GetMembersSearchedAsync(keyword, matchWholeWord, fields, limit).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns></returns>
        public async Task<List<IEssMember>> GetMembersSearchedAsync( string keyword, bool matchWholeWord = false, EssMemberFields? fields = null, int limit = 50, CancellationToken cancellationTokenn = default )
        {
            try
            {
                var api = GetApi<OutlineViewerApi>();

                // If fields are given, add the ones the returned members' derived properties need (WithRequiredFields).
                fields = fields.WithRequiredFields();

                if ( await api.OutlineGetMembersAsync(app: _application?.Name, _cube?.Name, keyword: keyword, matchWholeWord: matchWholeWord, fields: fields?.ToDelimitedString(), limit: limit, cancellationToken: cancellationTokenn).ConfigureAwait(false) is not { } membersList )
                    throw new Exception("Cannot get Members.");

                return membersList.ToEssSharpList(this) ?? new List<IEssMember>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get members from cube ""{Name}"". {e.Message}", e);
            }
        }
        */

        /// <inheritdoc />
        public void Unlock<T>( List<T> lockedList ) where T : class, IEssLock  => UnlockAsync<T>(lockedList).GetAwaiter().GetResult(); 

        /// <inheritdoc />
        public async Task UnlockAsync<T>(List<T> lockedList, CancellationToken cancellationToken = default ) where T : class, IEssLock
        {
            try
            {
                foreach ( var locked in lockedList )
                    await locked.UnlockAsync( cancellationToken ).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get locked objects from cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssLockBlock"/> objects.</returns>
        public List<IEssLockBlock> GetLockedBlocks() => GetLockedBlocksAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssLockBlock"/> objects.</returns>
        public async Task<List<IEssLockBlock>> GetLockedBlocksAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<LocksApi>();

                if ( await api.LocksGetLockedBlocksAsync(applicationName: Application.Name, databaseName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } lockBlocks )
                    throw new Exception("Cannot get locked blocks.");

                return lockBlocks?.ToEssSharpList(this) ?? new List<IEssLockBlock>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to load get locked blocks from cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public EssOutlineSettings GetOutlineSettings() => GetOutlineSettingsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<EssOutlineSettings> GetOutlineSettingsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DatabaseSettingsAndStatisticsApi>();

                if (await api.DatabaseSettingsStatisticsGetOutlineSettingsAsync(applicationName: Application.Name, databaseName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { General: { } general })
                    throw new Exception("The server returned no general outline settings.");

                return new EssOutlineSettings(general.CaseSensitiveMembers, general.AllowDuplicateMemberNames);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception e)
            {
                throw new Exception($@"Unable to get the outline settings of cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public EssCubeBufferSettings GetBufferSettings() => GetBufferSettingsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<EssCubeBufferSettings> GetBufferSettingsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DatabaseSettingsAndStatisticsApi>();

                if ( await api.DatabaseSettingsStatisticsGetBuffersSettingsAsync(applicationName: Application.Name, databaseName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { Buffers: { } buffers } )
                    throw new Exception("The server returned no buffer settings.");

                return buffers.ToEssSharp();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the buffer settings of cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public EssCubeCacheSettings GetCacheSettings() => GetCacheSettingsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<EssCubeCacheSettings> GetCacheSettingsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DatabaseSettingsAndStatisticsApi>();

                if ( await api.DatabaseSettingsStatisticsGetCachesSettingsAsync(applicationName: Application.Name, databaseName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { Caches: { } caches } )
                    throw new Exception("The server returned no cache settings.");

                return caches.ToEssSharp();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the cache settings of cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public EssCubeCalculationSettings GetCalculationSettings() => GetCalculationSettingsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<EssCubeCalculationSettings> GetCalculationSettingsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DatabaseSettingsAndStatisticsApi>();

                if ( await api.DatabaseSettingsStatisticsGetCalculationSettingsAsync(applicationName: Application.Name, databaseName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { Calculation: { } calculation } )
                    throw new Exception("The server returned no calculation settings.");

                return calculation.ToEssSharp();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the calculation settings of cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public EssCubeCompressionInfo GetCompressionInfo( bool fetch = false ) => GetCompressionInfoAsync(fetch).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<EssCubeCompressionInfo> GetCompressionInfoAsync( bool fetch = false, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DatabaseSettingsAndStatisticsApi>();

                if ( await api.DatabaseSettingsStatisticsGetCompressionInfoSettingsAsync(applicationName: Application.Name, databaseName: Name, fetch: fetch ? true : (bool?)null, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } info )
                    throw new Exception("The server returned no compression information.");

                return info.ToEssSharp();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the compression information of cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public List<EssCubeCompressionSettings> GetCompressionSettings() => GetCompressionSettingsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<List<EssCubeCompressionSettings>> GetCompressionSettingsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DatabaseSettingsAndStatisticsApi>();

                if ( await api.DatabaseSettingsStatisticsGetCompressSettingsAsync(applicationName: Application.Name, databaseName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { Compression: { } compression } )
                    throw new Exception("The server returned no compression settings.");

                return compression.Where(entry => entry is not null).Select(entry => entry.ToEssSharp()).ToList();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the compression settings of cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public EssOutlineAttributeSettings GetOutlineAttributeSettings() => GetOutlineAttributeSettingsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<EssOutlineAttributeSettings> GetOutlineAttributeSettingsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DatabaseSettingsAndStatisticsApi>();

                if ( await api.DatabaseSettingsStatisticsGetOutlineAttributesSettingsAsync(applicationName: Application.Name, databaseName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { Attributes: { } attributes } )
                    throw new Exception("The server returned no outline attribute settings.");

                return attributes.ToEssSharp();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the outline attribute settings of cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public List<EssOutlineDateFormat> GetOutlineDateFormats() => GetOutlineDateFormatsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<List<EssOutlineDateFormat>> GetOutlineDateFormatsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DatabaseSettingsAndStatisticsApi>();

                if ( await api.DatabaseSettingsStatisticsGetOutlineSettingsDateFormatsAsync(applicationName: Application.Name, databaseName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } formats )
                    throw new Exception("The server returned no outline date formats.");

                return formats.Where(format => format is not null).Select(format => format.ToEssSharp()).ToList();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the outline date formats of cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public EssCubeRuntimeStatistics GetRuntimeStatistics() => GetRuntimeStatisticsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<EssCubeRuntimeStatistics> GetRuntimeStatisticsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DatabaseSettingsAndStatisticsApi>();

                if ( await api.DatabaseSettingsStatisticsGetRuntimeStatsAsync(applicationName: Application.Name, databaseName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { Runtime: { } runtime } )
                    throw new Exception("The server returned no runtime statistics.");

                return runtime.ToEssSharp();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the runtime statistics of cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public EssCubeSettings GetSettings() => GetSettingsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<EssCubeSettings> GetSettingsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DatabaseSettingsAndStatisticsApi>();

                if ( await api.DatabaseSettingsStatisticsGetSettingsAsync(applicationName: Application.Name, databaseName: Name, expand: "all", cancellationToken: cancellationToken).ConfigureAwait(false) is not { General: { } } settings )
                    throw new Exception("The server returned no general settings.");

                return settings.ToEssSharp();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the settings of cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public EssCubeStartupSettings GetStartupSettings() => GetStartupSettingsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<EssCubeStartupSettings> GetStartupSettingsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DatabaseSettingsAndStatisticsApi>();

                if ( await api.DatabaseSettingsStatisticsGetStartupSettingsAsync(applicationName: Application.Name, databaseName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { Startup: { } startup } )
                    throw new Exception("The server returned no startup settings.");

                return startup.ToEssSharp();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the startup settings of cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public EssCubeStatistics GetStatistics() => GetStatisticsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<EssCubeStatistics> GetStatisticsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DatabaseSettingsAndStatisticsApi>();

                if ( await api.DatabaseSettingsStatisticsGetStatisticsAsync(applicationName: Application.Name, databaseName: Name, expand: "all", cancellationToken: cancellationToken).ConfigureAwait(false) is not { General: { } } statistics )
                    throw new Exception("The server returned no general statistics.");

                return statistics.ToEssSharp();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the statistics of cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public EssCubeStorageStatistics GetStorageStatistics() => GetStorageStatisticsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<EssCubeStorageStatistics> GetStorageStatisticsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DatabaseSettingsAndStatisticsApi>();

                if ( await api.DatabaseSettingsStatisticsGetStorageStatsAsync(applicationName: Application.Name, databaseName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { Storage: { } storage } )
                    throw new Exception("The server returned no storage statistics.");

                return storage.ToEssSharp();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the storage statistics of cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public EssCubeTransactionSettings GetTransactionSettings() => GetTransactionSettingsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<EssCubeTransactionSettings> GetTransactionSettingsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DatabaseSettingsAndStatisticsApi>();

                if ( await api.DatabaseSettingsStatisticsGetTransSettingsAsync(applicationName: Application.Name, databaseName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { Transactions: { } transactions } )
                    throw new Exception("The server returned no transaction settings.");

                return transactions.ToEssSharp();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the transaction settings of cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns> An <see cref="IEssScript"/> object of type <typeparamref name="T"/>. </returns>
        public T GetScript<T>( string scriptName, bool getContent = false ) where T : class, IEssScript => GetScriptAsync<T>(scriptName, getContent).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssScript"/> object of type <typeparamref name="T"/>.</returns>
        public async Task<T> GetScriptAsync<T>( string scriptName, bool getContent = false, CancellationToken cancellationToken = default ) where T : class, IEssScript
        {
            // Throw if a specific type of IEssScript is not given.
            if ( typeof(T) == typeof(IEssScript) )
                throw new ArgumentException($"A specific type of {nameof(IEssScript)} must be requested.", "T");

            // Get the script type associated with the given IEssScript interface.
            var scriptType = Extensions.GetScriptType<T>();

            if ( string.IsNullOrWhiteSpace(scriptName) )
                throw new ArgumentException($"A script name is required to get {(scriptType is EssScriptType.MDX ? "an" : "a")} {scriptType} script.", nameof(scriptName));

            // If a script name with an extension was given...
            if ( Path.HasExtension(scriptName) )
            {
                // ...and the extension is appropriate for the given script type
                bool hasAppropriateExtension = Path.GetExtension(scriptName)?.ToLowerInvariant() switch
                {
                    ".csc" => scriptType is EssScriptType.Calc,
                    ".rep" => scriptType is EssScriptType.Report,
                    ".mdx" => scriptType is EssScriptType.MDX,
                    ".msh" => scriptType is EssScriptType.MaxL,
                    _      => false
                };

                // Strip an appropriate extension for the given script type.
                if ( hasAppropriateExtension )
                    scriptName = Path.GetFileNameWithoutExtension(scriptName);
            }

            try
            {
                foreach ( var script in await GetScriptsAsync<T>(false, cancellationToken).ConfigureAwait(false) )
                {
                    if ( string.Equals(script.Name, scriptName, StringComparison.OrdinalIgnoreCase) )
                    {
                        if ( getContent )
                            await script.GetContentAsync(cancellationToken).ConfigureAwait(false);

                        return script;
                    }
                }

                throw new Exception($"Script not found.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch (Exception e)
            {
                throw new Exception($@"Unable to get the {scriptType} script named ""{scriptName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssScript"/> objects of <typeparamref name="T"/>.</returns>
        public List<T> GetScripts<T>( bool getContent = false ) where T : class, IEssScript => GetScriptsAsync<T>(getContent).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssScript"/> objects of <typeparamref name="T"/>.</returns>
       public async Task<List<T>> GetScriptsAsync<T>( bool getContent = false, CancellationToken cancellationToken = default ) where T : class, IEssScript
        {
            // Throw if a specific type of IEssScript is not given.
            if ( typeof(T) == typeof(IEssScript) )
                throw new ArgumentException($"A specific type of {nameof(IEssScript)} must be requested.", "T");

            var scriptType = Extensions.GetScriptType<T>();

            try
            {
                var api = GetApi<ScriptsApi>();
                var scripts = (await api.ScriptsListScriptsAsync(applicationName: Application.Name, databaseName: _cube.Name, file: scriptType.ToString()?.ToLowerInvariant(), cancellationToken: cancellationToken).ConfigureAwait(false))?
                    .ToEssSharpList<T>(this) ?? new List<T>();

                if ( getContent )
                {
                    foreach ( var script in scripts )
                        await script.GetContentAsync(cancellationToken).ConfigureAwait(false);
                }

                return scripts;
            }
            catch ( Exception e ) 
            {
                throw new Exception($@"Unable to get the list of {scriptType} scripts. {e.Message}", e); 
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssSmartList"/> object.</returns>
        public IEssSmartList GetSmartList( string smartListName ) => GetSmartListAsync(smartListName).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssSmartList"/> object.</returns>
        public async Task<IEssSmartList> GetSmartListAsync( string smartListName, CancellationToken cancellationToken = default )
        {
            if (string.IsNullOrWhiteSpace(smartListName))
                throw new ArgumentException($"A smart list name is required to get an {nameof(EssSmartList)}.", nameof(smartListName));

            try
            {
                if ((await GetSmartListsAsync(cancellationToken).ConfigureAwait(false)).FirstOrDefault(list => string.Equals(list?.Name, smartListName, StringComparison.OrdinalIgnoreCase)) is not { } smartList)
                    throw new Exception($@"The given {nameof(smartListName)} could not be found.");

                return smartList;
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception e)
            {
                throw new Exception($@"Unable to get smart list ""{smartListName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssSmartList"/> objects.</returns>
        public List<IEssSmartList> GetSmartLists() => GetSmartListsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssSmartList"/> objects.</returns>
        public async Task<List<IEssSmartList>> GetSmartListsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var listing = await GetApi<OutlineViewerApi>().OutlineGetSmartListsAsync(app: _application.Name, cube: Name, cancellationToken: cancellationToken).ConfigureAwait(false);

                return EssSmartList.FromListing(listing, this);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception e)
            {
                throw new Exception($@"Unable to get the smart lists of cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssCubeVariable"/> object.</returns>
        public IEssCubeVariable GetVariable( string name ) => GetVariableAsync(name).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssCubeVariable"/> object.</returns>
        public async Task<IEssCubeVariable> GetVariableAsync( string name, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(name) )
                throw new ArgumentException($"A variable name is required to get an {nameof(EssCubeVariable)}.", nameof(name));

            try
            {
                var api = GetApi<VariablesApi>();

                if ( await api.VariablesGetVariableAsync(_application.Name, Name, name, 0, cancellationToken).ConfigureAwait(false) is { } variable )
                    return new EssCubeVariable(variable, this);

                throw new Exception("Received an empty or invalid response.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the variable ""{name}"" of cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssCubeVariable"/> objects.</returns>
        public List<IEssCubeVariable> GetVariables() => GetVariablesAsync()?.GetAwaiter().GetResult() ?? new List<IEssCubeVariable>();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssCubeVariable"/> objects.</returns>
        public async Task<List<IEssCubeVariable>> GetVariablesAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<VariablesApi>();
                var variables = await api.VariablesListVariablesAsync(applicationName: _application?.Name, databaseName: _cube?.Name, cancellationToken: cancellationToken).ConfigureAwait(false);

                return variables?.ToEssSharpList<IEssCubeVariable>(this) ?? new List<IEssCubeVariable>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch (Exception)
            {
                throw;
            }
        }

        /// <inheritdoc />
        public void ImportQueryTracking( string fileName ) => ImportQueryTrackingAsync(fileName).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task ImportQueryTrackingAsync( string fileName, CancellationToken cancellationToken = default )
        {
            RequireQueryTrackingFileName(fileName);

            try
            {
                await GetApi<DatabaseSettingsAndStatisticsApi>().DatabaseSettingsStatisticsImportQueryDataAsync(Application.Name, Name, new QueryTrackingInputs(fileName), 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to import the query tracking of cube ""{Name}"" from ""{fileName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>true if scenarios are enabled, else false</returns>
        public bool IsScenariosEnabled() => IsScenariosEnabledAsync().GetAwaiter().GetResult();


        /// <inheritdoc />
        /// <returns>true if scenarios are enabled, else false</returns>
        public async Task<bool> IsScenariosEnabledAsync()
        {
            try
            {
                var api = GetApi<ScenariosApi>();
                var scenarioCubeList = await api.ScenariosGetRegisteredCubesAsync().ConfigureAwait(false);

                foreach (var scenarioCube in scenarioCubeList.Items)
                {
                    if (scenarioCube.Application.Equals(this.Application.Name))
                    {
                        var databases = scenarioCube.Databases;
                        return databases.Contains(this.Name);
                    }
                }
                return false;
            }
            catch ( OperationCanceledException ) { throw; }
            catch (Exception) 
            {
                throw;
            }
        }

        /// <inheritdoc />
        public IEssJob LoadDataToCube( EssJobLoadDataOptions options ) => LoadDataToCubeAsync(options).GetAwaiter().GetResult();


        /// <inheritdoc />
        public async Task<IEssJob> LoadDataToCubeAsync( EssJobLoadDataOptions options, CancellationToken cancellationToken = default )
        {
            try
            {
                // Check that EssJobLoadDataOptions is not null
                if ( options is null )
                    throw new ArgumentException($"{nameof(EssJobLoadDataOptions)} is required to load data to a {nameof(EssCube)}.");

                // Add Application and Cube name to options
                options.ApplicationName = Application.Name;
                options.CubeName = Name;
                IEssFolder folder = null;

                // If the rule list is null...
                if ( options.Rule is null )
                {
                    if ( !File.Exists(options.LocalRuleFilePath) && options.LocalRuleFileStream is null )
                    {
                        options.Rule = new List<string>() { "" };
                    }
                    else
                    {
                        folder = await Application.Server.GetFolderAsync($@"/applications/{Application.Name}/{Name}").ConfigureAwait(false);
                        var ruleFile = File.Exists(options.LocalRuleFilePath) ?
                            await folder.UploadFileAsync(path: options.LocalRuleFilePath, overwrite: true, cancellationToken: cancellationToken).ConfigureAwait(false) :
                            await folder.UploadFileAsync(stream: options.LocalRuleFileStream, overwrite: true, cancellationToken: cancellationToken).ConfigureAwait(false);

                        options.Rule = new List<string>() { $@"catalog{ruleFile.FullPath}" };
                    }
                }

                // If the data list is null or empty...
                if ( options.File?.Any() != true )
                {
                    if ( File.Exists(options.LocalDataFilePath) || options.LocalDataFileStream is not null )
                    {
                        folder = await Application.Server.GetFolderAsync($@"/applications/{Application.Name}/{Name}").ConfigureAwait(false);
                        var dataFile = File.Exists(options.LocalDataFilePath) ?
                            await folder.UploadFileAsync(path: options.LocalDataFilePath, overwrite: true, cancellationToken: cancellationToken).ConfigureAwait(false) :
                            await folder.UploadFileAsync(stream: options.LocalDataFileStream, overwrite: true, cancellationToken: cancellationToken).ConfigureAwait(false);

                        options.File = new List<string>() { $@"catalog{dataFile.FullPath}" };
                    }

                    if ( options.Rule is null )
                        throw new FileNotFoundException("Unable to find the data file at the given local path.", options.LocalDataFilePath);
                }

                // Check that options.File OR options.Rule is not null - If there is no data file, there needs to be a rule file.
                if ( options.File?.Any() != true && options.Rule?.Any() != true )
                  throw new Exception($"A server file is required to load data to {Name}.");
                

                // create and execute the Load Data job
                return (await Application.Server.CreateJob(options).ExecuteAsync(cancellationToken).ConfigureAwait(false)).ThrowIfFailed();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to load data to cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Rename( string newName ) => RenameAsync(newName).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task RenameAsync( string newName, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(newName) )
                throw new ArgumentException($"A new name is required to rename an {nameof(EssCube)}.", nameof(newName));

            // The name the server has for the cube is the name the cube takes, so the name is as the server will have it.
            newName = newName.ToServerName(nameof(newName));

            try
            {
                await GetApi<ApplicationsApi>().ApplicationsRenameDatabaseAsync(_application.Name, new CopyRenameBean(from: Name, to: newName), 0, cancellationToken).ConfigureAwait(false);

                // The server has renamed the cube, so this cube is the one of the new name. The server also stops a cube it renames.
                _cube.Name = newName;

                await RefreshStatusAsync(cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to rename cube ""{Name}"" to ""{newName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void SetActiveAlias( string aliasTableName ) => SetActiveAliasAsync(aliasTableName).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task SetActiveAliasAsync( string aliasTableName, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(aliasTableName) )
                throw new ArgumentException("A name is required to set the active alias table of a cube.", nameof(aliasTableName));

            try
            {
                // The server answers with nothing, though the document says it answers with the alias tables.
                await GetApi<ApplicationsApi>().SetActiveAliasAsync(applicationName: Application.Name, databaseName: Name, aliasTableName: aliasTableName, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to set the active alias table of cube ""{Name}"" to ""{aliasTableName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Start() => StartAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task StartAsync( CancellationToken cancellationToken = default ) => PerformOperationAsync(CubeAction.Start, cancellationToken);

        /// <inheritdoc />
        public void Stop() => StopAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task StopAsync( CancellationToken cancellationToken = default ) => PerformOperationAsync(CubeAction.Stop, cancellationToken);

        /// <inheritdoc />
        public void UpdateSettings( IEnumerable<KeyValuePair<string, object>> changes ) => UpdateSettingsAsync(changes).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task UpdateSettingsAsync( IEnumerable<KeyValuePair<string, object>> changes, CancellationToken cancellationToken = default )
        {
            var patch = changes.ToPatch();

            try
            {
                await GetApi<DatabaseSettingsAndStatisticsApi>().DatabaseSettingsStatisticsUpdateSettingsAsync(Application.Name, Name, patch, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to update the settings of cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void UpdateOutlineSettings( IEnumerable<KeyValuePair<string, object>> changes ) => UpdateOutlineSettingsAsync(changes).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task UpdateOutlineSettingsAsync( IEnumerable<KeyValuePair<string, object>> changes, CancellationToken cancellationToken = default )
        {
            var patch = changes.ToPatch();

            try
            {
                var api   = GetApi<DatabaseSettingsAndStatisticsApi>();
                var named = new HashSet<string>(patch.Select(element => element.Path), StringComparer.Ordinal);

                // The server writes the outline's case sensitivity, and an outline of block storage's automatic configuration, back as off in
                // every update that does not set them on, so the update gives the values the outline has for the ones it does not name.
                if ( !named.Contains(CaseSensitiveMembersPath) || !named.Contains(AutoConfigurePath) )
                {
                    if ( await api.DatabaseSettingsStatisticsGetOutlineSettingsAsync(applicationName: Application.Name, databaseName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { General: { } general } )
                        throw new Exception("The server returned no general outline settings.");

                    if ( !named.Contains(CaseSensitiveMembersPath) )
                        patch.Add(new PatchElement(op: ReplaceOperation, path: CaseSensitiveMembersPath, value: general.CaseSensitiveMembers));

                    // The server refuses to change the automatic configuration of an aggregate storage outline, after it has made the other changes.
                    if ( !named.Contains(AutoConfigurePath) && !string.Equals(general.OutlineType, AggregateStorageOutlineType, StringComparison.OrdinalIgnoreCase) )
                        patch.Add(new PatchElement(op: ReplaceOperation, path: AutoConfigurePath, value: general.AutoConfigure));
                }

                await api.DatabaseSettingsStatisticsUpdateOutlineSettingsAsync(Application.Name, Name, patch, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to update the outline settings of cube ""{Name}"". {e.Message}", e);
            }
        }

        #endregion

        #region Internal Methods

        /// <summary>
        /// Runs edit actions on the cube's outline as one batch outline edit.
        /// </summary>
        /// <param name="actions">The edit actions, in order: each an object with one property, named for the action.</param>
        /// <param name="restructureOption">What the restructure the edits need does with the cube's data, or null for the server's default.</param>
        /// <param name="membersToAdd">How many members the actions add, which the server's total is checked against.</param>
        /// <param name="membersToDelete">How many members the actions delete, which the server's total is checked against.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="EssOutlineEditException">Thrown when the server refuses an edit or the whole batch, or skips a member without saying why.</exception>
        internal async Task<EssOutlineEditResult> EditOutlineAsync( IEnumerable<JObject> actions, EssRestructureOption? restructureOption, int membersToAdd, int membersToDelete, CancellationToken cancellationToken )
        {
            var body = new JObject { [@"editActions"] = new JArray(actions) };

            if (restructureOption is { } option)
                body[@"restructOption"] = option.ToBatchRestructureOption();

            BOEOutput output;

            try
            {
                output = await GetApi<BatchOutlineEditingApi>().BatchOutlineEditingExecuteJsonAsync(_application.Name, Name, body, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            catch (Exception e) when (IsBadRequest(e))
            {
                // The server refuses a batch that would leave the outline invalid whole, with a bad request, and applies none of it.
                var refusal = new EssOutlineEditEntry(EssOutlineEditSeverity.Error, number: null, e.Message);

                throw new EssOutlineEditException(e.Message, new EssOutlineEditResult(new[] { refusal }, membersAdded: 0, membersDeleted: 0), e);
            }

            var result = new EssBatchOutlineEditResult(output?.Messages);

            // The server answers a refused edit with success, and says what it refused in its log. A refusal is two entries: the cause,
            // and the edit it stopped. The edits before it are kept, so the result goes with the exception.
            if (result.Errors is { Count: > 0 } errors)
                throw new EssOutlineEditException(string.Join(" ", errors.Select(error => error.ToString())), result);

            // The server skips some edits with a warning, and might skip one without any. Each member it did not add or delete should be
            // explained by a warning, or the caller would take the batch for done.
            foreach (var (name, requested, done) in new[] { (@"added", membersToAdd, result.MembersAdded), (@"deleted", membersToDelete, result.MembersDeleted) })
            {
                if (done is { } count && requested - count - result.Warnings.Count > 0)
                    throw new EssOutlineEditException($@"The server reported {count} of {requested} members {name}, and gave {result.Warnings.Count} warning(s) for the others.", result);
            }

            return result;
        }

        /// <summary>
        /// Runs one smart list edit action on the cube's outline as a batch outline edit.
        /// </summary>
        /// <param name="action">The edit action: an object with one property, named for the action.</param>
        /// <param name="warningsAreFailures">Whether a warning from the server means the action did not take effect.</param>
        /// <param name="cancellationToken" />
        internal async Task EditSmartListsAsync( JObject action, bool warningsAreFailures, CancellationToken cancellationToken )
        {
            var result = await EditOutlineAsync(new[] { action }, restructureOption: null, membersToAdd: 0, membersToDelete: 0, cancellationToken).ConfigureAwait(false);

            if (warningsAreFailures && result.Warnings.FirstOrDefault() is { } warning)
                throw new Exception(warning.ToString());
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// The path of the setting of an outline that configures a block storage outline by itself.
        /// </summary>
        private const string AutoConfigurePath = "/general/autoConfigure";

        /// <summary>
        /// The path of the setting of an outline that makes the names of its members case sensitive.
        /// </summary>
        private const string CaseSensitiveMembersPath = "/general/caseSensitiveMembers";

        /// <summary>
        /// What the server names the type of an aggregate storage outline, where a block storage outline is <c>NORMAL</c>.
        /// </summary>
        private const string AggregateStorageOutlineType = "ASO";

        /// <summary>
        /// The only operation of a JSON patch that the server does to settings.
        /// </summary>
        private const string ReplaceOperation = "replace";

        /// <summary>
        /// Refuses a name of a query tracking file that is empty or has a path in it. The server writes a file in the folder of the cube
        /// for a name, and for <c>../name.txt</c> it wrote the file in the folder of the application.
        /// </summary>
        /// <param name="fileName">The name of the file.</param>
        /// <exception cref="ArgumentException">The name is empty or blank, or has a path separator in it.</exception>
        private static void RequireQueryTrackingFileName( string fileName )
        {
            if ( string.IsNullOrWhiteSpace(fileName) )
                throw new ArgumentException("A file name is required for the query tracking of a cube.", nameof(fileName));

            if ( fileName.IndexOfAny(new[] { '/', '\\' }) >= 0 )
                throw new ArgumentException($@"The file name ""{fileName}"" has a path separator in it. The query tracking file is in the folder of the cube, so give its name and not a path.", nameof(fileName));
        }

        /// <summary />
        private enum CubeAction { Start, Stop }

        /// <summary>
        /// Starts or stops the cube, which the server does before it answers, and then reads the status the server has left it in.
        /// </summary>
        /// <param name="action">The operation to perform.</param>
        /// <param name="cancellationToken" />
        private async Task PerformOperationAsync( CubeAction action, CancellationToken cancellationToken )
        {
            try
            {
                await GetApi<ApplicationsApi>().ApplicationsPerformDbOperationAsync(_application.Name, Name, action.ToString(), 0, cancellationToken).ConfigureAwait(false);

                await RefreshStatusAsync(cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to {action.ToString().ToLowerInvariant()} cube ""{Name}"". {e.Message}", e);
            }
        }

        /// <summary>
        /// Reads the status of the cube from the server. The server does more to a cube's status than the operation that was asked of
        /// it (it stops a cube it renames), so what the operation was is not taken for what the status is. An operation that has
        /// succeeded does not fail because its status could not be read: the status is then not known. A caller who cancels the read is
        /// told so, and the status is not known then either, since it is not what it was before the operation.
        /// </summary>
        /// <param name="cancellationToken" />
        private async Task RefreshStatusAsync( CancellationToken cancellationToken )
        {
            try
            {
                var cube = await GetApi<ApplicationsApi>().ApplicationsGetCubeAsync(_application.Name, Name, 0, cancellationToken).ConfigureAwait(false);

                _cube.Status = cube?.Status;
            }
            catch ( OperationCanceledException )
            {
                _cube.Status = null;

                throw;
            }
            catch ( Exception )
            {
                _cube.Status = null;
            }
        }

        /// <summary>
        /// Returns whether a request failed because the server refused it as a bad request.
        /// </summary>
        /// <param name="exception">The exception the request threw.</param>
        private static bool IsBadRequest( Exception exception )
        {
            while ( exception is not null )
            {
                if ( exception is ApiException { ErrorCode: 400 } ||
                     exception is WebException { Response: WebExceptionRestResponse { StatusCode: HttpStatusCode.BadRequest } } )
                    return true;

                exception = exception.InnerException;
            }

            return false;
        }

        /// <summary>
        /// Returns the exception for an AI request that failed because the endpoint is unavailable. It keeps what the server
        /// said, which tells a missing endpoint from a server that has AI query switched off.
        /// </summary>
        private static NotSupportedException CreateAiQueryNotSupportedException( Exception exception ) =>
            new NotSupportedException($"AI Query is not supported by this Essbase server. {exception?.Message}".TrimEnd(), exception);

        /// <summary>
        /// Returns whether an AI request failed because the endpoint is unavailable.
        /// </summary>
        private static bool IsAiQueryUnsupported( Exception exception )
        {
            while ( exception is not null )
            {
                if ( exception is ApiException { ErrorCode: 404 or 405 } )
                    return true;

                if ( exception is WebException
                     {
                         Response: WebExceptionRestResponse
                         {
                             StatusCode: HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed
                         }
                     } )
                    return true;

                exception = exception.InnerException;
            }

            return false;
        }

        #endregion
    }
}
