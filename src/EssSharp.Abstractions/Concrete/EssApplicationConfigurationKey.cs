namespace EssSharp
{
    /// <summary>
    /// A setting that an application can be configured with, as the server describes it: what it is for, and how it is written.
    /// </summary>
    public class EssApplicationConfigurationKey
    {
        /// <summary />
        /// <param name="key">The key of the setting.</param>
        /// <param name="description">What the setting is for.</param>
        /// <param name="syntax">How the setting is written, such as <c>CALCTRACE OFF | ON</c>.</param>
        /// <param name="example">An example of the setting, such as <c>CALCTRACE ON</c>.</param>
        public EssApplicationConfigurationKey( string key, string description, string syntax, string example )
        {
            Key         = key;
            Description = description;
            Syntax      = syntax;
            Example     = example;
        }

        /// <summary>
        /// The key of the setting, which is the name of the configuration that sets it.
        /// </summary>
        public string Key { get; }

        /// <summary>
        /// What the setting is for.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// How the setting is written, such as <c>CALCTRACE OFF | ON</c>. A setting that can be made for a single cube is written with
        /// the cube's name before its value, as <c>CALCCACHE [dbname] TRUE | FALSE</c> is.
        /// </summary>
        public string Syntax { get; }

        /// <summary>
        /// An example of the setting, such as <c>CALCTRACE ON</c>.
        /// </summary>
        public string Example { get; }

        /// <inheritdoc />
        public override string ToString() => $"{nameof(EssApplicationConfigurationKey)} {{ {nameof(Key)} = {Key}, {nameof(Syntax)} = {Syntax} }}";
    }
}
