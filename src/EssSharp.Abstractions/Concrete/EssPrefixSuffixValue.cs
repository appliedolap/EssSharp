namespace EssSharp
{
    /// <summary>
    /// What a member name of an attribute dimension is prefixed or suffixed with.
    /// </summary>
    public enum EssPrefixSuffixValue
    {
        /// <summary>
        /// Nothing.
        /// </summary>
        None,

        /// <summary>
        /// The name of the parent.
        /// </summary>
        Parent,

        /// <summary>
        /// The names of the grandparent and the parent.
        /// </summary>
        GrandparentAndParent,

        /// <summary>
        /// The names of all the ancestors.
        /// </summary>
        AllAncestors,

        /// <summary>
        /// The name of the dimension.
        /// </summary>
        Dimension
    }
}
