namespace EssSharp
{
    /// <summary>
    /// One of the calculation scripts of a scenario.
    /// </summary>
    public class EssScenarioScript
    {
        /// <summary />
        /// <param name="type">Which of the scripts this is.</param>
        /// <param name="content">The text of the script.</param>
        public EssScenarioScript( EssScenarioScriptType type, string content )
        {
            Type    = type;
            Content = content;
        }

        /// <summary>
        /// Which of the scripts this is.
        /// </summary>
        public EssScenarioScriptType Type { get; }

        /// <summary>
        /// The text of the script.
        /// </summary>
        public string Content { get; }

        /// <inheritdoc />
        public override string ToString() => $"{nameof(EssScenarioScript)} {{ {nameof(Type)} = {Type}, {nameof(Content)} = {Content} }}";
    }
}
