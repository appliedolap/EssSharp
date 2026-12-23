namespace EssSharp
{
    /// <summary>
    /// The level that an application logs at.
    /// </summary>
    public enum EssApplicationLogLevel
    {
        /// <summary>
        /// Errors.
        /// </summary>
        Error,

        /// <summary>
        /// Warnings, and errors.
        /// </summary>
        Warn,

        /// <summary>
        /// Information, warnings and errors.
        /// </summary>
        Info,

        /// <summary>
        /// Everything, for debugging.
        /// </summary>
        Debug
    }
}
