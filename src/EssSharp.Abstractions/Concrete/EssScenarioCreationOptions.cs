using System.Collections.Generic;

namespace EssSharp
{
    /// <summary>
    /// What a new scenario has beyond its name and due date.
    /// </summary>
    public class EssScenarioCreationOptions
    {
        /// <summary />
        public string Description { get; set; }

        /// <summary>
        /// The priority, which is <see cref="EssScenarioPriority.Medium"/> when this is not set.
        /// </summary>
        public EssScenarioPriority? Priority { get; set; }

        /// <summary>
        /// Lets the scenario's refresh and apply scripts work on calculated values as well. It is set when the scenario is
        /// created and this library does not change it afterwards.
        /// </summary>
        public bool UseCalculatedValues { get; set; }

        /// <summary>
        /// The IDs of the users who approve or reject the scenario. Each needs access to the cube.
        /// </summary>
        public List<string> ApproverIds { get; set; }

        /// <summary>
        /// The IDs of the users who work on the scenario. Each needs access to the cube.
        /// </summary>
        public List<string> ParticipantIds { get; set; }
    }
}
