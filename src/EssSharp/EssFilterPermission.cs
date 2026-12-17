using System;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary>
    /// Represents the permission of a user or group on a filter.
    /// </summary>
    public class EssFilterPermission : EssObject, IEssFilterPermission
    {
        #region Private Data

        private readonly EssFilter              _filter;
        private readonly UserGroupProvisionInfo _permission;

        #endregion

        #region Constructors

        /// <summary />
        internal EssFilterPermission( UserGroupProvisionInfo permission, EssFilter filter ) : base(filter?.Configuration, filter?.Client)
        {
            _permission = permission ??
                throw new ArgumentNullException(nameof(permission), $"An API model {nameof(permission)} is required to create an {nameof(EssFilterPermission)}.");

            _filter = filter ??
                throw new ArgumentNullException(nameof(filter), $"A {nameof(filter)} is required to create an {nameof(EssFilterPermission)}.");
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name => _permission.Id;

        /// <inheritdoc />
        public override EssType Type => EssType.FilterPermission;

        #endregion

        #region IEssFilterPermission Members

        /// <inheritdoc />
        public IEssFilter Filter => _filter;

        /// <inheritdoc />
        public EssPermissionType PermissionType => _permission.Group ? EssPermissionType.Group : EssPermissionType.User;

        #endregion

        #region IEssFilterPermission Methods

        /// <inheritdoc />
        public void Remove() => RemoveAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task RemoveAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<FiltersApi>();

                await api.FiltersRemoveFilterPermissionAsync(_filter.Cube.Application.Name, _filter.Cube.Name, _filter.Name, Name, PermissionType is EssPermissionType.Group, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to remove the permission of {PermissionType.ToString().ToLowerInvariant()} {Name} on filter ""{_filter.Name}"". {e.Message}", e);
            }
        }

        #endregion
    }
}
