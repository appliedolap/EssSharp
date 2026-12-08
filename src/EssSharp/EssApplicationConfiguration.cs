using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary />
    public class EssApplicationConfiguration : EssObject, IEssApplicationConfiguration
    {
        #region Private Data

        private readonly EssApplication _application;
        private          ApplicationConfigEntry _appConfigEntity;

        #endregion

        #region Constructors

        /// <summary />
        internal EssApplicationConfiguration(EssApplication application, ApplicationConfigEntry appConfigEntity) : base(application?.Configuration, application?.Client)
        {
            _application = application ??
                throw new ArgumentNullException(nameof(application), $"An API model {nameof(application)} is required to create an {nameof(EssApplicationConfiguration)}.");

            _appConfigEntity = appConfigEntity ??
                throw new ArgumentNullException(nameof(appConfigEntity), $"An {nameof(EssServer)} {nameof(appConfigEntity)} is required to create an {nameof(EssApplicationConfiguration)}.");
        }


        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name => _appConfigEntity.Key;

        /// <inheritdoc />
        public override EssType Type => EssType.ApplicationConfiguration;

        #endregion

        #region IEssApplicatonConfiguration Members

        /// <inheritdoc />
        public IEssApplication Application => _application;

        /// <inheritdoc />
        public string Key => _appConfigEntity.Key;

        /// <inheritdoc />
        public string Value => _appConfigEntity.Value;

        /// <inheritdoc />
        public void Delete() => DeleteAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task DeleteAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                await GetApi<ApplicationConfigurationApi>().ApplicationConfigurationDeleteConfigurationAsync(_application.Name, Key, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to delete the configuration ""{Key}"" of application ""{_application.Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        /// <returns>This <see cref="IEssApplicationConfiguration"/>, as edited.</returns>
        public IEssApplicationConfiguration Edit( string value ) => EditAsync(value).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>This <see cref="IEssApplicationConfiguration"/>, as edited.</returns>
        public async Task<IEssApplicationConfiguration> EditAsync( string value, CancellationToken cancellationToken = default )
        {
            if ( value is null )
                throw new ArgumentNullException(nameof(value), $@"A value is required to edit the configuration ""{Key}"".");

            try
            {
                // The key is in the path, and the value is the only field of the body the server takes.
                if ( await GetApi<ApplicationConfigurationApi>().ApplicationConfigurationSetConfigurationAsync(_application.Name, Key, new ApplicationConfigEntry(value: value), 0, cancellationToken).ConfigureAwait(false) is not { } edited )
                    throw new Exception("The server did not return the edited configuration.");

                // The server answers with the value it stored, which is not always the value it was given. It names the value it returns, but
                // this keeps its own value should an answer leave it out. The key is the one in the path.
                _appConfigEntity = new ApplicationConfigEntry(key: Key, description: edited.Description, syntax: edited.Syntax, example: edited.Example, value: string.IsNullOrEmpty(edited.Value) ? Value : edited.Value, configured: edited.Configured);

                return this;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to edit the configuration ""{Key}"" of application ""{_application.Name}"". {e.Message}", e);
            }
        }

        #endregion

    }
}
