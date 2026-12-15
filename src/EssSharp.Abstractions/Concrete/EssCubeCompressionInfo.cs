using System.Collections.Generic;

namespace EssSharp
{
    /// <summary>
    /// The compression information of an aggregate storage cube, or the server's message about the job that is computing it.
    /// </summary>
    public class EssCubeCompressionInfo
    {
        /// <summary />
        /// <param name="message">What the server said when it started the job that computes the information, which is null otherwise.</param>
        /// <param name="dimensions">The compression information of each of the cube's dimensions, which is empty until the server has computed it.</param>
        public EssCubeCompressionInfo( string message, IReadOnlyList<EssCubeCompressionSettings> dimensions )
        {
            Message    = message;
            Dimensions = dimensions;
        }

        /// <summary>
        /// What the server said when it started the job that computes the information, which is null otherwise.
        /// </summary>
        public string Message { get; }

        /// <summary>
        /// The compression information of each of the cube's dimensions, which is empty until the server has computed it.
        /// </summary>
        public IReadOnlyList<EssCubeCompressionSettings> Dimensions { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssCubeCompressionInfo)} {{ {nameof(Message)} = {Message}, {nameof(Dimensions)} = {(Dimensions is null ? "null" : $"[{string.Join(", ", Dimensions)}]")} }}";
    }
}
