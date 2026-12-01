namespace EssSharp
{
    /// <summary>
    /// How a member of a block storage cube's outline stores its data.
    /// </summary>
    public enum EssMemberDataStorage
    {
        /// <summary>
        /// The member stores the data loaded into it and calculated for it.
        /// </summary>
        StoreData = 0,

        /// <summary>
        /// The member's value is calculated when it is retrieved, and stored the first time it is.
        /// </summary>
        DynamicCalcAndStore = 1,

        /// <summary>
        /// The member's value is calculated when it is retrieved, and never stored.
        /// </summary>
        DynamicCalc = 2,

        /// <summary>
        /// The member stores its data, and is not treated as sharing it with its parent when it is the parent's only child.
        /// </summary>
        NeverShare = 3,

        /// <summary>
        /// The member holds no data: it only labels a branch of the outline.
        /// </summary>
        LabelOnly = 4
    }
}
