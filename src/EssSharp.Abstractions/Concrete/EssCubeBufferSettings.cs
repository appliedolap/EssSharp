namespace EssSharp
{
    /// <summary>
    /// The sizes of a cube's retrieval buffers.
    /// </summary>
    public class EssCubeBufferSettings
    {
        /// <summary />
        /// <param name="dataRetrievalBufferSize">The size of the data retrieval buffer.</param>
        /// <param name="dataRetrievalSortBufferSize">The size of the data retrieval sort buffer.</param>
        public EssCubeBufferSettings( long dataRetrievalBufferSize, long dataRetrievalSortBufferSize )
        {
            DataRetrievalBufferSize     = dataRetrievalBufferSize;
            DataRetrievalSortBufferSize = dataRetrievalSortBufferSize;
        }

        /// <summary>
        /// The size of the data retrieval buffer.
        /// </summary>
        public long DataRetrievalBufferSize { get; }

        /// <summary>
        /// The size of the data retrieval sort buffer.
        /// </summary>
        public long DataRetrievalSortBufferSize { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssCubeBufferSettings)} {{ {nameof(DataRetrievalBufferSize)} = {DataRetrievalBufferSize}, {nameof(DataRetrievalSortBufferSize)} = {DataRetrievalSortBufferSize} }}";
    }
}
