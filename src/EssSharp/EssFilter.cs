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
    /// Represents a filter of a cube.
    /// </summary>
    public class EssFilter : EssObject, IEssFilter
    {
        #region Private Data

        private readonly EssCube   _cube;
        private          FilterBean _filter;

        #endregion

        #region Constructors

        /// <summary />
        internal EssFilter( FilterBean filter, EssCube cube ) : base(cube?.Configuration, cube?.Client)
        {
            _filter = filter ??
                throw new ArgumentNullException(nameof(filter), $"An API model {nameof(filter)} is required to create an {nameof(EssFilter)}.");

            _cube = cube ??
                throw new ArgumentNullException(nameof(cube), $"A {nameof(cube)} is required to create an {nameof(EssFilter)}.");
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name => _filter.Name;

        /// <inheritdoc />
        public override EssType Type => EssType.Filter;

        #endregion

        #region IEssFilter Members

        /// <inheritdoc />
        public IEssCube Cube => _cube;

        #endregion

        #region IEssFilter Methods

        /// <inheritdoc />
        public IEssFilter Copy( string newName ) => CopyAsync(newName).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<IEssFilter> CopyAsync( string newName, CancellationToken cancellationToken = default )
        {
            RequireNewName(newName, "copy");

            try
            {
                var api = GetApi<FiltersApi>();

                if ( await api.FiltersCopyFilterAsync(_cube.Application.Name, _cube.Name, new FilterCopy(from: Name, to: newName), 0, cancellationToken).ConfigureAwait(false) is not { } copy )
                    throw new Exception("Received an empty or invalid response.");

                // The server trims the name, and answers the name it made the copy by.
                if ( string.IsNullOrEmpty(copy.Name) )
                    copy.Name = newName.Trim();

                return new EssFilter(copy, _cube);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to copy filter ""{Name}"" of cube ""{_cube.Name}"" to ""{newName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public IEssFilterPermission CreatePermission( string id, bool isGroup = false ) => CreatePermissionAsync(id, isGroup).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<IEssFilterPermission> CreatePermissionAsync( string id, bool isGroup = false, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(id) )
                throw new ArgumentException("The ID of a user or group is required to give it a filter.", nameof(id));

            try
            {
                var api = GetApi<FiltersApi>();

                if ( await api.FiltersAddFilterPermissionAsync(_cube.Application.Name, _cube.Name, Name, new UserGroupProvisionInfo(id: id, group: isGroup), 0, cancellationToken).ConfigureAwait(false) is not { } permission )
                    throw new Exception("Received an empty or invalid response.");

                // The ID is the one that was given if the server does not answer one. The server answers that it is a group's, and leaves
                // the field out for a user's, so an answer that does not say it is a group's is not taken for a user's when a group was given.
                if ( string.IsNullOrEmpty(permission.Id) )
                    permission.Id = id;

                permission.Group |= isGroup;

                return new EssFilterPermission(permission, this);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to give {(isGroup ? "group" : "user")} {id} filter ""{Name}"" of cube ""{_cube.Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Delete() => DeleteAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task DeleteAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<FiltersApi>();

                await api.FiltersDeleteFilterAsync(_cube.Application.Name, _cube.Name, Name, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to delete filter ""{Name}"" of cube ""{_cube.Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Edit( IEnumerable<EssFilterRow> rows ) => EditAsync(rows).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task EditAsync( IEnumerable<EssFilterRow> rows, CancellationToken cancellationToken = default )
        {
            var body = FilterExtensions.ToFilterBean(Name, rows, "change");

            try
            {
                var api = GetApi<FiltersApi>();

                await api.FiltersEditFilterAsync(_cube.Application.Name, _cube.Name, Name, body, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to change the rows of filter ""{Name}"" of cube ""{_cube.Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public List<IEssFilterPermission> GetPermissions() => GetPermissionsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<List<IEssFilterPermission>> GetPermissionsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<FiltersApi>();

                var list = await api.FiltersGetFilterPermissionsAsync(_cube.Application.Name, _cube.Name, Name, 0, cancellationToken).ConfigureAwait(false);

                return list?.Items?.Where(permission => permission is not null)
                                   .Select(permission => new EssFilterPermission(permission, this) as IEssFilterPermission)
                                   .ToList() ?? new List<IEssFilterPermission>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the permissions on filter ""{Name}"" of cube ""{_cube.Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public List<EssFilterRow> GetRows() => GetRowsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<List<EssFilterRow>> GetRowsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<FiltersApi>();

                var list = await api.FiltersGetFilterRowsAsync(_cube.Application.Name, _cube.Name, Name, 0, cancellationToken).ConfigureAwait(false);

                return list?.Items?.Where(row => row is not null).Select(row => row.ToEssSharp()).ToList() ?? new List<EssFilterRow>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the rows of filter ""{Name}"" of cube ""{_cube.Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Rename( string newName ) => RenameAsync(newName).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task RenameAsync( string newName, CancellationToken cancellationToken = default )
        {
            RequireNewName(newName, "rename");

            try
            {
                var api = GetApi<FiltersApi>();

                if ( await api.FiltersRenameFilterAsync(_cube.Application.Name, _cube.Name, new FilterCopy(from: Name, to: newName), 0, cancellationToken).ConfigureAwait(false) is not { } renamed )
                    throw new Exception("Received an empty or invalid response.");

                // The server trims the name, and answers the name it gave the filter. The filter keeps its name if the server refuses.
                _filter = new FilterBean(name: string.IsNullOrEmpty(renamed.Name) ? newName.Trim() : renamed.Name);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to rename filter ""{Name}"" of cube ""{_cube.Name}"" to ""{newName}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public List<IEssFilterPermission> ReplacePermissions( IEnumerable<string> userIds, IEnumerable<string> groupIds = null ) =>
            ReplacePermissionsAsync(userIds, groupIds).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<List<IEssFilterPermission>> ReplacePermissionsAsync( IEnumerable<string> userIds, IEnumerable<string> groupIds = null, CancellationToken cancellationToken = default )
        {
            if ( userIds is null )
                throw new ArgumentNullException(nameof(userIds), "The IDs of the users are required to replace the permissions on a filter, and none removes them from every user.");

            var items = new List<UserGroupProvisionInfo>();

            foreach ( var (ids, isGroup) in new[] { (userIds, false), (groupIds ?? Enumerable.Empty<string>(), true) } )
            {
                foreach ( var id in ids )
                {
                    if ( string.IsNullOrWhiteSpace(id) )
                        throw new ArgumentException($"The ID of a {(isGroup ? "group" : "user")} cannot be blank.", isGroup ? nameof(groupIds) : nameof(userIds));

                    items.Add(new UserGroupProvisionInfo(id: id, group: isGroup));
                }
            }

            try
            {
                var api = GetApi<FiltersApi>();

                await api.FiltersReplaceFilterPermissionAsync(_cube.Application.Name, _cube.Name, Name, new UserGroupProvisionInfoList(items: items), 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to replace the permissions on filter ""{Name}"" of cube ""{_cube.Name}"". {e.Message}", e);
            }

            // The server leaves out the IDs it does not take without saying so, so what it holds is read back.
            return await GetPermissionsAsync(cancellationToken).ConfigureAwait(false);
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Refuses a new name for a copy or a rename that is blank or is the name of this filter, which the server matches without regard to
        /// case, and trims.
        /// </summary>
        /// <param name="newName">The new name.</param>
        /// <param name="what">What is done with the name, for the message.</param>
        /// <exception cref="ArgumentException">The name is blank, or is the name of this filter.</exception>
        private void RequireNewName( string newName, string what )
        {
            if ( string.IsNullOrWhiteSpace(newName) || string.Equals(Name, newName.Trim(), StringComparison.OrdinalIgnoreCase) )
                throw new ArgumentException($"A new name different than the current name must be given in order to {what} this filter.", nameof(newName));
        }

        #endregion
    }
}
