using System.Collections.Generic;

namespace EssSharp
{
    /// <summary>
    /// A cell whose value in a scenario differs from the base data.
    /// </summary>
    public class EssScenarioChange
    {
        /// <summary />
        /// <param name="members">The member of each dimension that names the cell, by the name of the dimension.</param>
        /// <param name="baseValue">The value in the base data.</param>
        /// <param name="scenarioValue">The value in the scenario.</param>
        public EssScenarioChange( IReadOnlyDictionary<string, string> members, string baseValue, string scenarioValue )
        {
            Members       = members;
            BaseValue     = baseValue;
            ScenarioValue = scenarioValue;
        }

        /// <summary>
        /// The member of each dimension that names the cell, by the name of the dimension.
        /// </summary>
        public IReadOnlyDictionary<string, string> Members { get; }

        /// <summary>
        /// The value in the base data, as the server writes it: a number, or <c>#Missing</c> when the cell holds nothing.
        /// </summary>
        public string BaseValue { get; }

        /// <summary>
        /// The value in the scenario, as the server writes it.
        /// </summary>
        public string ScenarioValue { get; }

        /// <inheritdoc />
        public override string ToString() => $"{nameof(EssScenarioChange)} {{ {nameof(BaseValue)} = {BaseValue}, {nameof(ScenarioValue)} = {ScenarioValue} }}";
    }
}
