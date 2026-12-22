using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// A streaming data load, started by <see cref="IEssCube.StartDataLoadStream(string, string)"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Send the data with <see cref="IEssStream.Send(string)"/> and then call <see cref="IEssStream.End"/>. The server loads what was sent when
    /// the stream is ended, so the cube has none of it until then. <see cref="Abort"/> drops the stream and loads nothing.
    /// </para>
    /// <para>
    /// End a stream unless what was sent must not be loaded. The server keeps hold of a load that was not ended, aborted or not: stopping the
    /// application of the cube afterwards took about two minutes in Essbase 26.1.
    /// </para>
    /// <para>
    /// <see cref="IEssStream.End"/> returns what the server says, such as <c>Data load completed successfully</c>. A load that rejected records
    /// is not an error: the server says <c>Data load completed with warnings</c> and names the file of the rejected records, which is in the
    /// cube's folder. A load that fails is an exception, and the stream is over all the same.
    /// </para>
    /// </remarks>
    public interface IEssDataLoadStream : IEssStream
    {
        /// <summary>
        /// Ends the stream without loading what was sent, by signing out of the session the stream lives in.
        /// </summary>
        /// <remarks>The server has no request that drops a stream. See <see cref="IEssDataLoadStream"/> for what it keeps hold of.</remarks>
        /// <exception cref="System.InvalidOperationException">The stream has ended.</exception>
        /// <exception cref="System.Exception">The session could not be signed out.</exception>
        public void Abort();

        /// <summary>
        /// Asynchronously ends the stream without loading what was sent, by signing out of the session the stream lives in.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <remarks>The server has no request that drops a stream. See <see cref="IEssDataLoadStream"/> for what it keeps hold of.</remarks>
        /// <exception cref="System.InvalidOperationException">The stream has ended.</exception>
        /// <exception cref="System.Exception">The session could not be signed out.</exception>
        public Task AbortAsync( CancellationToken cancellationToken = default );
    }
}
