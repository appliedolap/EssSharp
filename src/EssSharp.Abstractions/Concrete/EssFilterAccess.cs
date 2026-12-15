namespace EssSharp
{
    /// <summary>
    /// What a row of a filter lets the filter's users do with the members that the row names.
    /// </summary>
    public enum EssFilterAccess
    {
        /// <summary>
        /// The users get no access to the members.
        /// </summary>
        None,

        /// <summary>
        /// The users can read the data of the members.
        /// </summary>
        Read,

        /// <summary>
        /// The users can read and write the data of the members.
        /// </summary>
        Write,

        /// <summary>
        /// The users can see the members, and not their data.
        /// </summary>
        MetaRead
    }
}
