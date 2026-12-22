using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary />
    public class EssPerformanceFile : EssObject, IEssPerformanceFile
    {
        #region Private Data

        private readonly PerformanceFile _file;

        #endregion

        #region Constructors

        /// <summary />
        internal EssPerformanceFile( PerformanceFile file, EssServer server ) : base(server?.Configuration, server?.Client)
        {
            _file = file ??
                throw new ArgumentNullException(nameof(file), $"An API model {nameof(file)} is required to create an {nameof(EssPerformanceFile)}.");

            if ( server is null )
                throw new ArgumentNullException(nameof(server), $"An {nameof(EssServer)} {nameof(server)} is required to create an {nameof(EssPerformanceFile)}.");

            if ( string.IsNullOrWhiteSpace(file.Name) )
                throw new ArgumentException($"A file without a name cannot be an {nameof(EssPerformanceFile)}.", nameof(file));
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name => _file.Name;

        /// <inheritdoc />
        public override EssType Type => EssType.PerformanceFile;

        #endregion

        #region IEssPerformanceFile Members

        /// <inheritdoc />
        public DateTimeOffset LastModified => DateTimeOffset.FromUnixTimeMilliseconds(_file.LastmodifiedMillis);

        /// <inheritdoc />
        public long Size => _file.Size;

        /// <inheritdoc />
        /// <returns>A stream of the file.</returns>
        public Stream Download() => DownloadAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A stream of the file.</returns>
        public async Task<Stream> DownloadAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                return await GetApi<PerformanceAnalyzerApi>().PerformanceDownloadAsync(Name, 0, cancellationToken).ConfigureAwait(false) ??
                    throw new Exception("Received an empty or invalid response.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to download the performance file ""{Name}"". {e.Message}", e);
            }
        }

        #endregion

        /// <summary>
        /// Returns a textual description of this file.
        /// </summary>
        public override string ToString() =>
            $"{nameof(EssPerformanceFile)} {{ {nameof(Name)} = {Name}, {nameof(Size)} = {Size} }}";
    }
}
