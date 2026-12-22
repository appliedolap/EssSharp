using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// A stream of records that is sent to a cube in as many parts as needed, and then ended: <see cref="IEssDataLoadStream"/> or
    /// <see cref="IEssDimensionBuildStream"/>.
    /// </summary>
    /// <remarks>
    /// A stream lives in the server session that started it, so the stream keeps to that session, and no other request uses it until the
    /// stream has ended, and <see cref="IEssServer.SignOut(bool)"/> does not sign out of it. The requests of one stream are sent one at a
    /// time. A stream does nothing on its own when it is no longer used: end it.
    /// </remarks>
    public interface IEssStream : IEssObject
    {
        /// <summary>
        /// Returns the cube the stream is sent to.
        /// </summary>
        public IEssCube Cube { get; }

        /// <summary>
        /// Returns the ID the server gave the stream, which is also its <see cref="IEssObject.Name"/>.
        /// </summary>
        public string StreamId { get; }

        /// <summary>
        /// Returns whether this object has seen the stream end, after which it sends nothing more.
        /// </summary>
        public bool IsEnded { get; }

        /// <summary>
        /// Sends records to the stream.
        /// </summary>
        /// <param name="data">The records, in text. The server reads what one call sends as whole records, so a record cannot be split between two
        /// calls, and no line break is needed at the end.</param>
        /// <exception cref="System.ArgumentException">The data is null or empty, which the server refuses.</exception>
        /// <exception cref="System.InvalidOperationException">The stream has ended.</exception>
        /// <exception cref="System.Exception">The server refuses the request, for example because it no longer has the stream.</exception>
        public void Send( string data );

        /// <summary>
        /// Asynchronously sends records to the stream.
        /// </summary>
        /// <param name="data">The records, in text. The server reads what one call sends as whole records, so a record cannot be split between two
        /// calls, and no line break is needed at the end.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="System.ArgumentException">The data is null or empty, which the server refuses.</exception>
        /// <exception cref="System.InvalidOperationException">The stream has ended.</exception>
        /// <exception cref="System.Exception">The server refuses the request, for example because it no longer has the stream.</exception>
        public Task SendAsync( string data, CancellationToken cancellationToken = default );

        /// <summary>
        /// Ends the stream.
        /// </summary>
        /// <returns>What the server says became of the stream.</returns>
        /// <exception cref="System.InvalidOperationException">The stream has ended.</exception>
        /// <exception cref="System.Exception">The server refuses the request, or says that what the stream was to do failed.</exception>
        public string End();

        /// <summary>
        /// Asynchronously ends the stream.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>What the server says became of the stream.</returns>
        /// <exception cref="System.InvalidOperationException">The stream has ended.</exception>
        /// <exception cref="System.Exception">The server refuses the request, or says that what the stream was to do failed.</exception>
        public Task<string> EndAsync( CancellationToken cancellationToken = default );
    }
}
