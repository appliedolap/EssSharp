namespace EssSharp
{
    /// <summary>
    /// A node of a read-only cluster: a cube on a server.
    /// </summary>
    public class EssReadOnlyClusterNode
    {
        /// <summary>
        /// The URL of the server that holds the cube, which is the <see cref="IEssCentralizedUrl.Url"/> of an entry of the centralized URL list.
        /// </summary>
        public string AgentUrl { get; set; }

        /// <summary>
        /// The name of the machine that holds the cube, which the server gives for a node that was added by host and port rather than by URL.
        /// </summary>
        public string MachineName { get; set; }

        /// <summary>
        /// The name of the application of the cube.
        /// </summary>
        public string ApplicationName { get; set; }

        /// <summary>
        /// The name of the cube.
        /// </summary>
        public string CubeName { get; set; }

        /// <summary>
        /// The state of the node. It is enabled unless set, also when the node is given to change states or to update a cluster.
        /// </summary>
        public EssReadOnlyClusterNodeState State { get; set; } = EssReadOnlyClusterNodeState.Enabled;

        /// <inheritdoc />
        public override string ToString() => $"{nameof(EssReadOnlyClusterNode)} {{ {nameof(AgentUrl)} = {AgentUrl}, {nameof(ApplicationName)} = {ApplicationName}, {nameof(CubeName)} = {CubeName}, {nameof(State)} = {State} }}";
    }
}
