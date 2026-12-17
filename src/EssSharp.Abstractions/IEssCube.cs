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
        /// Exports the query tracking data of an aggregate storage cube to a text file in the cube's folder on the server.
        /// </summary>
        /// <param name="fileName">The name of the file to write in the folder of the cube on the server. It is a name, not a path.</param>
        /// <exception cref="ArgumentException">The name is null, empty or blank, or has a path separator (<c>/</c> or <c>\</c>) in it.</exception>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or one that is not an aggregate storage cube or does not track queries. The message has the server's message in it.</exception>
        /// <remarks>
        /// Essbase chooses the aggregate views to materialize from the queries it has tracked, and does not keep them when the cube is refreshed or
        /// restarted. They can be exported before, and <see cref="ImportQueryTracking"/> imports them after.
        /// <list type="bullet">
        /// <item>Only an aggregate storage cube tracks queries. The server refuses a block storage cube with <c>MaxL requires an aggregate storage
        /// application for this operation</c>, and a cube whose query tracking is off (see <see cref="EssCubeGeneralSettings.QueryTracking"/>) with
        /// <c>Query tracking is not enabled or no queries were executed since the last reset of the tracking data</c>.</item>
        /// <item>The server writes the file in the folder of the cube, and replaces a file of that name without saying so. A cube that has tracked no
        /// query is exported to a file that has nothing in it, which <see cref="ImportQueryTracking"/> refuses.</item>
        /// <item>The server takes a name with a path in it, and wrote a file in the folder of the application for the name <c>../name.txt</c>. A name
        /// that has a path separator in it is refused here.</item>
        /// </list>
        /// </remarks>
        public void ExportQueryTracking( string fileName );

        /// <summary>
        /// Asynchronously exports the query tracking data of an aggregate storage cube to a text file in the cube's folder on the server.
        /// </summary>
        /// <param name="fileName">The name of the file to write in the folder of the cube on the server. It is a name, not a path.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException">The name is null, empty or blank, or has a path separator (<c>/</c> or <c>\</c>) in it.</exception>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or one that is not an aggregate storage cube or does not track queries. The message has the server's message in it.</exception>
        /// <remarks>
        /// Essbase chooses the aggregate views to materialize from the queries it has tracked, and does not keep them when the cube is refreshed or
        /// restarted. They can be exported before, and <see cref="ImportQueryTracking"/> imports them after.
        /// <list type="bullet">
        /// <item>Only an aggregate storage cube tracks queries. The server refuses a block storage cube with <c>MaxL requires an aggregate storage
        /// application for this operation</c>, and a cube whose query tracking is off (see <see cref="EssCubeGeneralSettings.QueryTracking"/>) with
        /// <c>Query tracking is not enabled or no queries were executed since the last reset of the tracking data</c>.</item>
        /// <item>The server writes the file in the folder of the cube, and replaces a file of that name without saying so. A cube that has tracked no
        /// query is exported to a file that has nothing in it, which <see cref="ImportQueryTracking"/> refuses.</item>
        /// <item>The server takes a name with a path in it, and wrote a file in the folder of the application for the name <c>../name.txt</c>. A name
        /// that has a path separator in it is refused here.</item>
        /// </list>
        /// </remarks>
        public Task ExportQueryTrackingAsync( string fileName, CancellationToken cancellationToken = default );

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
        /// Gets the retrieval buffer sizes of the cube.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no buffer settings.</exception>
        /// <remarks>
        /// Both storage types have them.
        /// </remarks>
        /// <returns>The sizes of the cube's retrieval buffers.</returns>
        public EssCubeBufferSettings GetBufferSettings();

        /// <summary>
        /// Asynchronously gets the retrieval buffer sizes of the cube.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no buffer settings.</exception>
        /// <remarks>
        /// Both storage types have them.
        /// </remarks>
        /// <returns>The sizes of the cube's retrieval buffers.</returns>
        public Task<EssCubeBufferSettings> GetBufferSettingsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the caches of the cube, each as the cube is set to use it and as it is using it now.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no cache settings.</exception>
        /// <remarks>
        /// Only a block storage cube has caches: the server refuses an aggregate storage cube with <c>Caches settings are available
        /// only for BSO cube</c>, which this throws.
        /// The server answers for a cube whose application is stopped. It then reports the index cache that the cube is using now as
        /// 0, where it reports the cube's setting while the application is started.
        /// </remarks>
        /// <returns>The cube's caches.</returns>
        public EssCubeCacheSettings GetCacheSettings();

        /// <summary>
        /// Asynchronously gets the caches of the cube, each as the cube is set to use it and as it is using it now.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no cache settings.</exception>
        /// <remarks>
        /// Only a block storage cube has caches: the server refuses an aggregate storage cube with <c>Caches settings are available
        /// only for BSO cube</c>, which this throws.
        /// The server answers for a cube whose application is stopped. It then reports the index cache that the cube is using now as
        /// 0, where it reports the cube's setting while the application is started.
        /// </remarks>
        /// <returns>The cube's caches.</returns>
        public Task<EssCubeCacheSettings> GetCacheSettingsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets how the cube calculates.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no calculation settings.</exception>
        /// <remarks>
        /// Only a block storage cube has calculation settings: the server refuses an aggregate storage cube with <c>Calculation
        /// settings are available only for BSO cube</c>, which this throws.
        /// </remarks>
        /// <returns>How the cube calculates.</returns>
        public EssCubeCalculationSettings GetCalculationSettings();

        /// <summary>
        /// Asynchronously gets how the cube calculates.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no calculation settings.</exception>
        /// <remarks>
        /// Only a block storage cube has calculation settings: the server refuses an aggregate storage cube with <c>Calculation
        /// settings are available only for BSO cube</c>, which this throws.
        /// </remarks>
        /// <returns>How the cube calculates.</returns>
        public Task<EssCubeCalculationSettings> GetCalculationSettingsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the compression information of the cube, which the server computes in a job.
        /// </summary>
        /// <param name="fetch">(optional) True to have the server start the job that computes the information, false to get what it has computed.</param>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no compression information.</exception>
        /// <remarks>
        /// Only an aggregate storage cube has compression information: the server refuses a block storage cube with <c>Compression
        /// settings are available only for ASO cube</c>, which this throws.
        /// The server computes the information in a job. With <paramref name="fetch"/> true it starts the job and answers only a
        /// message, such as <c>Compression information job 14 is in progress.</c>; the information is what a call without it returns
        /// once the job has completed. A call before then, or for a cube that never had the job, returns no dimensions.
        /// </remarks>
        /// <returns>The compression information of each of the cube's dimensions, or the server's message about the job that it started.</returns>
        public EssCubeCompressionInfo GetCompressionInfo( bool fetch = false );

        /// <summary>
        /// Asynchronously gets the compression information of the cube, which the server computes in a job.
        /// </summary>
        /// <param name="fetch">(optional) True to have the server start the job that computes the information, false to get what it has computed.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no compression information.</exception>
        /// <remarks>
        /// Only an aggregate storage cube has compression information: the server refuses a block storage cube with <c>Compression
        /// settings are available only for ASO cube</c>, which this throws.
        /// The server computes the information in a job. With <paramref name="fetch"/> true it starts the job and answers only a
        /// message, such as <c>Compression information job 14 is in progress.</c>; the information is what a call without it returns
        /// once the job has completed. A call before then, or for a cube that never had the job, returns no dimensions.
        /// </remarks>
        /// <returns>The compression information of each of the cube's dimensions, or the server's message about the job that it started.</returns>
        public Task<EssCubeCompressionInfo> GetCompressionInfoAsync( bool fetch = false, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the compression of each dimension of the cube.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no compression settings.</exception>
        /// <remarks>
        /// Only an aggregate storage cube has compression settings: the server refuses a block storage cube with <c>Compression
        /// settings are available only for ASO cube</c>, which this throws.
        /// </remarks>
        /// <returns>The compression of each of the cube's dimensions, which is empty when the server lists none.</returns>
        public List<EssCubeCompressionSettings> GetCompressionSettings();

        /// <summary>
        /// Asynchronously gets the compression of each dimension of the cube.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no compression settings.</exception>
        /// <remarks>
        /// Only an aggregate storage cube has compression settings: the server refuses a block storage cube with <c>Compression
        /// settings are available only for ASO cube</c>, which this throws.
        /// </remarks>
        /// <returns>The compression of each of the cube's dimensions, which is empty when the server lists none.</returns>
        public Task<List<EssCubeCompressionSettings>> GetCompressionSettingsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the settings of the cube's outline that decide how its attribute dimensions are named and calculated.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no outline attribute settings.</exception>
        /// <remarks>
        /// An aggregate storage cube answers without its count, minimum, maximum and average members, which are then null.
        /// The server answers the same for a cube whose application is stopped.
        /// </remarks>
        /// <returns>The settings of the outline's attribute dimensions.</returns>
        public EssOutlineAttributeSettings GetOutlineAttributeSettings();

        /// <summary>
        /// Asynchronously gets the settings of the cube's outline that decide how its attribute dimensions are named and calculated.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no outline attribute settings.</exception>
        /// <remarks>
        /// An aggregate storage cube answers without its count, minimum, maximum and average members, which are then null.
        /// The server answers the same for a cube whose application is stopped.
        /// </remarks>
        /// <returns>The settings of the outline's attribute dimensions.</returns>
        public Task<EssOutlineAttributeSettings> GetOutlineAttributeSettingsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the formats that the cube's outline can write a date in.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no outline date formats.</exception>
        /// <remarks>
        /// The server answers the same for both storage types.
        /// </remarks>
        /// <returns>The date formats, each with the date of the request written in it.</returns>
        public List<EssOutlineDateFormat> GetOutlineDateFormats();

        /// <summary>
        /// Asynchronously gets the formats that the cube's outline can write a date in.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no outline date formats.</exception>
        /// <remarks>
        /// The server answers the same for both storage types.
        /// </remarks>
        /// <returns>The date formats, each with the date of the request written in it.</returns>
        public Task<List<EssOutlineDateFormat>> GetOutlineDateFormatsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets how the cube has been running.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no runtime statistics.</exception>
        /// <remarks>
        /// The server answers for a cube whose application is stopped.
        /// </remarks>
        /// <returns>How the cube has been running.</returns>
        public EssCubeRuntimeStatistics GetRuntimeStatistics();

        /// <summary>
        /// Asynchronously gets how the cube has been running.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no runtime statistics.</exception>
        /// <remarks>
        /// The server answers for a cube whose application is stopped.
        /// </remarks>
        /// <returns>How the cube has been running.</returns>
        public Task<EssCubeRuntimeStatistics> GetRuntimeStatisticsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the settings of the cube.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no general settings.</exception>
        /// <remarks>
        /// Asks the server for every group of settings at once. A cube has the groups of its storage type, and the server leaves out
        /// the others, which are then null.
        /// The server answers the same for a cube whose application is stopped.
        /// </remarks>
        /// <returns>The settings of the cube, each group of them that its storage type has.</returns>
        public EssCubeSettings GetSettings();

        /// <summary>
        /// Asynchronously gets the settings of the cube.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no general settings.</exception>
        /// <remarks>
        /// Asks the server for every group of settings at once. A cube has the groups of its storage type, and the server leaves out
        /// the others, which are then null.
        /// The server answers the same for a cube whose application is stopped.
        /// </remarks>
        /// <returns>The settings of the cube, each group of them that its storage type has.</returns>
        public Task<EssCubeSettings> GetSettingsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets how the cube is started.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no startup settings.</exception>
        /// <remarks>
        /// Only a block storage cube has startup settings: the server refuses an aggregate storage cube with <c>Startup settings are
        /// available only for BSO cube</c>, which this throws.
        /// </remarks>
        /// <returns>How the cube is started.</returns>
        public EssCubeStartupSettings GetStartupSettings();

        /// <summary>
        /// Asynchronously gets how the cube is started.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no startup settings.</exception>
        /// <remarks>
        /// Only a block storage cube has startup settings: the server refuses an aggregate storage cube with <c>Startup settings are
        /// available only for BSO cube</c>, which this throws.
        /// </remarks>
        /// <returns>How the cube is started.</returns>
        public Task<EssCubeStartupSettings> GetStartupSettingsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the statistics of the cube.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no general statistics.</exception>
        /// <remarks>
        /// Asks the server for every group of statistics at once.
        /// The server answers for a cube that is stopped, with a load status of <c>Not loaded</c>, and for a cube whose application is stopped.
        /// </remarks>
        /// <returns>The general, storage and runtime statistics of the cube.</returns>
        public EssCubeStatistics GetStatistics();

        /// <summary>
        /// Asynchronously gets the statistics of the cube.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no general statistics.</exception>
        /// <remarks>
        /// Asks the server for every group of statistics at once.
        /// The server answers for a cube that is stopped, with a load status of <c>Not loaded</c>, and for a cube whose application is stopped.
        /// </remarks>
        /// <returns>The general, storage and runtime statistics of the cube.</returns>
        public Task<EssCubeStatistics> GetStatisticsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets how the cube stores its data.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no storage statistics.</exception>
        /// <remarks>
        /// The server answers for both storage types. An aggregate storage cube lists its dimensions and a block storage cube does
        /// not, and the values that belong to the other storage type are zero.
        /// </remarks>
        /// <returns>How the cube stores its data.</returns>
        public EssCubeStorageStatistics GetStorageStatistics();

        /// <summary>
        /// Asynchronously gets how the cube stores its data.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no storage statistics.</exception>
        /// <remarks>
        /// The server answers for both storage types. An aggregate storage cube lists its dimensions and a block storage cube does
        /// not, and the values that belong to the other storage type are zero.
        /// </remarks>
        /// <returns>How the cube stores its data.</returns>
        public Task<EssCubeStorageStatistics> GetStorageStatisticsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets how the cube handles transactions.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no transaction settings.</exception>
        /// <remarks>
        /// Only a block storage cube has transaction settings: the server refuses an aggregate storage cube with <c>Transactions
        /// settings are available only for BSO cube</c>, which this throws.
        /// </remarks>
        /// <returns>How the cube handles transactions.</returns>
        public EssCubeTransactionSettings GetTransactionSettings();

        /// <summary>
        /// Asynchronously gets how the cube handles transactions.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or its answer has no transaction settings.</exception>
        /// <remarks>
        /// Only a block storage cube has transaction settings: the server refuses an aggregate storage cube with <c>Transactions
        /// settings are available only for BSO cube</c>, which this throws.
        /// </remarks>
        /// <returns>How the cube handles transactions.</returns>
        public Task<EssCubeTransactionSettings> GetTransactionSettingsAsync( CancellationToken cancellationToken = default );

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
        /// Imports the query tracking data of an aggregate storage cube from a text file in the cube's folder on the server.
        /// </summary>
        /// <param name="fileName">The name of the file in the folder of the cube on the server, such as one that <see cref="ExportQueryTracking"/> wrote. It is a name, not a path.</param>
        /// <exception cref="ArgumentException">The name is null, empty or blank, or has a path separator (<c>/</c> or <c>\</c>) in it.</exception>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or one that is not an aggregate storage cube or does not track queries. The message has the server's message in it.</exception>
        /// <remarks>
        /// Essbase chooses the aggregate views to materialize from the queries it has tracked, and does not keep them when the cube is refreshed or
        /// restarted. <see cref="ExportQueryTracking"/> exports them before, and this imports them after.
        /// <list type="bullet">
        /// <item>Only an aggregate storage cube tracks queries. The server refuses a block storage cube with <c>MaxL requires an aggregate storage
        /// application for this operation</c>, and a cube whose query tracking is off (see <see cref="EssCubeGeneralSettings.QueryTracking"/>) with
        /// <c>Query tracking is not enabled or no queries were executed since the last reset of the tracking data</c>.</item>
        /// <item>The server reads the file from the folder of the cube. It refuses a file it does not find with <c>Failed to open file [...]: file not found</c>,
        /// and a file with nothing in it, such as the export of a cube that had tracked no query, with <c>Query tracking file [...] is empty</c>.</item>
        /// <item>A name with a path separator in it is refused here, as for <see cref="ExportQueryTracking"/>.</item>
        /// </list>
        /// </remarks>
        public void ImportQueryTracking( string fileName );

        /// <summary>
        /// Asynchronously imports the query tracking data of an aggregate storage cube from a text file in the cube's folder on the server.
        /// </summary>
        /// <param name="fileName">The name of the file in the folder of the cube on the server, such as one that <see cref="ExportQueryTracking"/> wrote. It is a name, not a path.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException">The name is null, empty or blank, or has a path separator (<c>/</c> or <c>\</c>) in it.</exception>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or one that is not an aggregate storage cube or does not track queries. The message has the server's message in it.</exception>
        /// <remarks>
        /// Essbase chooses the aggregate views to materialize from the queries it has tracked, and does not keep them when the cube is refreshed or
        /// restarted. <see cref="ExportQueryTracking"/> exports them before, and this imports them after.
        /// <list type="bullet">
        /// <item>Only an aggregate storage cube tracks queries. The server refuses a block storage cube with <c>MaxL requires an aggregate storage
        /// application for this operation</c>, and a cube whose query tracking is off (see <see cref="EssCubeGeneralSettings.QueryTracking"/>) with
        /// <c>Query tracking is not enabled or no queries were executed since the last reset of the tracking data</c>.</item>
        /// <item>The server reads the file from the folder of the cube. It refuses a file it does not find with <c>Failed to open file [...]: file not found</c>,
        /// and a file with nothing in it, such as the export of a cube that had tracked no query, with <c>Query tracking file [...] is empty</c>.</item>
        /// <item>A name with a path separator in it is refused here, as for <see cref="ExportQueryTracking"/>.</item>
        /// </list>
        /// </remarks>
        public Task ImportQueryTrackingAsync( string fileName, CancellationToken cancellationToken = default );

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
        /// Sets the active alias table of the cube.
        /// </summary>
        /// <param name="aliasTableName">The name of an alias table of the cube, such as one that <see cref="GetAliases"/> lists.</param>
        /// <exception cref="ArgumentException">The name is null, empty or blank.</exception>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or an alias table that the cube does not have (<c>Alias [Nope] does not exist for database [Basic]</c>). The message has the server's message in it.</exception>
        /// <remarks>
        /// The server compares the name without regard to case. It answers with nothing, and <see cref="GetActiveAlias"/> does not report the table that
        /// was set: it answers as it did before.
        /// </remarks>
        public void SetActiveAlias( string aliasTableName );

        /// <summary>
        /// Asynchronously sets the active alias table of the cube.
        /// </summary>
        /// <param name="aliasTableName">The name of an alias table of the cube, such as one that <see cref="GetAliases"/> lists.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException">The name is null, empty or blank.</exception>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or an alias table that the cube does not have (<c>Alias [Nope] does not exist for database [Basic]</c>). The message has the server's message in it.</exception>
        /// <remarks>
        /// The server compares the name without regard to case. It answers with nothing, and <see cref="GetActiveAlias"/> does not report the table that
        /// was set: it answers as it did before.
        /// </remarks>
        public Task SetActiveAliasAsync( string aliasTableName, CancellationToken cancellationToken = default );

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

        /// <summary>
        /// Changes settings of the cube, such as its description, its caches and whether it tracks queries.
        /// </summary>
        /// <param name="changes">The settings to change: the path of each setting, and its new value, which is a string, a number or a boolean.</param>
        /// <exception cref="ArgumentNullException">The changes are null.</exception>
        /// <exception cref="ArgumentException">There are no changes, a path is empty, or a value is null, which the server would take for no change.</exception>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or for a setting that cannot be changed. The message has the server's message in it.</exception>
        /// <remarks>
        /// <para>
        /// A key is the path of a setting as the server names it in its answer: a slash, the name of its group, a slash and the name of the
        /// setting, such as <c>/general/description</c> or <c>/caches/indexCacheSetting</c>. Each change replaces the value of the setting. The
        /// server does not do the other operations of a JSON patch (add, remove, test, move and copy).
        /// </para>
        /// <list type="bullet">
        /// <item>It changes these settings of a block storage cube: <c>/general/description</c>, <c>/startup/allowUsersToStartDatabase</c>,
        /// <c>/startup/startDatabaseWhenApplicationStarts</c>, <c>/calculation/aggregateMissingValues</c>, <c>/calculation/createBlocksOnEquations</c>,
        /// <c>/calculation/twoPassCalculation</c>, <c>/buffers/dataRetrievalBufferSize</c>, <c>/buffers/dataRetrievalSortBufferSize</c>,
        /// <c>/caches/indexCacheSetting</c>, <c>/caches/dataFileCacheSetting</c>, <c>/transactions/committedAccess</c>,
        /// <c>/transactions/concurrencyWaitSeconds</c> and <c>/transactions/concurrencyPreImageAccess</c>, which it changes only while
        /// <c>committedAccess</c> is on, and <c>/transactions/commitBlocks</c> and <c>/transactions/commitRows</c>, which it changes only while it is off.</item>
        /// <item>It changes these of an aggregate storage cube: <c>/general/description</c>, <c>/general/queryTracking</c>,
        /// <c>/buffers/dataRetrievalBufferSize</c> and <c>/buffers/dataRetrievalSortBufferSize</c>.</item>
        /// <item>It refuses a path that is not one of those with <c>Following settings cannot be edited : /caches/indexPageSetting</c>, for a
        /// setting that cannot be changed (such as the sizes a cache has in use, the index page size, and the query tracking of a block storage
        /// cube) or that the cube does not have. A description of more than 80 characters is refused too.</item>
        /// <item>It does not make the changes as one. It makes those it can and then refuses the rest, so an update that throws can have changed
        /// some of its settings. An aggregate storage cube whose outline is empty refuses every update with <c>Database Outline Is Empty</c>, after it
        /// has made it.</item>
        /// <item>It does not refuse a value that it will not take. It answers as if it had made the change, and leaves the setting as it was: the
        /// size of the data cache, memory locking of a cache, a retrieval buffer of 1000 or a sort buffer of 10000, the wait and pre-image access of
        /// a cube that has no committed access, and the commit blocks and rows of one that has it, were kept as they were. Read the settings back
        /// to see what was changed.</item>
        /// <item>A wait of -1 seconds is stored as 2147483647, which is a wait with no end, and a wait of more than that is refused with no
        /// message. Commit blocks or rows that are negative are refused with <c>implicit_commit must be between 0 and 4294967295 blocks/rows</c>.</item>
        /// <item>A cache size below the smallest is stored as the smallest, which is 1048576 for the index cache and 33554432 for the data file
        /// cache. A negative size is not refused either, and does harm: the server stored 0 for an index cache size of -1, and for the data
        /// cache, and could not start the cube afterwards. Do not send a negative size.</item>
        /// <item>Do not turn <c>/startup/allowUsersToStartDatabase</c> off. The server then refuses to load the cube for anyone, an
        /// administrator included, with <c>Loading database X is not currently permitted</c>, so that the cube can no longer be read, started,
        /// stopped or changed, not even to turn the setting on again, and restarting the application does not help. Deleting the cube is what
        /// is left.</item>
        /// <item>A stopped aggregate storage cube refuses the first update with <c>Client Commands are currently not being accepted</c>, and
        /// is loaded by the server meanwhile, so that the update made again is made. Start the cube first.</item>
        /// </list>
        /// </remarks>
        public void UpdateSettings( IEnumerable<KeyValuePair<string, object>> changes );

        /// <summary>
        /// Asynchronously changes settings of the cube, such as its description, its caches and whether it tracks queries.
        /// </summary>
        /// <param name="changes">The settings to change: the path of each setting, and its new value, which is a string, a number or a boolean.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentNullException">The changes are null.</exception>
        /// <exception cref="ArgumentException">There are no changes, a path is empty, or a value is null, which the server would take for no change.</exception>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or for a setting that cannot be changed. The message has the server's message in it.</exception>
        /// <remarks>
        /// <para>
        /// A key is the path of a setting as the server names it in its answer: a slash, the name of its group, a slash and the name of the
        /// setting, such as <c>/general/description</c> or <c>/caches/indexCacheSetting</c>. Each change replaces the value of the setting. The
        /// server does not do the other operations of a JSON patch (add, remove, test, move and copy).
        /// </para>
        /// <list type="bullet">
        /// <item>It changes these settings of a block storage cube: <c>/general/description</c>, <c>/startup/allowUsersToStartDatabase</c>,
        /// <c>/startup/startDatabaseWhenApplicationStarts</c>, <c>/calculation/aggregateMissingValues</c>, <c>/calculation/createBlocksOnEquations</c>,
        /// <c>/calculation/twoPassCalculation</c>, <c>/buffers/dataRetrievalBufferSize</c>, <c>/buffers/dataRetrievalSortBufferSize</c>,
        /// <c>/caches/indexCacheSetting</c>, <c>/caches/dataFileCacheSetting</c>, <c>/transactions/committedAccess</c>,
        /// <c>/transactions/concurrencyWaitSeconds</c> and <c>/transactions/concurrencyPreImageAccess</c>, which it changes only while
        /// <c>committedAccess</c> is on, and <c>/transactions/commitBlocks</c> and <c>/transactions/commitRows</c>, which it changes only while it is off.</item>
        /// <item>It changes these of an aggregate storage cube: <c>/general/description</c>, <c>/general/queryTracking</c>,
        /// <c>/buffers/dataRetrievalBufferSize</c> and <c>/buffers/dataRetrievalSortBufferSize</c>.</item>
        /// <item>It refuses a path that is not one of those with <c>Following settings cannot be edited : /caches/indexPageSetting</c>, for a
        /// setting that cannot be changed (such as the sizes a cache has in use, the index page size, and the query tracking of a block storage
        /// cube) or that the cube does not have. A description of more than 80 characters is refused too.</item>
        /// <item>It does not make the changes as one. It makes those it can and then refuses the rest, so an update that throws can have changed
        /// some of its settings. An aggregate storage cube whose outline is empty refuses every update with <c>Database Outline Is Empty</c>, after it
        /// has made it.</item>
        /// <item>It does not refuse a value that it will not take. It answers as if it had made the change, and leaves the setting as it was: the
        /// size of the data cache, memory locking of a cache, a retrieval buffer of 1000 or a sort buffer of 10000, the wait and pre-image access of
        /// a cube that has no committed access, and the commit blocks and rows of one that has it, were kept as they were. Read the settings back
        /// to see what was changed.</item>
        /// <item>A wait of -1 seconds is stored as 2147483647, which is a wait with no end, and a wait of more than that is refused with no
        /// message. Commit blocks or rows that are negative are refused with <c>implicit_commit must be between 0 and 4294967295 blocks/rows</c>.</item>
        /// <item>A cache size below the smallest is stored as the smallest, which is 1048576 for the index cache and 33554432 for the data file
        /// cache. A negative size is not refused either, and does harm: the server stored 0 for an index cache size of -1, and for the data
        /// cache, and could not start the cube afterwards. Do not send a negative size.</item>
        /// <item>Do not turn <c>/startup/allowUsersToStartDatabase</c> off. The server then refuses to load the cube for anyone, an
        /// administrator included, with <c>Loading database X is not currently permitted</c>, so that the cube can no longer be read, started,
        /// stopped or changed, not even to turn the setting on again, and restarting the application does not help. Deleting the cube is what
        /// is left.</item>
        /// <item>A stopped aggregate storage cube refuses the first update with <c>Client Commands are currently not being accepted</c>, and
        /// is loaded by the server meanwhile, so that the update made again is made. Start the cube first.</item>
        /// </list>
        /// </remarks>
        public Task UpdateSettingsAsync( IEnumerable<KeyValuePair<string, object>> changes, CancellationToken cancellationToken = default );

        /// <summary>
        /// Changes settings of the cube's outline, such as its date format and the names of its attribute calculations.
        /// </summary>
        /// <param name="changes">The settings to change: the path of each setting, and its new value, which is a string, a number or a boolean.</param>
        /// <exception cref="ArgumentNullException">The changes are null.</exception>
        /// <exception cref="ArgumentException">There are no changes, a path is empty, or a value is null, which the server would take for no change.</exception>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or for a setting that cannot be changed, or the outline settings cannot be read. The message has the server's message in it.</exception>
        /// <remarks>
        /// <para>
        /// A key is the path of a setting as the server names it in its answer, such as <c>/general/dateFormat</c> or
        /// <c>/attributes/calcSumMember</c>, as for <see cref="UpdateSettings(IEnumerable{KeyValuePair{string, object}})"/>, which has more about how
        /// the server takes an update. It is for the settings of the outline's general and attribute groups, and changes only the ones listed below:
        /// a change to the members of the outline is for the batch outline edit.
        /// </para>
        /// <list type="bullet">
        /// <item>It changes <c>/general/caseSensitiveMembers</c>, <c>/general/dateFormat</c>, which has to be the name of one of the
        /// <see cref="GetOutlineDateFormatsAsync"/>, and <c>/attributes/calcDimensionName</c>, <c>/attributes/calcSumMember</c>,
        /// <c>/attributes/calcCountMember</c>, <c>/attributes/calcMinimumMember</c>, <c>/attributes/calcMaximumMember</c>,
        /// <c>/attributes/calcAverageMember</c> and <c>/attributes/prefixSuffixValue</c>. Of a block storage cube it also changes
        /// <c>/general/autoConfigure</c>, which the server refuses for an aggregate storage cube.</item>
        /// <item>It answers as if it had changed <c>/general/allowDuplicateMemberNames</c>, <c>/general/typeMeasuresEnabled</c> and
        /// <c>/general/varyingAttributesEnabled</c>, and leaves them as they were, and it refuses <c>/general/outlineType</c> and
        /// <c>/general/timeModified</c>. A date format that is not the name of one is left as it was. A prefix and suffix value that is not one
        /// of the server's, such as <c>Grandparent</c>, is stored as <c>None</c>.</item>
        /// <item>An update of the server writes <c>caseSensitiveMembers</c>, and for a block storage cube <c>autoConfigure</c>, back as off unless it sets
        /// them on, whatever they were and whatever else it changes. This reads their values, and sends them with the changes that do not set them, so that
        /// an update changes only what it names. That is a request more, and they are the values at the time of the read.</item>
        /// <item>A user who holds only the role <c>db_access</c> is answered as if the update had been made, and it is not made: the server does not refuse it,
        /// so nothing says that it was not. Get the settings again to know what the outline has.</item>
        /// <item>An update of the outline of a stopped aggregate storage cube is made, and starts the cube.</item>
        /// </list>
        /// </remarks>
        public void UpdateOutlineSettings( IEnumerable<KeyValuePair<string, object>> changes );

        /// <summary>
        /// Asynchronously changes settings of the cube's outline, such as its date format and the names of its attribute calculations.
        /// </summary>
        /// <param name="changes">The settings to change: the path of each setting, and its new value, which is a string, a number or a boolean.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentNullException">The changes are null.</exception>
        /// <exception cref="ArgumentException">There are no changes, a path is empty, or a value is null, which the server would take for no change.</exception>
        /// <exception cref="Exception">The server refuses the request, such as for a cube that does not exist, or for a setting that cannot be changed, or the outline settings cannot be read. The message has the server's message in it.</exception>
        /// <remarks>
        /// <para>
        /// A key is the path of a setting as the server names it in its answer, such as <c>/general/dateFormat</c> or
        /// <c>/attributes/calcSumMember</c>, as for <see cref="UpdateSettings(IEnumerable{KeyValuePair{string, object}})"/>, which has more about how
        /// the server takes an update. It is for the settings of the outline's general and attribute groups, and changes only the ones listed below:
        /// a change to the members of the outline is for the batch outline edit.
        /// </para>
        /// <list type="bullet">
        /// <item>It changes <c>/general/caseSensitiveMembers</c>, <c>/general/dateFormat</c>, which has to be the name of one of the
        /// <see cref="GetOutlineDateFormatsAsync"/>, and <c>/attributes/calcDimensionName</c>, <c>/attributes/calcSumMember</c>,
        /// <c>/attributes/calcCountMember</c>, <c>/attributes/calcMinimumMember</c>, <c>/attributes/calcMaximumMember</c>,
        /// <c>/attributes/calcAverageMember</c> and <c>/attributes/prefixSuffixValue</c>. Of a block storage cube it also changes
        /// <c>/general/autoConfigure</c>, which the server refuses for an aggregate storage cube.</item>
        /// <item>It answers as if it had changed <c>/general/allowDuplicateMemberNames</c>, <c>/general/typeMeasuresEnabled</c> and
        /// <c>/general/varyingAttributesEnabled</c>, and leaves them as they were, and it refuses <c>/general/outlineType</c> and
        /// <c>/general/timeModified</c>. A date format that is not the name of one is left as it was. A prefix and suffix value that is not one
        /// of the server's, such as <c>Grandparent</c>, is stored as <c>None</c>.</item>
        /// <item>An update of the server writes <c>caseSensitiveMembers</c>, and for a block storage cube <c>autoConfigure</c>, back as off unless it sets
        /// them on, whatever they were and whatever else it changes. This reads their values, and sends them with the changes that do not set them, so that
        /// an update changes only what it names. That is a request more, and they are the values at the time of the read.</item>
        /// <item>A user who holds only the role <c>db_access</c> is answered as if the update had been made, and it is not made: the server does not refuse it,
        /// so nothing says that it was not. Get the settings again to know what the outline has.</item>
        /// <item>An update of the outline of a stopped aggregate storage cube is made, and starts the cube.</item>
        /// </list>
        /// </remarks>
        public Task UpdateOutlineSettingsAsync( IEnumerable<KeyValuePair<string, object>> changes, CancellationToken cancellationToken = default );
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
