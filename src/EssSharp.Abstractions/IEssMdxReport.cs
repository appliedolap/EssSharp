using System;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// An MDX report that is saved in a cube: a name for an MDX query, which is run by that name, with the description, the preferences and the question in
    /// natural language that the query was saved with. The reports of a cube are shared by all of its users.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A user who holds <c>db_access</c> or <c>db_update</c> in the application may list, get and run the reports of a cube, and is refused saving, changing, renaming
    /// and deleting them. A user who holds <c>db_manager</c> or <c>app_manager</c> may do all of it, with the reports of other users as with their own. A user who holds no
    /// role is refused everything. Every refusal is HTTP 400, "User does not have permission to perform this operation".
    /// </para>
    /// <para>
    /// The server matches the name of a report exactly, so a request by a name that differs in case from the report's is for a report that is not there. The only
    /// exception is that it refuses to save a report, or to rename one, under a name that another report has in another case.
    /// </para>
    /// <para>
    /// The requests that save, change, rename and delete a report work for a cube that is stopped, and running a report starts it. Deleting the cube or its application
    /// deletes its reports. The server does not check that a cube exists when a report is saved for it.
    /// </para>
    /// </remarks>
    public interface IEssMdxReport : IEssObject
    {
        #region IEssObject Properties

        /// <summary>
        /// Returns the name of the report, as the server keeps it: it is not trimmed. A name that the server takes for a new report is at most 255 characters, and a rename can
        /// make a longer one.
        /// </summary>
        public new string Name { get; }

        #endregion

        #region Properties

        /// <summary>
        /// Returns the cube that holds the report.
        /// </summary>
        public IEssCube Cube { get; }

        /// <summary>
        /// Returns the kind of query that the server lists the report as: <see cref="NamedQueryType.MDX"/> for a report that this library saved. The kind cannot be
        /// changed by <see cref="Update(string, EssMdxReportOptions)"/>.
        /// </summary>
        public NamedQueryType QueryType { get; }

        /// <summary>
        /// Returns the description that the report was saved with, or null if it has none.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Returns the MDX of the report.
        /// </summary>
        /// <remarks>This is null for a report that was listed, until <see cref="GetDetails"/> or <see cref="GetDetailsAsync(CancellationToken)"/> reads it.</remarks>
        public string Mdx { get; }

        /// <summary>
        /// Returns the preferences that the report was saved with, or null if it has none. Of the preferences of a query, it holds those that the server keeps (see
        /// <see cref="EssMdxReportOptions.Preferences"/>), and the others are as a new <see cref="EssQueryPreferences"/> has them.
        /// </summary>
        /// <remarks>The preferences are made new from what the report holds each time, so a change to them is not kept by the report or the server: save it with
        /// <see cref="Update(string, EssMdxReportOptions)"/>.</remarks>
        /// <remarks>This is null for a report that was listed, until <see cref="GetDetails"/> or <see cref="GetDetailsAsync(CancellationToken)"/> reads it.</remarks>
        public EssQueryPreferences Preferences { get; }

        /// <summary>
        /// Returns the question in natural language that the report was saved with, or null if it has none.
        /// </summary>
        /// <remarks>This is null for a report that was listed, until <see cref="GetDetails"/> or <see cref="GetDetailsAsync(CancellationToken)"/> reads it.</remarks>
        public string NaturalLanguageQuery { get; }

        /// <summary>
        /// Returns whether the report is AI generated, which the server says it is when the report was saved with a question in natural language that is not empty. A report
        /// that was listed has the server's answer, and one that was read, saved or changed has it from its <see cref="NaturalLanguageQuery"/>, so it can change when
        /// <see cref="GetDetails"/> reads the report.
        /// </summary>
        public bool IsAiGenerated { get; }

        #endregion

        #region Methods

        /// <summary>
        /// Reads the MDX, the preferences and the question in natural language of the report, and the other details that the server lists for it.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request, as it has no report of this name (HTTP 400, "No query exists with this name").</exception>
        public void GetDetails();

        /// <summary>
        /// Asynchronously reads the MDX, the preferences and the question in natural language of the report, and the other details that the server lists for it.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request, as it has no report of this name (HTTP 400, "No query exists with this name").</exception>
        public Task GetDetailsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Replaces the MDX, the description, the preferences and the question in natural language of the report.
        /// </summary>
        /// <param name="mdx">The MDX of the report. The server does not check it, so a query that cannot be run is saved, and refused when the report is run.</param>
        /// <param name="options">What else to save with the report. What the options leave out is cleared, and no options clear all of it.</param>
        /// <exception cref="ArgumentException">The MDX is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request: it has no report of this name (HTTP 400, "No query exists with this name"), or the user may not change reports.</exception>
        /// <remarks>
        /// The server takes the whole of the report, and keeps nothing of what was saved with it that the request leaves out. It keeps the name and the kind of the
        /// report. It refuses (HTTP 400, "DUPLICATE.QUERY.EXISTS") a request for a report by a name that differs in case from the report's, and makes no report. A report that is
        /// named <c>rename</c> cannot be changed: the request is for the route of a rename, which the server answers with nothing and changes nothing, so this throws.
        /// </remarks>
        public void Update( string mdx, EssMdxReportOptions options = null );

        /// <summary>
        /// Asynchronously replaces the MDX, the description, the preferences and the question in natural language of the report.
        /// </summary>
        /// <param name="mdx">The MDX of the report. The server does not check it, so a query that cannot be run is saved, and refused when the report is run.</param>
        /// <param name="options">What else to save with the report. What the options leave out is cleared, and no options clear all of it.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException">The MDX is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request: it has no report of this name (HTTP 400, "No query exists with this name"), or the user may not change reports.</exception>
        /// <remarks>
        /// The server takes the whole of the report, and keeps nothing of what was saved with it that the request leaves out. It keeps the name and the kind of the
        /// report. It refuses (HTTP 400, "DUPLICATE.QUERY.EXISTS") a request for a report by a name that differs in case from the report's, and makes no report. A report that is
        /// named <c>rename</c> cannot be changed: the request is for the route of a rename, which the server answers with nothing and changes nothing, so this throws.
        /// </remarks>
        public Task UpdateAsync( string mdx, EssMdxReportOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Renames the report.
        /// </summary>
        /// <param name="newName">The new name of the report.</param>
        /// <exception cref="ArgumentException">The new name is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request, as the cube has a report of that name, in any case (HTTP 400), or the user may not rename reports. It also
        /// fails when the server has no report of this name, which it answers as it does a rename (see the remarks), and when the report cannot be read by its new name, in which
        /// case it is not known whether it was renamed, and the report keeps its name.</exception>
        /// <remarks>
        /// <para>
        /// The server does not check the new name as it does when a report is saved, so a rename can make a name that cannot be saved: with special characters, a space
        /// between characters, or of more than 255 characters. It makes a report of an empty name, which cannot be asked for by its name, so the library refuses a blank one.
        /// </para>
        /// <para>
        /// The server refuses a new name that another report has, whatever the case, and one that differs from this report's only in case. It answers a rename to this
        /// report's own name as done, and changes nothing. It answers a rename of a report that it does not have (for a name that differs in case from the report's, or
        /// a report that was deleted) as done as well, and changes nothing, so the report is read again by its new name, which fails for it.
        /// </para>
        /// </remarks>
        public void Rename( string newName );

        /// <summary>
        /// Asynchronously renames the report.
        /// </summary>
        /// <param name="newName">The new name of the report.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException">The new name is null, empty or only white space.</exception>
        /// <exception cref="Exception">The server refuses the request, as the cube has a report of that name, in any case (HTTP 400), or the user may not rename reports. It also
        /// fails when the server has no report of this name, which it answers as it does a rename (see the remarks), and when the report cannot be read by its new name, in which
        /// case it is not known whether it was renamed, and the report keeps its name.</exception>
        /// <remarks>
        /// <para>
        /// The server does not check the new name as it does when a report is saved, so a rename can make a name that cannot be saved: with special characters, a space
        /// between characters, or of more than 255 characters. It makes a report of an empty name, which cannot be asked for by its name, so the library refuses a blank one.
        /// </para>
        /// <para>
        /// The server refuses a new name that another report has, whatever the case, and one that differs from this report's only in case. It answers a rename to this
        /// report's own name as done, and changes nothing. It answers a rename of a report that it does not have (for a name that differs in case from the report's, or
        /// a report that was deleted) as done as well, and changes nothing, so the report is read again by its new name, which fails for it.
        /// </para>
        /// </remarks>
        public Task RenameAsync( string newName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Deletes the report from the cube.
        /// </summary>
        /// <exception cref="Exception">The user may not delete reports.</exception>
        /// <remarks>The server answers the deletion of a report that it does not have, or of one by a name that differs in case from the report's, as done, and deletes nothing.</remarks>
        public void Delete();

        /// <summary>
        /// Asynchronously deletes the report from the cube.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The user may not delete reports.</exception>
        /// <remarks>The server answers the deletion of a report that it does not have, or of one by a name that differs in case from the report's, as done, and deletes nothing.</remarks>
        public Task DeleteAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Runs the report, and gives the answer as a report.
        /// </summary>
        /// <param name="aliasTable">The name of an alias table, to have the answer name the members by their aliases in it. Without one, the answer names the members by
        /// their names, whatever member identifier is saved with the report.</param>
        /// <param name="preferences">How to lay out the answer: only <see cref="EssQueryPreferences.Axes"/>, <see cref="EssQueryPreferences.CaptureCellTypes"/>,
        /// <see cref="EssQueryPreferences.RelocateDimensionPropertyColumnsAndRows"/> and <see cref="EssQueryPreferences.PrefixStringValuesForExcel"/> are used. Which data the
        /// answer has is decided by the preferences that the report is saved with. The default is a new <see cref="EssQueryPreferences"/>.</param>
        /// <exception cref="Exception">The server refuses the request: it has no report of this name (HTTP 400, "No query exists with this name"), the MDX cannot be run (such as
        /// "Unknown Member x used in query"), it names another cube (HTTP 400, "The cube name x does not match with current application/database"), or the alias table is not the cube's.</exception>
        /// <remarks>
        /// <para>
        /// A query that names no cube is run against the cube of the report. Of the preferences that the server keeps, <see cref="EssQueryPreferences.Dataless"/> is
        /// used when the report is run, and the member identifier and the alias table that are saved with a report did not change the names that its answer has.
        /// </para>
        /// <para>The server starts a cube that is stopped, to run a report.</para>
        /// </remarks>
        public EssQueryReport GetReport( string aliasTable = null, EssQueryPreferences preferences = null );

        /// <summary>
        /// Asynchronously runs the report, and gives the answer as a report.
        /// </summary>
        /// <param name="aliasTable">The name of an alias table, to have the answer name the members by their aliases in it. Without one, the answer names the members by
        /// their names, whatever member identifier is saved with the report.</param>
        /// <param name="preferences">How to lay out the answer: only <see cref="EssQueryPreferences.Axes"/>, <see cref="EssQueryPreferences.CaptureCellTypes"/>,
        /// <see cref="EssQueryPreferences.RelocateDimensionPropertyColumnsAndRows"/> and <see cref="EssQueryPreferences.PrefixStringValuesForExcel"/> are used. Which data the
        /// answer has is decided by the preferences that the report is saved with. The default is a new <see cref="EssQueryPreferences"/>.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request: it has no report of this name (HTTP 400, "No query exists with this name"), the MDX cannot be run (such as
        /// "Unknown Member x used in query"), it names another cube (HTTP 400, "The cube name x does not match with current application/database"), or the alias table is not the cube's.</exception>
        /// <remarks>
        /// <para>
        /// A query that names no cube is run against the cube of the report. Of the preferences that the server keeps, <see cref="EssQueryPreferences.Dataless"/> is
        /// used when the report is run, and the member identifier and the alias table that are saved with a report did not change the names that its answer has.
        /// </para>
        /// <para>The server starts a cube that is stopped, to run a report.</para>
        /// </remarks>
        public Task<EssQueryReport> GetReportAsync( string aliasTable = null, EssQueryPreferences preferences = null, CancellationToken cancellationToken = default );

        #endregion
    }
}
