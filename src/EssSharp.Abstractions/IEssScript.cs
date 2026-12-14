using System;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// An Essbase script.
    /// </summary>
    public interface IEssScript : IEssObject
    {
        #region IEssObject Properties

        /// <summary>
        /// Returns or sets the name of the script.
        /// </summary>
        public new string Name { get; set; }

        #endregion

        #region Properties

        /// <summary>
        /// Returns or sets the content of the script.
        /// </summary>
        public string Content { get; set; }

        /// <summary>
        /// Returns the cube that holds the script.
        /// </summary>
        IEssCube Cube { get; }

        /// <summary>
        /// Returns the date and time the script was last modified.
        /// </summary>
        public DateTime ModifiedTime { get; }

        /// <summary>
        /// Returns the size of the script in bytes.
        /// </summary>
        public long Size { get; }

        /// <summary >
        /// Returns the type of the script.
        /// </summary>
        public EssScriptType ScriptType { get; }

        #endregion

        #region Methods

        /// <summary>
        /// Copies this script and returns the copy.
        /// </summary>
        /// <param name="newName">The name of the copy.</param>
        /// <returns>The copy, as the type <typeparamref name="T"/>, with the name, size and modified time that the server answers, which a later
        /// <see cref="Refresh"/> may report a little differently.</returns>
        /// <exception cref="InvalidCastException">This script is not a <typeparamref name="T"/>, as when a calc script is copied as an MDX script. Nothing
        /// is sent to the server, which would make the copy all the same.</exception>
        /// <exception cref="ArgumentException"><paramref name="newName"/> is blank, or is the name of this script, whatever the case.</exception>
        /// <exception cref="Exception">The server refuses the copy: it has no script of this name, it has one of the new name already, or it does not
        /// take the new name. For the other types of script the library refuses a new name the cube has already, and the server refuses the save
        /// of the copy.</exception>
        /// <remarks>The server copies a calc script itself, and the copy has the content of the script and none of its permissions, and the script
        /// keeps its content and its permissions. A calc script whose content in memory is what the server last gave it, or took from it, or that
        /// has none in memory, is copied by the server, which matches the name of the script without regard to case, copies a script that is
        /// locked, and refuses (HTTP 400) a new name that it has a script of already, whatever the case ("already exists"), and a new name with a
        /// space ("File name contains a space character."), a control character ("File name contains character below ASCII 32.") or a dot, as in
        /// the extension .csc ("File name contains an invalid special character."). One whose content in memory is not that, as when it was
        /// changed, or that the cube does not have yet, is saved under the new name with the content in memory, so the copy has that content,
        /// and the library refuses a new name that the cube has for a script of the type already, as the server saves a script over one of the
        /// same name, whatever the case, without refusing, and that script would be lost. The server does not copy the other types of script,
        /// as it looks for a calc script of the name. The library saves one under the new name, with the content that it has, which is read
        /// first for a script that was got without its content, and it refuses a new name that the cube has already.</remarks>
        public T Copy<T>( string newName ) where T : class, IEssScript;

        /// <summary>
        /// Asynchronously copies this script and returns the copy.
        /// </summary>
        /// <param name="newName">The name of the copy.</param>
        /// <param name="cancellationToken" />
        /// <returns>The copy, as the type <typeparamref name="T"/>, with the name, size and modified time that the server answers, which a later
        /// <see cref="Refresh"/> may report a little differently.</returns>
        /// <exception cref="InvalidCastException">This script is not a <typeparamref name="T"/>, as when a calc script is copied as an MDX script. Nothing
        /// is sent to the server, which would make the copy all the same.</exception>
        /// <exception cref="ArgumentException"><paramref name="newName"/> is blank, or is the name of this script, whatever the case.</exception>
        /// <exception cref="Exception">The server refuses the copy: it has no script of this name, it has one of the new name already, or it does not
        /// take the new name. For the other types of script the library refuses a new name the cube has already, and the server refuses the save
        /// of the copy.</exception>
        /// <remarks>The server copies a calc script itself, and the copy has the content of the script and none of its permissions, and the script
        /// keeps its content and its permissions. A calc script whose content in memory is what the server last gave it, or took from it, or that
        /// has none in memory, is copied by the server, which matches the name of the script without regard to case, copies a script that is
        /// locked, and refuses (HTTP 400) a new name that it has a script of already, whatever the case ("already exists"), and a new name with a
        /// space ("File name contains a space character."), a control character ("File name contains character below ASCII 32.") or a dot, as in
        /// the extension .csc ("File name contains an invalid special character."). One whose content in memory is not that, as when it was
        /// changed, or that the cube does not have yet, is saved under the new name with the content in memory, so the copy has that content,
        /// and the library refuses a new name that the cube has for a script of the type already, as the server saves a script over one of the
        /// same name, whatever the case, without refusing, and that script would be lost. The server does not copy the other types of script,
        /// as it looks for a calc script of the name. The library saves one under the new name, with the content that it has, which is read
        /// first for a script that was got without its content, and it refuses a new name that the cube has already.</remarks>
        public Task<T> CopyAsync<T>( string newName, CancellationToken cancellationToken = default ) where T : class, IEssScript;

        /// <summary>
        /// Deletes this script from the cube.
        /// </summary>
        void Delete();

        /// <summary>
        /// Asynchronously deletes this script from the cube.
        /// </summary>
        /// <param name="cancellationToken" />
        Task DeleteAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Executes this script.
        /// </summary>
        /// <param name="options">(optional) The options used when executing the script.</param>
        IEssJob Execute( EssJobScriptOptions options = null );

        /// <summary>
        /// Asynchronously executes this script.
        /// </summary>
        /// <param name="options">(optional) The options used when executing the script.</param>
        /// <param name="cancellationToken" />
        Task<IEssJob> ExecuteAsync( EssJobScriptOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets whether this script exists on the cube.
        /// </summary>
        public bool Exists();

        /// <summary>
        /// Asynchronously gets whether this script exists on the cube.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<bool> ExistsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the content of this script.
        /// </summary>
        public string GetContent();

        /// <summary>
        /// Asynchronously gets the content of this script.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<string> GetContentAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the details of this script from the cube again: its name, size and modified time.
        /// </summary>
        /// <returns>This script, as refreshed.</returns>
        /// <exception cref="Exception">The script does not exist on the cube, or the server refuses the request.</exception>
        /// <remarks>The content is not read, and a change made to <see cref="Content"/> is kept. <see cref="GetContent"/> reads the content.
        /// The server matches a name without regard to case, and answers the name it holds, which is the one this script takes.</remarks>
        public IEssScript Refresh();

        /// <summary>
        /// Asynchronously gets the details of this script from the cube again: its name, size and modified time.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>This script, as refreshed.</returns>
        /// <exception cref="Exception">The script does not exist on the cube, or the server refuses the request.</exception>
        /// <remarks>The content is not read, and a change made to <see cref="Content"/> is kept. <see cref="GetContent"/> reads the content.
        /// The server matches a name without regard to case, and answers the name it holds, which is the one this script takes.</remarks>
        public Task<IEssScript> RefreshAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Renames this script and saves the changes to the cube.
        /// </summary>
        /// <param name="newName">The name of the renamed script.</param>
        /// <exception cref="ArgumentException"><paramref name="newName"/> is blank, or is the name of this script, whatever the case.</exception>
        /// <exception cref="Exception">The server refuses the rename: it has no script of this name, it has one of the new name already, it does not
        /// take the new name, or, for a calc script, the script is locked. For the other types of script the library refuses a new name the cube
        /// has already, and the server refuses the save of the new script or, once that is saved, the delete of the old one.</exception>
        /// <remarks>The server renames a calc script itself, and the script keeps its content and its permissions. A calc script whose content in
        /// memory is not what the server last gave it, or took from it, is saved first, so that content is saved though the server then refuses
        /// the rename, and a script the cube does not have yet is saved under its name before it is renamed. One whose content is as it was, or
        /// that has none in memory, is renamed as the server holds it, and nothing is saved. The server matches the
        /// name of the script without regard to case, refuses a script that is locked though the signed-on user locked it (HTTP 400, "is locked by
        /// user"), and refused a new name with the extension .csc ("File name contains an invalid special character.").
        /// The server does not rename the other types of script. The library saves one under the new name and then deletes the script of the old
        /// name, and it refuses a new name that the cube has for a script of the type already, as the server saves over a script without refusing
        /// and that script would be lost. A script that was got without its content is renamed with the content the server holds, which is
        /// read first. A script whose save is refused keeps its name. One whose old script cannot be deleted is the script of the new name, and
        /// the exception says so. One that is cancelled between the save and the delete is the script of the new name too, and the cube has both
        /// scripts.</remarks>
        public void Rename( string newName );

        /// <summary>
        /// Renames this script and saves the changes to the cube.
        /// </summary>
        /// <param name="newName">The name of the renamed script.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException"><paramref name="newName"/> is blank, or is the name of this script, whatever the case.</exception>
        /// <exception cref="Exception">The server refuses the rename: it has no script of this name, it has one of the new name already, it does not
        /// take the new name, or, for a calc script, the script is locked. For the other types of script the library refuses a new name the cube
        /// has already, and the server refuses the save of the new script or, once that is saved, the delete of the old one.</exception>
        /// <remarks>The server renames a calc script itself, and the script keeps its content and its permissions. A calc script whose content in
        /// memory is not what the server last gave it, or took from it, is saved first, so that content is saved though the server then refuses
        /// the rename, and a script the cube does not have yet is saved under its name before it is renamed. One whose content is as it was, or
        /// that has none in memory, is renamed as the server holds it, and nothing is saved. The server matches the
        /// name of the script without regard to case, refuses a script that is locked though the signed-on user locked it (HTTP 400, "is locked by
        /// user"), and refused a new name with the extension .csc ("File name contains an invalid special character.").
        /// The server does not rename the other types of script. The library saves one under the new name and then deletes the script of the old
        /// name, and it refuses a new name that the cube has for a script of the type already, as the server saves over a script without refusing
        /// and that script would be lost. A script that was got without its content is renamed with the content the server holds, which is
        /// read first. A script whose save is refused keeps its name. One whose old script cannot be deleted is the script of the new name, and
        /// the exception says so. One that is cancelled between the save and the delete is the script of the new name too, and the cube has both
        /// scripts.</remarks>
        public Task RenameAsync( string newName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Saves any changes to the cube.
        /// </summary>
        /// <remarks>If the <see cref="Name" /> of this script has changed, a "Save As" operation is performed.</remarks>
        public void Save();

        /// <summary>
        /// Asynchronously saves any changes to the cube.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <remarks>If the <see cref="Name" /> of this script has changed, a "Save As" operation is performed.</remarks>
        public Task SaveAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Uploads the given text as the content of this script.
        /// </summary>
        /// <param name="content">The content of the script, which is sent as UTF-8.</param>
        /// <exception cref="ArgumentNullException"><paramref name="content"/> is null.</exception>
        /// <exception cref="Exception">The server refuses the upload, or refuses to give the details of the script after it, in which case the
        /// content has been uploaded all the same, and this script holds it.</exception>
        /// <remarks>The server saves a new script when there is none of this name. When there is one, it refuses the upload (HTTP 400,
        /// "already exists and is not locked by user") unless the signed-on user has the script locked, which
        /// <see cref="IEssCube.CreateLockObject(EssLockOptions)"/> does, and it releases that lock once the content is uploaded.
        /// It saves the content without checking it, Calc content that is invalid included. This script takes the content given, and the size
        /// and modified time the server reports.</remarks>
        public void UploadContent( string content );

        /// <summary>
        /// Asynchronously uploads the given text as the content of this script.
        /// </summary>
        /// <param name="content">The content of the script, which is sent as UTF-8.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentNullException"><paramref name="content"/> is null.</exception>
        /// <exception cref="Exception">The server refuses the upload, or refuses to give the details of the script after it, in which case the
        /// content has been uploaded all the same, and this script holds it.</exception>
        /// <remarks>The server saves a new script when there is none of this name. When there is one, it refuses the upload (HTTP 400,
        /// "already exists and is not locked by user") unless the signed-on user has the script locked, which
        /// <see cref="IEssCube.CreateLockObject(EssLockOptions)"/> does, and it releases that lock once the content is uploaded.
        /// It saves the content without checking it, Calc content that is invalid included. This script takes the content given, and the size
        /// and modified time the server reports.</remarks>
        public Task UploadContentAsync( string content, CancellationToken cancellationToken = default );

        /// <summary>
        /// Has the server check the content of this script, as it is in memory, whether or not it has been saved.
        /// </summary>
        /// <exception cref="Exception">The server finds the script invalid, or refuses to check it. Its message says why.</exception>
        /// <remarks>Nothing is stored, and the server does not look at the name. It checks Calc and MDX scripts, and refuses to check a Calc,
        /// MDX or Report script when the outline of the cube is empty (HTTP 400, "Database Outline Is Empty"). It accepted the content of a
        /// Report script it was given, and refused a MaxL script as an operation it does not support. It refuses content that is null or
        /// empty, and accepts Calc content of only whitespace or a comment.</remarks>
        public void Validate();

        /// <summary>
        /// Asynchronously has the server check the content of this script, as it is in memory, whether or not it has been saved.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server finds the script invalid, or refuses to check it. Its message says why.</exception>
        /// <remarks>Nothing is stored, and the server does not look at the name. It checks Calc and MDX scripts, and refuses to check a Calc,
        /// MDX or Report script when the outline of the cube is empty (HTTP 400, "Database Outline Is Empty"). It accepted the content of a
        /// Report script it was given, and refused a MaxL script as an operation it does not support. It refuses content that is null or
        /// empty, and accepts Calc content of only whitespace or a comment.</remarks>
        public Task ValidateAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Has the server check the saved copy of this script on the cube.
        /// </summary>
        /// <exception cref="Exception">The server finds the script invalid, does not have it, or refuses to check it. Its message says why.</exception>
        /// <remarks>The content in memory is not sent, only the name and the type of this script. The server does this for a Calc script
        /// only, and refuses an MDX, Report or MaxL script as an operation it does not support. Unlike getting a script, it matches the
        /// name with regard to case.</remarks>
        public void ValidateSaved();

        /// <summary>
        /// Asynchronously has the server check the saved copy of this script on the cube.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server finds the script invalid, does not have it, or refuses to check it. Its message says why.</exception>
        /// <remarks>The content in memory is not sent, only the name and the type of this script. The server does this for a Calc script
        /// only, and refuses an MDX, Report or MaxL script as an operation it does not support. Unlike getting a script, it matches the
        /// name with regard to case.</remarks>
        public Task ValidateSavedAsync( CancellationToken cancellationToken = default );

        #endregion
    }

    /// <summary>
    /// Fluent extensions for <see cref="EssSharp" />.
    /// </summary>
    public static partial class FluentExtensions
    {
        /// <summary>
        /// Asynchronously deletes this script from the cube.
        /// </summary>
        /// <param name="scriptTask" />
        /// <param name="cancellationToken" />
        public static async Task DeleteAsync<T>(this Task<T> scriptTask, CancellationToken cancellationToken = default) where T : class, IEssScript =>
            await (await scriptTask.ConfigureAwait(false)).DeleteAsync(cancellationToken).ConfigureAwait(false);
    }
}
