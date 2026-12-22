using System.Diagnostics.CodeAnalysis;
using System.Runtime.Serialization;

using Newtonsoft.Json;

namespace EssSharp.Model
{
    /// <summary />
    public partial class AVClientInfo
    {
        /// <summary>
        /// A serialization-only copy of <see cref="Enabled"/>.
        /// </summary>
        /// <remarks>
        /// The server gives <c>enabled</c>, but its own web interface sends <c>enable</c> when it saves the settings, so both are sent.
        /// </remarks>
        [DataMember(Name = "enable", EmitDefaultValue = true)]
        [JsonProperty]
        [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "This property is not referenced by code but is needed for serialization.")]
        private bool Enable => Enabled;
    }
}
