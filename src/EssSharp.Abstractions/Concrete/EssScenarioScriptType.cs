namespace EssSharp
{
    /// <summary>
    /// The three calculation scripts of a scenario.
    /// </summary>
    public enum EssScenarioScriptType
    {
        /// <summary>A type this library does not know.</summary>
        Unknown = 0,
        /// <summary>Brings the base data into the scenario.</summary>
        Refresh = 1,
        /// <summary>Removes the scenario's own values.</summary>
        Clear = 2,
        /// <summary>Writes the scenario's values to the base data.</summary>
        Apply = 3
    }
}
