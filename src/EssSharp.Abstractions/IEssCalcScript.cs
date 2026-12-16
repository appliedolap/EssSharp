using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary />
    public interface IEssCalcScript : IEssScript
    {
        #region Methods

        /// <summary>
        /// Gives a user or a group a permission on this calc script.
        /// </summary>
        /// <param name="id">The ID of the user or group.</param>
        /// <param name="isGroup">Whether the ID is a group's, which the server looks up apart from the users.</param>
        /// <returns>The permission, with the ID of the user or group and whether it is a group's, from the server's answer where it gives them and as given where it leaves them out.</returns>
        /// <exception cref="ArgumentException"><paramref name="id"/> is blank.</exception>
        /// <exception cref="Exception">The server refuses the permission: the script does not exist, there is no such user or group (HTTP 400, "does not exist"), or the user or group has the Database Access role on the application (HTTP 400, "has insufficient privilege").</exception>
        /// <remarks>No role is sent, and the server lists none: only the ID of the user or group, and whether it is a group's. It answers a
        /// user or group of the Database Manager role without storing a permission, so <see cref="GetPermissions"/> does not list it. It
        /// answers the same when the user or group has the permission already, and does not store a second.</remarks>
        public IEssScriptPermission CreatePermission( string id, bool isGroup = false );

        /// <summary>
        /// Asynchronously gives a user or a group a permission on this calc script.
        /// </summary>
        /// <param name="id">The ID of the user or group.</param>
        /// <param name="isGroup">Whether the ID is a group's, which the server looks up apart from the users.</param>
        /// <param name="cancellationToken" />
        /// <returns>The permission, with the ID of the user or group and whether it is a group's, from the server's answer where it gives them and as given where it leaves them out.</returns>
        /// <exception cref="ArgumentException"><paramref name="id"/> is blank.</exception>
        /// <exception cref="Exception">The server refuses the permission: the script does not exist, there is no such user or group (HTTP 400, "does not exist"), or the user or group has the Database Access role on the application (HTTP 400, "has insufficient privilege").</exception>
        /// <remarks>No role is sent, and the server lists none: only the ID of the user or group, and whether it is a group's. It answers a
        /// user or group of the Database Manager role without storing a permission, so <see cref="GetPermissions"/> does not list it. It
        /// answers the same when the user or group has the permission already, and does not store a second.</remarks>
        public Task<IEssScriptPermission> CreatePermissionAsync( string id, bool isGroup = false, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the permissions of the users and groups on this calc script, or an empty list when there are none.
        /// </summary>
        /// <exception cref="Exception">The script does not exist, or the server refuses the request.</exception>
        /// <remarks>The server lists each permission it stores by the ID of its user or group, and whether it is a group's. It lists no role or name.</remarks>
        /// <returns>The users and groups that have a permission on the script.</returns>
        public List<IEssScriptPermission> GetPermissions();

        /// <summary>
        /// Asynchronously returns the permissions of the users and groups on this calc script, or an empty list when there are none.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The script does not exist, or the server refuses the request.</exception>
        /// <remarks>The server lists each permission it stores by the ID of its user or group, and whether it is a group's. It lists no role or name.</remarks>
        /// <returns>The users and groups that have a permission on the script.</returns>
        public Task<List<IEssScriptPermission>> GetPermissionsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the runtime substitution variables this calc script declares, or an empty list when it declares none.
        /// </summary>
        public List<IEssRuntimeSubstitutionVariable> GetRuntimeSubstitutionVariables();

        /// <summary>
        /// Asynchronously returns the runtime substitution variables this calc script declares, or an empty list when it
        /// declares none.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task<List<IEssRuntimeSubstitutionVariable>> GetRuntimeSubstitutionVariablesAsync( CancellationToken cancellationToken = default );

        #endregion
    }

    /// <summary>
    /// Fluent extensions for <see cref="EssSharp" />.
    /// </summary>
    public static partial class FluentExtensions
    {
        /// <summary>
        /// Asynchronously executes (or re-runs) this job, updating its status and returning the updated job.
        /// </summary>
        /// <param name="scriptTask" />
        /// <param name="cancellationToken" />
        public static async Task<IEssJob> ExecuteAsync( this Task<IEssCalcScript> scriptTask, CancellationToken cancellationToken = default ) =>
            await (await scriptTask.ConfigureAwait(false)).ExecuteAsync(cancellationToken: cancellationToken).ConfigureAwait(false);

        /// <summary>
        /// Asynchronously returns the runtime substitution variables this calc script declares, or an empty list when it
        /// declares none.
        /// </summary>
        /// <param name="scriptTask" />
        /// <param name="cancellationToken" />
        public static async Task<List<IEssRuntimeSubstitutionVariable>> GetRuntimeSubstitutionVariablesAsync( this Task<IEssCalcScript> scriptTask, CancellationToken cancellationToken = default ) =>
            await (await scriptTask.ConfigureAwait(false)).GetRuntimeSubstitutionVariablesAsync(cancellationToken).ConfigureAwait(false);
    }
}
