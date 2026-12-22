namespace EssSharp
{
    /// <summary>
    /// A user who works on a scenario.
    /// </summary>
    public class EssScenarioParticipant
    {
        /// <summary />
        /// <param name="id">The user's ID.</param>
        /// <param name="name">The user's display name.</param>
        /// <param name="email">The user's email.</param>
        public EssScenarioParticipant( string id, string name, string email )
        {
            Id    = id;
            Name  = name;
            Email = email;
        }

        /// <summary>
        /// The user's ID, as it was given when the participant was added.
        /// </summary>
        public string Id { get; }

        /// <summary>
        /// The user's display name.
        /// </summary>
        public string Name { get; }

        /// <summary />
        public string Email { get; }

        /// <inheritdoc />
        public override string ToString() => $"{nameof(EssScenarioParticipant)} {{ {nameof(Id)} = {Id} }}";
    }
}
