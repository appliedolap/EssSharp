using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// A data file of Performance Analyzer. The name of the file is <see cref="IEssObject.Name"/>.
    /// </summary>
    public interface IEssPerformanceFile : IEssObject
    {
        /// <summary>
        /// When the file was last written.
        /// </summary>
        public DateTimeOffset LastModified { get; }

        /// <summary>
        /// The size of the file in bytes.
        /// </summary>
        public long Size { get; }

        /// <summary>
        /// Downloads the file.
        /// </summary>
        /// <returns>A stream of the file, which is read into memory in full.</returns>
        /// <remarks>A service administrator is required. The server answers HTTP 500 for a file that is gone, which this throws as an exception.</remarks>
        public Stream Download();

        /// <summary>
        /// Asynchronously downloads the file.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>A stream of the file, which is read into memory in full.</returns>
        /// <remarks>A service administrator is required. The server answers HTTP 500 for a file that is gone, which this throws as an exception.</remarks>
        public Task<Stream> DownloadAsync( CancellationToken cancellationToken = default );
    }
}
