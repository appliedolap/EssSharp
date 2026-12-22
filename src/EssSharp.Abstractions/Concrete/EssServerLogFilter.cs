using System;
using System.Collections.Generic;

namespace EssSharp
{
    /// <summary>
    /// Which of the server's log records to return. A property that is null does not limit them.
    /// </summary>
    public class EssServerLogFilter
    {
        /// <summary>
        /// The types of the messages, such as ERROR.
        /// </summary>
        public List<string> MessageTypes { get; set; }

        /// <summary>
        /// The ID of the user.
        /// </summary>
        public string UserId { get; set; }

        /// <summary>
        /// The time after which the records were written.
        /// </summary>
        public DateTimeOffset? After { get; set; }

        /// <summary>
        /// The time before which the records were written.
        /// </summary>
        public DateTimeOffset? Before { get; set; }

        /// <summary>
        /// The number of records to return, counted from the last: at least 1, and at most 1000.
        /// </summary>
        public int? Tail { get; set; }

        /// <summary>
        /// The kinds of log files to read: PLATFORM, AGENT, APP_SERVER, APS, APP_SERVER_CONSOLE or APPLICATION.
        /// </summary>
        public List<string> FileTypes { get; set; }

        /// <summary>
        /// The names of the applications.
        /// </summary>
        public List<string> ApplicationNames { get; set; }

        /// <summary>
        /// Text that a record's message has.
        /// </summary>
        public string Contains { get; set; }

        /// <summary>
        /// Whether to include the supporting details of the records.
        /// </summary>
        public bool? IncludeDetails { get; set; }
    }
}
