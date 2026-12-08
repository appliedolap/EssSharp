using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary />
    public interface IEssApplicationConfiguration : IEssObject
    {
        /// <summary>
        /// Returns the application that this configuration is associated with
        /// </summary>
        IEssApplication Application { get; }

        /// <summary>
        /// Returns the key of this configuration, which is the name of the setting it makes. The server matches a key without regard to
        /// case, and answers it as it was asked for, so a configuration asked for in another case has the key in that case. A setting made
        /// for a single cube has the cube's name in its key, as in <c>CALCCACHE Basic</c>, and that is the key to get, edit or delete it by.
        /// </summary>
        public string Key { get; }

        /// <summary>
        /// Returns the value of this configuration, as it was last read from the server or edited.
        /// </summary>
        public string Value { get; }

        /// <summary>
        /// Deletes this configuration from the application.
        /// </summary>
        /// <remarks>The server refuses a configuration the application does not have, and this throws.</remarks>
        public void Delete();

        /// <summary>
        /// Asynchronously deletes this configuration from the application.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <remarks>The server refuses a configuration the application does not have, and this throws.</remarks>
        public Task DeleteAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Edits the value of this configuration. This then has the value the server stored, which is not always the value given: the
        /// server drops the whitespace around a value.
        /// </summary>
        /// <param name="value">The new value.</param>
        /// <returns>This configuration, as edited.</returns>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        /// <remarks>
        /// The server refuses an empty value, and a configuration the application does not have: an edit never adds one. It does not check
        /// the value of every setting. It stored MAYBE for <c>IGNORECONSTANTS</c>, which is written <c>TRUE | FALSE</c>, and refused it for
        /// <c>SUPNA</c>, which is written <c>ON | OFF</c>, with HTTP 400, which this throws. It stores a value of non-ASCII characters as given.
        /// <para>
        /// A value is one word. The server splits one of several at its first whitespace and takes the first word for part of the key. An
        /// edit of <c>IGNORECONSTANTS</c> to <c>c d</c> removed that configuration, stored <c>IGNORECONSTANTS c</c> with the value <c>d</c>,
        /// and answered HTTP 400, which this throws, with this object left as it was.
        /// </para>
        /// </remarks>
        public IEssApplicationConfiguration Edit( string value );

        /// <summary>
        /// Asynchronously edits the value of this configuration. This then has the value the server stored, which is not always the value
        /// given: the server drops the whitespace around a value.
        /// </summary>
        /// <param name="value">The new value.</param>
        /// <param name="cancellationToken" />
        /// <returns>This configuration, as edited.</returns>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        /// <remarks>
        /// The server refuses an empty value, and a configuration the application does not have: an edit never adds one. It does not check
        /// the value of every setting. It stored MAYBE for <c>IGNORECONSTANTS</c>, which is written <c>TRUE | FALSE</c>, and refused it for
        /// <c>SUPNA</c>, which is written <c>ON | OFF</c>, with HTTP 400, which this throws. It stores a value of non-ASCII characters as given.
        /// <para>
        /// A value is one word. The server splits one of several at its first whitespace and takes the first word for part of the key. An
        /// edit of <c>IGNORECONSTANTS</c> to <c>c d</c> removed that configuration, stored <c>IGNORECONSTANTS c</c> with the value <c>d</c>,
        /// and answered HTTP 400, which this throws, with this object left as it was.
        /// </para>
        /// </remarks>
        public Task<IEssApplicationConfiguration> EditAsync( string value, CancellationToken cancellationToken = default );
    }
}
