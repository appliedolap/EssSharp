namespace EssSharp
{
    /// <summary>
    /// How a block storage cube handles transactions.
    /// </summary>
    public class EssCubeTransactionSettings
    {
        /// <summary />
        /// <param name="committedAccess">Whether the cube uses committed access.</param>
        /// <param name="concurrencyWaitSeconds">The concurrency wait, in seconds.</param>
        /// <param name="concurrencyPreImageAccess">Whether pre-image access is on.</param>
        /// <param name="commitBlocks">The number of commit blocks.</param>
        /// <param name="commitRows">The number of commit rows.</param>
        public EssCubeTransactionSettings(
            bool committedAccess,
            int concurrencyWaitSeconds,
            bool concurrencyPreImageAccess,
            long commitBlocks,
            long commitRows
        )
        {
            CommittedAccess           = committedAccess;
            ConcurrencyWaitSeconds    = concurrencyWaitSeconds;
            ConcurrencyPreImageAccess = concurrencyPreImageAccess;
            CommitBlocks              = commitBlocks;
            CommitRows                = commitRows;
        }

        /// <summary>
        /// Whether the cube uses committed access.
        /// </summary>
        public bool CommittedAccess { get; }

        /// <summary>
        /// The concurrency wait, in seconds.
        /// </summary>
        public int ConcurrencyWaitSeconds { get; }

        /// <summary>
        /// Whether pre-image access is on.
        /// </summary>
        public bool ConcurrencyPreImageAccess { get; }

        /// <summary>
        /// The number of commit blocks.
        /// </summary>
        public long CommitBlocks { get; }

        /// <summary>
        /// The number of commit rows.
        /// </summary>
        public long CommitRows { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssCubeTransactionSettings)} {{ {nameof(CommittedAccess)} = {CommittedAccess}, {nameof(ConcurrencyWaitSeconds)} = {ConcurrencyWaitSeconds}, {nameof(ConcurrencyPreImageAccess)} = {ConcurrencyPreImageAccess}, {nameof(CommitBlocks)} = {CommitBlocks}, {nameof(CommitRows)} = {CommitRows} }}";
    }
}
