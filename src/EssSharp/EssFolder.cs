using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary />
    public class EssFolder : EssFile, IEssFolder
    {
        #region Private Data
        #endregion

        #region Constructors

        /// <summary />
        internal EssFolder( FileBean folder, EssServer server ) : base(folder, server)
        {
            if ( server is null )
                throw new ArgumentNullException(nameof(server), $"An {nameof(EssServer)} {nameof(server)} is required to create an {nameof(EssFolder)}.");

            if ( folder is null )
                throw new ArgumentNullException(nameof(folder), $"An API model file is required to create an {nameof(EssFolder)}.");
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override EssType Type => EssType.Folder;

        #endregion

        #region IEssFile Members

        /// <inheritdoc/>
        /// <exception cref="NotImplementedException">Copying a folder is not supported.</exception>
        public override void Copy( string newFilePath, bool overwrite = false )
            => throw new NotImplementedException("Copying a folder is not supported.");

        /// <inheritdoc/>
        /// <exception cref="NotImplementedException">Copying a folder is not supported.</exception>
        public override Task CopyAsync( string newFilePath, bool overwrite = false, CancellationToken cancellationToken = default )
            => throw new NotImplementedException("Copying a folder is not supported.");

        /// <inheritdoc/>
        /// <exception cref="NotImplementedException">Moving a folder is not supported.</exception>
        public override void Move( string newFilePath, bool overwrite = false )
            => throw new NotImplementedException("Moving a folder is not supported.");

        /// <inheritdoc/>
        /// <exception cref="NotImplementedException">Moving a folder is not supported.</exception>
        public override Task MoveAsync( string newFilePath, bool overwrite = false, CancellationToken cancellationToken = default )
            => throw new NotImplementedException("Moving a folder is not supported.");

        /// <inheritdoc/>
        public override async Task RenameAsync( string newFolderName, bool overwrite = false, CancellationToken cancellationToken = default )
        {
            try
            {
                if ( string.IsNullOrEmpty(newFolderName) )
                    throw new ArgumentNullException(nameof(newFolderName), $"An {nameof(newFolderName)} is required.");

                var api = GetApi<FilesApi>();
                var newPathDetail = new FilePathDetail($@"{ParentPath}/{newFolderName}", FullPath);
                await api.FilesMoveResourceAsync(newPathDetail, overwrite, 0, cancellationToken).ConfigureAwait(false);

                if ( await Server.GetFolderAsync(newPathDetail.To, cancellationToken).ConfigureAwait(false) is not EssFolder folder )
                    throw new Exception("Renamed folder not found.");

                // Update our model FileBean with the renamed FileBean.
                FileBean = folder.FileBean;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to rename the folder ""{Name}"". {e.Message}", e);
            }
        }

        #endregion

        #region IEssFolder Methods

        /// <inheritdoc/>
        /// <returns>An <see cref="EssFolder"/> object.</returns>
        public IEssFolder CreateSubfolder( string subfolderName ) => CreateSubfolderAsync(subfolderName)?.GetAwaiter().GetResult();

        /// <inheritdoc/>
        /// <returns>An <see cref="EssFolder"/> object.</returns>
        public async Task<IEssFolder> CreateSubfolderAsync( string subfolderName, CancellationToken cancellationToken = default )
        {
            try
            {
                // Trim the given subfolder name.
                subfolderName = subfolderName?.Trim('/');

                var api = GetApi<FilesApi>();

                // If the given subfolder already exists, return the existing subfolder.
                foreach ( var folder in await GetFoldersAsync(subfolderName, cancellationToken).ConfigureAwait(false) )
                    if ( string.Equals(subfolderName, folder?.Name, StringComparison.OrdinalIgnoreCase) )
                        return folder;

                await api.FilesCreateFolderAsync(path: $@"{FullPath}/{subfolderName}".TrimStart('/'), cancellationToken: cancellationToken).ConfigureAwait(false);

                // If the given subfolder was successfully created, return it.
                foreach ( var folder in await GetFoldersAsync(subfolderName, cancellationToken).ConfigureAwait(false) )
                    if ( string.Equals(subfolderName, folder?.Name, StringComparison.OrdinalIgnoreCase) )
                        return folder;

                throw new Exception("Folder not found.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create or get the subfolder ""{subfolderName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFileUpload"/> object.</returns>
        public IEssFileUpload CreateUpload( string filename, bool overwrite = false ) => CreateUploadAsync(filename, overwrite).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFileUpload"/> object.</returns>
        public async Task<IEssFileUpload> CreateUploadAsync( string filename, bool overwrite = false, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(filename) )
                throw new ArgumentException("A file name is required to create an upload.", nameof(filename));

            // A name with a slash is a path, which the server takes to be a folder inside this one, whose file this folder could not find after the upload.
            if ( filename.IndexOf('/') >= 0 )
                throw new ArgumentException($@"The file name ""{filename}"" has a slash in it. Upload the file to the folder that it is to be in.", nameof(filename));

            try
            {
                var api = GetApi<FilesApi>();

                // The server registers the file for a request of JSON that is empty, and for none other. It makes an upload that adds to a file that is there
                // of the file of the parts alone, so no request to add is made.
                if ( await api.FilesCreateUploadAsync($"{FullPath?.Trim('/')}/{filename}", overwrite, false, new object(), 0, cancellationToken).ConfigureAwait(false) is not { UploadId: { Length: > 0 } uploadId } )
                    throw new Exception("Received an empty or invalid response.");

                return new EssFileUpload(this, filename, uploadId);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create the upload of file ""{filename}"" to folder ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="EssUploadConfiguration"/> object.</returns>
        public EssUploadConfiguration GetUploadConfiguration() => GetUploadConfigurationAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssUploadConfiguration"/> object.</returns>
        public async Task<EssUploadConfiguration> GetUploadConfigurationAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<FilesApi>();

                if ( await api.GetUploadConfigAsync(FullPath, 0, cancellationToken).ConfigureAwait(false) is not { } configuration )
                    throw new Exception("Received an empty or invalid response.");

                return new EssUploadConfiguration(
                    configuration.UploadPartSizeInMB,
                    configuration.MaxAllowedUploadPartSizeInGB,
                    configuration.MaxNumAllowedParts,
                    configuration.UploadeRetryCount,
                    configuration.PurgePartsAfterDays,
                    configuration.CleanUpPartsInterval,
                    configuration.MinFileSize,
                    configuration.MaxFileSize);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the upload configuration of folder ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFile"/> object.</returns>
        public IEssFile GetFile( string filename ) => GetFileAsync(filename)?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFile"/> object.</returns>
        public async Task<IEssFile> GetFileAsync( string filename, CancellationToken cancellationToken = default )
        {
            try
            {
                // If a file with the given filename is found, return it.
                foreach ( var file in await GetFilesAsync(filename, cancellationToken).ConfigureAwait(false) )
                    if ( string.Equals(filename, file?.Name, StringComparison.OrdinalIgnoreCase) )
                        return file;

                throw new Exception("File not found.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the file ""{filename}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssFile"/> objects.</returns>
        public List<IEssFile> GetFiles( string nameFilter = null ) => GetFilesAsync(nameFilter)?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssFile"/> objects.</returns>
        public async Task<List<IEssFile>> GetFilesAsync( string nameFilter = null, CancellationToken cancellationToken = default )
        {
            var api = GetApi<FilesApi>();
            var path = FullPath?.TrimStart('/');
            var files = await api.FilesListFilesAsync(path: path, filter: nameFilter, recursive: false, cancellationToken: cancellationToken).ConfigureAwait(false);

            return files?.ToEssSharpList<IEssFile>(Server as EssServer) ?? new List<IEssFile>();
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFolder"/> object.</returns>
        public IEssFolder GetFolder( string folderName ) => GetFolderAsync(folderName)?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFolder"/> object.</returns>
        public async Task<IEssFolder> GetFolderAsync( string folderName, CancellationToken cancellationToken = default )
        {
            try
            {
                // If a folder with the given folder name is found, return it.
                foreach ( var folder in await GetFoldersAsync(folderName, cancellationToken).ConfigureAwait(false) )
                    if ( string.Equals(folderName, folder?.Name, StringComparison.OrdinalIgnoreCase) )
                        return folder;

                throw new Exception("Folder not found.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the folder ""{folderName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssFolder"/> objects.</returns>
        public List<IEssFolder> GetFolders( string nameFilter = null ) => GetFoldersAsync(nameFilter)?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>A list of <see cref="IEssFolder"/> objects.</returns>
        public async Task<List<IEssFolder>> GetFoldersAsync( string nameFilter = null, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<FilesApi>();
                var path = FullPath?.TrimStart('/');
                if ( await api.FilesListFilesAsync(path: path, type: "folder", filter: nameFilter, recursive: false, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } files )
                    throw new Exception("Cannot get the folders.");

                return files?.ToEssSharpList<IEssFolder>(Server as EssServer) ?? new List<IEssFolder>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the folders. {e.Message}", e);
            }
        }

        /// <inheritdoc/>
        /// <returns>An <see cref="IEssFile"/> object.</returns>
        public IEssFile UploadFile( string path, string filename = null, bool overwrite = false ) => UploadFileAsync(path, filename, overwrite)?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFile"/> object.</returns>
        public async Task<IEssFile> UploadFileAsync( string path, string filename = null, bool overwrite = false, CancellationToken cancellationToken = default )
        {
            try
            {
                if ( !File.Exists(path) )
                    throw new FileNotFoundException("Unable to find the file at the given local path.", path);

                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read);
                return await UploadFileAsync(stream, filename, overwrite, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create the file ""{filename ?? Path.GetFileName(path)}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFile"/> object.</returns>
        public IEssFile UploadFile( FileStream stream, string filename = null, bool overwrite = false ) => UploadFileAsync(stream, filename, overwrite)?.GetAwaiter().GetResult();

        /// <inheritdoc/>
        /// <returns>An <see cref="IEssFile"/> object.</returns>
        public Task<IEssFile> UploadFileAsync( FileStream stream, string filename = null, bool overwrite = false, CancellationToken cancellationToken = default ) =>
            UploadFileAsync(stream as Stream, filename ?? Path.GetFileName(stream.Name), overwrite, cancellationToken);

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFile"/> object.</returns>
        public IEssFile UploadFile( Stream stream, string filename, bool overwrite = false ) => UploadFileAsync(stream, filename, overwrite)?.GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="IEssFile"/> object.</returns>
        public async Task<IEssFile> UploadFileAsync( Stream stream, string filename, bool overwrite = false, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<FilesApi>();

                // if overwrite is false, check for existing file and throw exception if it does, otherwise just overwrite it
                if ( !overwrite )
                {
                    foreach ( var file in await GetFilesAsync().ConfigureAwait(false) )
                        if ( string.Equals(filename, file?.Name, StringComparison.OrdinalIgnoreCase) )
                            throw new Exception("File already exists");
                }

                var path = $"{FullPath?.TrimStart('/')}/{filename}";
                await api.FilesAddFileAsync(path: path, overwrite: overwrite, stream: stream, cancellationToken: cancellationToken).ConfigureAwait(false);

                foreach ( var file in await GetFilesAsync().ConfigureAwait(false) )
                    if ( string.Equals(filename, file?.Name, StringComparison.OrdinalIgnoreCase) )
                        return file;

                throw new Exception("File not found.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to create the file ""{filename}"". {e.Message}", e);
            }
        }

        #endregion
    }
}
