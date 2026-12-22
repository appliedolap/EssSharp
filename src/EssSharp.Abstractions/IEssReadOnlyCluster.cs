using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// A read-only cluster of a server: a set of cubes, on one or more Essbase servers, that answer queries for one another.
    /// The name of the cluster is <see cref="IEssObject.Name"/>.
    /// </summary>
    public interface IEssReadOnlyCluster : IEssObject
    {
        /// <summary>
        /// The description of the cluster.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// The nodes of the cluster. Each read gives copies, so a change to a node is not a change to the cluster until it is sent.
        /// </summary>
        public IReadOnlyList<EssReadOnlyClusterNode> Nodes { get; }

        /// <summary>
        /// Deletes this cluster and its nodes.
        /// </summary>
        public void Delete();

        /// <summary>
        /// Asynchronously deletes this cluster and its nodes.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task DeleteAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Enables or disables nodes of this cluster. Give only the nodes to change, each with the <see cref="EssReadOnlyClusterNode.State"/> to give it.
        /// </summary>
        /// <param name="nodes">The nodes to change.</param>
        /// <exception cref="ArgumentNullException">The nodes are null.</exception>
        /// <exception cref="ArgumentException">There are no nodes, or a node is incomplete or has a state other than enabled or disabled.</exception>
        /// <remarks>
        /// The matching nodes of this object then have those states. Get the cluster again to see what the server reports. The
        /// description sent with the change is the one this object was read with, so it may undo a change made to it since then.
        /// </remarks>
        public void SetNodeStates( IEnumerable<EssReadOnlyClusterNode> nodes );

        /// <summary>
        /// Asynchronously enables or disables nodes of this cluster. Give only the nodes to change, each with the
        /// <see cref="EssReadOnlyClusterNode.State"/> to give it.
        /// </summary>
        /// <param name="nodes">The nodes to change.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentNullException">The nodes are null.</exception>
        /// <exception cref="ArgumentException">There are no nodes, or a node is incomplete or has a state other than enabled or disabled.</exception>
        /// <remarks>
        /// The matching nodes of this object then have those states. Get the cluster again to see what the server reports. The
        /// description sent with the change is the one this object was read with, so it may undo a change made to it since then.
        /// </remarks>
        public Task SetNodeStatesAsync( IEnumerable<EssReadOnlyClusterNode> nodes, CancellationToken cancellationToken = default );

        /// <summary>
        /// Replaces the nodes, and optionally the description, of this cluster. The server removes the cluster and makes it again with the nodes given.
        /// </summary>
        /// <param name="nodes">All the nodes that the cluster is to have.</param>
        /// <param name="description">The new description, or null to keep the description.</param>
        /// <exception cref="ArgumentNullException">The nodes are null.</exception>
        /// <exception cref="ArgumentException">There are no nodes, or a node is incomplete or has a state other than enabled or disabled.</exception>
        /// <remarks>
        /// A description that is not given is the one this object was read with, so it may undo a change made to it since then. A
        /// node that was read as <see cref="EssReadOnlyClusterNodeState.Bad"/> has to be given as enabled or disabled.
        /// </remarks>
        public void Update( IEnumerable<EssReadOnlyClusterNode> nodes, string description = null );

        /// <summary>
        /// Asynchronously replaces the nodes, and optionally the description, of this cluster. The server removes the cluster and makes it
        /// again with the nodes given.
        /// </summary>
        /// <param name="nodes">All the nodes that the cluster is to have.</param>
        /// <param name="description">The new description, or null to keep the description.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentNullException">The nodes are null.</exception>
        /// <exception cref="ArgumentException">There are no nodes, or a node is incomplete or has a state other than enabled or disabled.</exception>
        /// <remarks>
        /// A description that is not given is the one this object was read with, so it may undo a change made to it since then. A
        /// node that was read as <see cref="EssReadOnlyClusterNodeState.Bad"/> has to be given as enabled or disabled.
        /// </remarks>
        public Task UpdateAsync( IEnumerable<EssReadOnlyClusterNode> nodes, string description = null, CancellationToken cancellationToken = default );
    }
}
