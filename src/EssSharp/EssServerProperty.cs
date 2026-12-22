using System;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary />
    public class EssServerProperty : EssObject, IEssServerProperty
    {
        #region Private Data

        private PropertyEntry _property;

        #endregion

        #region Constructors

        /// <summary />
        internal EssServerProperty( PropertyEntry property, EssServer server ) : base(server?.Configuration, server?.Client)
        {
            _property = property ??
                throw new ArgumentNullException(nameof(property), $"An API model {nameof(property)} is required to create an {nameof(EssServerProperty)}.");

            if ( server is null )
                throw new ArgumentNullException(nameof(server), $"An {nameof(EssServer)} {nameof(server)} is required to create an {nameof(EssServerProperty)}.");

            if ( string.IsNullOrWhiteSpace(property.Name) )
                throw new ArgumentException($"A property without a name cannot be an {nameof(EssServerProperty)}.", nameof(property));
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name => _property.Name;

        /// <inheritdoc />
        public override EssType Type => EssType.ServerProperty;

        #endregion

        #region IEssServerProperty Members

        /// <inheritdoc />
        public string Value => _property.Value;

        /// <inheritdoc />
        public void Delete() => DeleteAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task DeleteAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                await GetApi<PropertiesApi>().PropertiesDeletePropertyAsync(Name, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to delete the server property ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Update( string value ) => UpdateAsync(value).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task UpdateAsync( string value, CancellationToken cancellationToken = default )
        {
            if ( value is null )
                throw new ArgumentNullException(nameof(value), $@"A value is required to update the server property ""{Name}"".");

            try
            {
                // The server takes the name of the property from the path.
                var response = await GetApi<PropertiesApi>().PropertiesSetPropertyAsync(Name, new PropertyEntry(name: Name, value: value), 0, cancellationToken).ConfigureAwait(false);

                _property = new PropertyEntry(name: Name, value: response?.Value ?? value);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to update the server property ""{Name}"". {e.Message}", e);
            }
        }

        #endregion

        /// <summary>
        /// Returns a textual description of this property.
        /// </summary>
        public override string ToString() =>
            $"{nameof(EssServerProperty)} {{ {nameof(Name)} = {Name}, {nameof(Value)} = {Value} }}";
    }
}
