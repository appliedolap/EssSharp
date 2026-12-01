namespace EssSharp
{
    /// <summary>
    /// How serious an entry in the result of an outline edit is.
    /// </summary>
    public enum EssOutlineEditSeverity
    {
        /// <summary>
        /// The entry says what was done, and needs no action.
        /// </summary>
        Information = 0,

        /// <summary>
        /// The entry says an edit was skipped or changed without failing the rest, such as a member to add that the outline already has.
        /// </summary>
        Warning = 1,

        /// <summary>
        /// The entry says an edit could not be made.
        /// </summary>
        Error = 2
    }
}
