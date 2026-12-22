namespace EssSharp
{
    /// <summary>
    /// The part a user takes in a scenario.
    /// </summary>
    public enum EssScenarioRole
    {
        /// <summary>The user who owns the scenario.</summary>
        Owner,
        /// <summary>A user who works on the scenario's data.</summary>
        Participant,
        /// <summary>A user who approves or rejects the scenario.</summary>
        Approver
    }
}
