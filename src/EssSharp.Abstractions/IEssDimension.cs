using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;

namespace EssSharp
{
    /// <summary />
    public interface IEssDimension : IEssObject
    {
        /// <summary>
        /// Gets the dimension type.
        /// </summary>
        public string DimensionType { get; }

        /// <summary>
        /// Returns the dimension number.
        /// </summary>
        public int DimensionNumber { get; set; }

        /// <summary>
        /// Gets dimension members.
        /// </summary>
        public int MemberCount { get; }

        /// <summary>
        /// Gets the stored dimension members count.
        /// </summary>
        public int StoredMemberCount { get; }

        /// <summary>
        /// List of member ID's
        /// </summary>
        public List<string> Members { get; set; }

        /// <summary>
        /// Returns the dimension tag.
        /// </summary>
        public EssDimensionType DimensionTag { get; }

        /// <summary>
        /// Get members names.
        /// </summary>
        /// <returns></returns>
        public List<IEssMember> GetChildren();

        /// <summary>
        /// Asynchronously get members names.
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public Task<List<IEssMember>> GetChildrenAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the dimension tag for the current dimension.
        /// </summary>
        public EssDimensionType GetDimensionTag();

        /// <summary>
        /// Asynchronously gets the dimension tag for the current dimension.
        /// </summary>
        /// <param name="cancellationToken"></param>
        public Task<EssDimensionType> GetDimensionTagAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the generation of the given number from the dimension.
        /// </summary>
        /// <param name="generationNumber">The number of the generation, counted from 1, which is the dimension itself.</param>
        /// <remarks>The server answers HTTP 400, rather than 404, for a number the dimension has no generation of, and this throws.</remarks>
        /// <returns>The generation of the number.</returns>
        public IEssGeneration GetGeneration( int generationNumber );

        /// <summary>
        /// Asynchronously gets the generation of the given number from the dimension.
        /// </summary>
        /// <param name="generationNumber">The number of the generation, counted from 1, which is the dimension itself.</param>
        /// <param name="cancellationToken" />
        /// <remarks>The server answers HTTP 400, rather than 404, for a number the dimension has no generation of, and this throws.</remarks>
        /// <returns>The generation of the number.</returns>
        public Task<IEssGeneration> GetGenerationAsync( int generationNumber, CancellationToken cancellationToken = default );

        /// <summary>
        /// 
        /// </summary>
        public List<IEssGeneration> GetGenerations();

        /// <summary>
        /// 
        /// </summary>
        /// <param name="cancellationToken"></param>
        public Task<List<IEssGeneration>> GetGenerationsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Gets the level of the given number from the dimension, as an <see cref="IEssGeneration"/> whose <see cref="IEssGeneration.IsLevel"/> is true.
        /// </summary>
        /// <param name="levelNumber">The number of the level, counted from 0, which is the leaves.</param>
        /// <remarks>The server answers HTTP 400, rather than 404, for a number the dimension has no level of, and this throws.</remarks>
        /// <returns>The level of the number.</returns>
        public IEssGeneration GetLevel( int levelNumber );

        /// <summary>
        /// Asynchronously gets the level of the given number from the dimension, as an <see cref="IEssGeneration"/> whose <see cref="IEssGeneration.IsLevel"/> is true.
        /// </summary>
        /// <param name="levelNumber">The number of the level, counted from 0, which is the leaves.</param>
        /// <param name="cancellationToken" />
        /// <remarks>The server answers HTTP 400, rather than 404, for a number the dimension has no level of, and this throws.</remarks>
        /// <returns>The level of the number.</returns>
        public Task<IEssGeneration> GetLevelAsync( int levelNumber, CancellationToken cancellationToken = default );

        /// <summary>
        /// 
        /// </summary>
        public List<IEssGeneration> GetLevels();

        /// <summary>
        /// 
        /// </summary>
        /// <param name="cancellationToken"></param>
        public Task<List<IEssGeneration>> GetLevelsAsync( CancellationToken cancellationToken = default );
    }
}
