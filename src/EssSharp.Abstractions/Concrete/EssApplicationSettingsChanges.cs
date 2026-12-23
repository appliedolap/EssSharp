namespace EssSharp
{
    /// <summary>
    /// Changes to the settings of an application. Set the ones to change: a property that is null is not sent, and the application keeps its
    /// setting.
    /// </summary>
    /// <remarks>
    /// A property says when only an application of block storage has its setting. The server refuses such a setting for aggregate storage.
    /// </remarks>
    public class EssApplicationSettingsChanges
    {
        /// <summary>
        /// The description of the application. An empty string clears it.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// The level that the application logs at.
        /// </summary>
        public EssApplicationLogLevel? LogLevel { get; set; }

        /// <summary>
        /// The timeout on data block locks. Only for block storage.
        /// </summary>
        public long? TimeoutOnDataBlockLocks { get; set; }

        /// <summary>
        /// The largest attachment file the application accepts, in kilobytes. Only for block storage.
        /// </summary>
        public long? MaxAttachmentFileSizeInKbs { get; set; }

        /// <summary>
        /// Whether users are allowed to start the application.
        /// </summary>
        public bool? AllowUsersToStartApplication { get; set; }

        /// <summary>
        /// Whether the application starts when the server starts.
        /// </summary>
        public bool? StartApplicationWhenServerStarts { get; set; }

        /// <summary>
        /// Whether the application allows commands.
        /// </summary>
        public bool? AllowCommands { get; set; }

        /// <summary>
        /// Whether the application allows connections.
        /// </summary>
        public bool? AllowConnects { get; set; }

        /// <summary>
        /// Whether the application allows updates.
        /// </summary>
        public bool? AllowUpdates { get; set; }
    }
}
