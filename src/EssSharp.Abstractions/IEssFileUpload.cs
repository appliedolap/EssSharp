using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// An upload of a file in parts. The server has registered the file and takes the parts of it, in any order, until the upload is committed,
    /// which makes the file of the parts, or aborted, which deletes them.
    /// </summary>
    /// <remarks>
    /// The file is not in its folder until the upload is committed. The server does not replace a part that is uploaded again by its number: it keeps both,
    /// makes the file of both (the parts in the order of their numbers, and the two of that number one after the other in the order that they were uploaded), and refuses a commit that is told of the entity tag of that number. So each
    /// number is uploaded once, and an upload that went wrong is aborted and made again. An upload that is not going to be committed is aborted.
    /// </remarks>
    public interface IEssFileUpload : IEssObject
    {
        #region IEssObject Properties

        /// <summary>
        /// Returns the name of the file that the upload makes.
        /// </summary>
        public new string Name { get; }

        #endregion

        #region Properties

        /// <summary>
        /// Returns the folder that the file is uploaded to.
        /// </summary>
        IEssFolder Folder { get; }

        /// <summary>
        /// Returns the path of the file that the upload makes.
        /// </summary>
        string FullPath { get; }

        /// <summary>
        /// Returns the ID that the server gave the upload, which every request of the upload carries.
        /// </summary>
        string UploadId { get; }

        /// <summary>
        /// Returns the parts that were uploaded, in the order of their numbers.
        /// </summary>
        IReadOnlyList<EssFilePart> Parts { get; }

        #endregion

        #region Methods

        /// <summary>
        /// Uploads a part of the file.
        /// </summary>
        /// <param name="partNumber">The number of the part, from 1. The parts make the file in the order of their numbers, which need not follow each other.</param>
        /// <param name="stream">The content of the part, which is read from the stream's current position to its end.</param>
        /// <returns>The part, with the entity tag that the server gave it.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The part number is less than 1.</exception>
        /// <exception cref="ArgumentNullException">The stream is null.</exception>
        /// <exception cref="InvalidOperationException">The part number was uploaded to this upload already, or is being uploaded to it.</exception>
        /// <exception cref="Exception">The server refused the request, as it does for an upload that was committed or aborted.</exception>
        /// <remarks>The server takes a part of any size, even above what <see cref="EssUploadConfiguration"/> gives, and of no size, and a part number that is
        /// negative or above the number of parts that it gives, which is why a number below 1 is refused here. A part whose upload failed here is not one of the
        /// <see cref="Parts"/> and may be uploaded again, though the server may have taken it all the same, and then holds it twice. The upload of a part reads the
        /// stream, so the stream of a part whose upload failed may be at its end: rewind it, or give the part a new stream, before the part is uploaded again, as the
        /// server takes a part of no size without a word and the file would be made without the content of the part. The part is read into memory to be sent.</remarks>
        EssFilePart UploadPart( int partNumber, Stream stream );

        /// <summary>
        /// Asynchronously uploads a part of the file.
        /// </summary>
        /// <param name="partNumber">The number of the part, from 1. The parts make the file in the order of their numbers, which need not follow each other.</param>
        /// <param name="stream">The content of the part, which is read from the stream's current position to its end.</param>
        /// <param name="cancellationToken" />
        /// <returns>The part, with the entity tag that the server gave it.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The part number is less than 1.</exception>
        /// <exception cref="ArgumentNullException">The stream is null.</exception>
        /// <exception cref="InvalidOperationException">The part number was uploaded to this upload already, or is being uploaded to it.</exception>
        /// <exception cref="Exception">The server refused the request, as it does for an upload that was committed or aborted.</exception>
        /// <remarks>The server takes a part of any size, even above what <see cref="EssUploadConfiguration"/> gives, and of no size, and a part number that is
        /// negative or above the number of parts that it gives, which is why a number below 1 is refused here. A part whose upload failed here is not one of the
        /// <see cref="Parts"/> and may be uploaded again, though the server may have taken it all the same, and then holds it twice. The upload of a part reads the
        /// stream, so the stream of a part whose upload failed may be at its end: rewind it, or give the part a new stream, before the part is uploaded again, as the
        /// server takes a part of no size without a word and the file would be made without the content of the part. The part is read into memory to be sent.</remarks>
        Task<EssFilePart> UploadPartAsync( int partNumber, Stream stream, CancellationToken cancellationToken = default );

        /// <summary>
        /// Commits the upload, which makes the file of the parts that were uploaded.
        /// </summary>
        /// <returns>The file, as it is in its folder.</returns>
        /// <exception cref="InvalidOperationException">A part is still being uploaded.</exception>
        /// <exception cref="Exception">The server refused the request, as it does for an upload with no part, and for one that was committed or aborted. An upload
        /// that the server refused to commit because of a part is as it was, and may be committed again or aborted. The message says that the upload was committed,
        /// when the server made the file and it is the file that could not be got from its folder.</exception>
        /// <remarks>The server makes the file of every part that it holds, whether or not it is told of the part, so a part whose upload failed here after the
        /// server took it is in the file. It refuses the commit when a part that it is told of is not the part it holds by that number and entity tag. Once the server
        /// made the file the ID of the upload is spent, so an upload whose file could not be got is not committed or aborted again, nor made again with
        /// <c>overwrite</c>, which deletes the file: the file is got from the folder. A cancellation that comes after the server made the file is thrown as one, and
        /// the file is in its folder.</remarks>
        IEssFile Commit();

        /// <summary>
        /// Asynchronously commits the upload, which makes the file of the parts that were uploaded.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>The file, as it is in its folder.</returns>
        /// <exception cref="InvalidOperationException">A part is still being uploaded.</exception>
        /// <exception cref="Exception">The server refused the request, as it does for an upload with no part, and for one that was committed or aborted. An upload
        /// that the server refused to commit because of a part is as it was, and may be committed again or aborted. The message says that the upload was committed,
        /// when the server made the file and it is the file that could not be got from its folder.</exception>
        /// <remarks>The server makes the file of every part that it holds, whether or not it is told of the part, so a part whose upload failed here after the
        /// server took it is in the file. It refuses the commit when a part that it is told of is not the part it holds by that number and entity tag. Once the server
        /// made the file the ID of the upload is spent, so an upload whose file could not be got is not committed or aborted again, nor made again with
        /// <c>overwrite</c>, which deletes the file: the file is got from the folder. A cancellation that comes after the server made the file is thrown as one, and
        /// the file is in its folder.</remarks>
        Task<IEssFile> CommitAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Aborts the upload, which deletes the parts that were uploaded and makes no file.
        /// </summary>
        /// <exception cref="Exception">The server refused the request, as it does for an upload that was committed or aborted.</exception>
        void Abort();

        /// <summary>
        /// Asynchronously aborts the upload, which deletes the parts that were uploaded and makes no file.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refused the request, as it does for an upload that was committed or aborted.</exception>
        Task AbortAsync( CancellationToken cancellationToken = default );

        #endregion
    }
}
