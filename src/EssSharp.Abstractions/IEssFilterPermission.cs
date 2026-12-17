using System;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// The permission of a user or group on a filter, which makes the filter the user's or group's.
    /// </summary>
    public interface IEssFilterPermission : IEssObject
    {
        #region IEssObject Properties

        /// <summary>
        /// Returns the ID of the user or group. The server writes the ID of a user as the user has it, whatever the case it was given in.
        /// </summary>
        public new string Name { get; }

        #endregion

        #region Properties

        /// <summary>
        /// Returns the filter that the permission is on.
        /// </summary>
        public IEssFilter Filter { get; }

        /// <summary>
        /// Returns whether the permission is a user's or a group's.
        /// </summary>
        public EssPermissionType PermissionType { get; }

        #endregion

        #region Methods

        /// <summary>
        /// Removes the permission from the filter.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request.</exception>
        /// <remarks>The server answers the same when the user or group has no permission on the filter. It looks the ID up as a user's or as a
        /// group's, as <see cref="PermissionType"/> says, so it refuses an ID of the other kind, and a user or group that it does not have
        /// (HTTP 400, "User 'x' does not exist" or "Group 'x' does not exist").</remarks>
        public void Remove();

        /// <summary>
        /// Asynchronously removes the permission from the filter.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request.</exception>
        /// <remarks>The server answers the same when the user or group has no permission on the filter. It looks the ID up as a user's or as a
        /// group's, as <see cref="PermissionType"/> says, so it refuses an ID of the other kind, and a user or group that it does not have
        /// (HTTP 400, "User 'x' does not exist" or "Group 'x' does not exist").</remarks>
        public Task RemoveAsync( CancellationToken cancellationToken = default );

        #endregion
    }
}
