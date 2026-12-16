using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;
using EssSharp.Api;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary />
    public class EssDimension : EssObject, IEssDimension
    {
        #region Private Data

        private readonly EssCube           _cube;
        private readonly DimensionBean     _dimension;
        private          EssDimensionType? _dimensionTag;

        #endregion

        #region Constructors

        /// <summary />
        internal EssDimension( DimensionBean dimension, EssCube cube ) : base(cube?.Configuration, cube?.Client)
        {
            _dimension = dimension ??
                throw new ArgumentNullException(nameof(dimension), $"An API model {nameof(dimension)} is required to create an {nameof(EssDimension)}.");

            _cube = cube ??
                throw new ArgumentNullException(nameof(cube), $"An {nameof(EssCube)} {nameof(cube)} is required to create an {nameof(EssCube)}.");
        }

        #endregion

        #region IEssDimensionMembers

        /// <inheritdoc />
        public override string Name => _dimension?.Name;

        /// <inheritdoc />
        public override EssType Type => EssType.Dimension;

        /// <summary>
        /// Returns the dimension number.
        /// </summary>
        public int DimensionNumber { get; set; }

        /// <inheritdoc />
        public string DimensionType => _dimension?.Type;

        /// <inheritdoc />
        public int MemberCount => _dimension.Members;

        /// <inheritdoc />
        public int StoredMemberCount => _dimension.StoredMembers;

        /// <inheritdoc />
        public List<string> Members { get; set; }

        /// <inheritdoc />
        public EssDimensionType DimensionTag => GetDimensionTag();

        #endregion

        /// <inheritdoc />
        /// <returns>A List of <see cref="IEssMember"/> of Member Names.</returns>
        public List<IEssMember> GetChildren() => GetChildrenAsync().GetAwaiter().GetResult();

        /// TODO: finish implementation 
        /// <inheritdoc />
        /// <returns>A List of <see cref="IEssMember"/> of Member Names.</returns>
        public async Task<List<IEssMember>> GetChildrenAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<OutlineViewerApi>();

                if ( await api.OutlineGetMembersAsync(app: _cube.Application.Name, cube: _cube.Name, parent: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } members )
                    throw new Exception("Cannot get members"); // TODO: update later

                return members.ToEssSharpList(_cube) ?? new List<IEssMember>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get list of members from dimension ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public EssDimensionType GetDimensionTag() => GetDimensionTagAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<EssDimensionType> GetDimensionTagAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                if ( _dimensionTag.HasValue )
                    return _dimensionTag.Value;

                if ( await _cube.GetMemberAsync(Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } member )
                    throw new Exception("Cannot get dimension member.");

                return (_dimensionTag = member.DimensionType).Value;
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception e)
            {
                throw new Exception($@"Unable to get the dimension tag for dimension ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public IEssGeneration GetGeneration( int generationNumber ) => GetGenerationAsync(generationNumber).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<IEssGeneration> GetGenerationAsync( int generationNumber, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DimensionsApi>();

                if ( await api.DimensionsGetDimGenerationsAsync(applicationName: _cube.Application.Name, databaseName: _cube.Name, dimensionName: Name, generationNumber: generationNumber, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } generation )
                    throw new Exception("Received an empty or invalid response.");

                return new EssGeneration(generation, this, isLevel: false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get generation {generationNumber} of dimension ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public List<IEssGeneration> GetGenerations() => GetGenerationsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<List<IEssGeneration>> GetGenerationsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DimensionsApi>();

                if ( await api.DimensionsListDimGenerationsAsync(applicationName: _cube.Application.Name, databaseName: _cube.Name, dimensionName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } generations )
                    throw new Exception("Cannot get generations"); // TODO: update later

                return generations.ToEssSharpList(this, isLevel: false) ?? new List<IEssGeneration>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get list of generations from dimension ""{Name}"". {e.Message}", e);
            }
        }

        /// inheritdoc />
        /// <returns></returns>
        public List<IEssGeneration> GetGenerationLevels() => GetGenerationLevelsAsync().GetAwaiter().GetResult();

        /// inheritdoc />
        /// <returns></returns>
        public async Task<List<IEssGeneration>> GetGenerationLevelsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DimensionsApi>();

                if ( await api.DimensionsListDimGenerationsAsync(applicationName: _cube.Application.Name, databaseName: _cube.Name, dimensionName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } generations )
                    throw new Exception("Cannot get generations"); // TODO: update later

                return generations.ToEssSharpList(this, isLevel: false) ?? new List<IEssGeneration>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get list of generations from dimension ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public IEssGeneration GetLevel( int levelNumber ) => GetLevelAsync(levelNumber).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<IEssGeneration> GetLevelAsync( int levelNumber, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DimensionsApi>();

                if ( await api.DimensionsGetDimLevelsAsync(applicationName: _cube.Application.Name, databaseName: _cube.Name, dimensionName: Name, levelNumber: levelNumber, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } level )
                    throw new Exception("Received an empty or invalid response.");

                return new EssGeneration(level, this, isLevel: true);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get level {levelNumber} of dimension ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritDoc />
        /// <returns></returns>
        public List<IEssGeneration> GetLevels() => GetLevelsAsync().GetAwaiter().GetResult();

        /// <inheritDoc />
        /// <returns></returns>
        public async Task<List<IEssGeneration>> GetLevelsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<DimensionsApi>();

                if ( await api.DimensionsListDimLevelsAsync(applicationName: _cube.Application.Name, databaseName: _cube.Name, dimensionName: Name, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } generations )
                    throw new Exception("Cannot get generations"); // TODO: update later

                return generations.ToEssSharpList(this, isLevel: true) ?? new List<IEssGeneration>();
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get list of generations from dimension ""{Name}"". {e.Message}", e);
            }
        }

        #region Internal Methods

        /// <summary>
        /// Edits a generation or level of this dimension on the server, and returns what the server stored.
        /// </summary>
        /// <param name="isLevel">Whether it is a level, and not a generation.</param>
        /// <param name="number">The number of the generation or level.</param>
        /// <param name="body">The generation or level, with the name to give it.</param>
        /// <param name="cancellationToken" />
        internal Task<GenerationLevel> EditGenerationLevelAsync( bool isLevel, int number, GenerationLevel body, CancellationToken cancellationToken )
        {
            var api = GetApi<DimensionsApi>();

            return isLevel
                ? api.DimensionsEditDimLevelsAsync(_cube.Application.Name, _cube.Name, Name, number, body, 0, cancellationToken)
                : api.DimensionsEditDimGenerationsAsync(_cube.Application.Name, _cube.Name, Name, number, body, 0, cancellationToken);
        }

        #endregion
    }
}
