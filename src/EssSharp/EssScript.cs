using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary>
    /// Represents a script that is specific to a cube.
    /// </summary>
    public class EssScript : EssObject, ICloneable, IEssScript
    {
        #region Private Data

        private readonly EssCube _cube;
        private          Script  _script;

        // What the server last gave this script as its content, or took from it, so a content that is still the same is not saved again.
        // It is null when the script has not had its content from the server, as when it is not on the server yet.
        private          string  _savedContent;

        #endregion

        #region Constructors

        /// <summary />
        internal EssScript( Script script, EssCube cube ) : base(cube?.Configuration, cube?.Client)
        {
            _script = script ??
                throw new ArgumentNullException(nameof(script), $"An API model {nameof(script)} is required to create an {nameof(EssScript)} of type {ScriptType}.");

            _cube = cube ??
                throw new ArgumentNullException(nameof(cube), $"An API model {nameof(cube)} is required to create an {nameof(EssScript)} of type {ScriptType}.");
        }

        #endregion

        #region ICloneable Members

        /// <inheritdoc />
        public object Clone()
        {
            if ( MemberwiseClone() is not EssScript clone )
                throw new Exception("Failed to clone the script.");

            // Deep copy the model Script object.
            clone._script = new Script()
            {
                Content = _script.Content,
                Links = _script.Links,
                Locked = _script.Locked,
                LockedBy = _script.LockedBy,
                LockedTime = _script.LockedTime,
                ModifiedTime = _script.ModifiedTime,
                Name = _script.Name,
                SizeInBytes = _script.SizeInBytes
            };

            return clone;
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override EssType Type => EssType.Script;

        #endregion

        #region IEssScript Members

        /// <inheritdoc />
        public string Content
        {
            get => _script.Content;
            set => _script.Content = value;
        }

        /// <inheritdoc />
        public IEssCube Cube => _cube;

        /// <inheritdoc />
        public DateTime ModifiedTime => DateTimeOffset.FromUnixTimeMilliseconds(_script.ModifiedTime).DateTime;

        /// <inheritdoc cref="IEssScript" />
        public new string Name
        {
            get => _script.Name;
            set => _script.Name = value;
        }

        /// <inheritdoc />
        public virtual EssScriptType ScriptType => EssScriptType.Unknown;

        /// <inheritdoc />
        public long Size => _script.SizeInBytes;

        #endregion

        #region IEssScript Methods

        /// <inheritdoc />
        public T Copy<T>( string newName ) where T : class, IEssScript => CopyAsync<T>(newName).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<T> CopyAsync<T>( string newName, CancellationToken cancellationToken = default ) where T : class, IEssScript
        {
            if ( string.IsNullOrWhiteSpace(newName) || string.Equals(Name, newName, StringComparison.OrdinalIgnoreCase) )
                throw new ArgumentException("A new name different than the current name must be given in order to copy this script.", nameof(newName));

            // The copy is a script of the type of this one, so it is not a script of another type, which would be made all the same.
            if ( this is not T )
                throw new InvalidCastException($@"A {ScriptType} script cannot be copied as a {typeof(T).Name}.");

            try
            {
                // The server copies a calc script itself, as it holds it, so a calc script whose content in memory is that content, or that has
                // none, is copied by the server. A content in memory that is not what the server last had is the content of the copy, so it is
                // saved under the new name instead, as the other types of script are, which the server does not copy.
                if ( ScriptType is EssScriptType.Calc && ( Content is null || string.Equals(Content, _savedContent, StringComparison.Ordinal) ) )
                    return await CopyCalcScriptAsync(newName, cancellationToken).ConfigureAwait(false) as T;

                // A script that was got without its content has none to save, so the content the server holds is read first.
                if ( Content is null )
                    await GetContentAsync(cancellationToken).ConfigureAwait(false);

                // Copy the original script.
                if ( Clone() is not EssScript copiedScript )
                    throw new ArgumentException("Unable to clone the current script in order to copy it.");

                // Update the name of the copied script.
                copiedScript.Name = newName;

                // The server saves over a script of the same name without refusing, which would lose that script, so it is not saved over.
                if ( await copiedScript.ExistsAsync(cancellationToken).ConfigureAwait(false) )
                    throw new Exception($@"The cube already has a script of the same type named ""{newName}"".");

                // Save the copied script (with a different name), which creates a new script.
                await copiedScript.SaveAsync(cancellationToken).ConfigureAwait(false);

                // Return the copied script.
                return copiedScript as T;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to copy {ScriptType} script ""{Name}"" to ""{newName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Delete() => DeleteAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task DeleteAsync ( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ScriptsApi>();
                await api.ScriptsDeleteScriptAsync( Cube.Application.Name, Cube.Name, Name, ScriptType.ToString(), 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception )
            {
                throw;
            }
        }

        /// <inheritdoc />
        /// <returns>An <see cref="EssJob" /> object.</returns>
        public virtual IEssJob Execute( EssJobScriptOptions options = null ) => ExecuteAsync(options).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssJob" /> object.</returns>
        public virtual async Task<IEssJob> ExecuteAsync( EssJobScriptOptions options = null, CancellationToken cancellationToken = default )
        {
            try
            {
                options ??= new EssJobScriptOptions(essScript: this);

                // Set the application and cube names if not explicitly set by the caller.
                options.ApplicationName ??= Cube.Application.Name;
                options.CubeName        ??= Cube.Name;

                var job = await Cube.Application.Server.CreateJob(options).ExecuteAsync(cancellationToken).ThrowIfFailed().ConfigureAwait(false);

                return job;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception )
            {
                throw;
            }
        }

        /// <inheritdoc />
        public bool Exists() => ExistsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<bool> ExistsAsync( CancellationToken cancellationToken = default )
        {
            var api = GetApi<ScriptsApi>();

            // Return whether this script exists under the cube.
            return (await api.ScriptsListScriptsAsync(applicationName: Cube.Application.Name, databaseName: Cube.Name, file: ScriptType.ToString().ToLowerInvariant(), cancellationToken: cancellationToken).ConfigureAwait(false))?
                .Items?.Any(script => string.Equals(Name, script?.Name, StringComparison.OrdinalIgnoreCase)) ?? false;
        }

        /// <inheritdoc />
        /// <returns><see cref="string"/> containing script content</returns>
        public string GetContent() => GetContentAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns><see cref="string"/> containing script content</returns>
        public async Task<string> GetContentAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ScriptsApi>();

                // We don't need to verify that the script exists on the server at the expense of another API call.
                // The server gives a good error message when the script doesn't exist.
                //if ( !await ExistsAsync(cancellationToken).ConfigureAwait(false) )
                    //throw new Exception("The script must exist on the cube in order to get its content.");

                if ( await api.ScriptsGetScriptContentAsync(applicationName: Cube.Application.Name, databaseName: Cube.Name, scriptName: Name, file: ScriptType.ToString(), cancellationToken: cancellationToken).ConfigureAwait(false) is not { } content )
                    throw new Exception("Could not get script content.");

                return _script.Content = _savedContent = content.Content;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e)
            {
                throw new Exception($@"Unable to get script content for {Name}. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public IEssScript Refresh() => RefreshAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>This <see cref="EssScript" />, as refreshed.</returns>
        public async Task<IEssScript> RefreshAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ScriptsApi>();

                if ( await api.ScriptsGetScriptAsync(Cube.Application.Name, Cube.Name, Name, ScriptType.ToString().ToLowerInvariant(), 0, cancellationToken).ConfigureAwait(false) is not { } details )
                    throw new Exception("Received an empty or invalid response.");

                // The server does not answer the content, so the content this script holds, which may have been changed, is kept.
                details.Content = _script.Content;
                _script         = details;

                return this;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to refresh {ScriptType} script ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Rename( string newName ) => RenameAsync(newName).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task RenameAsync( string newName, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(newName) || string.Equals(Name, newName, StringComparison.OrdinalIgnoreCase) )
                throw new ArgumentException("A new name different than the current name must be given in order to rename this script.", nameof(newName));

            // The server renames a calc script itself, which keeps what it holds of the script, its permissions among them.
            if ( ScriptType is EssScriptType.Calc )
            {
                await RenameCalcScriptAsync(newName, cancellationToken).ConfigureAwait(false);

                return;
            }

            // The server does not rename the other types of script, so the script is saved under the new name, and the script of the old
            // name is deleted. A script that was got without its content has none to save, so the content the server holds is read first.
            if ( Content is null )
            {
                try
                {
                    await GetContentAsync(cancellationToken).ConfigureAwait(false);
                }
                catch ( OperationCanceledException ) { throw; }
                catch ( Exception e )
                {
                    throw new Exception($@"Unable to rename {ScriptType} script ""{Name}"" to ""{newName}"". {e.Message}", e);
                }
            }

            // It is saved through a copy, so that this script keeps its name if the server refuses.
            if ( Clone() is not EssScript originalScript || Clone() is not EssScript renamedScript )
                throw new ArgumentException("Unable to clone the current script prior to renaming it.");

            renamedScript._script.Name = newName;

            try
            {
                // The server saves over a script of the same name without refusing, which would lose that script, so it is not saved over.
                if ( await renamedScript.ExistsAsync(cancellationToken).ConfigureAwait(false) )
                    throw new Exception($@"The cube already has a script of the same type named ""{newName}"".");

                await renamedScript.SaveAsync(cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to rename {ScriptType} script ""{Name}"" to ""{newName}"". {e.Message}", e);
            }

            // The server has the script under the new name, which is the script this one is now.
            _script       = renamedScript._script;
            _savedContent = renamedScript._savedContent;

            try
            {
                // If the original script exists on the server, delete it.
                if ( await originalScript.ExistsAsync(cancellationToken).ConfigureAwait(false) )
                    await originalScript.DeleteAsync(cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to rename {ScriptType} script ""{originalScript.Name}"" to ""{newName}"". The script was saved as ""{newName}"", but ""{originalScript.Name}"" could not be deleted. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Save() => SaveAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task SaveAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                if ( Content is null )
                    throw new ArgumentNullException(nameof(Content), "The content of this script must set before it can be saved.");

                var api = GetApi<ScriptsApi>();

                // If this script already exists on the cube, edit it.
                if ( await ExistsAsync(cancellationToken).ConfigureAwait(false) )
                {
                    try
                    {
                        if ( await api.ScriptsEditScriptAsync(applicationName: Cube.Application.Name, databaseName: Cube.Name, scriptName: Name, body: _script, file: ScriptType.ToString().ToLowerInvariant(), cancellationToken: cancellationToken).ConfigureAwait(false) is not { } updatedScript )
                            throw new Exception("Received an empty or invalid response.");

                        // Update the backing script.
                        _script = updatedScript;
                    }
                    catch ( OperationCanceledException ) { throw; }
                    catch ( Exception e )
                    {
                        throw new Exception($"Could not update the existing script. {e.Message}", e);
                    }
                }
                // Otherwise, save it as a new script.
                else
                {
                    try
                    {
                        if ( await api.ScriptsCreateScriptAsync(applicationName: Cube.Application.Name, databaseName: Cube.Name, body: _script, file: ScriptType.ToString().ToLowerInvariant(), cancellationToken: cancellationToken).ConfigureAwait(false) is not { } createdScript )
                            throw new Exception("Received an empty or invalid response.");

                        // Update the backing script.
                        _script = createdScript;
                    }
                    catch ( OperationCanceledException ) { throw; }
                    catch ( Exception e )
                    {
                        throw new Exception($"Could not create the new script. {e.Message}", e);
                    }
                }

                // Get the content.
                await GetContentAsync(cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to save script ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void UploadContent( string content ) => UploadContentAsync(content).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task UploadContentAsync( string content, CancellationToken cancellationToken = default )
        {
            if ( content is null )
                throw new ArgumentNullException(nameof(content), "The content to upload is required.");

            try
            {
                var api = GetApi<ScriptsApi>();

                // A stream is sent as it is, with the text/plain type the server takes, where a string would be sent as JSON.
                using var body = new MemoryStream(new UTF8Encoding(false).GetBytes(content));

                await api.UploadScriptContentAsync(Cube.Application.Name, Cube.Name, Name, ScriptType.ToString().ToLowerInvariant(), body, 0, cancellationToken).ConfigureAwait(false);

                _script.Content = _savedContent = content;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to upload content to {ScriptType} script ""{Name}"". {e.Message}", e);
            }

            // The content is what the server holds now, and its size and modified time are the server's to say. The upload is done by here,
            // so a refusal to say is reported as the refusal it is, which is of the details and not of the upload, and this script holds
            // the content all the same, as the documentation of the member says.
            await RefreshAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public void Validate() => ValidateAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task ValidateAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ScriptsApi>();

                // What is sent is a script of this name and the content in memory, and nothing else this script holds of what the server says.
                await api.ScriptsValidateScriptAsync(Cube.Application.Name, Cube.Name, new Script(content: Content, name: Name), ScriptType.ToString().ToLowerInvariant(), 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to validate {ScriptType} script ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void ValidateSaved() => ValidateSavedAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task ValidateSavedAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ScriptsApi>();

                await api.ScriptsValidateScriptFileAsync(Cube.Application.Name, Cube.Name, Name, ScriptType.ToString().ToLowerInvariant(), 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to validate the saved {ScriptType} script ""{Name}"". {e.Message}", e);
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Copies this calc script at the server, which is the only type of script it copies, and returns the copy.
        /// </summary>
        /// <param name="newName">The name of the copy.</param>
        /// <param name="cancellationToken" />
        private async Task<EssScript> CopyCalcScriptAsync( string newName, CancellationToken cancellationToken )
        {
            var api = GetApi<ScriptsApi>();

            var copied = await api.ScriptsCopyScriptAsync(Cube.Application.Name, Cube.Name, new ScriptCopy(from: Name, to: newName), 0, cancellationToken).ConfigureAwait(false);

            if ( Clone() is not EssScript copy )
                throw new ArgumentException("Unable to clone the current script in order to copy it.");

            // The name, size and modified time are the server's to say. The name given is the copy's name if the server does not answer one,
            // as it has copied the script when it answers at all. The copy holds the content this script holds, which is the content the
            // server copied, or none.
            if ( copied is null )
            {
                copy._script.Name = newName;
            }
            else
            {
                copied.Content = _script.Content;
                copied.Name    = string.IsNullOrEmpty(copied.Name) ? newName : copied.Name;
                copy._script   = copied;
            }

            return copy;
        }

        /// <summary>
        /// Renames this calc script at the server, which is the only type of script it renames.
        /// </summary>
        /// <param name="newName">The name of the renamed script.</param>
        /// <param name="cancellationToken" />
        private async Task RenameCalcScriptAsync( string newName, CancellationToken cancellationToken )
        {
            try
            {
                // The server renames the script it holds, and so a script whose content in memory is not what the server last had of it is
                // saved first, which also makes it a script the server holds if it did not. A content that is as it was is not saved again,
                // so it does not replace a change made to the script on the server since.
                if ( Content is not null && !string.Equals(Content, _savedContent, StringComparison.Ordinal) )
                    await SaveAsync(cancellationToken).ConfigureAwait(false);

                var api = GetApi<ScriptsApi>();

                var renamed = await api.ScriptsRenameScriptAsync(Cube.Application.Name, Cube.Name, new ScriptCopy(from: Name, to: newName), 0, cancellationToken).ConfigureAwait(false);

                // The name, size and modified time are the server's to say. The name given is this script's name if the server does not
                // answer one, as it has renamed the script when it answers at all.
                if ( renamed is null )
                {
                    _script.Name = newName;
                }
                else
                {
                    renamed.Content = _script.Content;
                    renamed.Name    = string.IsNullOrEmpty(renamed.Name) ? newName : renamed.Name;
                    _script         = renamed;
                }
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to rename {ScriptType} script ""{Name}"" to ""{newName}"". {e.Message}", e);
            }
        }

        #endregion
    }
}
