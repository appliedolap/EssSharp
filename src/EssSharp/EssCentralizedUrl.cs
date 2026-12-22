using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary />
    public class EssCentralizedUrl : EssObject, IEssCentralizedUrl
    {
        #region Private Data

        private CentralizedURL _entry;

        #endregion

        #region Constructors

        /// <summary />
        internal EssCentralizedUrl( CentralizedURL entry, EssServer server ) : base(server?.Configuration, server?.Client)
        {
            _entry = entry ??
                throw new ArgumentNullException(nameof(entry), $"An API model {nameof(entry)} is required to create an {nameof(EssCentralizedUrl)}.");

            if ( server is null )
                throw new ArgumentNullException(nameof(server), $"An {nameof(EssServer)} {nameof(server)} is required to create an {nameof(EssCentralizedUrl)}.");

            // A request that deletes an entry names it in the query, which is left out for no name.
            if ( string.IsNullOrWhiteSpace(entry.Name) )
                throw new ArgumentException($"An entry without a name cannot be an {nameof(EssCentralizedUrl)}.", nameof(entry));
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name => _entry.Name;

        /// <inheritdoc />
        public override EssType Type => EssType.CentralizedUrl;

        #endregion

        #region IEssCentralizedUrl Members

        /// <inheritdoc />
        public string Url => _entry.Value;

        /// <inheritdoc />
        public void Delete() => DeleteAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task DeleteAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                await GetApi<CentralizedURLApi>().CentralizedUrlDeletSingleURLPropertiesAsync(Name, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to delete the centralized URL ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>The names of the cubes, by the name of the application.</returns>
        public Dictionary<string, List<string>> GetApplicationCubes() => GetApplicationCubesAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>The names of the cubes, by the name of the application.</returns>
        public async Task<Dictionary<string, List<string>>> GetApplicationCubesAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var cubes = await GetApi<ROClusterApi>().ROClusterGetAppAndCubeListByServerNameAsync(Name, 0, cancellationToken).ConfigureAwait(false);

                if ( string.IsNullOrWhiteSpace(cubes) )
                    throw new Exception("Received an empty or invalid response.");

                return cubes.ToApplicationCubes();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the applications and cubes of ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Update( string url ) => UpdateAsync(url).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task UpdateAsync( string url, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(url) )
                throw new ArgumentException($@"A URL is required to update the centralized URL ""{Name}"".", nameof(url));

            try
            {
                var entry = new CentralizedURL(name: Name, value: url);

                await GetApi<CentralizedURLApi>().CentralizedUrlUpdateSingleURLPropertiesAsync(new List<CentralizedURL> { entry }, 0, cancellationToken).ConfigureAwait(false);

                _entry = entry;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to update the centralized URL ""{Name}"". {e.Message}", e);
            }
        }

        #endregion

        /// <summary>
        /// Returns a textual description of this entry.
        /// </summary>
        public override string ToString() =>
            $"{nameof(EssCentralizedUrl)} {{ {nameof(Name)} = {Name}, {nameof(Url)} = {Url} }}";
    }
}
