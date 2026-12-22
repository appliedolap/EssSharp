namespace EssSharp
{
    /// <summary>
    /// Where a scenario is in its approval workflow.
    /// </summary>
    public enum EssScenarioState
    {
        /// <summary>A state this library does not know.</summary>
        Unknown = 0,
        /// <summary>Open for work. The server's messages call this state "InProgress".</summary>
        New = 1,
        /// <summary>Waiting for its approvers.</summary>
        Submitted = 2,
        /// <summary>Approved by every approver.</summary>
        Approved = 3,
        /// <summary>Rejected by an approver.</summary>
        Rejected = 4,
        /// <summary>Its changes have been written to the base data.</summary>
        Applied = 5
    }
}
