namespace EssSharp
{
    /// <summary>
    /// The general settings of an application.
    /// </summary>
    public class EssApplicationGeneralSettings
    {
        /// <summary />
        /// <param name="description">The description of the application.</param>
        /// <param name="logLevel">The level that the application logs at, such as <c>ERROR</c>.</param>
        /// <param name="timeoutOnDataBlockLocks">The timeout on data block locks.</param>
        /// <param name="maxAttachmentFileSizeInKbs">The largest attachment file the application accepts, in kilobytes.</param>
        /// <param name="pendingCacheSizeLimitInMbs">The limit of the size of the pending cache, in megabytes.</param>
        public EssApplicationGeneralSettings(
            string description,
            string logLevel,
            long timeoutOnDataBlockLocks,
            long maxAttachmentFileSizeInKbs,
            long pendingCacheSizeLimitInMbs
        )
        {
            Description                = description;
            LogLevel                   = logLevel;
            TimeoutOnDataBlockLocks    = timeoutOnDataBlockLocks;
            MaxAttachmentFileSizeInKbs = maxAttachmentFileSizeInKbs;
            PendingCacheSizeLimitInMbs = pendingCacheSizeLimitInMbs;
        }

        /// <summary>
        /// The description of the application.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// The level that the application logs at, such as <c>ERROR</c>.
        /// </summary>
        public string LogLevel { get; }

        /// <summary>
        /// The timeout on data block locks.
        /// </summary>
        public long TimeoutOnDataBlockLocks { get; }

        /// <summary>
        /// The largest attachment file the application accepts, in kilobytes.
        /// </summary>
        public long MaxAttachmentFileSizeInKbs { get; }

        /// <summary>
        /// The limit of the size of the pending cache, in megabytes.
        /// </summary>
        public long PendingCacheSizeLimitInMbs { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssApplicationGeneralSettings)} {{ {nameof(Description)} = {Description}, {nameof(LogLevel)} = {LogLevel}, {nameof(TimeoutOnDataBlockLocks)} = {TimeoutOnDataBlockLocks}, {nameof(MaxAttachmentFileSizeInKbs)} = {MaxAttachmentFileSizeInKbs}, {nameof(PendingCacheSizeLimitInMbs)} = {PendingCacheSizeLimitInMbs} }}";
    }
}
