using System;

namespace EssSharp
{
    /// <summary>
    /// Which job records to delete. Set at least one property.
    /// </summary>
    public class EssJobPurgeOptions
    {
        /// <summary>
        /// Deletes records older than this time.
        /// </summary>
        public DateTimeOffset? OlderThan { get; set; }

        /// <summary>
        /// The start of a range of time whose records are deleted. It is given together with <see cref="To"/>.
        /// </summary>
        public DateTimeOffset? From { get; set; }

        /// <summary>
        /// The end of a range of time whose records are deleted. It is given together with <see cref="From"/>.
        /// </summary>
        public DateTimeOffset? To { get; set; }

        /// <summary>
        /// Deletes the records of this application.
        /// </summary>
        public string ApplicationName { get; set; }

        /// <summary>
        /// Deletes the records of this cube. It is given together with <see cref="ApplicationName"/>.
        /// </summary>
        public string CubeName { get; set; }

        /// <summary>
        /// Deletes the records of jobs of this type.
        /// </summary>
        public EssJobType? JobType { get; set; }

        /// <summary>
        /// Deletes the records of jobs with this status: completed, completed with warnings, failed or in progress.
        /// </summary>
        public EssJobStatus? Status { get; set; }
    }
}
