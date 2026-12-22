using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Every member of the server-wide settings (centralized URLs, read-only clusters, e-mail, file scanner, object storage, Performance
    /// Analyzer, platform settings and server properties): the request it sends, a refusal, a cancellation, and its synchronous form.
    /// What each sends and reads back is tested with its object.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class ServerSettingsRequestTests
    {
        private sealed record Member( string Request, string Failure, Func<EssServer, CancellationToken, Task> Async, Action<EssServer> Sync );

        private static readonly EssReadOnlyClusterNode _node = new EssReadOnlyClusterNode() { AgentUrl = "http://a.example.test/essbase/agent", ApplicationName = "Sample", CubeName = "Basic" };

        private static readonly Dictionary<string, Member> _members = new Dictionary<string, Member>()
        {
            ["GetCentralizedUrls"] = new("GET /centralizedurl", "Unable to get the centralized URLs of",
                ( s, t ) => s.GetCentralizedUrlsAsync(cancellationToken: t), s => s.GetCentralizedUrls()),
            ["CreateCentralizedUrl"] = new("POST /centralizedurl", @"Unable to create the centralized URL ""Third"".",
                ( s, t ) => s.CreateCentralizedUrlAsync("Third", "http://c.example.test/essbase/agent", t), s => s.CreateCentralizedUrl("Third", "http://c.example.test/essbase/agent")),
            ["CentralizedUrl.Update"] = new("PUT /centralizedurl", @"Unable to update the centralized URL ""Other"".",
                async ( s, t ) => await (await UrlAsync(s)).UpdateAsync("http://c.example.test/essbase/agent", t), s => Url(s).Update("http://c.example.test/essbase/agent")),
            ["CentralizedUrl.Delete"] = new("DELETE /centralizedurl?aliasName=Other", @"Unable to delete the centralized URL ""Other"".",
                async ( s, t ) => await (await UrlAsync(s)).DeleteAsync(t), s => Url(s).Delete()),
            ["CentralizedUrl.GetApplicationCubes"] = new("GET /rocluster/Other/appcubelist", @"Unable to get the applications and cubes of ""Other"".",
                async ( s, t ) => await (await UrlAsync(s)).GetApplicationCubesAsync(t), s => Url(s).GetApplicationCubes()),

            ["GetReadOnlyClusters"] = new("GET /rocluster", "Unable to get the read-only clusters of",
                ( s, t ) => s.GetReadOnlyClustersAsync(t), s => s.GetReadOnlyClusters()),
            ["GetReadOnlyCluster"] = new("GET /rocluster/findByName?clusterName=Readers", @"Unable to get the read-only cluster ""Readers"" of",
                ( s, t ) => s.GetReadOnlyClusterAsync("Readers", t), s => s.GetReadOnlyCluster("Readers")),
            ["CreateReadOnlyCluster"] = new("POST /rocluster", @"Unable to create the read-only cluster ""Readers"".",
                ( s, t ) => s.CreateReadOnlyClusterAsync("Readers", new[] { _node }, cancellationToken: t), s => s.CreateReadOnlyCluster("Readers", new[] { _node })),
            ["ReadOnlyCluster.Update"] = new("PUT /rocluster", @"Unable to update the read-only cluster ""Readers"".",
                async ( s, t ) => await (await ClusterAsync(s)).UpdateAsync(new[] { _node }, cancellationToken: t), s => Cluster(s).Update(new[] { _node })),
            ["ReadOnlyCluster.SetNodeStates"] = new("POST /rocluster/changestatus", @"Unable to change the node states of the read-only cluster ""Readers"".",
                async ( s, t ) => await (await ClusterAsync(s)).SetNodeStatesAsync(new[] { _node }, t), s => Cluster(s).SetNodeStates(new[] { _node })),
            ["ReadOnlyCluster.Delete"] = new("DELETE /rocluster?clusterName=Readers", @"Unable to delete the read-only cluster ""Readers"".",
                async ( s, t ) => await (await ClusterAsync(s)).DeleteAsync(t), s => Cluster(s).Delete()),

            ["GetEmailLinks"] = new("GET /email", "Unable to get the e-mail links of",
                ( s, t ) => s.GetEmailLinksAsync(t), s => s.GetEmailLinks()),
            ["GetSmtpSettings"] = new("GET /email/smtp", "Unable to get the SMTP settings of",
                ( s, t ) => s.GetSmtpSettingsAsync(t), s => s.GetSmtpSettings()),
            ["SetSmtpSettings"] = new("PUT /email/smtp", "Unable to save the SMTP settings of",
                ( s, t ) => s.SetSmtpSettingsAsync(new EssEmailServerSettings(), t), s => s.SetSmtpSettings(new EssEmailServerSettings())),
            ["DeleteSmtpSettings"] = new("DELETE /email/smtp", "Unable to delete the SMTP settings of",
                ( s, t ) => s.DeleteSmtpSettingsAsync(t), s => s.DeleteSmtpSettings()),
            ["GetImapSettings"] = new("GET /email/imap", "Unable to get the IMAP settings of",
                ( s, t ) => s.GetImapSettingsAsync(t), s => s.GetImapSettings()),
            ["SetImapSettings"] = new("PUT /email/imap", "Unable to save the IMAP settings of",
                ( s, t ) => s.SetImapSettingsAsync(new EssEmailServerSettings(), t), s => s.SetImapSettings(new EssEmailServerSettings())),
            ["DeleteImapSettings"] = new("DELETE /email/imap", "Unable to delete the IMAP settings of",
                ( s, t ) => s.DeleteImapSettingsAsync(t), s => s.DeleteImapSettings()),

            ["GetFileScannerSettings"] = new("GET /filescanner", "Unable to get the file scanner settings of",
                ( s, t ) => s.GetFileScannerSettingsAsync(t), s => s.GetFileScannerSettings()),
            ["SetFileScannerSettings"] = new("PUT /filescanner", "Unable to save the file scanner settings of",
                ( s, t ) => s.SetFileScannerSettingsAsync(new EssFileScannerSettings() { Enabled = true }, t), s => s.SetFileScannerSettings(new EssFileScannerSettings() { Enabled = true })),
            ["DeleteFileScannerSettings"] = new("DELETE /filescanner", "Unable to delete the file scanner settings of",
                ( s, t ) => s.DeleteFileScannerSettingsAsync(t), s => s.DeleteFileScannerSettings()),
            ["ValidateFileScannerSettings"] = new("POST /filescanner/actions/validate", "Unable to validate the file scanner settings of",
                ( s, t ) => s.ValidateFileScannerSettingsAsync(new EssFileScannerSettings() { Enabled = true }, t), s => s.ValidateFileScannerSettings(new EssFileScannerSettings() { Enabled = true })),

            ["GetCloudStorageSettings"] = new("GET /cloudstorage/config", "Unable to get the object storage settings of",
                ( s, t ) => s.GetCloudStorageSettingsAsync(t), s => s.GetCloudStorageSettings()),
            ["SetCloudStorageSettings"] = new("PUT /cloudstorage/config", "Unable to save the object storage settings of",
                ( s, t ) => s.SetCloudStorageSettingsAsync(new EssCloudStorageSettings(), t), s => s.SetCloudStorageSettings(new EssCloudStorageSettings())),
            ["TestCloudStorageSettings"] = new("POST /cloudstorage/config/test", "Unable to test the object storage settings of",
                ( s, t ) => s.TestCloudStorageSettingsAsync(new EssCloudStorageSettings(), t), s => s.TestCloudStorageSettings(new EssCloudStorageSettings())),

            ["GetPerformanceAnalyzerSettings"] = new("GET /performance/settings", "Unable to get the Performance Analyzer settings of",
                ( s, t ) => s.GetPerformanceAnalyzerSettingsAsync(t), s => s.GetPerformanceAnalyzerSettings()),
            ["SetPerformanceAnalyzerSettings"] = new("PUT /performance/settings", "Unable to change the Performance Analyzer settings of",
                ( s, t ) => s.SetPerformanceAnalyzerSettingsAsync(new EssPerformanceAnalyzerSettings() { Enabled = true }, t), s => s.SetPerformanceAnalyzerSettings(new EssPerformanceAnalyzerSettings() { Enabled = true })),
            ["GetPerformanceFiles"] = new("GET /performance/files", "Unable to get the performance files of",
                ( s, t ) => s.GetPerformanceFilesAsync(t), s => s.GetPerformanceFiles()),
            ["DownloadPerformanceFiles"] = new("GET /performance/files/actions/download", "Unable to download the performance files of",
                ( s, t ) => s.DownloadPerformanceFilesAsync(t), s => s.DownloadPerformanceFiles()),
            ["DeletePerformanceFiles"] = new("DELETE /performance/files", "Unable to delete the performance files of",
                ( s, t ) => s.DeletePerformanceFilesAsync(t), s => s.DeletePerformanceFiles()),
            ["PerformanceFile.Download"] = new("GET /performance/files/EssbaseHpa_Data.csv", @"Unable to download the performance file ""EssbaseHpa_Data.csv"".",
                async ( s, t ) => await (await s.GetPerformanceFilesAsync(CancellationToken.None))[0].DownloadAsync(t), s => s.GetPerformanceFiles()[0].Download()),

            ["GetPlatformSettingsLinks"] = new("GET /settings", "Unable to get the platform settings links of",
                ( s, t ) => s.GetPlatformSettingsLinksAsync(t), s => s.GetPlatformSettingsLinks()),
            ["GetMaintenanceSettings"] = new("GET /settings/maintenance", "Unable to get the maintenance settings of",
                ( s, t ) => s.GetMaintenanceSettingsAsync(t), s => s.GetMaintenanceSettings()),
            ["GetDiagnosticLogSettings"] = new("GET /settings/odlLogSettings", "Unable to get the diagnostic log settings of",
                ( s, t ) => s.GetDiagnosticLogSettingsAsync(t), s => s.GetDiagnosticLogSettings()),
            ["SetDiagnosticLogSettings"] = new("PUT /settings/odlLogSettings", "Unable to change the diagnostic log settings of",
                ( s, t ) => s.SetDiagnosticLogSettingsAsync(new[] { new EssLogHandlerSettings() { HandlerName = "serverhandler" } }, t),
                s => s.SetDiagnosticLogSettings(new[] { new EssLogHandlerSettings() { HandlerName = "serverhandler" } })),

            ["GetProperties"] = new("GET /properties", "Unable to get the server properties of",
                ( s, t ) => s.GetPropertiesAsync(t), s => s.GetProperties()),
            ["GetProperty"] = new("GET /properties/olap.server.netRetryCount", @"Unable to get the server property ""olap.server.netRetryCount"" of",
                ( s, t ) => s.GetPropertyAsync("olap.server.netRetryCount", t), s => s.GetProperty("olap.server.netRetryCount")),
            ["CreateProperty"] = new("POST /properties", @"Unable to create the server property ""added"".",
                ( s, t ) => s.CreatePropertyAsync("added", "1", t), s => s.CreateProperty("added", "1")),
            ["UpdateProperties"] = new("PUT /properties", "Unable to update the server properties of",
                ( s, t ) => s.UpdatePropertiesAsync(new Dictionary<string, string>() { ["added"] = "1" }, t), s => s.UpdateProperties(new Dictionary<string, string>() { ["added"] = "1" })),
            ["Property.Update"] = new("PUT /properties/olap.server.netRetryCount", @"Unable to update the server property ""olap.server.netRetryCount"".",
                async ( s, t ) => await (await PropertyAsync(s)).UpdateAsync("1", t), s => Property(s).Update("1")),
            ["Property.Delete"] = new("DELETE /properties/olap.server.netRetryCount", @"Unable to delete the server property ""olap.server.netRetryCount"".",
                async ( s, t ) => await (await PropertyAsync(s)).DeleteAsync(t), s => Property(s).Delete())
        };

        public static TheoryData<string> Members => new TheoryData<string>(_members.Keys.ToArray());

        [Theory(DisplayName = "ServerSettingsRequestTests - Member_SendsItsRequest"), MemberData(nameof(Members))]
        public async Task Member_SendsItsRequest( string name )
        {
            using var stub = ServerSettingsStub.Start();

            await _members[name].Async(ServerSettingsStub.Server(stub), TestContext.Current.CancellationToken);

            ServerSettingsStub.AssertRequest(_members[name].Request, ServerSettingsStub.Last(stub));
        }

        [Theory(DisplayName = "ServerSettingsRequestTests - Member_WhenTheServerRefuses_ThrowsWithItsMessage"), MemberData(nameof(Members))]
        public async Task Member_WhenTheServerRefuses_ThrowsWithItsMessage( string name )
        {
            var member = _members[name];

            using var stub = ServerSettingsStub.Start(( method, path ) => $"{method} {path}" == member.Request ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Refused by the stub""}") : null);

            var exception = await Assert.ThrowsAsync<Exception>(() => member.Async(ServerSettingsStub.Server(stub), TestContext.Current.CancellationToken));

            Assert.StartsWith(member.Failure, exception.Message);
            Assert.Contains("Refused by the stub", exception.Message);
            Assert.IsType<WebException>(exception.InnerException);
        }

        [Theory(DisplayName = "ServerSettingsRequestTests - Member_WhenCancelled_ThrowsTheCancellationUnwrapped"), MemberData(nameof(Members))]
        public async Task Member_WhenCancelled_ThrowsTheCancellationUnwrapped( string name )
        {
            using var stub      = ServerSettingsStub.Start();
            using var cancelled = new CancellationTokenSource();

            cancelled.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _members[name].Async(ServerSettingsStub.Server(stub), cancelled.Token));
        }

        [Theory(DisplayName = "ServerSettingsRequestTests - Member_SynchronousForm_DoesNotDeadlock"), MemberData(nameof(Members))]
        public async Task Member_SynchronousForm_DoesNotDeadlock( string name )
        {
            using var stub = ServerSettingsStub.Start();

            var server = ServerSettingsStub.Server(stub);

            await BlockedContext.RunAsync(() => _members[name].Sync(server));

            ServerSettingsStub.AssertRequest(_members[name].Request, ServerSettingsStub.Last(stub));
        }

        private static async Task<IEssCentralizedUrl> UrlAsync( EssServer server ) => (await server.GetCentralizedUrlsAsync(cancellationToken: CancellationToken.None)).Single();

        private static IEssCentralizedUrl Url( EssServer server ) => server.GetCentralizedUrls().Single();

        private static Task<IEssReadOnlyCluster> ClusterAsync( EssServer server ) => server.GetReadOnlyClusterAsync("Readers", CancellationToken.None);

        private static IEssReadOnlyCluster Cluster( EssServer server ) => server.GetReadOnlyCluster("Readers");

        private static Task<IEssServerProperty> PropertyAsync( EssServer server ) => server.GetPropertyAsync("olap.server.netRetryCount", CancellationToken.None);

        private static IEssServerProperty Property( EssServer server ) => server.GetProperty("olap.server.netRetryCount");
    }
}
