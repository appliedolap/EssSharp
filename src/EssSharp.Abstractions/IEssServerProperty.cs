using System;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// A Provider Services configuration property of a server, such as a network timeout. The name of the property is <see cref="IEssObject.Name"/>.
    /// </summary>
    public interface IEssServerProperty : IEssObject
    {
        /// <summary>
        /// The value of the property.
        /// </summary>
        public string Value { get; }

        /// <summary>
        /// Deletes this property from the server.
        /// </summary>
        public void Delete();

        /// <summary>
        /// Asynchronously deletes this property from the server.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task DeleteAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Changes the value of this property.
        /// </summary>
        /// <param name="value">The new value.</param>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public void Update( string value );

        /// <summary>
        /// Asynchronously changes the value of this property.
        /// </summary>
        /// <param name="value">The new value.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public Task UpdateAsync( string value, CancellationToken cancellationToken = default );
    }
}
