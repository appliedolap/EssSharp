namespace EssSharp
{
    /// <summary>
    /// What the server holds for a file that is uploaded, whole or in parts.
    /// </summary>
    public class EssUploadConfiguration
    {
        /// <summary />
        /// <param name="uploadPartSizeInMB">The size of a part, in megabytes, that the server asks a file to be uploaded in.</param>
        /// <param name="maxAllowedUploadPartSizeInGB">The size of a part, in gigabytes, that the server allows at the most.</param>
        /// <param name="maxNumAllowedParts">The number of parts that the server allows a file at the most.</param>
        /// <param name="uploadRetryCount">The number of times that the server asks an upload of a part to be tried again.</param>
        /// <param name="purgePartsAfterDays">The number of days after which the server purges the parts of an upload that was neither committed nor aborted.</param>
        /// <param name="cleanUpPartsInterval">The number of days between the times that the server purges such parts.</param>
        /// <param name="minFileSize">The size of the smallest file, in bytes, that the server takes.</param>
        /// <param name="maxFileSize">The size of the largest file, in bytes, that the server takes in the folder: 0 for a folder that is not there, and -1 when no folder was asked for.</param>
        public EssUploadConfiguration(
            int  uploadPartSizeInMB,
            int  maxAllowedUploadPartSizeInGB,
            int  maxNumAllowedParts,
            int  uploadRetryCount,
            int  purgePartsAfterDays,
            int  cleanUpPartsInterval,
            long minFileSize,
            long maxFileSize
        )
        {
            UploadPartSizeInMB           = uploadPartSizeInMB;
            MaxAllowedUploadPartSizeInGB = maxAllowedUploadPartSizeInGB;
            MaxNumAllowedParts           = maxNumAllowedParts;
            UploadRetryCount             = uploadRetryCount;
            PurgePartsAfterDays          = purgePartsAfterDays;
            CleanUpPartsInterval         = cleanUpPartsInterval;
            MinFileSize                  = minFileSize;
            MaxFileSize                  = maxFileSize;
        }

        /// <summary>
        /// The size of a part, in megabytes, that the server asks a file to be uploaded in.
        /// </summary>
        public int UploadPartSizeInMB { get; }

        /// <summary>
        /// The size of a part, in gigabytes, that the server allows at the most.
        /// </summary>
        public int MaxAllowedUploadPartSizeInGB { get; }

        /// <summary>
        /// The number of parts that the server allows a file at the most.
        /// </summary>
        public int MaxNumAllowedParts { get; }

        /// <summary>
        /// The number of times that the server asks an upload of a part to be tried again. The server spells its name <c>uploadeRetryCount</c>.
        /// </summary>
        public int UploadRetryCount { get; }

        /// <summary>
        /// The number of days after which the server purges the parts of an upload that was neither committed nor aborted.
        /// </summary>
        public int PurgePartsAfterDays { get; }

        /// <summary>
        /// The interval between the times that the server purges such parts, as the server gives it. The server does not say what unit it counts in.
        /// </summary>
        public int CleanUpPartsInterval { get; }

        /// <summary>
        /// The size of the smallest file, in bytes, that the server takes.
        /// </summary>
        public long MinFileSize { get; }

        /// <summary>
        /// The size of the largest file, in bytes, that the server takes in the folder, which is 0 for a folder that is not there. The figure is not a fixed limit: the server
        /// gives a different one from one request to the next.
        /// </summary>
        public long MaxFileSize { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssUploadConfiguration)} {{ {nameof(UploadPartSizeInMB)} = {UploadPartSizeInMB}, {nameof(MaxNumAllowedParts)} = {MaxNumAllowedParts}, {nameof(MinFileSize)} = {MinFileSize}, {nameof(MaxFileSize)} = {MaxFileSize} }}";
    }
}
