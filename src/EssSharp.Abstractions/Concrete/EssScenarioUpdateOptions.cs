using System;

namespace EssSharp
{
    /// <summary>
    /// The details of a scenario to change. What is left unset (null) is kept as it is.
    /// </summary>
    public class EssScenarioUpdateOptions
    {
        /// <summary>
        /// The new description. An empty string removes the description.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// The new due date, which has to be in the future. A time of unspecified kind is taken as local time.
        /// </summary>
        public DateTime? DueDate { get; set; }

        /// <summary />
        public EssScenarioPriority? Priority { get; set; }

        /// <summary>
        /// The ID of the new owner.
        /// </summary>
        public string Owner { get; set; }
    }
}
