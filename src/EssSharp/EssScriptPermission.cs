using System;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary>
    /// Represents the permission of a user or group on a calc script.
    /// </summary>
    public class EssScriptPermission : EssObject, IEssScriptPermission
    {
        #region Private Data

        private readonly EssCalcScript          _script;
        private readonly UserGroupProvisionInfo _permission;

        #endregion

        #region Constructors

        /// <summary />
        internal EssScriptPermission( UserGroupProvisionInfo permission, EssCalcScript script ) : base(script?.Configuration, script?.Client)
        {
            _permission = permission ??
                throw new ArgumentNullException(nameof(permission), $"An API model {nameof(permission)} is required to create an {nameof(EssScriptPermission)}.");

            _script = script ??
                throw new ArgumentNullException(nameof(script), $"A {nameof(script)} is required to create an {nameof(EssScriptPermission)}.");
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name => _permission.Id;

        /// <inheritdoc />
        public override EssType Type => EssType.ScriptPermission;

        #endregion

        #region IEssScriptPermission Members

        /// <inheritdoc />
        public EssPermissionType PermissionType => _permission.Group ? EssPermissionType.Group : EssPermissionType.User;

        /// <inheritdoc />
        public IEssCalcScript Script => _script;

        #endregion

        #region IEssScriptPermission Methods

        /// <inheritdoc />
        public void Remove() => RemoveAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task RemoveAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ScriptsApi>();

                await api.ScriptsRemoveScriptPermissionAsync(_script.Cube.Application.Name, _script.Cube.Name, _script.Name, Name, PermissionType is EssPermissionType.Group, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to remove the permission of {PermissionType.ToString().ToLowerInvariant()} {Name} on calc script ""{_script.Name}"". {e.Message}", e);
            }
        }

        #endregion
    }
}
