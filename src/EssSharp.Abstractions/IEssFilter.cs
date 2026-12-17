using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// A filter of a cube: rows that give the users and groups that have the filter more or less access to the cube's members than their role
    /// does.
    /// </summary>
    public interface IEssFilter : IEssObject
    {
        #region IEssObject Properties

        /// <summary>
        /// Returns the name of the filter, as the server answers it. A name that is padded with spaces is trimmed when a filter is made, copied
        /// or renamed, and the server answers a filter that is got the name it was asked for, as it was asked, as it matches the name of a
        /// filter without regard to case.
        /// </summary>
        public new string Name { get; }

        #endregion

        #region Properties

        /// <summary>
        /// Returns the cube that holds the filter.
        /// </summary>
        public IEssCube Cube { get; }

        #endregion

        #region Methods

        /// <summary>
        /// Copies this filter and returns the copy.
        /// </summary>
        /// <param name="newName">The name of the copy.</param>
        /// <returns>The copy.</returns>
        /// <exception cref="ArgumentException"><paramref name="newName"/> is blank, or is the name of this filter, whatever the case.</exception>
        /// <exception cref="Exception">The server refuses the copy: it has no filter of this name, it has one of the new name already, or it does not
        /// take the new name.</exception>
        /// <remarks>The copy has the rows of the filter and none of its permissions. The server refuses (HTTP 400) a filter that it does not
        /// have ("Filter 'x' does not exist in 'application'-'cube'"), a new name that it has a filter of already, whatever the case
        /// ("already exists"), and a new name with a space ("Filter name contains a space character.") or a special character
        /// ("Filter name contains an invalid special character.").</remarks>
        public IEssFilter Copy( string newName );

        /// <summary>
        /// Asynchronously copies this filter and returns the copy.
        /// </summary>
        /// <param name="newName">The name of the copy.</param>
        /// <param name="cancellationToken" />
        /// <returns>The copy.</returns>
        /// <exception cref="ArgumentException"><paramref name="newName"/> is blank, or is the name of this filter, whatever the case.</exception>
        /// <exception cref="Exception">The server refuses the copy: it has no filter of this name, it has one of the new name already, or it does not
        /// take the new name.</exception>
        /// <remarks>The copy has the rows of the filter and none of its permissions. The server refuses (HTTP 400) a filter that it does not
        /// have ("Filter 'x' does not exist in 'application'-'cube'"), a new name that it has a filter of already, whatever the case
        /// ("already exists"), and a new name with a space ("Filter name contains a space character.") or a special character
        /// ("Filter name contains an invalid special character.").</remarks>
        public Task<IEssFilter> CopyAsync( string newName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gives a user or group the filter.
        /// </summary>
        /// <param name="id">The ID of the user or group.</param>
        /// <param name="isGroup">Whether <paramref name="id"/> is the ID of a group.</param>
        /// <returns>The permission.</returns>
        /// <exception cref="ArgumentException"><paramref name="id"/> is blank.</exception>
        /// <exception cref="Exception">The server refuses the request.</exception>
        /// <remarks>
        /// <para>
        /// The user or group has to hold the role <c>db_access</c>, <c>db_update</c> or <c>db_manager</c> in the filter's application. The server
        /// refuses (HTTP 400) one that holds no role in it, and one that holds <c>app_manager</c>: "This user/group is not allowed to be assigned
        /// to a filter". It refuses an ID that is not a user's or a group's, as <paramref name="isGroup"/> says, with "Specified user/group: x does
        /// not exist".
        /// </para>
        /// <para>
        /// Giving the filter to one that has it already is not refused, and makes no second permission. A user or group can have more than one
        /// filter of a cube. A user's permission is gone when the user's role in the application is removed.
        /// </para>
        /// </remarks>
        public IEssFilterPermission CreatePermission( string id, bool isGroup = false );

        /// <summary>
        /// Asynchronously gives a user or group the filter.
        /// </summary>
        /// <param name="id">The ID of the user or group.</param>
        /// <param name="isGroup">Whether <paramref name="id"/> is the ID of a group.</param>
        /// <param name="cancellationToken" />
        /// <returns>The permission.</returns>
        /// <exception cref="ArgumentException"><paramref name="id"/> is blank.</exception>
        /// <exception cref="Exception">The server refuses the request.</exception>
        /// <remarks>
        /// <para>
        /// The user or group has to hold the role <c>db_access</c>, <c>db_update</c> or <c>db_manager</c> in the filter's application. The server
        /// refuses (HTTP 400) one that holds no role in it, and one that holds <c>app_manager</c>: "This user/group is not allowed to be assigned
        /// to a filter". It refuses an ID that is not a user's or a group's, as <paramref name="isGroup"/> says, with "Specified user/group: x does
        /// not exist".
        /// </para>
        /// <para>
        /// Giving the filter to one that has it already is not refused, and makes no second permission. A user or group can have more than one
        /// filter of a cube. A user's permission is gone when the user's role in the application is removed.
        /// </para>
        /// </remarks>
        public Task<IEssFilterPermission> CreatePermissionAsync( string id, bool isGroup = false, CancellationToken cancellationToken = default );

        /// <summary>
        /// Deletes this filter from the cube, and its permissions with it.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request, as it has no filter of this name (HTTP 400).</exception>
        public void Delete();

        /// <summary>
        /// Asynchronously deletes this filter from the cube, and its permissions with it.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request, as it has no filter of this name (HTTP 400).</exception>
        public Task DeleteAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Replaces the rows of this filter.
        /// </summary>
        /// <param name="rows">The rows that the filter is to have, which are at least one.</param>
        /// <exception cref="ArgumentNullException"><paramref name="rows"/> is null.</exception>
        /// <exception cref="ArgumentException">There are no rows, a row is null, its access is not one of <see cref="EssFilterAccess"/>, or its
        /// member specification is blank.</exception>
        /// <exception cref="Exception">The server refuses the request, such as for a member specification that it cannot read.</exception>
        /// <remarks>The filter keeps its name and its permissions. A filter whose rows the server refuses keeps the rows it had. See
        /// <see cref="IEssCube.CreateFilter(string, IEnumerable{EssFilterRow})"/> for what the server does with the rows.</remarks>
        public void Edit( IEnumerable<EssFilterRow> rows );

        /// <summary>
        /// Asynchronously replaces the rows of this filter.
        /// </summary>
        /// <param name="rows">The rows that the filter is to have, which are at least one.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentNullException"><paramref name="rows"/> is null.</exception>
        /// <exception cref="ArgumentException">There are no rows, a row is null, its access is not one of <see cref="EssFilterAccess"/>, or its
        /// member specification is blank.</exception>
        /// <exception cref="Exception">The server refuses the request, such as for a member specification that it cannot read.</exception>
        /// <remarks>The filter keeps its name and its permissions. A filter whose rows the server refuses keeps the rows it had. See
        /// <see cref="IEssCube.CreateFilter(string, IEnumerable{EssFilterRow})"/> for what the server does with the rows.</remarks>
        public Task EditAsync( IEnumerable<EssFilterRow> rows, CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the permissions on this filter: the users and groups that have it.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request, as it has no filter of this name (HTTP 400).</exception>
        /// <remarks>A user who holds only the role <c>db_access</c> in the application is refused (HTTP 400, "Insufficient privilege for this
        /// operation"), even for a filter that was given to them: they can get the rows of their own filters, but not who else has them.</remarks>
        public List<IEssFilterPermission> GetPermissions();

        /// <summary>
        /// Asynchronously gets the permissions on this filter: the users and groups that have it.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request, as it has no filter of this name (HTTP 400).</exception>
        /// <remarks>A user who holds only the role <c>db_access</c> in the application is refused (HTTP 400, "Insufficient privilege for this
        /// operation"), even for a filter that was given to them: they can get the rows of their own filters, but not who else has them.</remarks>
        public Task<List<IEssFilterPermission>> GetPermissionsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the rows of this filter.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request, as it has no filter of this name (HTTP 400), or gives a row an access that is not
        /// the name of one of <see cref="EssFilterAccess"/>, which fails the whole list.</exception>
        /// <remarks>The server does not give the rows in the order it was given them, and no order is to be relied on, so compare the rows without
        /// regard to their order.</remarks>
        public List<EssFilterRow> GetRows();

        /// <summary>
        /// Asynchronously gets the rows of this filter.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request, as it has no filter of this name (HTTP 400), or gives a row an access that is not
        /// the name of one of <see cref="EssFilterAccess"/>, which fails the whole list.</exception>
        /// <remarks>The server does not give the rows in the order it was given them, and no order is to be relied on, so compare the rows without
        /// regard to their order.</remarks>
        public Task<List<EssFilterRow>> GetRowsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Renames this filter.
        /// </summary>
        /// <param name="newName">The new name of the filter.</param>
        /// <exception cref="ArgumentException"><paramref name="newName"/> is blank, or is the name of this filter, whatever the case.</exception>
        /// <exception cref="Exception">The server refuses the rename: it has no filter of this name, it has one of the new name already, or it does
        /// not take the new name.</exception>
        /// <remarks>The filter keeps its rows and its permissions. A filter that the server refuses to rename keeps its name. See
        /// <see cref="Copy(string)"/> for what the server refuses.</remarks>
        public void Rename( string newName );

        /// <summary>
        /// Asynchronously renames this filter.
        /// </summary>
        /// <param name="newName">The new name of the filter.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException"><paramref name="newName"/> is blank, or is the name of this filter, whatever the case.</exception>
        /// <exception cref="Exception">The server refuses the rename: it has no filter of this name, it has one of the new name already, or it does
        /// not take the new name.</exception>
        /// <remarks>The filter keeps its rows and its permissions. A filter that the server refuses to rename keeps its name. See
        /// <see cref="Copy(string)"/> for what the server refuses.</remarks>
        public Task RenameAsync( string newName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Replaces the permissions on this filter: the users and groups that have it become those given, and no others.
        /// </summary>
        /// <param name="userIds">The IDs of the users that are to have the filter. None removes the filter from every user.</param>
        /// <param name="groupIds">The IDs of the groups that are to have the filter, or null for none.</param>
        /// <returns>The permissions that the filter has now, which are fewer than those given where the server did not take one.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="userIds"/> is null.</exception>
        /// <exception cref="ArgumentException">An ID is blank.</exception>
        /// <exception cref="Exception">The server refuses the request.</exception>
        /// <remarks>The server does not refuse an ID that it will not take. It leaves that user or group out and answers as if it had made the
        /// change, so the permissions are read back, and the ones that the filter has are returned. It leaves out a user or group that it does
        /// not have, a user that holds no role in the application, and a user's ID given as a group's. It does not leave out a user that holds
        /// the role <c>app_manager</c>, whom <see cref="CreatePermission(string, bool)"/> refuses. It takes an ID once, however many times it
        /// is given. Giving no IDs at all leaves the filter with no permission. The permissions are replaced before they are read back, so an
        /// exception that says that it was unable to get the permissions on the filter is thrown after the replacement was made.</remarks>
        public List<IEssFilterPermission> ReplacePermissions( IEnumerable<string> userIds, IEnumerable<string> groupIds = null );

        /// <summary>
        /// Asynchronously replaces the permissions on this filter: the users and groups that have it become those given, and no others.
        /// </summary>
        /// <param name="userIds">The IDs of the users that are to have the filter. None removes the filter from every user.</param>
        /// <param name="groupIds">The IDs of the groups that are to have the filter, or null for none.</param>
        /// <param name="cancellationToken" />
        /// <returns>The permissions that the filter has now, which are fewer than those given where the server did not take one.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="userIds"/> is null.</exception>
        /// <exception cref="ArgumentException">An ID is blank.</exception>
        /// <exception cref="Exception">The server refuses the request.</exception>
        /// <remarks>The server does not refuse an ID that it will not take. It leaves that user or group out and answers as if it had made the
        /// change, so the permissions are read back, and the ones that the filter has are returned. It leaves out a user or group that it does
        /// not have, a user that holds no role in the application, and a user's ID given as a group's. It does not leave out a user that holds
        /// the role <c>app_manager</c>, whom <see cref="CreatePermission(string, bool)"/> refuses. It takes an ID once, however many times it
        /// is given. Giving no IDs at all leaves the filter with no permission. The permissions are replaced before they are read back, so an
        /// exception that says that it was unable to get the permissions on the filter is thrown after the replacement was made.</remarks>
        public Task<List<IEssFilterPermission>> ReplacePermissionsAsync( IEnumerable<string> userIds, IEnumerable<string> groupIds = null, CancellationToken cancellationToken = default );

        #endregion
    }
}
