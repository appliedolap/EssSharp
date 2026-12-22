namespace EssSharp
{
    /// <summary>
    /// The cells that a replication takes from the source cube of a replicated partition.
    /// </summary>
    public enum EssPartitionReplicateOption
    {
        /// <summary>
        /// The server's <c>UPDATED_CELLS</c>, which it takes when no option is given: the cells updated since the data was last replicated. In testing,
        /// it did not fill an area that a change to the partition added, which <see cref="AllCells"/> did.
        /// </summary>
        UpdatedCells,

        /// <summary>
        /// The server's <c>ALL_CELLS</c>.
        /// </summary>
        AllCells,
    }
}
