namespace EssSharp
{
    /// <summary>
    /// What a copy of a scenario takes along. A copy always has the original's description, priority and use of calculated values.
    /// </summary>
    public class EssScenarioCopyOptions
    {
        /// <summary>
        /// Copies the comments.
        /// </summary>
        public bool Comments { get; set; }

        /// <summary>
        /// Copies the values the scenario holds. Without them the copy's cells show the base data.
        /// </summary>
        public bool Data { get; set; }

        /// <summary>
        /// Copies the approvers.
        /// </summary>
        public bool Approvers { get; set; }

        /// <summary>
        /// Copies the participants.
        /// </summary>
        public bool Participants { get; set; }
    }
}
