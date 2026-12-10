using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary>
    /// Represents an MDX script that is specific to a cube.
    /// </summary>
    public class EssCalcScript : EssScript, IEssCalcScript
    {
        #region Constructors

        /// <summary />
        internal EssCalcScript( Script script, EssCube cube ) : base(script, cube) { }

        #endregion

        #region IEssScript Members

        /// <inheritdoc />
        public override EssScriptType ScriptType => EssScriptType.Calc;

        #endregion

        #region IEssCalcScript Members

        /// <inheritdoc />
        public IEssScriptPermission CreatePermission( string id, bool isGroup = false ) => CreatePermissionAsync(id, isGroup).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>An <see cref="EssScriptPermission" /> object.</returns>
        public async Task<IEssScriptPermission> CreatePermissionAsync( string id, bool isGroup = false, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(id) )
                throw new ArgumentException("The ID of a user or group is required to give it a permission on a script.", nameof(id));

            try
            {
                var api = GetApi<ScriptsApi>();

                if ( await api.ScriptsAddScriptPermissionAsync(Cube.Application.Name, Cube.Name, Name, new UserGroupProvisionInfo(id: id, group: isGroup), 0, cancellationToken).ConfigureAwait(false) is not { } permission )
                    throw new Exception("Received an empty or invalid response.");

                // The ID is the one that was given if the server does not answer one. The server answers that it is a group's, and leaves
                // the field out for a user's, so an answer that does not say it is a group's is not taken for a user's when a group was given.
                if ( string.IsNullOrEmpty(permission.Id) )
                    permission.Id = id;

                permission.Group |= isGroup;

                return new EssScriptPermission(permission, this);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to give {(isGroup ? "group" : "user")} {id} a permission on calc script ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public List<IEssScriptPermission> GetPermissions() => GetPermissionsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<List<IEssScriptPermission>> GetPermissionsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ScriptsApi>();

                var list = await api.ScriptsGetScriptPermissionsAsync(Cube.Application.Name, Cube.Name, Name, 0, cancellationToken).ConfigureAwait(false);

                return list?.Items?.Where(permission => permission is not null)
                                   .Select(permission => new EssScriptPermission(permission, this) as IEssScriptPermission)
                                   .ToList() ?? new List<IEssScriptPermission>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the permissions on calc script ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public List<IEssRuntimeSubstitutionVariable> GetRuntimeSubstitutionVariables() => GetRuntimeSubstitutionVariablesAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<List<IEssRuntimeSubstitutionVariable>> GetRuntimeSubstitutionVariablesAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ScriptsApi>();

                // The server gives a good error message when the script doesn't exist.
                var list = await api.ScriptsGetRTSVsForScriptsAsync(applicationName: Cube.Application.Name, databaseName: Cube.Name, scriptName: Name, cancellationToken: cancellationToken).ConfigureAwait(false);

                return list?.Items?.Where(rtsv => rtsv is not null)
                                   .Select(rtsv => new EssRuntimeSubstitutionVariable(rtsv, this) as IEssRuntimeSubstitutionVariable)
                                   .ToList() ?? new List<IEssRuntimeSubstitutionVariable>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the runtime substitution variables of calc script {Name}. {e.Message}", e);
            }
        }

        #endregion
    }
}
