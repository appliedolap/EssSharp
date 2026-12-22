using System;

namespace EssSharp
{
    /// <summary>
    /// A user who approves or rejects a scenario.
    /// </summary>
    public class EssScenarioApprover
    {
        /// <summary />
        /// <param name="id">The user's ID.</param>
        /// <param name="name">The user's display name.</param>
        /// <param name="email">The user's email.</param>
        /// <param name="approved">Whether the user has approved the scenario.</param>
        /// <param name="approvedTime">When the user approved the scenario, in UTC.</param>
        public EssScenarioApprover( string id, string name, string email, bool approved, DateTime? approvedTime )
        {
            Id           = id;
            Name         = name;
            Email        = email;
            Approved     = approved;
            ApprovedTime = approvedTime;
        }

        /// <summary>
        /// The user's ID, as it was given when the approver was added.
        /// </summary>
        public string Id { get; }

        /// <summary>
        /// The user's display name.
        /// </summary>
        public string Name { get; }

        /// <summary />
        public string Email { get; }

        /// <summary>
        /// Whether the user has approved the scenario.
        /// </summary>
        public bool Approved { get; }

        /// <summary>
        /// When the user approved the scenario, in UTC, or null when the user has not.
        /// </summary>
        public DateTime? ApprovedTime { get; }

        /// <inheritdoc />
        public override string ToString() => $"{nameof(EssScenarioApprover)} {{ {nameof(Id)} = {Id}, {nameof(Approved)} = {Approved} }}";
    }
}
