using System;
using System.Collections.Generic;
using System.Linq;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using EssSharp.Model;

namespace EssSharp
{
    /// <summary>
    /// Conversions between the API models of the server-wide settings and EssSharp's types.
    /// </summary>
    internal static class ServerSettingsExtensions
    {
        /// <summary>
        /// Gives the applications and cubes in the answer of the read-only cluster's list, which names the cubes of an application
        /// in one text, separated by <c>|</c>.
        /// </summary>
        /// <param name="json">The answer of the server.</param>
        internal static Dictionary<string, List<string>> ToApplicationCubes( this string json ) =>
            JObject.Parse(json).Properties().ToDictionary(
                application => application.Name,
                application => ((string) application.Value ?? string.Empty).Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).ToList(),
                StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Gives the links of a resource, by their relation.
        /// </summary>
        /// <param name="links">The links.</param>
        internal static Dictionary<string, Uri> ToLinkDictionary( this IEnumerable<Link> links )
        {
            var result = new Dictionary<string, Uri>(StringComparer.OrdinalIgnoreCase);

            foreach ( var link in links ?? Enumerable.Empty<Link>() )
            {
                if ( !string.IsNullOrEmpty(link?.Rel) && !result.ContainsKey(link.Rel) && Uri.TryCreate(link.Href, UriKind.Absolute, out var uri) )
                    result.Add(link.Rel, uri);
            }

            return result;
        }

        /// <summary>
        /// Gives the body of a request that sends nodes of a read-only cluster, after checking them.
        /// </summary>
        /// <param name="nodes">The nodes.</param>
        /// <param name="clusterName">The name of the cluster, for the message of an exception.</param>
        /// <param name="requireEnabledOrDisabled">Whether each node must have a state of enabled or disabled.</param>
        internal static List<ClusterNode> ToClusterNodes( this IEnumerable<EssReadOnlyClusterNode> nodes, string clusterName, bool requireEnabledOrDisabled )
        {
            if ( nodes is null )
                throw new ArgumentNullException(nameof(nodes), $@"Nodes are required for the read-only cluster ""{clusterName}"".");

            var result = new List<ClusterNode>();

            foreach ( var node in nodes )
            {
                if ( node is null )
                    throw new ArgumentException($@"A node of the read-only cluster ""{clusterName}"" cannot be null.", nameof(nodes));

                if ( string.IsNullOrWhiteSpace(node.ApplicationName) || string.IsNullOrWhiteSpace(node.CubeName) )
                    throw new ArgumentException($@"A node of the read-only cluster ""{clusterName}"" needs an application and a cube.", nameof(nodes));

                if ( string.IsNullOrWhiteSpace(node.AgentUrl) && string.IsNullOrWhiteSpace(node.MachineName) )
                    throw new ArgumentException($@"A node of the read-only cluster ""{clusterName}"" needs the URL or the machine name of its server.", nameof(nodes));

                if ( !Enum.IsDefined(typeof(EssReadOnlyClusterNodeState), node.State) || (requireEnabledOrDisabled && node.State == EssReadOnlyClusterNodeState.Bad) )
                    throw new ArgumentException($@"The state {node.State} of a node of the read-only cluster ""{clusterName}"" is not one that can be sent.", nameof(nodes));

                // The server's own web interface sends empty text, rather than nothing, for the one of these that a node does not have.
                result.Add(new ClusterNode(
                    machineName: node.MachineName ?? string.Empty,
                    appName:     node.ApplicationName,
                    dbName:      node.CubeName,
                    state:       (int) node.State,
                    agentUrl:    node.AgentUrl ?? string.Empty));
            }

            if ( result.Count == 0 )
                throw new ArgumentException($@"At least one node is required for the read-only cluster ""{clusterName}"".", nameof(nodes));

            return result;
        }

        /// <summary />
        /// <param name="node" />
        internal static EssReadOnlyClusterNode ToEssNode( this ClusterNode node ) => new EssReadOnlyClusterNode()
        {
            AgentUrl        = node.AgentUrl,
            MachineName     = node.MachineName,
            ApplicationName = node.AppName,
            CubeName        = node.DbName,
            State           = (EssReadOnlyClusterNodeState) node.State
        };

        /// <summary />
        /// <param name="settings" />
        internal static ServerConfiguration ToModelObject( this EssEmailServerSettings settings ) => new ServerConfiguration(
            host:            settings.Host,
            port:            settings.Port,
            user:            settings.User,
            password:        settings.Password,
            folder:          settings.Folder,
            messageAction:   settings.MessageAction,
            messageLocation: settings.MessageLocation);

        /// <summary />
        /// <param name="settings" />
        internal static EssEmailServerSettings ToEssSettings( this ServerConfiguration settings ) => new EssEmailServerSettings()
        {
            Host            = settings.Host,
            Port            = settings.Port,
            User            = settings.User,
            Password        = settings.Password,
            Folder          = settings.Folder,
            MessageAction   = settings.MessageAction,
            MessageLocation = settings.MessageLocation
        };

        /// <summary />
        /// <param name="settings" />
        internal static AVClientInfo ToModelObject( this EssFileScannerSettings settings ) =>
            new AVClientInfo(enabled: settings.Enabled, host: settings.Host, port: settings.Port);

        /// <summary />
        /// <param name="settings" />
        internal static EssFileScannerSettings ToEssSettings( this AVClientInfo settings ) =>
            new EssFileScannerSettings() { Enabled = settings.Enabled, Host = settings.Host, Port = settings.Port };

        /// <summary />
        /// <param name="settings" />
        internal static CloudStorageDetails ToModelObject( this EssCloudStorageSettings settings ) => new CloudStorageDetails(
            userId:       settings.UserId,
            fingerprint:  settings.Fingerprint,
            tenantId:     settings.TenantId,
            region:       settings.Region,
            keyContents:  settings.KeyContents,
            bucketName:   settings.BucketName,
            varNamespace: settings.Namespace,
            passphrase:   settings.Passphrase);

        /// <summary>
        /// Gives the object storage settings in the answer of the server, or null when the answer has none.
        /// </summary>
        /// <param name="json">The answer of the server, which is an empty object when nothing is saved.</param>
        internal static EssCloudStorageSettings ToCloudStorageSettings( this string json )
        {
            if ( string.IsNullOrWhiteSpace(json) || JsonConvert.DeserializeObject<CloudStorageDetails>(json) is not { } details )
                return null;

            var values = new[] { details.UserId, details.Fingerprint, details.TenantId, details.Region, details.KeyContents, details.BucketName, details.Namespace, details.Passphrase };

            if ( values.All(string.IsNullOrEmpty) )
                return null;

            return new EssCloudStorageSettings()
            {
                UserId      = details.UserId,
                Fingerprint = details.Fingerprint,
                TenantId    = details.TenantId,
                Region      = details.Region,
                KeyContents = details.KeyContents,
                BucketName  = details.BucketName,
                Namespace   = details.Namespace,
                Passphrase  = details.Passphrase
            };
        }

        /// <summary />
        /// <param name="settings" />
        internal static HPA ToModelObject( this EssPerformanceAnalyzerSettings settings ) =>
            new HPA(maxFileCount: settings.MaxFileCount, interval: settings.Interval, enabled: settings.Enabled);

        /// <summary />
        /// <param name="settings" />
        internal static EssPerformanceAnalyzerSettings ToEssSettings( this HPA settings ) =>
            new EssPerformanceAnalyzerSettings() { Enabled = settings.Enabled, Interval = settings.Interval, MaxFileCount = settings.MaxFileCount };

        /// <summary />
        /// <param name="settings" />
        internal static EssMaintenanceSettings ToMaintenanceSettings( this JObject settings ) =>
            new EssMaintenanceSettings(ToResourceLimit(settings["disk"]), ToResourceLimit(settings["ram"]));

        /// <summary />
        /// <param name="handler" />
        internal static ODLLogHandlerSetting ToModelObject( this EssLogHandlerSettings handler ) => new ODLLogHandlerSetting(
            handlerName:           handler.HandlerName,
            logType:               handler.LogType,
            maxLogSize:            handler.MaxLogSize,
            maxAllLogSize:         handler.MaxAllLogSize,
            rotationPeriod:        handler.RotationPeriod,
            rotationPeriodCustom:  handler.RotationPeriodCustom,
            retentionPeriod:       handler.RetentionPeriod,
            retentionPeriodCustom: handler.RetentionPeriodCustom);

        /// <summary />
        /// <param name="handler" />
        internal static EssLogHandlerSettings ToEssSettings( this ODLLogHandlerSetting handler ) => new EssLogHandlerSettings()
        {
            HandlerName           = handler.HandlerName,
            LogType               = handler.LogType,
            MaxLogSize            = handler.MaxLogSize,
            MaxAllLogSize         = handler.MaxAllLogSize,
            RotationPeriod        = handler.RotationPeriod,
            RotationPeriodCustom  = handler.RotationPeriodCustom,
            RetentionPeriod       = handler.RetentionPeriod,
            RetentionPeriodCustom = handler.RetentionPeriodCustom
        };

        private static EssResourceLimit ToResourceLimit( JToken resource ) => resource is JObject
            ? new EssResourceLimit((string) resource["id"], (long?) resource["available"] ?? 0, (long?) resource["limit"] ?? 0)
            : null;
    }
}
