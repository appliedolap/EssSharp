namespace EssSharp
{
    /// <summary>
    /// How an application is started.
    /// </summary>
    public class EssApplicationStartupSettings
    {
        /// <summary />
        /// <param name="allowUsersToStartApplication">Whether users are allowed to start the application.</param>
        /// <param name="startApplicationWhenServerStarts">Whether the application starts when the server starts.</param>
        public EssApplicationStartupSettings( bool allowUsersToStartApplication, bool startApplicationWhenServerStarts )
        {
            AllowUsersToStartApplication     = allowUsersToStartApplication;
            StartApplicationWhenServerStarts = startApplicationWhenServerStarts;
        }

        /// <summary>
        /// Whether users are allowed to start the application.
        /// </summary>
        public bool AllowUsersToStartApplication { get; }

        /// <summary>
        /// Whether the application starts when the server starts.
        /// </summary>
        public bool StartApplicationWhenServerStarts { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssApplicationStartupSettings)} {{ {nameof(AllowUsersToStartApplication)} = {AllowUsersToStartApplication}, {nameof(StartApplicationWhenServerStarts)} = {StartApplicationWhenServerStarts} }}";
    }
}
