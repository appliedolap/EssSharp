using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Threading;
using EssSharp;

namespace EssSharp
{
    /// <summary />
    public interface IEssCube : IEssObject
    {
        /// <summary>
        /// Returns the parent application of the cube.
        /// </summary>
        public IEssApplication Application { get; }

        /// <summary>
        /// Returns the type of the cube.
        /// </summary>
        public EssCubeType CubeType { get; }

        /// <summary>
        /// 
        /// </summary>
        public List<IEssDimension> Dimensions { get; set; }

        /// <summary>
        /// Returns the status of the cube as it was last read from the server. <see cref="Start"/>, <see cref="Stop"/> and
        /// <see cref="Rename(string)"/> read it again. The server can change it in ways this cannot see, such as another caller starting or
        /// stopping the cube or its application, or a copy of the cube, which starts out stopped.
        /// </summary>
        public EssApplicationStatus Status { get; }

        /// <summary>
        /// Adds members to the cube's outline.
        /// </summary>
        /// <param name="members">The members to add, in order. A member can be the parent of one that follows it. None are added when there are none.</param>
        /// <param name="restructureOption">(optional) What restructuring the cube, which an edit may need, does with the cube's data. The data the cube holds is kept when none is given.</param>
        /// <returns>What the backend reported: what it said about the edits, and how many members it added.</returns>
        /// <exception cref="ArgumentException">A member is null, or has a consolidation operator or data storage the backend cannot take. None are added.</exception>
        /// <exception cref="EssOutlineEditException">The backend refused an edit, or the whole batch. Its <see cref="EssOutlineEditException.Result"/> says what was done before it refused, which is nothing when it refused the whole batch. A failure that is not a refusal, such as one to connect or to authenticate, is thrown as the backend reports it.</exception>
        /// <remarks>
        /// A member the outline already has is skipped, and left as it is, with a warning in the result. Adding members that may exist
        /// can be repeated. Where a member goes among its parent's children when it has no previous sibling is not specified: name one
        /// when the order matters.
        /// </remarks>
        public EssOutlineEditResult AddMembers( IEnumerable<EssMemberCreationOptions> members, EssRestructureOption? restructureOption = null );

        /// <summary>
        /// Asynchronously adds members to the cube's outline.
        /// </summary>
        /// <param name="members">The members to add, in order. A member can be the parent of one that follows it. None are added when there are none.</param>
        /// <param name="restructureOption">(optional) What restructuring the cube, which an edit may need, does with the cube's data. The data the cube holds is kept when none is given.</param>
        /// <param name="cancellationToken" />
        /// <returns>What the backend reported: what it said about the edits, and how many members it added.</returns>
        /// <exception cref="ArgumentException">A member is null, or has a consolidation operator or data storage the backend cannot take. None are added.</exception>
        /// <exception cref="EssOutlineEditException">The backend refused an edit, or the whole batch. Its <see cref="EssOutlineEditException.Result"/> says what was done before it refused, which is nothing when it refused the whole batch. A failure that is not a refusal, such as one to connect or to authenticate, is thrown as the backend reports it.</exception>
        /// <remarks>
        /// A member the outline already has is skipped, and left as it is, with a warning in the result. Adding members that may exist
        /// can be repeated. Where a member goes among its parent's children when it has no previous sibling is not specified: name one
        /// when the order matters.
        /// </remarks>
        public Task<EssOutlineEditResult> AddMembersAsync( IEnumerable<EssMemberCreationOptions> members, EssRestructureOption? restructureOption = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// 
        /// </summary>
        /// <param name="options"></param>
        public IEssJob BuildDimensionOnCube( EssJobBuildDimensionOptions options );


        /// <summary>
        /// 
        /// </summary>
        /// <param name="options"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public Task<IEssJob> BuildDimensionOnCubeAsync( EssJobBuildDimensionOptions options, CancellationToken cancellationToken = default );

        /// <summary>
        /// Clears data from a cube.
        /// </summary>
        /// <param name="options"></param>
        public void ClearDataFromCube( EssJobClearDataOptions options = null );

        /// <summary>
        /// Asynchronously clears data from a cube.
        /// </summary>
        /// <param name="options">(optional) Options for clearing data from a cube.</param>
        /// <param name="cancellationToken"></param>
        public Task ClearDataFromCubeAsync( EssJobClearDataOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Clears the AI query conversation history for the given chat profile.
        /// </summary>
        /// <param name="profileName">The AI chat profile name.</param>
        /// <remarks>Requires an Essbase server with AI query configured (Essbase 26ai).</remarks>
        /// <exception cref="ArgumentException">The profile name is empty.</exception>
        /// <exception cref="NotSupportedException">The server does not provide the AI query endpoints (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public void ClearAiQueryConversation( string profileName );

        /// <summary>
        /// Asynchronously clears the AI query conversation history for the given chat profile.
        /// </summary>
        /// <param name="profileName">The AI chat profile name.</param>
        /// <param name="cancellationToken" />
        /// <remarks>Requires an Essbase server with AI query configured (Essbase 26ai).</remarks>
        /// <exception cref="ArgumentException">The profile name is empty.</exception>
        /// <exception cref="NotSupportedException">The server does not provide the AI query endpoints (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public Task ClearAiQueryConversationAsync( string profileName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Copies the cube to a new cube.
        /// </summary>
        /// <param name="copyName">The name of the new cube.</param>
        /// <param name="applicationName">The name of the application to copy the cube to. Null, empty or whitespace copies it to the cube's own application.</param>
        /// <exception cref="System.ArgumentException">The name of the new cube is null, empty or whitespace.</exception>
        /// <remarks>The server refuses to copy a cube of an aggregate storage application, a name the destination application already uses, and an application that does not exist. The server may start a copy by itself a little after it is made, so a copy that is read at once may be stopped or started.</remarks>
        public void Copy( string copyName, string applicationName = null );

        /// <summary>
        /// Asynchronously copies the cube to a new cube.
        /// </summary>
        /// <param name="copyName">The name of the new cube.</param>
        /// <param name="applicationName">The name of the application to copy the cube to. Null, empty or whitespace copies it to the cube's own application.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="System.ArgumentException">The name of the new cube is null, empty or whitespace.</exception>
        /// <remarks>The server refuses to copy a cube of an aggregate storage application, a name the destination application already uses, and an application that does not exist. The server may start a copy by itself a little after it is made, so a copy that is read at once may be stopped or started.</remarks>
        public Task CopyAsync( string copyName, string applicationName = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Create a cube variable.
        /// </summary>
        /// <param name="name">Name of cube variable.</param>
        /// <param name="value">Value to store in the cube variable.</param>
        public IEssCubeVariable CreateCubeVariable( string name, string value );

        /// <summary>
        /// Asynchronously create a cube variable.
        /// </summary>
        /// <param name="name">Name of cube variable.</param>
        /// <param name="value">Value to store in the cube variable.</param>
        /// <param name="cancellationToken"></param>
        public Task<IEssCubeVariable> CreateCubeVariableAsync( string name, string value, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a smart list (text list) in the cube's outline.
        /// </summary>
        /// <param name="name">The name of the smart list.</param>
        /// <param name="entries">The entries of the list: each numeric value and the text displayed for it.</param>
        /// <param name="missingName">The text displayed for a cell that holds no value.</param>
        /// <param name="outOfRangeName">The text displayed for a cell whose value is not an entry of the list.</param>
        /// <remarks>Essbase requires the outline to have typed measures enabled. A name the outline already uses for a smart list is refused.</remarks>
        public IEssSmartList CreateSmartList( string name, IEnumerable<EssSmartListEntry> entries, string missingName, string outOfRangeName );

        /// <summary>
        /// Asynchronously creates a smart list (text list) in the cube's outline.
        /// </summary>
        /// <param name="name">The name of the smart list.</param>
        /// <param name="entries">The entries of the list: each numeric value and the text displayed for it.</param>
        /// <param name="missingName">The text displayed for a cell that holds no value.</param>
        /// <param name="outOfRangeName">The text displayed for a cell whose value is not an entry of the list.</param>
        /// <param name="cancellationToken" />
        /// <remarks>Essbase requires the outline to have typed measures enabled. A name the outline already uses for a smart list is refused.</remarks>
        public Task<IEssSmartList> CreateSmartListAsync( string name, IEnumerable<EssSmartListEntry> entries, string missingName, string outOfRangeName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Lock an object on the server.
        /// </summary>
        /// <param name="lockOptions">Includes file name, and file type</param>
        public IEssLockObject CreateLockObject( EssLockOptions lockOptions );

        /// <summary>
        /// Asynchronously lock an object on the server.
        /// </summary>
        /// <param name="lockOptions">Includes file name, and file type</param>
        /// <param name="cancellationToken"></param>
        public Task<IEssLockObject> CreateLockObjectAsync( EssLockOptions lockOptions, CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a script with the given name (and type <typeparamref name="T"/>) on the cube.
        /// </summary>
        /// <param name="name">The name of the script.</param>
        /// <param name="content">(optional) The content of the new script.</param>
        /// <param name="saveToCube">(optional) Whether to save the new script to the cube or just create it in memory for temporary use.</param>
        /// <remarks>Creates an <see cref="IEssScript"/> of the specific given type <typeparamref name="T"/>.</remarks>
        public T CreateScript<T>( string name, string content = null, bool saveToCube = true ) where T : class, IEssScript;

        /// <summary>
        /// Asynchronously creates a script with the given name (and type <typeparamref name="T"/>) on the cube.
        /// </summary>
        /// <param name="name">The name of the script.</param>
        /// <param name="content">(optional) The content of the new script.</param>
        /// <param name="saveToCube">(optional) Whether to save the new script to the cube or just create it in memory for temporary use.</param>
        /// <param name="cancellationToken"></param>
        /// <remarks>Creates an <see cref="IEssScript"/> of the specific type <typeparamref name="T"/>.</remarks>
        public Task<T> CreateScriptAsync<T>( string name, string content = null, bool saveToCube = true, CancellationToken cancellationToken = default ) where T : class, IEssScript;

        /// <summary>
        /// Deletes the cube from its application.
        /// </summary>
        public void Delete();

        /// <summary>
        /// Asynchronously deletes the cube from its application.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task DeleteAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Deletes members, and their descendants, from the cube's outline.
        /// </summary>
        /// <param name="memberNames">The names of the members to delete. Name only the top-most members to delete. None are deleted when there are none.</param>
        /// <param name="restructureOption">(optional) What restructuring the cube, which an edit may need, does with the cube's data. The data of the members that remain is kept when none is given.</param>
        /// <returns>What the backend reported: what it said about the edits, and how many members it deleted.</returns>
        /// <exception cref="ArgumentException">A name is null or blank, or is the name of a dimension. None are deleted.</exception>
        /// <exception cref="EssOutlineEditException">The backend refused an edit, or the whole batch. Its <see cref="EssOutlineEditException.Result"/> says what was done before it refused, which is nothing when it refused the whole batch. A failure that is not a refusal, such as one to connect or to authenticate, is thrown as the backend reports it.</exception>
        /// <remarks>
        /// Deleting a member deletes its descendants. A dimension cannot be deleted this way: naming one, however it is written, is
        /// refused before anything is changed. A name that differs from a dimension's only in case names the dimension unless the
        /// outline's members are case-sensitive. A member named after one of its ancestors is deleted with the ancestor, so an edit
        /// that deletes it cannot be made. A name given twice is deleted once. Names are compared as they are given.
        /// </remarks>
        public EssOutlineEditResult DeleteMembers( IEnumerable<string> memberNames, EssRestructureOption? restructureOption = null );

        /// <summary>
        /// Asynchronously deletes members, and their descendants, from the cube's outline.
        /// </summary>
        /// <param name="memberNames">The names of the members to delete. Name only the top-most members to delete. None are deleted when there are none.</param>
        /// <param name="restructureOption">(optional) What restructuring the cube, which an edit may need, does with the cube's data. The data of the members that remain is kept when none is given.</param>
        /// <param name="cancellationToken" />
        /// <returns>What the backend reported: what it said about the edits, and how many members it deleted.</returns>
        /// <exception cref="ArgumentException">A name is null or blank, or is the name of a dimension. None are deleted.</exception>
        /// <exception cref="EssOutlineEditException">The backend refused an edit, or the whole batch. Its <see cref="EssOutlineEditException.Result"/> says what was done before it refused, which is nothing when it refused the whole batch. A failure that is not a refusal, such as one to connect or to authenticate, is thrown as the backend reports it.</exception>
        /// <remarks>
        /// Deleting a member deletes its descendants. A dimension cannot be deleted this way: naming one, however it is written, is
        /// refused before anything is changed. A name that differs from a dimension's only in case names the dimension unless the
        /// outline's members are case-sensitive. A member named after one of its ancestors is deleted with the ancestor, so an edit
        /// that deletes it cannot be made. A name given twice is deleted once. Names are compared as they are given.
        /// </remarks>
        public Task<EssOutlineEditResult> DeleteMembersAsync( IEnumerable<string> memberNames, EssRestructureOption? restructureOption = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Executes a report query.
        /// </summary>
        /// <param name="query">Report query to execute.</param>
        /// <param name="preferences">Execution preferences</param>
        public EssQueryReport ExecuteReportQuery( string query, EssQueryPreferences preferences = null );

        /// <summary>
        /// Asynchronously executes a report query.
        /// </summary>
        /// <param name="query">Report query to execute.</param>
        /// <param name="preferences">Execution preferences</param>
        /// <param name="cancellationToken" />
        public Task<EssQueryReport> ExecuteReportQueryAsync( string query, EssQueryPreferences preferences = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Executes an MDX query.
        /// </summary>
        /// <param name="query">Query to execute</param>
        /// <param name="preferences">Execution preferences</param>
        public EssQueryReport ExecuteMdxQuery( string query, EssQueryPreferences preferences = null );

        /// <summary>
        /// Asynchronously executes an MDX query.
        /// </summary>
        /// <param name="query">Query to execute</param>
        /// <param name="preferences">Execution preferences</param>
        /// <param name="cancellationToken"></param>
        public Task<EssQueryReport> ExecuteMdxQueryAsync( string query, EssQueryPreferences preferences = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Generates and executes an MDX query from natural language.
        /// </summary>
        /// <param name="query">The natural-language query.</param>
        /// <param name="profileName">The AI chat profile name.</param>
        /// <param name="options">Options for generating the MDX query.</param>
        /// <returns>An <see cref="EssAiQueryExecutionResult"/> with the generated query and the grid it returned.</returns>
        /// <remarks>Requires an Essbase server with AI query configured (Essbase 26ai). The generated MDX is executed as it is generated, without review, and AI generated MDX can be wrong; use <see cref="GenerateMdxFromNaturalLanguage(string, string, EssAiQueryOptions)"/> when it should be reviewed before it runs.</remarks>
        /// <exception cref="ArgumentException">The query or the profile name is empty.</exception>
        /// <exception cref="NotSupportedException">The server does not provide the AI query endpoints (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        /// <exception cref="Exception">Generating the MDX failed, or the generated MDX failed to run. In the second case the message and <c>Exception.Data["Mdx"]</c> hold the MDX that was run.</exception>
        public EssAiQueryExecutionResult ExecuteNaturalLanguageQuery( string query, string profileName, EssAiQueryOptions options = null );

        /// <summary>
        /// Asynchronously generates and executes an MDX query from natural language.
        /// </summary>
        /// <param name="query">The natural-language query.</param>
        /// <param name="profileName">The AI chat profile name.</param>
        /// <param name="options">Options for generating the MDX query.</param>
        /// <param name="cancellationToken" />
        /// <returns>An <see cref="EssAiQueryExecutionResult"/> with the generated query and the grid it returned.</returns>
        /// <remarks>Requires an Essbase server with AI query configured (Essbase 26ai). The generated MDX is executed as it is generated, without review, and AI generated MDX can be wrong; use <see cref="GenerateMdxFromNaturalLanguage(string, string, EssAiQueryOptions)"/> when it should be reviewed before it runs.</remarks>
        /// <exception cref="ArgumentException">The query or the profile name is empty.</exception>
        /// <exception cref="NotSupportedException">The server does not provide the AI query endpoints (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        /// <exception cref="Exception">Generating the MDX failed, or the generated MDX failed to run. In the second case the message and <c>Exception.Data["Mdx"]</c> hold the MDX that was run.</exception>
        public Task<EssAiQueryExecutionResult> ExecuteNaturalLanguageQueryAsync( string query, string profileName, EssAiQueryOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Executes a script (Calc, MDX, or Report) on a cube.
        /// </summary>
        /// <param name="options"></param>
        public void ExecuteScript( EssJobScriptOptions options );

        /// <summary>
        /// Asynchronously executes a script (Calc, MDX, or Report) on a cube.
        /// </summary>
        /// <param name="options">Options include script name or report script name, and lock for update</param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public Task ExecuteScriptAsync( EssJobScriptOptions options, CancellationToken cancellationToken = default );

        /// <summary>
        /// 
        /// </summary>
        /// <param name="options"></param>
        public Stream ExportToLcm( EssJobExportLcmOptions options = null );

        /// <summary>
        /// 
        /// </summary>
        /// <param name="options"></param>
        /// <param name="cancellationToken"></param>
        public Task<Stream> ExportToLcmAsync( EssJobExportLcmOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Exports the outline of the cube to XML.
        /// </summary>
        /// <param name="options">(optional) The dimensions to export, the alias table to export, and whether to export only member names. The whole outline is exported when none are given.</param>
        /// <returns>A <see cref="Stream"/> of the outline XML.</returns>
        public Stream ExportOutlineToXml( EssOutlineXmlExportOptions options = null );

        /// <summary>
        /// Asynchronously exports the outline of the cube to XML.
        /// </summary>
        /// <param name="options">(optional) The dimensions to export, the alias table to export, and whether to export only member names. The whole outline is exported when none are given.</param>
        /// <param name="cancellationToken"></param>
        /// <returns>A <see cref="Stream"/> of the outline XML.</returns>
        public Task<Stream> ExportOutlineToXmlAsync( EssOutlineXmlExportOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Exports a cube to an excel workbook.
        /// </summary>
        /// <param name="options">Export options including Build method, calc, data, and include member IDs.</param>
        /// <returns></returns>
        public Stream ExportCubeToWorkbook( EssJobExportExcelOptions options = null );

        /// <summary>
        /// Asynchronously exports a cube to an excel workbook.
        /// </summary>
        /// <param name="options">Export options including Build method, calc, data, and include member IDs.</param>
        /// <param name="cancellationToken"></param>
        public Task<Stream> ExportCubeToWorkbookAsync( EssJobExportExcelOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Generates an MDX query from natural language.
        /// </summary>
        /// <param name="query">The natural-language query.</param>
        /// <param name="profileName">The AI chat profile name.</param>
        /// <param name="options">Options for generating the MDX query.</param>
        /// <returns>An <see cref="EssAiQueryResult"/> with the generated MDX and any explanation Essbase gave.</returns>
        /// <remarks>Requires an Essbase server with AI query configured (Essbase 26ai). When <see cref="EssAiQueryOptions.StartNewConversation"/> is set, Essbase starts a conversation under the profile name and does not replace an existing one; clear it with <see cref="ClearAiQueryConversation(string)"/> when it is no longer needed.</remarks>
        /// <exception cref="ArgumentException">The query or the profile name is empty.</exception>
        /// <exception cref="NotSupportedException">The server does not provide the AI query endpoints (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        /// <exception cref="Exception">The request failed, or the response held no MDX. The message says why and includes what the server answered.</exception>
        public EssAiQueryResult GenerateMdxFromNaturalLanguage( string query, string profileName, EssAiQueryOptions options = null );

        /// <summary>
        /// Asynchronously generates an MDX query from natural language.
        /// </summary>
        /// <param name="query">The natural-language query.</param>
        /// <param name="profileName">The AI chat profile name.</param>
        /// <param name="options">Options for generating the MDX query.</param>
        /// <param name="cancellationToken" />
        /// <returns>An <see cref="EssAiQueryResult"/> with the generated MDX and any explanation Essbase gave.</returns>
        /// <remarks>Requires an Essbase server with AI query configured (Essbase 26ai). When <see cref="EssAiQueryOptions.StartNewConversation"/> is set, Essbase starts a conversation under the profile name and does not replace an existing one; clear it with <see cref="ClearAiQueryConversation(string)"/> when it is no longer needed.</remarks>
        /// <exception cref="ArgumentException">The query or the profile name is empty.</exception>
        /// <exception cref="NotSupportedException">The server does not provide the AI query endpoints (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        /// <exception cref="Exception">The request failed, or the response held no MDX. The message says why and includes what the server answered.</exception>
        public Task<EssAiQueryResult> GenerateMdxFromNaturalLanguageAsync( string query, string profileName, EssAiQueryOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the active alias of the cube.
        /// </summary>
        public string GetActiveAlias();

        /// <summary>
        /// Asynchronously returns the active alias of the cube.
        /// </summary>
        /// <param name="cancellationToken"></param>
        public Task<string> GetActiveAliasAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns sample natural-language queries for the cube.
        /// </summary>
        /// <returns>The sample natural-language queries Essbase offers for the cube, which may be none.</returns>
        /// <remarks>Requires an Essbase server with AI query configured (Essbase 26ai).</remarks>
        /// <exception cref="NotSupportedException">The server does not provide the AI query endpoints (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public List<string> GetAiQuerySamples();

        /// <summary>
        /// Asynchronously returns sample natural-language queries for the cube.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>The sample natural-language queries Essbase offers for the cube, which may be none.</returns>
        /// <remarks>Requires an Essbase server with AI query configured (Essbase 26ai).</remarks>
        /// <exception cref="NotSupportedException">The server does not provide the AI query endpoints (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public Task<List<string>> GetAiQuerySamplesAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Starts the job that vectorizes the outline of the cube for the AI features, and waits for it to finish.
        /// </summary>
        /// <returns>The job as it finished, whether it succeeded or not; <see cref="IEssJob.ThrowIfFailed"/> throws when it failed.</returns>
        /// <remarks>The application needs an AI connection; see <see cref="IEssApplication.AssociateAiConnection"/>.</remarks>
        /// <exception cref="Exception">The server refuses the request, or the job cannot be followed.</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public IEssJob VectorizeOutline();

        /// <summary>
        /// Asynchronously starts the job that vectorizes the outline of the cube for the AI features, and waits for it to finish.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>The job as it finished, whether it succeeded or not; <see cref="IEssJob.ThrowIfFailed"/> throws when it failed.</returns>
        /// <remarks>The application needs an AI connection; see <see cref="IEssApplication.AssociateAiConnection"/>.</remarks>
        /// <exception cref="Exception">The server refuses the request, or the job cannot be followed.</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public Task<IEssJob> VectorizeOutlineAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets when the outline of the cube was last vectorized.
        /// </summary>
        /// <returns>The time in UTC, or null when the server holds none, which it answers with -1.</returns>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), for example for an application without an AI connection.</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public DateTime? GetOutlineVectorizationDate();

        /// <summary>
        /// Asynchronously gets when the outline of the cube was last vectorized.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>The time in UTC, or null when the server holds none, which it answers with -1.</returns>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), for example for an application without an AI connection.</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public Task<DateTime?> GetOutlineVectorizationDateAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Runs an N-nearest neighbour search on the cube.
        /// </summary>
        /// <param name="data">The data of the request, sent as it is given: the texts to search for, by dimension name, under the key <c>0</c>, as in
        /// <c>{"0":{"Market":["eastern states"]}}</c>. The server's OpenAPI document gives only the shape; under other keys the server tried fails with HTTP 400.</param>
        /// <param name="responseParam">What the answer gives of a member: <c>MEM_NAME</c> or <c>MEM_ID</c>. The server refuses a value that it does not know (HTTP 400).</param>
        /// <param name="topMatches">How many of the top matches to give.</param>
        /// <param name="aliasTable">The alias table, or null to send none.</param>
        /// <param name="threshold">The threshold, or null to send none, for which the server's default is 1.</param>
        /// <returns>The server's answer, as it sent it. It is JSON that gives, under the same keys as the data, the matches of each text: each with its
        /// <c>KEY</c>, its <c>DIM_NAME</c>, the <c>MEM_NAME</c> or <c>MEM_ID</c> that was asked for, and a <c>SCORE</c> when it was found by meaning. Empty data is answered with an empty object.</returns>
        /// <exception cref="ArgumentNullException">The data is null.</exception>
        /// <exception cref="ArgumentException">The response parameter is null, empty or only white space.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The number of matches is less than 1.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400).</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public string SearchNearestNeighbors( Dictionary<string, Dictionary<string, List<string>>> data, string responseParam, int topMatches = 1, string aliasTable = null, double? threshold = null );

        /// <summary>
        /// Asynchronously runs an N-nearest neighbour search on the cube.
        /// </summary>
        /// <param name="data">The data of the request, sent as it is given: the texts to search for, by dimension name, under the key <c>0</c>, as in
        /// <c>{"0":{"Market":["eastern states"]}}</c>. The server's OpenAPI document gives only the shape; under other keys the server tried fails with HTTP 400.</param>
        /// <param name="responseParam">What the answer gives of a member: <c>MEM_NAME</c> or <c>MEM_ID</c>. The server refuses a value that it does not know (HTTP 400).</param>
        /// <param name="topMatches">How many of the top matches to give.</param>
        /// <param name="aliasTable">The alias table, or null to send none.</param>
        /// <param name="threshold">The threshold, or null to send none, for which the server's default is 1.</param>
        /// <param name="cancellationToken" />
        /// <returns>The server's answer, as it sent it. It is JSON that gives, under the same keys as the data, the matches of each text: each with its
        /// <c>KEY</c>, its <c>DIM_NAME</c>, the <c>MEM_NAME</c> or <c>MEM_ID</c> that was asked for, and a <c>SCORE</c> when it was found by meaning. Empty data is answered with an empty object.</returns>
        /// <exception cref="ArgumentNullException">The data is null.</exception>
        /// <exception cref="ArgumentException">The response parameter is null, empty or only white space.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The number of matches is less than 1.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400).</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public Task<string> SearchNearestNeighborsAsync( Dictionary<string, Dictionary<string, List<string>>> data, string responseParam, int topMatches = 1, string aliasTable = null, double? threshold = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Searches the cube's outline with a question in natural language, by meaning rather than by name.
        /// </summary>
        /// <param name="query">The question in natural language.</param>
        /// <param name="profileName">The AI chat profile name.</param>
        /// <param name="responseParam">What the answer gives of a member: <c>MEM_NAME</c> or <c>MEM_ID</c>.</param>
        /// <param name="startNewConversation">Whether the question starts a new conversation under the profile name (the default), rather than continuing one.</param>
        /// <param name="aliasTable">The alias table, or null to send none.</param>
        /// <returns>The server's answer. The server's OpenAPI document does not describe the answer, so it is returned as the server sent it.</returns>
        /// <remarks>The server asks the chat model of the application's AI connection. A search that starts a conversation makes a chat profile of the profile name, which stays
        /// even when the search fails, and the server refuses to start another under that name until it is deleted with <see cref="ClearAiQueryConversation(string)"/>.
        /// <see cref="IEssServer.Supports(EssFeature)"/> with <see cref="EssFeature.AISemanticSearch"/> tells whether the server offers it.</remarks>
        /// <exception cref="ArgumentException">The query, the profile name or the response parameter is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400).</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public string SemanticSearch( string query, string profileName, string responseParam, bool startNewConversation = true, string aliasTable = null );

        /// <summary>
        /// Asynchronously searches the cube's outline with a question in natural language, by meaning rather than by name.
        /// </summary>
        /// <param name="query">The question in natural language.</param>
        /// <param name="profileName">The AI chat profile name.</param>
        /// <param name="responseParam">What the answer gives of a member: <c>MEM_NAME</c> or <c>MEM_ID</c>.</param>
        /// <param name="startNewConversation">Whether the question starts a new conversation under the profile name (the default), rather than continuing one.</param>
        /// <param name="aliasTable">The alias table, or null to send none.</param>
        /// <param name="cancellationToken" />
        /// <returns>The server's answer. The server's OpenAPI document does not describe the answer, so it is returned as the server sent it.</returns>
        /// <remarks>The server asks the chat model of the application's AI connection. A search that starts a conversation makes a chat profile of the profile name, which stays
        /// even when the search fails, and the server refuses to start another under that name until it is deleted with <see cref="ClearAiQueryConversation(string)"/>.
        /// <see cref="IEssServer.Supports(EssFeature)"/> with <see cref="EssFeature.AISemanticSearch"/> tells whether the server offers it.</remarks>
        /// <exception cref="ArgumentException">The query, the profile name or the response parameter is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400).</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public Task<string> SemanticSearchAsync( string query, string profileName, string responseParam, bool startNewConversation = true, string aliasTable = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Asks AI for a calculation script for the cube that does what the prompt says.
        /// </summary>
        /// <param name="prompt">What the script is to do, in natural language.</param>
        /// <param name="conversationId">The ID of the conversation to continue, or null to send none.</param>
        /// <param name="conversationCount">The <c>conversation_count</c> of the request, which the server's OpenAPI document requires and does not describe.</param>
        /// <returns>The server's answer. The server's OpenAPI document does not describe the answer, so it is returned as the server sent it.</returns>
        /// <remarks>It only asks for a script: it does not save or run one. AI generated scripts can be wrong. <see cref="IEssServer.Supports(EssFeature)"/> with <see cref="EssFeature.AICalcGeneration"/> tells whether the server offers it.</remarks>
        /// <exception cref="ArgumentException">The prompt is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400).</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public string GenerateCalcScriptFromNaturalLanguage( string prompt, string conversationId = null, int conversationCount = 0 );

        /// <summary>
        /// Asynchronously asks AI for a calculation script for the cube that does what the prompt says.
        /// </summary>
        /// <param name="prompt">What the script is to do, in natural language.</param>
        /// <param name="conversationId">The ID of the conversation to continue, or null to send none.</param>
        /// <param name="conversationCount">The <c>conversation_count</c> of the request, which the server's OpenAPI document requires and does not describe.</param>
        /// <param name="cancellationToken" />
        /// <returns>The server's answer. The server's OpenAPI document does not describe the answer, so it is returned as the server sent it.</returns>
        /// <remarks>It only asks for a script: it does not save or run one. AI generated scripts can be wrong. <see cref="IEssServer.Supports(EssFeature)"/> with <see cref="EssFeature.AICalcGeneration"/> tells whether the server offers it.</remarks>
        /// <exception cref="ArgumentException">The prompt is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400).</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public Task<string> GenerateCalcScriptFromNaturalLanguageAsync( string prompt, string conversationId = null, int conversationCount = 0, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the cube's conversations about calculation scripts with AI.
        /// </summary>
        /// <returns>The server's answer, as it sent it: a JSON object that gives, for the ID of each conversation, the prompt that started it, and is empty when there are none.</returns>
        /// <remarks>The server keeps a conversation also for a prompt that it could not make a script for.</remarks>
        /// <exception cref="Exception">The server refuses the request (HTTP 400).</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public string GetAiCalcConversations();

        /// <summary>
        /// Asynchronously gets the cube's conversations about calculation scripts with AI.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>The server's answer, as it sent it: a JSON object that gives, for the ID of each conversation, the prompt that started it, and is empty when there are none.</returns>
        /// <remarks>The server keeps a conversation also for a prompt that it could not make a script for.</remarks>
        /// <exception cref="Exception">The server refuses the request (HTTP 400).</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public Task<string> GetAiCalcConversationsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets a conversation about calculation scripts with AI.
        /// </summary>
        /// <param name="conversationId">The ID of the conversation.</param>
        /// <returns>The server's answer. The server's OpenAPI document does not describe the answer, so it is returned as the server sent it. For an ID that it does not have, and for a conversation with no answer, the server answers an empty JSON object.</returns>
        /// <exception cref="ArgumentException">The ID is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400).</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public string GetAiCalcConversation( string conversationId );

        /// <summary>
        /// Asynchronously gets a conversation about calculation scripts with AI.
        /// </summary>
        /// <param name="conversationId">The ID of the conversation.</param>
        /// <param name="cancellationToken" />
        /// <returns>The server's answer. The server's OpenAPI document does not describe the answer, so it is returned as the server sent it. For an ID that it does not have, and for a conversation with no answer, the server answers an empty JSON object.</returns>
        /// <exception cref="ArgumentException">The ID is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400).</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public Task<string> GetAiCalcConversationAsync( string conversationId, CancellationToken cancellationToken = default );

        /// <summary>
        /// Deletes a conversation about calculation scripts with AI.
        /// </summary>
        /// <param name="conversationId">The ID of the conversation.</param>
        /// <exception cref="ArgumentException">The ID is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), for example an ID that it does not have.</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public void DeleteAiCalcConversation( string conversationId );

        /// <summary>
        /// Asynchronously deletes a conversation about calculation scripts with AI.
        /// </summary>
        /// <param name="conversationId">The ID of the conversation.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException">The ID is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), for example an ID that it does not have.</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public Task DeleteAiCalcConversationAsync( string conversationId, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the cube's conversations with AI.
        /// </summary>
        /// <returns>The server's items, which may be none: an item that is text as it is, and any other as its JSON text.</returns>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), for example when it cannot get an AI connection for the application, or its answer is not a list.</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public List<string> GetAiConversations();

        /// <summary>
        /// Asynchronously gets the cube's conversations with AI.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>The server's items, which may be none: an item that is text as it is, and any other as its JSON text.</returns>
        /// <exception cref="Exception">The server refuses the request (HTTP 400), for example when it cannot get an AI connection for the application, or its answer is not a list.</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public Task<List<string>> GetAiConversationsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the history of the AI query conversation under the given chat profile name.
        /// </summary>
        /// <param name="profileName">The AI chat profile name.</param>
        /// <returns>The server's answer. The server's OpenAPI document does not describe the answer, so it is returned as the server sent it.</returns>
        /// <remarks>A name with no history is answered with an empty text. <see cref="ClearAiQueryConversation(string)"/> deletes the conversation.</remarks>
        /// <exception cref="ArgumentException">The profile name is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400).</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public string GetAiQueryConversationHistory( string profileName );

        /// <summary>
        /// Asynchronously gets the history of the AI query conversation under the given chat profile name.
        /// </summary>
        /// <param name="profileName">The AI chat profile name.</param>
        /// <param name="cancellationToken" />
        /// <returns>The server's answer. The server's OpenAPI document does not describe the answer, so it is returned as the server sent it.</returns>
        /// <remarks>A name with no history is answered with an empty text. <see cref="ClearAiQueryConversation(string)"/> deletes the conversation.</remarks>
        /// <exception cref="ArgumentException">The profile name is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request (HTTP 400).</exception>
        /// <exception cref="NotSupportedException">The server does not provide the endpoint (it answered with HTTP 404 or 405), for example an older Essbase or a deployment without AI.</exception>
        public Task<string> GetAiQueryConversationHistoryAsync( string profileName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns a list of aliases on a cube.
        /// </summary>
        public List<string> GetAliases();

        /// <summary>
        /// Asynchronously returns a list of aliases on a cube.
        /// </summary>
        /// <param name="cancellationToken"></param>
        public Task<List<string>> GetAliasesAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the default grid from a cube.
        /// </summary>
        /// <param name="reset">Reset flag to avoid saved grid layout.</param>
        public IEssGrid GetDefaultGrid( bool reset = true );

        /// <summary>
        /// Asynchronously returns the default grid from a cube
        /// </summary>
        /// <param name="reset">Reset flag to avoid saved grid layout.</param>
        /// <param name="cancellationToken"></param>
        public Task<IEssGrid> GetDefaultGridAsync( bool reset = true, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the list of dimensions.
        /// </summary>
        public List<IEssDimension> GetDimensions();

        /// <summary>
        /// Asynchronously gets the list of dimensions.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<List<IEssDimension>> GetDimensionsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the drillthrough report with the given name.
        /// </summary>
        /// <param name="reportName">The name of the report</param>
        /// <param name="getDetails">(optional) Whether to get the full report specification (or only summary details).</param>
        public IEssDrillthroughReport GetDrillthroughReport( string reportName, bool getDetails = false );

        /// <summary>
        /// Asynchronously gets the drillthrough report with the given name.
        /// </summary>
        /// <param name="reportName">The name of the report.</param> />
        /// <param name="getDetails">(optional) Whether to get the full report specification (or only summary details).</param>
        /// <param name="cancellationToken" />
        public Task<IEssDrillthroughReport> GetDrillthroughReportAsync( string reportName, bool getDetails = false, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the list of drillthrough reports for this cube.
        /// </summary>
        /// <param name="getDetails">(optional) Whether to get the full report specification (or only summary details).</param>
        public List<IEssDrillthroughReport> GetDrillthroughReports( bool getDetails = false );

        /// <summary>
        /// Asynchronously gets the list of drillthrough reports for this cube.
        /// </summary>
        /// <param name="getDetails">(optional) Whether to get the full report specification (or only summary details).</param>
        /// <param name="cancellationToken" />
        public Task<List<IEssDrillthroughReport>> GetDrillthroughReportsAsync( bool getDetails = false, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets a file with the given file name.
        /// </summary>
        /// <param name="fileName">Name of file on the server.</param>
        /// <returns></returns>
        public IEssFile GetFile( string fileName );

        /// <summary>
        /// Asynchronously gets a file with the given file name.
        /// </summary>
        /// <param name="fileName">Name of file on the server.</param>
        /// <param name="cancellationToken"></param>
        public Task<IEssFile> GetFileAsync( string fileName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets a list of all files on a cube.
        /// </summary>
        public List<IEssFile> GetFiles();

        /// <summary>
        /// Asynchronously gets a list of all files on a cube.
        /// </summary>
        /// <param name="cancellationToken"></param>
        public Task<List<IEssFile>> GetFilesAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets a list of all folders on a cube.
        /// </summary>
        public IEssFolder GetFolder();

        /// <summary>
        /// Asynchronously gets a list of all folders on a cube.
        /// </summary>
        /// <param name="cancellationToken"></param>
        public Task<IEssFolder> GetFolderAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// 
        /// </summary>
        /// <param name="grid"></param>
        public IEssGrid GetGrid();

        /// <summary>
        /// 
        /// </summary>
        /// <param name="grid"></param>
        public IEssLayout GetGridLayout( IEssGrid grid );

        /// <summary>
        /// 
        /// </summary>
        /// <param name="grid"></param>
        /// <param name="cancellationToken"></param>
        public Task<IEssLayout> GetGridLayoutAsync( IEssGrid grid, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets a locked object with the given name.
        /// </summary>
        /// <param name="name" />
        public IEssLockObject GetLockedObject( string name );

        /// <summary>
        /// Asynchronously gets a locked object with the given name.
        /// </summary>
        /// <param name="name" />
        /// <param name="cancellationToken" />
        public Task<IEssLockObject> GetLockedObjectAsync( string name, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets a list of locked objects.
        /// </summary>
        public List<IEssLockObject> GetLockedObjects();

        /// <summary>
        /// Gets specified member using provided unique name.
        /// </summary>
        /// <param name="uniqueName"></param>
        /// <param name="fields"></param>
        /// <returns></returns>
        public IEssMember GetMember( string uniqueName, EssMemberFields? fields = null );

        /// <summary>
        /// Asynchronously gets specified member using provided unique name.
        /// </summary>
        /// <param name="uniqueName"></param>
        /// <param name="fields"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public Task<IEssMember> GetMemberAsync( string uniqueName, EssMemberFields? fields = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Attempts to get the specified member by unique name, and returns false if the member cannot be found.
        /// </summary>
        /// <exception cref="Exception">Any exception other than a web exception with a 400 response will be thrown.</exception>
        public (bool result, IEssMember member) TryGetMember( string uniqueName, EssMemberFields? fields = null );

        /// <summary>
        /// Asynchronously attempts to get the specified member by unique name, and returns false if the member cannot be found.
        /// </summary>
        /// <exception cref="Exception">Any exception other than a web exception with a 400 response will be thrown.</exception>
        public Task<(bool result, IEssMember member)> TryGetMemberAsync( string uniqueName, EssMemberFields? fields = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets a list of dimension members.
        /// </summary>
        /// <param name="fields"></param>
        public List<IEssMember> GetDimensionMembers( EssMemberFields? fields = null );

        /// <summary>
        /// Asynchronously gets a list of dimension members.
        /// </summary>
        /// <param name="fields"></param>
        /// <param name="cancellationToken"></param>
        public Task<List<IEssMember>> GetDimensionMembersAsync( EssMemberFields? fields = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// 
        /// </summary>
        /// <param name="parentUniqueName"></param>
        /// <param name="fields"></param>
        /// <param name="limit"></param>
        /// <returns></returns>
        public List<IEssMember> GetMembers( string parentUniqueName = null, EssMemberFields? fields = null, int limit = 50 );

        /// <summary>
        /// 
        /// </summary>
        /// <param name="parentUniqueName"></param>
        /// <param name="fields"></param>
        /// <param name="limit"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public Task<List<IEssMember>> GetMembersAsync( string parentUniqueName = null, EssMemberFields? fields = null, int limit = 50, CancellationToken cancellationToken = default );

        /// <summary>
        /// 
        /// </summary>
        /// <param name="fields"></param>
        /// <returns></returns>
        public List<IEssMember> GetDynamicTimeSeriesMembers( EssMemberFields? fields = null );

        /// <summary>
        /// 
        /// </summary>
        /// <param name="fields"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public Task<List<IEssMember>> GetDynamicTimeSeriesMembersAsync( EssMemberFields? fields = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// 
        /// </summary>
        /// <param name="dimensionName"></param>
        /// <param name="generationNumber"></param>
        /// <param name="fields"></param>
        /// <param name="limit"></param>
        public List<IEssMember> GetMembersByGeneration( string dimensionName, int generationNumber, EssMemberFields? fields = null, int limit = 50 );

        /// <summary>
        /// 
        /// </summary>
        /// <param name="dimensionName"></param>
        /// <param name="generationNumber"></param>
        /// <param name="fields"></param>
        /// <param name="limit"></param>
        /// <param name="cancellationToken"></param>
        public Task<List<IEssMember>> GetMembersByGenerationAsync( string dimensionName, int generationNumber, EssMemberFields? fields = null, int limit = 50, CancellationToken cancellationToken = default );

        /// <summary>
        /// 
        /// </summary>
        /// <param name="dimensionName"></param>
        /// <param name="generationNumber"></param>
        /// <param name="fields"></param>
        /// <param name="limit"></param>
        public List<IEssMember> GetMembersByLevel( string dimensionName, int levelNumber, EssMemberFields? fields = null, int limit = 50 );

        /// <summary>
        /// 
        /// </summary>
        /// <param name="dimensionName"></param>
        /// <param name="generationNumber"></param>
        /// <param name="fields"></param>
        /// <param name="limit"></param>
        /// <param name="cancellationToken"></param>
        public Task<List<IEssMember>> GetMembersByLevelAsync( string dimensionName, int levelNumber, EssMemberFields? fields = null, int limit = 50, CancellationToken cancellationToken = default );

        /// <summary>
        /// 
        /// </summary>
        /// <param name="search"></param>
        /// <param name="isCaseSensitive"></param>
        /// <param name="searchOptions"></param>
        /// <param name="fields"></param>
        /// <param name="limit"></param>
        public List<IEssMember> GetMembersSearched(string search = null, string dimensionName = null, string aliasName = null, bool isCaseSensitive = false, EssMemberSearchType searchType = EssMemberSearchType.search, EssMemberSearchOptions searchOptions = EssMemberSearchOptions.membersOnly, EssMemberFields? fields = null, int limit = 50);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="search"></param>
        /// <param name="isCaseSensitive"></param>
        /// <param name="searchOptions"></param>
        /// <param name="fields"></param>
        /// <param name="limit"></param>
        /// <param name="cancellationToken"></param>
        public Task<List<IEssMember>> GetMembersSearchedAsync(string search = null, string dimensionName = null, string aliasName = null, bool isCaseSensitive = false, EssMemberSearchType searchType = EssMemberSearchType.search, EssMemberSearchOptions searchOptions = EssMemberSearchOptions.membersOnly, EssMemberFields? fields = null, int limit = 50, CancellationToken cancellationToken = default);

        /*
        /// <summary>
        /// 
        /// </summary>
        /// <param name="keyword"></param>
        /// <param name="fields"></param>
        /// <param name="limit"></param>
        public List<IEssMember> GetMembersSearched( string keyword, bool matchWholeWord = false, EssMemberFields? fields = null, int limit = 50 );

        /// <summary>
        /// 
        /// </summary>
        /// <param name="keyword"></param>
        /// <param name="fields"></param>
        /// <param name="limit"></param>
        /// <param name="cancellationTokenn"></param>
        public Task<List<IEssMember>> GetMembersSearchedAsync( string keyword, bool matchWholeWord = false, EssMemberFields? fields = null, int limit = 50, CancellationToken cancellationTokenn = default );
        */

        /// <summary>
        /// Asynchronously gets a list of locked objects.
        /// </summary>
        /// <param name="cancellationToken"></param>
        public Task<List<IEssLockObject>> GetLockedObjectsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets a list of locked blocks on a cube.
        /// </summary>
        public List<IEssLockBlock> GetLockedBlocks();

        /// <summary>
        /// Asynchronously gets a list of locked blocks on a cube.
        /// </summary>
        /// <param name="cancellationToken"></param>
        public Task<List<IEssLockBlock>> GetLockedBlocksAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the settings of the cube's outline that decide how its members are named.
        /// </summary>
        public EssOutlineSettings GetOutlineSettings();

        /// <summary>
        /// Asynchronously gets the settings of the cube's outline that decide how its members are named.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<EssOutlineSettings> GetOutlineSettingsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Unlocks an object or block of type <typeparamref name="T"/>.
        /// </summary>
        /// <param name="lockedList">List of locked objects or blocks to unlock.</param>
        public void Unlock<T>( List<T> lockedList ) where T : class, IEssLock;

        /// <summary>
        /// Asynchronously unlocks an object or block of type <typeparamref name="T"/>.
        /// </summary>
        /// <param name="lockedList">List of locked objects or blocks to unlock.</param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public Task UnlockAsync<T>( List<T> lockedList, CancellationToken cancellationToken = default ) where T : class, IEssLock;

        /// <summary>
        /// Gets the script with the given name (and type <typeparamref name="T"/>) from the cube.
        /// </summary>
        /// <param name="scriptName">The name of the script.</param>
        /// <param name="getContent">Whether to get the full script, including content, or only summary details.</param>
        /// <remarks>Returns an <see cref="IEssScript"/> of the specific given type <typeparamref name="T"/>.</remarks>
        public T GetScript<T>( string scriptName, bool getContent = false ) where T : class, IEssScript;

        /// <summary>
        /// Asynchronously gets the script with the given name (and type <typeparamref name="T"/>) from the cube.
        /// </summary>
        /// <param name="scriptName">The name of the script.</param>
        /// <param name="getContent">Whether to get the full script, including content, or only summary details.</param>
        /// <param name="cancellationToken" />
        /// <remarks>Returns an <see cref="IEssScript"/> of the specific given type <typeparamref name="T"/>.</remarks>
        public Task<T> GetScriptAsync<T>( string scriptName, bool getContent = false, CancellationToken cancellationToken = default ) where T : class, IEssScript;

        /// <summary>
        /// Gets the list of scripts with the given type <typeparamref name="T"/> from the cube.
        /// </summary>
        /// <param name="getContent">Whether to get the full scripts, including content, or only summary details.</param>
        /// <remarks>Returns a list of <see cref="IEssScript"/> objects of the specific given type <typeparamref name="T"/>.</remarks>
        public List<T> GetScripts<T>( bool getContent = false ) where T : class, IEssScript;

        /// <summary>
        /// Asynchronously gets the list of scripts with the given type <typeparamref name="T"/> from the cube.
        /// </summary>
        /// <param name="getContent">Whether to get the full scripts, including content, or only summary details.</param>
        /// <param name="cancellationToken" />
        /// <remarks>Returns a list of <see cref="IEssScript"/> objects of the specific given type <typeparamref name="T"/>.</remarks>
        public Task<List<T>> GetScriptsAsync<T>( bool getContent = false, CancellationToken cancellationToken = default ) where T : class, IEssScript;

        /// <summary>
        /// Gets the smart list (text list) of the given name from the cube's outline.
        /// </summary>
        /// <param name="smartListName">The name of the smart list.</param>
        public IEssSmartList GetSmartList( string smartListName );

        /// <summary>
        /// Asynchronously gets the smart list (text list) of the given name from the cube's outline.
        /// </summary>
        /// <param name="smartListName">The name of the smart list.</param>
        /// <param name="cancellationToken" />
        public Task<IEssSmartList> GetSmartListAsync( string smartListName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the smart lists (text lists) of the cube's outline.
        /// </summary>
        public List<IEssSmartList> GetSmartLists();

        /// <summary>
        /// Asynchronously gets the smart lists (text lists) of the cube's outline.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<List<IEssSmartList>> GetSmartListsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the cube-scoped variable of the given name. A variable of the cube's application or of the server is not found here.
        /// </summary>
        /// <param name="name">The name of the variable. The server matches it without regard to case.</param>
        /// <exception cref="System.ArgumentException">The name is null, empty or whitespace.</exception>
        /// <remarks>The server answers HTTP 400, rather than 404, for a variable that does not exist, and this throws.</remarks>
        /// <returns>The variable of the name, at the scope of the cube.</returns>
        public IEssCubeVariable GetVariable( string name );

        /// <summary>
        /// Asynchronously gets the cube-scoped variable of the given name. A variable of the cube's application or of the server is not found here.
        /// </summary>
        /// <param name="name">The name of the variable. The server matches it without regard to case.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="System.ArgumentException">The name is null, empty or whitespace.</exception>
        /// <remarks>The server answers HTTP 400, rather than 404, for a variable that does not exist, and this throws.</remarks>
        /// <returns>The variable of the name, at the scope of the cube.</returns>
        public Task<IEssCubeVariable> GetVariableAsync( string name, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the list of cube-scoped variables available to the connected user.
        /// </summary>
        public List<IEssCubeVariable> GetVariables();

        /// <summary>
        /// Asynchronously gets the list of cube-scoped variables available to the connected user.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<List<IEssCubeVariable>> GetVariablesAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns true if this cube has scenarios are enabled, else false
        /// </summary>
        public bool IsScenariosEnabled();

        /// <summary>
        /// Asynchronously returns true if this cube has scenarios are enabled, else false
        /// </summary>
        public Task<bool> IsScenariosEnabledAsync();

        /// <summary>
        /// Loads data to a cube from a file on the Server.
        /// </summary>
        /// <param name="options">Options for loading data, includes data file, rule file, and whether to abort on error</param>
        public IEssJob LoadDataToCube( EssJobLoadDataOptions options );

        /// <summary>
        /// Asynchronously loads data to a cube from a file on the Server.
        /// </summary>
        /// <param name="options">Options for loading data, includes data file, rule file, and whether to abort on error</param>
        /// <param name="cancellationToken"></param>
        public Task<IEssJob> LoadDataToCubeAsync( EssJobLoadDataOptions options, CancellationToken cancellationToken = default );

        /// <summary>
        /// Renames the cube. The cube then has the new name.
        /// </summary>
        /// <param name="newName">The new name of the cube.</param>
        /// <exception cref="System.ArgumentException">The new name is null, empty, or has nothing but whitespace and control characters.</exception>
        /// <remarks>
        /// The server refuses a name that the application already uses for a cube, without regard to case, and a name with a space inside it.
        /// It drops the space, and every control character before it in the ASCII table, from both ends of a name, and the cube takes the name without them. It refuses a control character inside a name. The server stops a cube it renames, and starts the cube's
        /// application if that was stopped, so the cube reads its <see cref="Status"/> again; an application object already held does not see an
        /// application started in this way until it is read again.
        /// </remarks>
        public void Rename( string newName );

        /// <summary>
        /// Asynchronously renames the cube. The cube then has the new name.
        /// </summary>
        /// <param name="newName">The new name of the cube.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="System.ArgumentException">The new name is null, empty, or has nothing but whitespace and control characters.</exception>
        /// <remarks>
        /// The server refuses a name that the application already uses for a cube, without regard to case, and a name with a space inside it.
        /// It drops the space, and every control character before it in the ASCII table, from both ends of a name, and the cube takes the name without them. It refuses a control character inside a name. The server stops a cube it renames, and starts the cube's
        /// application if that was stopped, so the cube reads its <see cref="Status"/> again; an application object already held does not see an
        /// application started in this way until it is read again.
        /// </remarks>
        public Task RenameAsync( string newName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Starts the cube. This starts the cube's application too, if it is stopped, which an application object already held does not see until it is read again.
        /// </summary>
        public void Start();

        /// <summary>
        /// Asynchronously starts the cube. This starts the cube's application too, if it is stopped, which an application object already held does not see until it is read again.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task StartAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Stops the cube.
        /// </summary>
        public void Stop();

        /// <summary>
        /// Asynchronously stops the cube.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task StopAsync( CancellationToken cancellationToken = default );
    }

    /// <summary>
    /// Fluent extensions for <see cref="EssSharp" />.
    /// </summary>
    public static partial class FluentExtensions
    {
        /// <summary>
        /// Asynchronously clears the AI query conversation history for the given chat profile.
        /// </summary>
        /// <param name="cubeTask" />
        /// <param name="profileName">The AI chat profile name.</param>
        /// <param name="cancellationToken" />
        public static async Task ClearAiQueryConversationAsync( this Task<IEssCube> cubeTask, string profileName, CancellationToken cancellationToken = default ) =>
            await (await cubeTask.ConfigureAwait(false)).ClearAiQueryConversationAsync(profileName, cancellationToken).ConfigureAwait(false);

        /// <summary>
        /// Asynchronously creates a script with the given name (and type <typeparamref name="T"/>) on the cube.
        /// </summary>
        /// <param name="cubeTask" />
        /// <param name="name">The name of the script.</param>
        /// <param name="content">(optional) The content of the new script.</param>
        /// <param name="saveToCube">(optional) Whether to save the new script to the cube or just create it in memory for temporary use.</param>
        /// <param name="cancellationToken" />
        /// <remarks>Creates an <see cref="IEssScript"/> of the specific type <typeparamref name="T"/>.</remarks>
        public static async Task<T> CreateScriptAsync<T>( this Task<IEssCube> cubeTask, string name, string content = null, bool saveToCube = true, CancellationToken cancellationToken = default ) where T : class, IEssScript =>
            await (await cubeTask.ConfigureAwait(false)).CreateScriptAsync<T>(name, content, saveToCube, cancellationToken).ConfigureAwait(false);

        /// <summary>
        /// Asynchronously generates and executes an MDX query from natural language.
        /// </summary>
        /// <param name="cubeTask" />
        /// <param name="query">The natural-language query.</param>
        /// <param name="profileName">The AI chat profile name.</param>
        /// <param name="options">Options for generating the MDX query.</param>
        /// <param name="cancellationToken" />
        public static async Task<EssAiQueryExecutionResult> ExecuteNaturalLanguageQueryAsync( this Task<IEssCube> cubeTask, string query, string profileName, EssAiQueryOptions options = null, CancellationToken cancellationToken = default ) =>
            await (await cubeTask.ConfigureAwait(false)).ExecuteNaturalLanguageQueryAsync(query, profileName, options, cancellationToken).ConfigureAwait(false);

        /// <summary>
        /// Asynchronously generates an MDX query from natural language.
        /// </summary>
        /// <param name="cubeTask" />
        /// <param name="query">The natural-language query.</param>
        /// <param name="profileName">The AI chat profile name.</param>
        /// <param name="options">Options for generating the MDX query.</param>
        /// <param name="cancellationToken" />
        public static async Task<EssAiQueryResult> GenerateMdxFromNaturalLanguageAsync( this Task<IEssCube> cubeTask, string query, string profileName, EssAiQueryOptions options = null, CancellationToken cancellationToken = default ) =>
            await (await cubeTask.ConfigureAwait(false)).GenerateMdxFromNaturalLanguageAsync(query, profileName, options, cancellationToken).ConfigureAwait(false);

        /// <summary>
        /// Asynchronously returns sample natural-language queries for the cube.
        /// </summary>
        /// <param name="cubeTask" />
        /// <param name="cancellationToken" />
        public static async Task<List<string>> GetAiQuerySamplesAsync( this Task<IEssCube> cubeTask, CancellationToken cancellationToken = default ) =>
            await (await cubeTask.ConfigureAwait(false)).GetAiQuerySamplesAsync(cancellationToken).ConfigureAwait(false);

        /// <summary>
        /// Asynchronously gets the drillthrough report with the given name.
        /// </summary>
        /// <param name="cubeTask" />
        /// <param name="reportName">The name of the report.</param>
        /// <param name="getDetails">(optional) Whether to get the full report specification (or only summary details).</param>
        /// <param name="cancellationToken" />
        public static async Task<IEssDrillthroughReport> GetDrillthroughReportAsync( this Task<IEssCube> cubeTask, string reportName, bool getDetails = false, CancellationToken cancellationToken = default ) =>
            await (await cubeTask.ConfigureAwait(false)).GetDrillthroughReportAsync(reportName, getDetails, cancellationToken).ConfigureAwait(false);

        /// <summary>
        /// Asynchronously gets the list of drillthrough reports.
        /// </summary>
        /// <param name="cubeTask" />
        /// <param name="getDetails">(optional) Whether to get the full report specification (or only summary details).</param>
        /// <param name="cancellationToken" />
        public static async Task<List<IEssDrillthroughReport>> GetDrillthroughReportsAsync( this Task<IEssCube> cubeTask, bool getDetails = false, CancellationToken cancellationToken = default ) =>
            await (await cubeTask.ConfigureAwait(false)).GetDrillthroughReportsAsync(getDetails, cancellationToken).ConfigureAwait(false);

        /// <summary>
        /// Asynchronously gets the locked object with the given name.
        /// </summary>
        /// <param name="cubeTask" />
        /// <param name="name" />
        /// <param name="cancellationToken" />
        public static async Task<IEssLockObject> GetLockedObjectAsync( this Task<IEssCube> cubeTask, string name, CancellationToken cancellationToken = default ) =>
            await (await cubeTask.ConfigureAwait(false)).GetLockedObjectAsync(name, cancellationToken).ConfigureAwait(false);

        /// <summary>
        /// Asynchronously gets the script with the given name (and type <typeparamref name="T"/>) from the cube.
        /// </summary>
        /// <param name="cubeTask" />
        /// <param name="scriptName">The name of the script.</param>
        /// <param name="getContent">Whether to get the full script, including content, or only summary details.</param>
        /// <param name="cancellationToken" />
        /// <remarks>Returns an <see cref="IEssScript"/> of the specific given type <typeparamref name="T"/>.</remarks>
        public static async Task<T> GetScriptAsync<T>( this Task<IEssCube> cubeTask, string scriptName, bool getContent = false, CancellationToken cancellationToken = default ) where T : class, IEssScript =>
            await (await cubeTask.ConfigureAwait(false)).GetScriptAsync<T>(scriptName, getContent, cancellationToken).ConfigureAwait(false);
    }
}
