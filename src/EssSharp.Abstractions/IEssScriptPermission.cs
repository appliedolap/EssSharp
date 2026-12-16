using System;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// The permission of a user or group on a calc script.
    /// </summary>
    public interface IEssScriptPermission : IEssObject
    {
        #region IEssObject Properties

        /// <summary>
        /// Returns the ID of the user or group.
        /// </summary>
        public new string Name { get; }

        #endregion

        #region Properties

        /// <summary>
        /// Returns whether the permission is a user's or a group's.
        /// </summary>
        public EssPermissionType PermissionType { get; }

        /// <summary>
        /// Returns the calc script that the permission is on.
        /// </summary>
        public IEssCalcScript Script { get; }

        #endregion

        #region Methods

        /// <summary>
        /// Removes the permission from the calc script.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request.</exception>
        /// <remarks>The server answers the same when the user or group has no permission on the script. It looks the ID up as a user's or as a
        /// group's, as <see cref="PermissionType"/> says, so it refuses an ID of the other kind (HTTP 400).</remarks>
        public void Remove();

        /// <summary>
        /// Asynchronously removes the permission from the calc script.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request.</exception>
        /// <remarks>The server answers the same when the user or group has no permission on the script. It looks the ID up as a user's or as a
        /// group's, as <see cref="PermissionType"/> says, so it refuses an ID of the other kind (HTTP 400).</remarks>
        public Task RemoveAsync( CancellationToken cancellationToken = default );

        #endregion
    }
}
