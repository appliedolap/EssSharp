using System.Collections.Generic;

namespace EssSharp
{
    /// <summary>
    /// How an application is encrypted, and how it can be.
    /// </summary>
    public class EssApplicationEncryption
    {
        /// <summary />
        /// <param name="mode">The encryption mode of the application.</param>
        /// <param name="availableTypes">The types of encryption the server has for the application.</param>
        public EssApplicationEncryption( int mode, List<string> availableTypes = null )
        {
            Mode           = mode;
            AvailableTypes = availableTypes ?? new List<string>();
        }

        /// <summary>
        /// The types of encryption the server has for the application, such as <c>OCID</c>. Empty when the server cannot encrypt it.
        /// </summary>
        public List<string> AvailableTypes { get; }

        /// <summary>
        /// The encryption mode as the server numbers it: 0 is no encryption, and 2 is encryption with a key held in a vault.
        /// </summary>
        public int Mode { get; }

        /// <inheritdoc />
        public override string ToString() => $"{nameof(EssApplicationEncryption)} {{ {nameof(Mode)} = {Mode}, {nameof(AvailableTypes)} = {string.Join(", ", AvailableTypes)} }}";
    }
}
