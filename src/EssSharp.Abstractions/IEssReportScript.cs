using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// An Essbase report script.
    /// </summary>
    public interface IEssReportScript : IEssScript
    {
        #region Properties 

        /// <summary>
        /// The report generated from executing the script.
        /// </summary>
        public string Report { get; set; }

        #endregion

        #region Methods

        /// <summary>
        /// Executes a report query and returns a grid with the result.
        /// </summary>
        /// <param name="preferences">(optional) The preferences that configure the returned report and grid.</param>
        public IEssGrid GetGrid( EssQueryPreferences preferences = null );

        /// <summary>
        /// Asynchronously executes a report query and returns a grid with the result.
        /// </summary>
        /// <param name="preferences">(optional) The preferences that configure the returned report and grid.</param>
        /// <param name="cancellationToken" />
        public Task<IEssGrid> GetGridAsync( EssQueryPreferences preferences = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Executes a report query and returns a report with the result.
        /// </summary>
        /// <param name="preferences">(optional) The preferences that configure the returned report.</param>
        public EssQueryReport GetReport( EssQueryPreferences preferences = null );

        /// <summary>
        /// Asynchronously executes a report query and returns a report with the result.
        /// </summary>
        /// <param name="preferences">(optional) The preferences that configure the returned report.</param>
        /// <param name="cancellationToken" />
        public Task<EssQueryReport> GetReportAsync( EssQueryPreferences preferences = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Runs the report script as it is saved on the cube, and returns the text that the server answers.
        /// </summary>
        /// <param name="lockForUpdate">(optional) True to have the server lock the blocks that the report reads.</param>
        /// <remarks>
        /// The server runs the report of this script's name, matched with its case, so content that has not been saved is not run.
        /// <see cref="GetReport(EssQueryPreferences)"/> runs the content as a job and builds a report from what it gives.
        /// </remarks>
        /// <returns>The report, as text.</returns>
        public string GetReportText( bool lockForUpdate = false );

        /// <summary>
        /// Asynchronously runs the report script as it is saved on the cube, and returns the text that the server answers.
        /// </summary>
        /// <param name="lockForUpdate">(optional) True to have the server lock the blocks that the report reads.</param>
        /// <param name="cancellationToken" />
        /// <remarks>
        /// The server runs the report of this script's name, matched with its case, so content that has not been saved is not run.
        /// <see cref="GetReport(EssQueryPreferences)"/> runs the content as a job and builds a report from what it gives.
        /// </remarks>
        /// <returns>The report, as text.</returns>
        public Task<string> GetReportTextAsync( bool lockForUpdate = false, CancellationToken cancellationToken = default );

        #endregion
    }
}
