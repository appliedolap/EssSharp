using System;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Model;

namespace EssSharp
{
    /// <summary />
    public class EssGeneration : IEssGeneration
    {
        #region Private Data

        private readonly EssDimension _dimension;
        private readonly bool         _isLevel;
        private          GenerationLevel _generation;

        #endregion

        #region Constructors

        /// <summary />
        internal EssGeneration( GenerationLevel generation, EssDimension dimension, bool isLevel )
        {
            _generation = generation ?? 
                throw new ArgumentNullException(nameof(generation), $"An API model {nameof(GenerationLevel)} is required to create an {nameof(EssGeneration)}.");

            _dimension = dimension ??
                throw new ArgumentNullException(nameof(dimension), $"An {nameof(EssDimension)} {nameof(dimension)} is required to create an {nameof(EssGeneration)}.");

            _isLevel = isLevel;
        }

        #endregion

        #region IEssGeneration Members

        /// <inheritdoc />
        public IEssDimension Dimension => _dimension;

        /// <inheritdoc />
        public bool IsLevel => _isLevel;

        /// <inheritdoc />
        public string Name => _generation?.Name;

        /// <inheritdoc />
        public string ActualName => _generation?.ActualName;

        /// <inheritdoc />
        public int Number => _generation.Number;

        /// <inheritdoc />
        /// <returns>This <see cref="IEssGeneration"/>, as edited.</returns>
        public IEssGeneration Edit( string name ) => EditAsync(name).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>This <see cref="IEssGeneration"/>, as edited.</returns>
        public async Task<IEssGeneration> EditAsync( string name, CancellationToken cancellationToken = default )
        {
            if ( name is null )
                throw new ArgumentNullException(nameof(name), $@"A name is required to edit {Describe()}.");

            try
            {
                // The number is in the path, and the name is the only field of the body the server takes.
                if ( await _dimension.EditGenerationLevelAsync(_isLevel, Number, new GenerationLevel(name: name), cancellationToken).ConfigureAwait(false) is not { } edited )
                    throw new Exception("The server did not return the edited generation or level.");

                // The server answers with the name it stored, which is not always the name it was given. It names what it returns, but this
                // keeps its own name should an answer leave it out. The number is the one in the path.
                _generation = new GenerationLevel(name: string.IsNullOrEmpty(edited.Name) ? Name : edited.Name, actualName: edited.ActualName, number: Number, unique: edited.Unique);

                return this;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to edit {Describe()}. {e.Message}", e);
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Describes this generation or level, for a message.
        /// </summary>
        private string Describe() => $@"{(_isLevel ? "level" : "generation")} {Number} of dimension ""{_dimension.Name}""";

        #endregion
    }
}
