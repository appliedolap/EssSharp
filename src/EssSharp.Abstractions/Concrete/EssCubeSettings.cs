using System.Collections.Generic;

namespace EssSharp
{
    /// <summary>
    /// The settings of a cube. A cube has the settings of its own storage type: a block storage cube has startup, calculation, caches and
    /// transactions settings and an aggregate storage cube has compression settings, so the settings of the other storage type are null.
    /// </summary>
    public class EssCubeSettings
    {
        /// <summary />
        /// <param name="general">The general settings of the cube.</param>
        /// <param name="startup">How the cube is started. Null for an aggregate storage cube.</param>
        /// <param name="calculation">How the cube calculates. Null for an aggregate storage cube.</param>
        /// <param name="buffers">The sizes of the cube's retrieval buffers. Both storage types have them, so this is null only if the server's answer leaves them out.</param>
        /// <param name="caches">The cube's caches. Null for an aggregate storage cube.</param>
        /// <param name="transactions">How the cube handles transactions. Null for an aggregate storage cube.</param>
        /// <param name="compression">The compression of each of the cube's dimensions. Null for a block storage cube.</param>
        public EssCubeSettings(
            EssCubeGeneralSettings general,
            EssCubeStartupSettings startup,
            EssCubeCalculationSettings calculation,
            EssCubeBufferSettings buffers,
            EssCubeCacheSettings caches,
            EssCubeTransactionSettings transactions,
            IReadOnlyList<EssCubeCompressionSettings> compression
        )
        {
            General      = general;
            Startup      = startup;
            Calculation  = calculation;
            Buffers      = buffers;
            Caches       = caches;
            Transactions = transactions;
            Compression  = compression;
        }

        /// <summary>
        /// The general settings of the cube.
        /// </summary>
        public EssCubeGeneralSettings General { get; }

        /// <summary>
        /// How the cube is started. Null for an aggregate storage cube.
        /// </summary>
        public EssCubeStartupSettings Startup { get; }

        /// <summary>
        /// How the cube calculates. Null for an aggregate storage cube.
        /// </summary>
        public EssCubeCalculationSettings Calculation { get; }

        /// <summary>
        /// The sizes of the cube's retrieval buffers. Both storage types have them, so this is null only if the server's answer leaves them out.
        /// </summary>
        public EssCubeBufferSettings Buffers { get; }

        /// <summary>
        /// The cube's caches. Null for an aggregate storage cube.
        /// </summary>
        public EssCubeCacheSettings Caches { get; }

        /// <summary>
        /// How the cube handles transactions. Null for an aggregate storage cube.
        /// </summary>
        public EssCubeTransactionSettings Transactions { get; }

        /// <summary>
        /// The compression of each of the cube's dimensions. Null for a block storage cube.
        /// </summary>
        public IReadOnlyList<EssCubeCompressionSettings> Compression { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssCubeSettings)} {{ {nameof(General)} = {General}, {nameof(Startup)} = {Startup}, {nameof(Calculation)} = {Calculation}, {nameof(Buffers)} = {Buffers}, {nameof(Caches)} = {Caches}, {nameof(Transactions)} = {Transactions}, {nameof(Compression)} = {(Compression is null ? "null" : $"[{string.Join(", ", Compression)}]")} }}";
    }
}
