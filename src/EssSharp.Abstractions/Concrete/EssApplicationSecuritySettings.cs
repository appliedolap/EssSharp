namespace EssSharp
{
    /// <summary>
    /// What an application allows its users to do.
    /// </summary>
    public class EssApplicationSecuritySettings
    {
        /// <summary />
        /// <param name="allowCommands">Whether the application allows commands.</param>
        /// <param name="allowConnects">Whether the application allows connections.</param>
        /// <param name="allowUpdates">Whether the application allows updates.</param>
        public EssApplicationSecuritySettings( bool allowCommands, bool allowConnects, bool allowUpdates )
        {
            AllowCommands = allowCommands;
            AllowConnects = allowConnects;
            AllowUpdates  = allowUpdates;
        }

        /// <summary>
        /// Whether the application allows commands.
        /// </summary>
        public bool AllowCommands { get; }

        /// <summary>
        /// Whether the application allows connections.
        /// </summary>
        public bool AllowConnects { get; }

        /// <summary>
        /// Whether the application allows updates.
        /// </summary>
        public bool AllowUpdates { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssApplicationSecuritySettings)} {{ {nameof(AllowCommands)} = {AllowCommands}, {nameof(AllowConnects)} = {AllowConnects}, {nameof(AllowUpdates)} = {AllowUpdates} }}";
    }
}
