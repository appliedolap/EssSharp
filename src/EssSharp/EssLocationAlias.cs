using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary>
    /// Represents a location alias of a cube.
    /// </summary>
    public class EssLocationAlias : EssObject, IEssLocationAlias
    {
        #region Private Data

        /// <summary>
        /// The longest name that the server takes for an alias, and for the application and the cube that it is pointed at.
        /// </summary>
        internal const int MaxNameLength = 30;

        /// <summary>
        /// The characters that the server trims from the name of an alias: those up to the space, which are the white space of the ASCII range and not a
        /// no-break space.
        /// </summary>
        private static readonly char[] _trimmed = Enumerable.Range(0, ' ' + 1).Select(code => (char)code).ToArray();

        private readonly EssCube          _cube;
        private          LocationAliasBean _alias;

        #endregion

        #region Constructors

        /// <summary />
        internal EssLocationAlias( LocationAliasBean alias, EssCube cube ) : base(cube?.Configuration, cube?.Client)
        {
            _alias = alias ??
                throw new ArgumentNullException(nameof(alias), $"An API model {nameof(alias)} is required to create an {nameof(EssLocationAlias)}.");

            _cube = cube ??
                throw new ArgumentNullException(nameof(cube), $"A {nameof(cube)} is required to create an {nameof(EssLocationAlias)}.");
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name => _alias.AliasName;

        /// <inheritdoc />
        public override EssType Type => EssType.LocationAlias;

        #endregion

        #region IEssLocationAlias Members

        /// <inheritdoc />
        public IEssCube Cube => _cube;

        /// <inheritdoc />
        public string ServerName => _alias.ServerName;

        /// <inheritdoc />
        public string TargetApplicationName => _alias.ApplicationName;

        /// <inheritdoc />
        public string TargetCubeName => _alias.DatabaseName;

        /// <inheritdoc />
        public string UserName => _alias.UserName;

        #endregion

        #region IEssLocationAlias Methods

        /// <inheritdoc />
        public void Delete() => DeleteAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task DeleteAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<LocationAliasesApi>();

                await api.LocationAliasesDeleteAsync(_cube.Application.Name, _cube.Name, Name, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to delete location alias ""{Name}"" of cube ""{_cube.Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Update( string targetApplicationName, string targetCubeName ) => UpdateAsync(targetApplicationName, targetCubeName).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task UpdateAsync( string targetApplicationName, string targetCubeName, CancellationToken cancellationToken = default )
        {
            // The server changes an alias by deleting it and making it again, and one it fails to make again is gone, so what it refuses to make
            // is not asked of it.
            RequireTarget(targetApplicationName, targetCubeName, requireShort: true);

            try
            {
                var api = GetApi<LocationAliasesApi>();

                await api.LocationAliasesUpdateAsync(_cube.Application.Name, _cube.Name, Name, new LocationAliasBean(applicationName: targetApplicationName, databaseName: targetCubeName), 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to point location alias ""{Name}"" of cube ""{_cube.Name}"" at cube ""{targetCubeName}"" of application ""{targetApplicationName}"". {e.Message}", e);
            }

            // The server answers the change with nothing. The alias is pointed where it was asked to be, whatever the read back finds, and what it holds is read back.
            _alias.ApplicationName = targetApplicationName;
            _alias.DatabaseName    = targetCubeName;

            _alias = await _cube.GetLocationAliasModelAsync(Name, cancellationToken).ConfigureAwait(false);
        }

        #endregion

        #region Internal Methods

        /// <summary>
        /// Trims a name as the server does, which is of the characters up to the space, so that the alias that is made is got by the name that the server keeps.
        /// </summary>
        /// <param name="name">The name.</param>
        internal static string TrimName( string name ) => name.Trim(_trimmed);

        /// <summary>
        /// Refuses the name of the application or the cube that a location alias is to point at that is blank, and, where asked, is longer than the
        /// server takes.
        /// </summary>
        /// <param name="targetApplicationName">The name of the application of the target cube.</param>
        /// <param name="targetCubeName">The name of the target cube.</param>
        /// <param name="requireShort">Whether a name longer than <see cref="MaxNameLength"/> is refused.</param>
        /// <exception cref="ArgumentException">A name is blank, or is too long.</exception>
        internal static void RequireTarget( string targetApplicationName, string targetCubeName, bool requireShort = false )
        {
            if ( string.IsNullOrWhiteSpace(targetApplicationName) )
                throw new ArgumentException("The name of the application of the target cube is required for a location alias.", nameof(targetApplicationName));

            if ( string.IsNullOrWhiteSpace(targetCubeName) )
                throw new ArgumentException("The name of the target cube is required for a location alias.", nameof(targetCubeName));

            if ( requireShort && targetApplicationName.Length > MaxNameLength )
                throw new ArgumentException($"The name of the application of the target cube cannot be more than {MaxNameLength} characters, or the server deletes the location alias.", nameof(targetApplicationName));

            if ( requireShort && targetCubeName.Length > MaxNameLength )
                throw new ArgumentException($"The name of the target cube cannot be more than {MaxNameLength} characters, or the server deletes the location alias.", nameof(targetCubeName));
        }

        #endregion
    }
}
