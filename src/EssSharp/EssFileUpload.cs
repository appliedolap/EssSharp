using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;

namespace EssSharp
{
    /// <summary>
    /// Represents the upload of a file to a folder in parts.
    /// </summary>
    public class EssFileUpload : EssObject, IEssFileUpload
    {
        #region Private Data

        private readonly EssFolder _folder;
        private readonly string    _name;
        private readonly string    _uploadId;

        // The entity tag of each part by its number, which the server is told of when the upload is committed, and the numbers of the parts that are being uploaded.
        // Parts are uploaded at the same time, and a number is uploaded once: the server keeps a part that is uploaded again beside the first.
        private readonly SortedDictionary<int, string> _parts     = new SortedDictionary<int, string>();
        private readonly HashSet<int>                  _uploading = new HashSet<int>();
        private readonly object                        _partsLock = new object();

        // Whether the server committed the upload, which makes the file and spends the ID of the upload.
        private bool _committed;

        #endregion

        #region Constructors

        /// <summary />
        internal EssFileUpload( EssFolder folder, string name, string uploadId ) : base(folder?.Configuration, folder?.Client)
        {
            _folder = folder ??
                throw new ArgumentNullException(nameof(folder), $"A {nameof(folder)} is required to create an {nameof(EssFileUpload)}.");

            _name = name ??
                throw new ArgumentNullException(nameof(name), $"A {nameof(name)} is required to create an {nameof(EssFileUpload)}.");

            _uploadId = uploadId ??
                throw new ArgumentNullException(nameof(uploadId), $"An {nameof(uploadId)} is required to create an {nameof(EssFileUpload)}.");
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name => _name;

        /// <inheritdoc />
        public override EssType Type => EssType.FileUpload;

        #endregion

        #region IEssFileUpload Properties

        /// <inheritdoc />
        public IEssFolder Folder => _folder;

        /// <inheritdoc />
        public string FullPath => $"{_folder.FullPath?.TrimEnd('/')}/{_name}";

        /// <inheritdoc />
        public string UploadId => _uploadId;

        /// <inheritdoc />
        public IReadOnlyList<EssFilePart> Parts
        {
            get
            {
                lock ( _partsLock )
                    return _parts.Select(part => new EssFilePart(part.Key, part.Value)).ToList();
            }
        }

        #endregion

        #region IEssFileUpload Methods

        /// <inheritdoc />
        public EssFilePart UploadPart( int partNumber, Stream stream ) => UploadPartAsync(partNumber, stream).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<EssFilePart> UploadPartAsync( int partNumber, Stream stream, CancellationToken cancellationToken = default )
        {
            if ( partNumber < 1 )
                throw new ArgumentOutOfRangeException(nameof(partNumber), partNumber, "The number of a part is 1 or more.");

            if ( stream is null )
                throw new ArgumentNullException(nameof(stream), "A stream is required to upload a part.");

            lock ( _partsLock )
                if ( _parts.ContainsKey(partNumber) || !_uploading.Add(partNumber) )
                    throw new InvalidOperationException($@"Part {partNumber} of file ""{_name}"" is uploaded already. The server keeps a part that is uploaded again beside the first, and refuses to commit the upload.");

            try
            {
                var api = GetApi<FilesApi>();

                if ( await api.FilesUploadPartAsync(ApiPath, partNumber, _uploadId, stream, 0, cancellationToken).ConfigureAwait(false) is not { Response: { Etag: { } eTag } } )
                    throw new Exception("Received an empty or invalid response.");

                lock ( _partsLock )
                    _parts[partNumber] = eTag;

                return new EssFilePart(partNumber, eTag);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to upload part {partNumber} of file ""{_name}"". {e.Message}{CommittedNote}", e);
            }
            finally
            {
                lock ( _partsLock )
                    _uploading.Remove(partNumber);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFile"/> object.</returns>
        public IEssFile Commit() => CommitAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFile"/> object.</returns>
        public async Task<IEssFile> CommitAsync( CancellationToken cancellationToken = default )
        {
            // The server makes the file of the parts that it holds when it is asked, so a part that is on its way may or may not be in the file.
            lock ( _partsLock )
                if ( _uploading.Count > 0 )
                    throw new InvalidOperationException($@"Part {string.Join(", ", _uploading.OrderBy(number => number))} of file ""{_name}"" is still being uploaded. Wait for the parts before the commit.");

            try
            {
                var api = GetApi<FilesApi>();

                // The server is told of the parts by their numbers, which it reads as integers, and by the entity tags it gave them.
                Dictionary<string, string> parts;

                lock ( _partsLock )
                    parts = _parts.ToDictionary(part => part.Key.ToString(CultureInfo.InvariantCulture), part => part.Value);

                if ( await api.FilesUploadCommitAsync(ApiPath, _uploadId, parts, 0, cancellationToken).ConfigureAwait(false) is null )
                    throw new Exception("Received an empty or invalid response.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to commit the upload of file ""{_name}"". {e.Message}{CommittedNote}", e);
            }

            lock ( _partsLock )
                _committed = true;

            // The file is made and the ID of the upload is spent, so a file that cannot be got from its folder is not a commit that failed: it is said so, as a caller who
            // took it for one would commit or abort the upload again, or make it again with overwrite, which deletes the file that was just made.
            try
            {
                return await _folder.GetFileAsync(_name, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"The upload of file ""{_name}"" was committed, which made the file and spent the ID of the upload, but the file could not be got from its folder. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Abort() => AbortAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task AbortAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<FilesApi>();

                await api.FilesAbortUploadAsync(ApiPath, _uploadId, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to abort the upload of file ""{_name}"". {e.Message}{CommittedNote}", e);
            }
        }

        #endregion

        #region Private Properties

        /// <summary>
        /// Gives the sentence that follows the server's refusal of a request once the upload was committed, as the server has no such upload any more to commit, abort or add
        /// a part to, and nothing otherwise.
        /// </summary>
        private string CommittedNote
        {
            get
            {
                lock ( _partsLock )
                    return _committed ? " The upload was committed, which spends its ID." : string.Empty;
            }
        }

        /// <summary>
        /// Gives the path of the file as the requests of the API take it, without the slash that they put before it.
        /// </summary>
        private string ApiPath => $"{_folder.FullPath?.Trim('/')}/{_name}";

        #endregion
    }
}
