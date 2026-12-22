using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary />
    public class EssReadOnlyCluster : EssObject, IEssReadOnlyCluster
    {
        #region Private Data

        private ROCluster _cluster;

        #endregion

        #region Constructors

        /// <summary />
        internal EssReadOnlyCluster( ROCluster cluster, EssServer server ) : base(server?.Configuration, server?.Client)
        {
            _cluster = cluster ??
                throw new ArgumentNullException(nameof(cluster), $"An API model {nameof(cluster)} is required to create an {nameof(EssReadOnlyCluster)}.");

            if ( server is null )
                throw new ArgumentNullException(nameof(server), $"An {nameof(EssServer)} {nameof(server)} is required to create an {nameof(EssReadOnlyCluster)}.");

            // A request that deletes a cluster names it in the query, which is left out for no name.
            if ( string.IsNullOrWhiteSpace(cluster.Name) )
                throw new ArgumentException($"A cluster without a name cannot be an {nameof(EssReadOnlyCluster)}.", nameof(cluster));
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name => _cluster.Name;

        /// <inheritdoc />
        public override EssType Type => EssType.ReadOnlyCluster;

        #endregion

        #region IEssReadOnlyCluster Members

        /// <inheritdoc />
        public string Description => _cluster.Desc;

        /// <inheritdoc />
        public IReadOnlyList<EssReadOnlyClusterNode> Nodes =>
            _cluster.Items?.Where(node => node is not null).Select(node => node.ToEssNode()).ToList() ?? new List<EssReadOnlyClusterNode>();

        /// <inheritdoc />
        public void Delete() => DeleteAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task DeleteAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                await GetApi<ROClusterApi>().ROClusterDeleteROClusterAsync(Name, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to delete the read-only cluster ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void SetNodeStates( IEnumerable<EssReadOnlyClusterNode> nodes ) => SetNodeStatesAsync(nodes).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task SetNodeStatesAsync( IEnumerable<EssReadOnlyClusterNode> nodes, CancellationToken cancellationToken = default )
        {
            var items = nodes.ToClusterNodes(Name, requireEnabledOrDisabled: true);

            try
            {
                var body = new ROCluster(name: Name, desc: Description ?? string.Empty, items: items);

                await GetApi<ROClusterApi>().ROClusterEnableClusterAsync(body, 0, cancellationToken).ConfigureAwait(false);

                // Only the changed nodes are sent, so the states are set here rather than the nodes taken from the answer.
                _cluster = new ROCluster(name: Name, desc: Description, items: _cluster.Items?.Where(node => node is not null).Select(node =>
                    items.FirstOrDefault(sent => IsSameNode(node, sent)) is { } changed
                        ? new ClusterNode(machineName: node.MachineName, appName: node.AppName, dbName: node.DbName, state: changed.State, agentUrl: node.AgentUrl)
                        : node).ToList());
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to change the node states of the read-only cluster ""{Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Update( IEnumerable<EssReadOnlyClusterNode> nodes, string description = null ) => UpdateAsync(nodes, description).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task UpdateAsync( IEnumerable<EssReadOnlyClusterNode> nodes, string description = null, CancellationToken cancellationToken = default )
        {
            var items = nodes.ToClusterNodes(Name, requireEnabledOrDisabled: false);

            try
            {
                var body = new ROCluster(name: Name, desc: description ?? Description ?? string.Empty, items: items);

                await GetApi<ROClusterApi>().ROClusterUpdateROClusterAsync(body, 0, cancellationToken).ConfigureAwait(false);

                _cluster = body;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to update the read-only cluster ""{Name}"". {e.Message}", e);
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Whether a node is the one that was sent: the same cube, on the same server by whatever the sent node names it with.
        /// </summary>
        private static bool IsSameNode( ClusterNode node, ClusterNode sent ) =>
            string.Equals(node.AppName, sent.AppName, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(node.DbName, sent.DbName, StringComparison.OrdinalIgnoreCase) &&
            (string.IsNullOrEmpty(sent.AgentUrl) || string.Equals(node.AgentUrl, sent.AgentUrl, StringComparison.OrdinalIgnoreCase)) &&
            (string.IsNullOrEmpty(sent.MachineName) || string.Equals(node.MachineName, sent.MachineName, StringComparison.OrdinalIgnoreCase));

        #endregion

        /// <summary>
        /// Returns a textual description of this cluster.
        /// </summary>
        public override string ToString() =>
            $"{nameof(EssReadOnlyCluster)} {{ {nameof(Name)} = {Name}, {nameof(Description)} = {Description} }}";
    }
}
