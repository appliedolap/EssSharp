namespace EssSharp
{
    /// <summary>
    /// Which scenarios to list, and in which order. What is left unset does not narrow the list.
    /// </summary>
    public class EssScenarioSearchOptions
    {
        /// <summary>
        /// The name of the scenario, in which <c>*</c> stands for any text. Without a <c>*</c> the whole name has to match.
        /// </summary>
        public string NameFilter { get; set; }

        /// <summary>
        /// Lists only the scenarios in which the connected user has this role.
        /// </summary>
        public EssScenarioRole? Role { get; set; }

        /// <summary>
        /// Lists only the scenarios in this state.
        /// </summary>
        public EssScenarioState? State { get; set; }

        /// <summary>
        /// Lists only the scenarios that are past their due date.
        /// </summary>
        public bool Overdue { get; set; }

        /// <summary>
        /// Lists only the submitted scenarios that wait for the approval of the connected user.
        /// </summary>
        public bool ApprovalPending { get; set; }

        /// <summary>
        /// Lists only the scenarios of this application. A cube that lists its scenarios sets this itself.
        /// </summary>
        public string ApplicationName { get; set; }

        /// <summary>
        /// Lists only the scenarios of cubes of this name. A cube that lists its scenarios sets this itself.
        /// </summary>
        public string CubeName { get; set; }

        /// <summary>
        /// The number of scenarios to leave out from the start of the list.
        /// </summary>
        public int? Offset { get; set; }

        /// <summary>
        /// The most scenarios to list. The server lists 50 when this is not set.
        /// </summary>
        public int? Limit { get; set; }

        /// <summary>
        /// The field to order by. The server lists the newest first when this is not set.
        /// </summary>
        public EssScenarioOrderBy? OrderBy { get; set; }

        /// <summary>
        /// Orders from high to low by <see cref="OrderBy"/>, rather than from low to high.
        /// </summary>
        public bool Descending { get; set; }
    }
}
