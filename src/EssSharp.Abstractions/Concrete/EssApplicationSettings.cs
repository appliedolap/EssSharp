namespace EssSharp
{
    /// <summary>
    /// The settings of an application.
    /// </summary>
    public class EssApplicationSettings
    {
        /// <summary />
        /// <param name="general">The general settings of the application.</param>
        /// <param name="startup">How the application is started. Null if the server's answer leaves it out.</param>
        /// <param name="security">What the application allows its users to do. Null if the server's answer leaves it out.</param>
        public EssApplicationSettings( EssApplicationGeneralSettings general, EssApplicationStartupSettings startup, EssApplicationSecuritySettings security )
        {
            General  = general;
            Startup  = startup;
            Security = security;
        }

        /// <summary>
        /// The general settings of the application.
        /// </summary>
        public EssApplicationGeneralSettings General { get; }

        /// <summary>
        /// How the application is started. Null if the server's answer leaves it out.
        /// </summary>
        public EssApplicationStartupSettings Startup { get; }

        /// <summary>
        /// What the application allows its users to do. Null if the server's answer leaves it out.
        /// </summary>
        public EssApplicationSecuritySettings Security { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssApplicationSettings)} {{ {nameof(General)} = {General}, {nameof(Startup)} = {Startup}, {nameof(Security)} = {Security} }}";
    }
}
