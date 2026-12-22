namespace EssSharp
{
    /// <summary>
    /// The state of a node of a read-only cluster.
    /// </summary>
    public enum EssReadOnlyClusterNodeState
    {
        /// <summary>
        /// The server reports the node as not working.
        /// </summary>
        Bad = 0,

        /// <summary>
        /// The node is enabled.
        /// </summary>
        Enabled = 1,

        /// <summary>
        /// The node is disabled.
        /// </summary>
        Disabled = 2
    }
}
