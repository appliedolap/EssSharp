namespace EssSharp
{
    /// <summary>
    /// Which applications to name, by whether they are hidden. An application is hidden when it was made as a hidden shadow copy.
    /// </summary>
    public enum EssApplicationVisibility
    {
        /// <summary>
        /// Both the applications that are hidden and those that are not.
        /// </summary>
        All,

        /// <summary>
        /// Only the hidden applications, which the list of applications leaves out.
        /// </summary>
        Hidden,

        /// <summary>
        /// Only the applications that are not hidden.
        /// </summary>
        Regular
    }
}
