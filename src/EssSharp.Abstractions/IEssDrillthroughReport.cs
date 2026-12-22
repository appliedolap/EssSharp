using System.Threading.Tasks;
using System.Threading;
using System;
using System.Collections.Generic;

namespace EssSharp
{
    /// <summary />
    public interface IEssDrillthroughReport : IEssObject
    {
        #region Properties

        /// <summary>
        /// Returns the cube of this report.
        /// </summary>
        public IEssCube Cube { get; }

        /// <summary>
        /// Returns the full drillthrough report specification details.
        /// </summary>
        /// <remarks>The report details are available after calling <see cref="GetDetails"/> or <see cref="GetDetailsAsync(CancellationToken)"/>.</remarks>
        public EssDrillthroughDetails Details { get; }

        #endregion

        /// <summary>
        /// Executes the drillthrough report and returns records.
        /// </summary>
        /// <param name="context" />
        /// <param name="options" />
        public (object[,] report, string[] columnTypes) Execute( IEssDrillthroughRange context, IEssDrillthroughOptions options );

        /// <summary>
        /// Executes the drillthrough report and returns records.
        /// </summary>
        /// <param name="context" />
        /// <param name="options" />
        public (object[,] report, string[] columnTypes) Execute( IEnumerable<IEssDrillthroughRange> context, IEssDrillthroughOptions options );

        /// <summary>
        /// Asynchronously executes the drillthrough report and returns records.
        /// </summary>
        /// <param name="context" />
        /// <param name="options" />
        /// <param name="cancellationToken" />
        public Task<(object[,] report, string[] columnTypes)> ExecuteAsync( IEssDrillthroughRange context, IEssDrillthroughOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Asynchronously executes the drillthrough report and returns records.
        /// </summary>
        /// <param name="context" />
        /// <param name="options" />
        /// <param name="cancellationToken" />
        public Task<(object[,] report, string[] columnTypes)> ExecuteAsync( IEnumerable<IEssDrillthroughRange> context, IEssDrillthroughOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the full report specification details returned by <see cref="Details" />.
        /// </summary>
        public void GetDetails();

        /// <summary>
        /// Asynchronously gets the full report specification details returned by <see cref="Details" />.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task GetDetailsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Deletes this report from the cube.
        /// </summary>
        public void Delete();

        /// <summary>
        /// Asynchronously deletes this report from the cube.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task DeleteAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Replaces the definition of this report.
        /// </summary>
        /// <param name="details">
        /// The new definition, which replaces the whole of the old one: what it leaves out is lost. To change one thing, read the
        /// <see cref="Details"/> with <see cref="GetDetails"/> and change them. Its <see cref="EssDrillthroughDetails.Name"/> is null or
        /// the name of this report, since a report cannot be renamed.
        /// </param>
        /// <returns>This report, with its <see cref="Details"/> as the server saved them.</returns>
        /// <exception cref="ArgumentNullException">No definition is given.</exception>
        /// <exception cref="ArgumentException">The definition names another report, lacks a type, a drillable region or the URL of a URL report, or names a type of mapping that there is none of.</exception>
        /// <remarks>Essbase 26.1 saves a URL report that is updated with <see cref="EssDrillthroughDetails.UseTempTables"/> off, whatever the definition says.</remarks>
        public IEssDrillthroughReport Update( EssDrillthroughDetails details );

        /// <summary>
        /// Asynchronously replaces the definition of this report.
        /// </summary>
        /// <param name="details">
        /// The new definition, which replaces the whole of the old one: what it leaves out is lost. To change one thing, read the
        /// <see cref="Details"/> with <see cref="GetDetailsAsync(CancellationToken)"/> and change them. Its
        /// <see cref="EssDrillthroughDetails.Name"/> is null or the name of this report, since a report cannot be renamed.
        /// </param>
        /// <param name="cancellationToken" />
        /// <returns>This report, with its <see cref="Details"/> as the server saved them.</returns>
        /// <exception cref="ArgumentNullException">No definition is given.</exception>
        /// <exception cref="ArgumentException">The definition names another report, lacks a type, a drillable region or the URL of a URL report, or names a type of mapping that there is none of.</exception>
        /// <remarks>Essbase 26.1 saves a URL report that is updated with <see cref="EssDrillthroughDetails.UseTempTables"/> off, whatever the definition says.</remarks>
        public Task<IEssDrillthroughReport> UpdateAsync( EssDrillthroughDetails details, CancellationToken cancellationToken = default );
    }

    /// <summary>
    /// Fluent extensions for <see cref="EssSharp" />.
    /// </summary>
    public static partial class FluentExtensions
    {
        /// <summary>
        /// Asynchronously executes the drill-through report and returns records.
        /// </summary>
        /// <param name="drillthroughReportTask" />
        /// <param name="context" />
        /// <param name="options" />
        /// <param name="cancellationToken" />
        public static async Task<(object[,] report, string[] columnTypes)> ExecuteAsync( this Task<IEssDrillthroughReport> drillthroughReportTask, IEssDrillthroughRange context, IEssDrillthroughOptions options = null, CancellationToken cancellationToken = default ) =>
            await (await drillthroughReportTask.ConfigureAwait(false)).ExecuteAsync(new List<IEssDrillthroughRange>() { context }, options, cancellationToken).ConfigureAwait(false);

        /// <summary>
        /// Asynchronously executes the drill-through report and returns records.
        /// </summary>
        /// <param name="drillthroughReportTask" />
        /// <param name="context" />
        /// <param name="options" />
        /// <param name="cancellationToken" />
        public static async Task<(object[,] report, string[] columnTypes)> ExecuteAsync( this Task<IEssDrillthroughReport> drillthroughReportTask, IEnumerable<IEssDrillthroughRange> context, IEssDrillthroughOptions options = null, CancellationToken cancellationToken = default ) =>
            await (await drillthroughReportTask.ConfigureAwait(false)).ExecuteAsync(context, options, cancellationToken).ConfigureAwait(false);
    }
}
