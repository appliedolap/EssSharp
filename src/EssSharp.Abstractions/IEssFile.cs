using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;


namespace EssSharp
{
    /// <summary />
    public interface IEssFile : IEssObject
    {
        #region Properties

        /// <summary>
        /// Returns the server that contains this file.
        /// </summary>
        IEssServer Server { get; }

        /// <summary>
        /// Returns the full path of the file.
        /// </summary>
        string FullPath { get; }

        /// <summary>
        /// Returns the full path of the parent folder.
        /// </summary>
        string ParentPath { get; }

        #endregion

        #region Methods

        /// <summary>
        /// Copy a file from source to destination
        /// </summary>
        /// <param name="newFilePath"></param>
        /// <param name="overwrite"></param>
        public void Copy( string newFilePath, bool overwrite = default );

        /// <summary>
        /// Copy a file from source to destination
        /// </summary>
        /// <param name="newFilePath"></param>
        /// <param name="overwrite"></param>
        /// <param name="cancellationToken"></param>
        public Task CopyAsync( string newFilePath, bool overwrite = default, CancellationToken cancellationToken = default );

        /// <summary>
        /// Downloads a file to a stream.
        /// </summary>
        public Stream Download();

        /// <summary>
        /// Asynchronously downloads a file to a stream.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<Stream> DownloadAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Delete a specific file
        /// </summary>
        public void Delete();

        /// <summary>
        /// Delete a specific file
        /// </summary>
        public Task DeleteAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Moves a file from source to destination
        /// </summary>
        /// <param name="newFilePath"></param>
        /// <param name="overwrite"></param>
        public void Move( string newFilePath, bool overwrite = false );

        /// <summary>
        /// Moves a file from source to destination
        /// </summary>
        /// <param name="newFilePath" />
        /// <param name="overwrite" />
        /// <param name="cancellationToken" />
        public Task MoveAsync( string newFilePath, bool overwrite = false, CancellationToken cancellationToken = default );

        /// <summary>
        /// Renames a file or folder
        /// </summary>
        /// <param name="newFileName"></param>
        /// <param name="overwrite"></param>
        public void Rename( string newFileName, bool overwrite = false );

        /// <summary>
        /// Renames a file or folder
        /// </summary>
        /// <param name="newFilePath"></param>
        /// <param name="overwrite"></param>
        /// <param name="cancellationToken"></param>
        public Task RenameAsync( string newFilePath, bool overwrite = false, CancellationToken cancellationToken = default );

        /// <summary>
        /// Extract a zip file on same location
        /// </summary>
        /// <param name="overwrite"></param>
        public void Extract( bool overwrite = false );

        /// <summary>
        /// Extract a zip file on same location
        /// </summary>
        /// <param name="overwrite"></param>
        /// <param name="cancellationToken"></param>
        public Task ExtractAsync( bool overwrite = false, CancellationToken cancellationToken = default );

        /// <summary>
        /// Extracts a zip file into its folder as a job of the server, and waits for the job to finish.
        /// </summary>
        /// <param name="overwrite">True to ask the server to overwrite the files that the zip file has in its folder, which it does not do for a job: see the remarks.</param>
        /// <returns>The job, finished. It has failed when its status says so, and <see cref="IEssJob.ThrowIfFailed"/> throws with its message.</returns>
        /// <exception cref="Exception">The server refused the request, or the job could not be read.</exception>
        /// <remarks>The server starts the job without looking at the file: a file that is not there, and one that is not a zip file, are the job's failure, with the
        /// message <c>Specified path '...' does not exist</c> or <c>zip END header not found</c>. The job fails for a file of the zip file that is in the folder already,
        /// with the message <c>File with name '...' already exists</c>, whether or not it is asked to overwrite the files: <see cref="Extract"/> with <c>overwrite</c>
        /// does overwrite them.</remarks>
        public IEssJob ExtractJob( bool overwrite = false );

        /// <summary>
        /// Asynchronously extracts a zip file into its folder as a job of the server, and waits for the job to finish.
        /// </summary>
        /// <param name="overwrite">True to ask the server to overwrite the files that the zip file has in its folder, which it does not do for a job: see the remarks.</param>
        /// <param name="cancellationToken">Stops the wait for the job, not the job.</param>
        /// <returns>The job, finished. It has failed when its status says so, and <see cref="IEssJob.ThrowIfFailed"/> throws with its message.</returns>
        /// <exception cref="Exception">The server refused the request, or the job could not be read.</exception>
        /// <remarks>The server starts the job without looking at the file: a file that is not there, and one that is not a zip file, are the job's failure, with the
        /// message <c>Specified path '...' does not exist</c> or <c>zip END header not found</c>. The job fails for a file of the zip file that is in the folder already,
        /// with the message <c>File with name '...' already exists</c>, whether or not it is asked to overwrite the files: <see cref="Extract"/> with <c>overwrite</c>
        /// does overwrite them.</remarks>
        public Task<IEssJob> ExtractJobAsync( bool overwrite = false, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the names of the databases that an LCM zip file holds.
        /// </summary>
        /// <returns>The names of the databases, which are none for a zip file that is not an LCM export.</returns>
        /// <exception cref="Exception">The server refused the request, as it does for a file that is not a zip file.</exception>
        public List<string> GetLcmDatabaseNames();

        /// <summary>
        /// Asynchronously gets the names of the databases that an LCM zip file holds.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>The names of the databases, which are none for a zip file that is not an LCM export.</returns>
        /// <exception cref="Exception">The server refused the request, as it does for a file that is not a zip file.</exception>
        public Task<List<string>> GetLcmDatabaseNamesAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the URI of the file in the object store that the server keeps its files in.
        /// </summary>
        /// <returns>The URI.</returns>
        /// <exception cref="Exception">The server refused the request.</exception>
        /// <remarks>A server that does not keep its files in an object store refuses the request with <c>Specified operation is not supported</c>.</remarks>
        public string GetObjectStoreUri();

        /// <summary>
        /// Asynchronously gets the URI of the file in the object store that the server keeps its files in.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>The URI.</returns>
        /// <exception cref="Exception">The server refused the request.</exception>
        /// <remarks>A server that does not keep its files in an object store refuses the request with <c>Specified operation is not supported</c>.</remarks>
        public Task<string> GetObjectStoreUriAsync( CancellationToken cancellationToken = default );

        #endregion
    }

    /// <summary>
    /// Fluent extensions for <see cref="EssSharp" />.
    /// </summary>
    public static partial class FluentExtensions
    {
        /// <summary>
        /// Asynchronously downloads a file to a stream.
        /// </summary>
        /// <param name="fileTask" />
        /// <param name="cancellationToken" />
        public static async Task<Stream> DownloadAsync( this Task<IEssFile> fileTask, CancellationToken cancellationToken = default ) =>
            await (await fileTask.ConfigureAwait(false)).DownloadAsync(cancellationToken).ConfigureAwait(false);
    }
}
