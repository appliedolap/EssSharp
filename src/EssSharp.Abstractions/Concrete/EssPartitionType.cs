namespace EssSharp
{
    /// <summary>
    /// The kind of a partition.
    /// </summary>
    public enum EssPartitionType
    {
        /// <summary>
        /// No kind is given, or the server gave one that the library does not know.
        /// </summary>
        Unknown,

        /// <summary>
        /// The cube reads the data of the area from the source cube when it is asked for it.
        /// </summary>
        Transparent,

        /// <summary>
        /// The cube holds a copy of the data of the area, which is taken from the source cube when it is replicated.
        /// </summary>
        Replicated,

        /// <summary>
        /// The cube takes the data of the area from a datasource. The server has this kind only where it supports federated partitions.
        /// </summary>
        Federated,
    }
}
