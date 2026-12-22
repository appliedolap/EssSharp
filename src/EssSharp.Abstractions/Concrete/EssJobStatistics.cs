namespace EssSharp
{
    /// <summary>
    /// How many of a user's jobs succeeded, failed or are running.
    /// </summary>
    public class EssJobStatistics
    {
        /// <summary />
        /// <param name="succeeded">The number of jobs that succeeded.</param>
        /// <param name="failed">The number of jobs that failed.</param>
        /// <param name="warnings">The number of jobs that completed with warnings.</param>
        /// <param name="running">The number of jobs that are running.</param>
        public EssJobStatistics( long succeeded, long failed, long warnings, long running )
        {
            Succeeded = succeeded;
            Failed    = failed;
            Warnings  = warnings;
            Running   = running;
        }

        /// <summary>
        /// The number of jobs that succeeded.
        /// </summary>
        public long Succeeded { get; }

        /// <summary>
        /// The number of jobs that failed.
        /// </summary>
        public long Failed { get; }

        /// <summary>
        /// The number of jobs that completed with warnings.
        /// </summary>
        public long Warnings { get; }

        /// <summary>
        /// The number of jobs that are running.
        /// </summary>
        public long Running { get; }
    }
}
