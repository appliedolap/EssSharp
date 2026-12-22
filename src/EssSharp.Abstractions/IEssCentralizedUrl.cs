using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// An entry of the centralized URL list of a server: a name (an alias) for the URL of an Essbase server. The name is <see cref="IEssObject.Name"/>.
    /// </summary>
    public interface IEssCentralizedUrl : IEssObject
    {
        /// <summary>
        /// The URL of the Essbase server.
        /// </summary>
        public string Url { get; }

        /// <summary>
        /// Deletes this entry from the centralized URL list.
        /// </summary>
        /// <remarks>Nothing stops this for the server's own entry, named <c>Localhost</c>, so leave that one out when working through a list.</remarks>
        public void Delete();

        /// <summary>
        /// Asynchronously deletes this entry from the centralized URL list.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <remarks>Nothing stops this for the server's own entry, named <c>Localhost</c>, so leave that one out when working through a list.</remarks>
        public Task DeleteAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the applications and cubes of the Essbase server of this entry, as the server lists them for making a read-only cluster.
        /// </summary>
        /// <returns>The names of the cubes, by the name of the application.</returns>
        /// <remarks>The server refuses a name that it does not know, with HTTP 500, which this throws as an exception.</remarks>
        public Dictionary<string, List<string>> GetApplicationCubes();

        /// <summary>
        /// Asynchronously returns the applications and cubes of the Essbase server of this entry, as the server lists them for making a read-only cluster.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>The names of the cubes, by the name of the application.</returns>
        /// <remarks>The server refuses a name that it does not know, with HTTP 500, which this throws as an exception.</remarks>
        public Task<Dictionary<string, List<string>>> GetApplicationCubesAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Changes the URL of this entry.
        /// </summary>
        /// <param name="url">The new URL of the Essbase server.</param>
        /// <exception cref="ArgumentException">The URL is null, empty or whitespace.</exception>
        /// <remarks>Nothing stops this for the server's own entry, named <c>Localhost</c>, so leave that one out when working through a list.</remarks>
        public void Update( string url );

        /// <summary>
        /// Asynchronously changes the URL of this entry.
        /// </summary>
        /// <param name="url">The new URL of the Essbase server.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException">The URL is null, empty or whitespace.</exception>
        /// <remarks>Nothing stops this for the server's own entry, named <c>Localhost</c>, so leave that one out when working through a list.</remarks>
        public Task UpdateAsync( string url, CancellationToken cancellationToken = default );
    }
}
