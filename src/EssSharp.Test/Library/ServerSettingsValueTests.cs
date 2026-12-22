using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// What the server-wide members send and read back, and their argument guards. See <see cref="ServerSettingsRequestTests"/> for the
    /// request, refusal and cancellation of each.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class ServerSettingsValueTests
    {
        #region Centralized URLs

        [Fact(DisplayName = "ServerSettingsValueTests - CentralizedUrls_AreReadSentAndUpdated")]
        public async Task CentralizedUrls_AreReadSentAndUpdated()
        {
            using var stub = ServerSettingsStub.Start();

            var server = ServerSettingsStub.Server(stub);
            var url    = (await server.GetCentralizedUrlsAsync(includeLocalServer: true, TestContext.Current.CancellationToken)).Single();

            // The server leaves its own entry out unless it is filtered with "none".
            ServerSettingsStub.AssertRequest("GET /centralizedurl?filter=none", ServerSettingsStub.Last(stub));
            Assert.Equal("Other", url.Name);
            Assert.Equal("http://other.example.test:9000/essbase/agent", url.Url);
            Assert.Equal(EssType.CentralizedUrl, url.Type);

            var created = await server.CreateCentralizedUrlAsync("Third", "http://c.example.test/essbase/agent", TestContext.Current.CancellationToken);

            ServerSettingsStub.AssertBody(@"{""name"":""Third"",""value"":""http://c.example.test/essbase/agent""}", ServerSettingsStub.Last(stub));
            Assert.Equal("Third", created.Name);

            await url.UpdateAsync("http://d.example.test/essbase/agent", TestContext.Current.CancellationToken);

            ServerSettingsStub.AssertBody(@"[{""name"":""Other"",""value"":""http://d.example.test/essbase/agent""}]", ServerSettingsStub.Last(stub));
            Assert.Equal("http://d.example.test/essbase/agent", url.Url);
        }

        [Fact(DisplayName = "ServerSettingsValueTests - GetApplicationCubes_SplitsTheCubesOfAnApplication")]
        public async Task GetApplicationCubes_SplitsTheCubesOfAnApplication()
        {
            using var stub = ServerSettingsStub.Start();

            var url   = (await ServerSettingsStub.Server(stub).GetCentralizedUrlsAsync(cancellationToken: TestContext.Current.CancellationToken)).Single();
            var cubes = await url.GetApplicationCubesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(new[] { "Basic", "Interntl" }, cubes["sample"]);
            Assert.Equal(new[] { "Basic" }, cubes["Demo"]);
            Assert.Empty(cubes["Empty"]);
        }

        [Fact(DisplayName = "ServerSettingsValueTests - CentralizedUrls_WithoutNameOrUrl_Throw")]
        public async Task CentralizedUrls_WithoutNameOrUrl_Throw()
        {
            using var stub = ServerSettingsStub.Start();

            var server = ServerSettingsStub.Server(stub);

            foreach ( var blank in new[] { null, string.Empty, " " } )
            {
                await Assert.ThrowsAsync<ArgumentException>(() => server.CreateCentralizedUrlAsync(blank, "http://c.example.test", TestContext.Current.CancellationToken));
                await Assert.ThrowsAsync<ArgumentException>(() => server.CreateCentralizedUrlAsync("Third", blank, TestContext.Current.CancellationToken));
            }

            Assert.Empty(stub.Requests);

            var url = (await server.GetCentralizedUrlsAsync(cancellationToken: TestContext.Current.CancellationToken)).Single();

            await Assert.ThrowsAsync<ArgumentException>(() => url.UpdateAsync(" ", TestContext.Current.CancellationToken));
            Assert.Single(stub.Requests);
        }

        #endregion

        #region Read-Only Clusters

        [Fact(DisplayName = "ServerSettingsValueTests - GetReadOnlyClusters_ReadsTheClustersInTheItemsOfTheAnswer")]
        public async Task GetReadOnlyClusters_ReadsTheClustersInTheItemsOfTheAnswer()
        {
            using var stub = ServerSettingsStub.Start();

            var cluster = (await ServerSettingsStub.Server(stub).GetReadOnlyClustersAsync(TestContext.Current.CancellationToken)).Single();

            Assert.Equal("Readers", cluster.Name);
            Assert.Equal("Two copies", cluster.Description);
            Assert.Equal(EssType.ReadOnlyCluster, cluster.Type);
            Assert.Equal(new[] { EssReadOnlyClusterNodeState.Enabled, EssReadOnlyClusterNodeState.Disabled }, cluster.Nodes.Select(node => node.State));
            Assert.Equal("http://a.example.test/essbase/agent", cluster.Nodes[0].AgentUrl);
            Assert.Equal("machine-b", cluster.Nodes[1].MachineName);
            Assert.Equal("Sample", cluster.Nodes[1].ApplicationName);
            Assert.Equal("Basic", cluster.Nodes[1].CubeName);

            // A change to a node that was read is not a change to the cluster.
            cluster.Nodes[0].CubeName = "Changed";
            Assert.Equal("Basic", cluster.Nodes[0].CubeName);
        }

        [Fact(DisplayName = "ServerSettingsValueTests - GetReadOnlyClusters_OfAServerWithNone_IsEmpty")]
        public async Task GetReadOnlyClusters_OfAServerWithNone_IsEmpty()
        {
            using var stub = ServerSettingsStub.Start(( _, _ ) => (HttpStatusCode.OK, @"{""items"":[]}"));

            Assert.Empty(await ServerSettingsStub.Server(stub).GetReadOnlyClustersAsync(TestContext.Current.CancellationToken));
        }

        [Fact(DisplayName = "ServerSettingsValueTests - ReadOnlyCluster_IsCreatedUpdatedAndItsNodesChanged")]
        public async Task ReadOnlyCluster_IsCreatedUpdatedAndItsNodesChanged()
        {
            using var stub = ServerSettingsStub.Start();

            var server = ServerSettingsStub.Server(stub);
            var node   = new EssReadOnlyClusterNode() { AgentUrl = "http://a.example.test/essbase/agent", ApplicationName = "Sample", CubeName = "Basic" };

            const string sent = @"{""machineName"":"""",""appName"":""Sample"",""dbName"":""Basic"",""state"":1,""agentUrl"":""http://a.example.test/essbase/agent""}";

            var cluster = await server.CreateReadOnlyClusterAsync("Writers", new[] { node }, cancellationToken: TestContext.Current.CancellationToken);

            ServerSettingsStub.AssertBody(@"{""name"":""Writers"",""desc"":"""",""items"":[" + sent + "]}", ServerSettingsStub.Last(stub));
            Assert.Equal("Writers", cluster.Name);

            await cluster.UpdateAsync(new[] { node }, "Now described", TestContext.Current.CancellationToken);

            ServerSettingsStub.AssertBody(@"{""name"":""Writers"",""desc"":""Now described"",""items"":[" + sent + "]}", ServerSettingsStub.Last(stub));
            Assert.Equal("Now described", cluster.Description);

            // An update without a description keeps it.
            await cluster.UpdateAsync(new[] { node }, cancellationToken: TestContext.Current.CancellationToken);

            ServerSettingsStub.AssertBody(@"{""name"":""Writers"",""desc"":""Now described"",""items"":[" + sent + "]}", ServerSettingsStub.Last(stub));

        }

        [Fact(DisplayName = "ServerSettingsValueTests - SetNodeStates_SendsTheNodesGiven_AndKeepsTheOthers")]
        public async Task SetNodeStates_SendsTheNodesGiven_AndKeepsTheOthers()
        {
            using var stub = ServerSettingsStub.Start();

            var cluster = await ServerSettingsStub.Server(stub).GetReadOnlyClusterAsync("Readers", TestContext.Current.CancellationToken);
            var node    = cluster.Nodes[0];

            node.State = EssReadOnlyClusterNodeState.Disabled;

            await cluster.SetNodeStatesAsync(new[] { node }, TestContext.Current.CancellationToken);

            ServerSettingsStub.AssertBody(@"{""name"":""Readers"",""desc"":""Two copies"",""items"":[{""machineName"":"""",""appName"":""Sample"",""dbName"":""Basic"",""state"":2,""agentUrl"":""http://a.example.test/essbase/agent""}]}", ServerSettingsStub.Last(stub));
            Assert.Equal(new[] { EssReadOnlyClusterNodeState.Disabled, EssReadOnlyClusterNodeState.Disabled }, cluster.Nodes.Select(each => each.State));

            // A node that names its server by the machine changes that one only.
            await cluster.SetNodeStatesAsync(new[] { new EssReadOnlyClusterNode() { MachineName = "MACHINE-B", ApplicationName = "sample", CubeName = "basic" } }, TestContext.Current.CancellationToken);

            Assert.Equal(new[] { EssReadOnlyClusterNodeState.Disabled, EssReadOnlyClusterNodeState.Enabled }, cluster.Nodes.Select(each => each.State));
            Assert.Equal("machine-b", cluster.Nodes[1].MachineName);
        }

        [Fact(DisplayName = "ServerSettingsValueTests - ReadOnlyCluster_WithBadArguments_Throws")]
        public async Task ReadOnlyCluster_WithBadArguments_Throws()
        {
            using var stub = ServerSettingsStub.Start();

            var server = ServerSettingsStub.Server(stub);
            var good   = new EssReadOnlyClusterNode() { MachineName = "machine-a", ApplicationName = "Sample", CubeName = "Basic" };
            var bad    = new[]
            {
                null,
                new EssReadOnlyClusterNode() { MachineName = "machine-a", CubeName = "Basic" },
                new EssReadOnlyClusterNode() { MachineName = "machine-a", ApplicationName = "Sample" },
                new EssReadOnlyClusterNode() { ApplicationName = "Sample", CubeName = "Basic" },
                new EssReadOnlyClusterNode() { MachineName = "machine-a", ApplicationName = "Sample", CubeName = "Basic", State = (EssReadOnlyClusterNodeState) 7 },
                new EssReadOnlyClusterNode() { MachineName = "machine-a", ApplicationName = "Sample", CubeName = "Basic", State = EssReadOnlyClusterNodeState.Bad }
            };

            await Assert.ThrowsAsync<ArgumentException>(() => server.GetReadOnlyClusterAsync(" ", TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>(() => server.CreateReadOnlyClusterAsync(null, new[] { good }, cancellationToken: TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentNullException>(() => server.CreateReadOnlyClusterAsync("Writers", null, cancellationToken: TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>(() => server.CreateReadOnlyClusterAsync("Writers", Array.Empty<EssReadOnlyClusterNode>(), cancellationToken: TestContext.Current.CancellationToken));

            foreach ( var node in bad )
                await Assert.ThrowsAsync<ArgumentException>(() => server.CreateReadOnlyClusterAsync("Writers", new[] { node }, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Empty(stub.Requests);

            var cluster = await server.GetReadOnlyClusterAsync("Readers", TestContext.Current.CancellationToken);

            await Assert.ThrowsAsync<ArgumentNullException>(() => cluster.UpdateAsync(null, cancellationToken: TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentNullException>(() => cluster.SetNodeStatesAsync(null, TestContext.Current.CancellationToken));

            // A node whose state is bad is not one to set.
            good.State = EssReadOnlyClusterNodeState.Bad;
            await Assert.ThrowsAsync<ArgumentException>(() => cluster.SetNodeStatesAsync(new[] { good }, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>(() => cluster.UpdateAsync(new[] { good }, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Single(stub.Requests);
        }

        #endregion

        #region E-mail

        [Fact(DisplayName = "ServerSettingsValueTests - EmailSettings_AreReadAndSent")]
        public async Task EmailSettings_AreReadAndSent()
        {
            using var stub = ServerSettingsStub.Start();

            var server = ServerSettingsStub.Server(stub);

            foreach ( var settings in new[] { await server.GetSmtpSettingsAsync(TestContext.Current.CancellationToken), await server.GetImapSettingsAsync(TestContext.Current.CancellationToken) } )
            {
                Assert.Equal("mail.example.test", settings.Host);
                Assert.Equal(587, settings.Port);
                Assert.Equal("essbase@example.test", settings.User);
                Assert.Equal("made-up-password", settings.Password);
                Assert.Equal("Inbox", settings.Folder);
                Assert.Equal("Keep", settings.MessageAction);
                Assert.Equal("Archive", settings.MessageLocation);

                await server.SetSmtpSettingsAsync(settings, TestContext.Current.CancellationToken);
                ServerSettingsStub.AssertBody(ServerSettingsStub.EmailServer, ServerSettingsStub.Last(stub));

                await server.SetImapSettingsAsync(settings, TestContext.Current.CancellationToken);
                ServerSettingsStub.AssertBody(ServerSettingsStub.EmailServer, ServerSettingsStub.Last(stub));
            }

            var links = await server.GetEmailLinksAsync(TestContext.Current.CancellationToken);

            Assert.Equal("http://essbase.example.test/essbase/rest/v1/email/imap", links["IMAP"].AbsoluteUri);
            Assert.Equal(2, links.Count);
        }

        [Fact(DisplayName = "ServerSettingsValueTests - EmailSettings_ThatTheServerDoesNotHave_AreNull")]
        public async Task EmailSettings_ThatTheServerDoesNotHave_AreNull()
        {
            using var stub = ServerSettingsStub.Start(( _, _ ) => (HttpStatusCode.NotFound, @"{""errorMessage"":""Not Found"",""errorCode"":404}"));

            var server = ServerSettingsStub.Server(stub);

            Assert.Null(await server.GetSmtpSettingsAsync(TestContext.Current.CancellationToken));
            Assert.Null(await server.GetImapSettingsAsync(TestContext.Current.CancellationToken));
        }

        #endregion

        #region File Scanner and Object Storage

        [Fact(DisplayName = "ServerSettingsValueTests - FileScannerSettings_AreReadAndSentWithBothNamesOfEnabled")]
        public async Task FileScannerSettings_AreReadAndSentWithBothNamesOfEnabled()
        {
            using var stub = ServerSettingsStub.Start();

            var server   = ServerSettingsStub.Server(stub);
            var settings = await server.GetFileScannerSettingsAsync(TestContext.Current.CancellationToken);

            Assert.True(settings.Enabled);
            Assert.Equal("av.example.test", settings.Host);
            Assert.Equal(1344, settings.Port);

            const string sent = @"{""enabled"":true,""enable"":true,""host"":""av.example.test"",""port"":1344}";

            await server.SetFileScannerSettingsAsync(settings, TestContext.Current.CancellationToken);
            ServerSettingsStub.AssertBody(sent, ServerSettingsStub.Last(stub));

            await server.ValidateFileScannerSettingsAsync(settings, TestContext.Current.CancellationToken);
            ServerSettingsStub.AssertBody(sent, ServerSettingsStub.Last(stub));

            settings.Enabled = false;

            await server.SetFileScannerSettingsAsync(settings, TestContext.Current.CancellationToken);
            ServerSettingsStub.AssertBody(sent.Replace("true", "false"), ServerSettingsStub.Last(stub));
        }

        [Fact(DisplayName = "ServerSettingsValueTests - CloudStorageSettings_AreReadAndSent")]
        public async Task CloudStorageSettings_AreReadAndSent()
        {
            using var stub = ServerSettingsStub.Start();

            var server   = ServerSettingsStub.Server(stub);
            var settings = await server.GetCloudStorageSettingsAsync(TestContext.Current.CancellationToken);

            Assert.Equal("user-1", settings.UserId);
            Assert.Equal("aa:bb", settings.Fingerprint);
            Assert.Equal("tenant-1", settings.TenantId);
            Assert.Equal("region-1", settings.Region);
            Assert.Equal("made-up-key", settings.KeyContents);
            Assert.Equal("bucket-1", settings.BucketName);
            Assert.Equal("namespace-1", settings.Namespace);
            Assert.Equal("made-up-passphrase", settings.Passphrase);

            await server.SetCloudStorageSettingsAsync(settings, TestContext.Current.CancellationToken);
            ServerSettingsStub.AssertBody(ServerSettingsStub.CloudStorage, ServerSettingsStub.Last(stub));

            await server.TestCloudStorageSettingsAsync(settings, TestContext.Current.CancellationToken);
            ServerSettingsStub.AssertBody(ServerSettingsStub.CloudStorage, ServerSettingsStub.Last(stub));
        }

        [Fact(DisplayName = "ServerSettingsValueTests - CloudStorageSettings_ThatTheServerDoesNotHave_AreNull")]
        public async Task CloudStorageSettings_ThatTheServerDoesNotHave_AreNull()
        {
            using var stub = ServerSettingsStub.Start(( _, _ ) => (HttpStatusCode.OK, "{}"));

            Assert.Null(await ServerSettingsStub.Server(stub).GetCloudStorageSettingsAsync(TestContext.Current.CancellationToken));
        }

        #endregion

        #region Performance Analyzer and Platform Settings

        [Fact(DisplayName = "ServerSettingsValueTests - PerformanceAnalyzer_SettingsAndFilesAreReadAndSent")]
        public async Task PerformanceAnalyzer_SettingsAndFilesAreReadAndSent()
        {
            using var stub = ServerSettingsStub.Start();

            var server   = ServerSettingsStub.Server(stub);
            var settings = await server.GetPerformanceAnalyzerSettingsAsync(TestContext.Current.CancellationToken);

            Assert.True(settings.Enabled);
            Assert.Equal(15, settings.Interval);
            Assert.Equal(112, settings.MaxFileCount);

            settings.Enabled = false;

            await server.SetPerformanceAnalyzerSettingsAsync(settings, TestContext.Current.CancellationToken);
            ServerSettingsStub.AssertBody(@"{""maxFileCount"":112,""interval"":15,""enabled"":false}", ServerSettingsStub.Last(stub));

            var files = await server.GetPerformanceFilesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(new[] { "EssbaseHpa_Data.csv", "EssbaseHpa_2_Data.csv" }, files.Select(file => file.Name));
            Assert.Equal(2963236, files[0].Size);
            Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(1797952413176), files[0].LastModified);
            Assert.Equal(EssType.PerformanceFile, files[0].Type);

            // The downloads are bytes, which the server refuses to give to a request that accepts only JSON.
            stub.ContentType = "application/octet-stream";

            using ( var reader = new StreamReader(await files[0].DownloadAsync(TestContext.Current.CancellationToken)) )
                Assert.Equal("a,b\r\n1,2\r\n", await reader.ReadToEndAsync(TestContext.Current.CancellationToken));

            Assert.Contains("\r\nAccept: application/octet-stream\r\n", ServerSettingsStub.Last(stub));

            using ( var reader = new StreamReader(await server.DownloadPerformanceFilesAsync(TestContext.Current.CancellationToken)) )
                Assert.Equal("PK-zip", await reader.ReadToEndAsync(TestContext.Current.CancellationToken));

            Assert.Contains("\r\nAccept: application/octet-stream\r\n", ServerSettingsStub.Last(stub));
        }

        [Fact(DisplayName = "ServerSettingsValueTests - PlatformSettings_AreReadAndTheLogHandlersSent")]
        public async Task PlatformSettings_AreReadAndTheLogHandlersSent()
        {
            using var stub = ServerSettingsStub.Start();

            var server = ServerSettingsStub.Server(stub);

            Assert.Equal(new[] { "resources", "maintenance" }, (await server.GetPlatformSettingsLinksAsync(TestContext.Current.CancellationToken)).Keys);

            var maintenance = await server.GetMaintenanceSettingsAsync(TestContext.Current.CancellationToken);

            Assert.Equal("DISK", maintenance.Disk.Id);
            Assert.Equal(744367, maintenance.Disk.Available);
            Assert.Equal(100, maintenance.Disk.Limit);
            Assert.Equal("RAM", maintenance.Ram.Id);
            Assert.Equal(7256, maintenance.Ram.Available);
            Assert.Equal(0, maintenance.Ram.Limit);

            var handlers = await server.GetDiagnosticLogSettingsAsync(TestContext.Current.CancellationToken);

            Assert.Equal(new[] { "serverhandler", "jagent-handler-text" }, handlers.Select(handler => handler.HandlerName));
            Assert.Equal("SIZEBASED", handlers[0].LogType);
            Assert.Equal("10", handlers[0].MaxLogSize);
            Assert.Equal("500", handlers[0].MaxAllLogSize);

            handlers[0].MaxLogSize      = "20";
            handlers[0].RetentionPeriod = "P30D";

            await server.SetDiagnosticLogSettingsAsync(new[] { handlers[0] }, TestContext.Current.CancellationToken);
            ServerSettingsStub.AssertBody(@"[{""handlerName"":""serverhandler"",""logType"":""SIZEBASED"",""maxLogSize"":""20"",""maxAllLogSize"":""500"",""retentionPeriod"":""P30D""}]", ServerSettingsStub.Last(stub));
        }

        #endregion

        #region Server Properties

        [Fact(DisplayName = "ServerSettingsValueTests - ServerProperties_AreReadCreatedAndUpdated")]
        public async Task ServerProperties_AreReadCreatedAndUpdated()
        {
            using var stub = ServerSettingsStub.Start();

            var server     = ServerSettingsStub.Server(stub);
            var properties = await server.GetPropertiesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(new[] { "olap.server.netRetryCount", "olap.server.netSocketTimeOut" }, properties.Select(property => property.Name));
            Assert.Equal("2950", properties[0].Value);
            Assert.Equal(EssType.ServerProperty, properties[0].Type);

            var created = await server.CreatePropertyAsync("added", "1", TestContext.Current.CancellationToken);

            ServerSettingsStub.AssertBody(@"{""name"":""added"",""value"":""1""}", ServerSettingsStub.Last(stub));
            Assert.Equal("1", created.Value);

            // A value of nothing is sent as such.
            await created.UpdateAsync(string.Empty, TestContext.Current.CancellationToken);

            ServerSettingsStub.AssertBody(@"{""name"":""added"",""value"":""""}", ServerSettingsStub.Last(stub));
            Assert.Equal(string.Empty, created.Value);

            await server.UpdatePropertiesAsync(new Dictionary<string, string>() { ["added"] = "2", ["other"] = "3" }, TestContext.Current.CancellationToken);

            ServerSettingsStub.AssertBody(@"[{""name"":""added"",""value"":""2""},{""name"":""other"",""value"":""3""}]", ServerSettingsStub.Last(stub));
        }

        [Fact(DisplayName = "ServerSettingsValueTests - ServerProperty_ReportsTheValueTheServerAnswers")]
        public async Task ServerProperty_ReportsTheValueTheServerAnswers()
        {
            using var stub = ServerSettingsStub.Start(( method, _ ) => method == "PUT" ? (HttpStatusCode.OK, @"{""name"":""olap.server.netRetryCount"",""value"":""Stored""}") : null);

            var property = await ServerSettingsStub.Server(stub).GetPropertyAsync("olap.server.netRetryCount", TestContext.Current.CancellationToken);

            await property.UpdateAsync("Sent", TestContext.Current.CancellationToken);

            Assert.Equal("Stored", property.Value);
        }

        #endregion

        #region Guards

        [Fact(DisplayName = "ServerSettingsValueTests - Settings_ThatDoNotSayWhetherTheyAreOn_Throw_AndSendNothing")]
        public async Task Settings_ThatDoNotSayWhetherTheyAreOn_Throw_AndSendNothing()
        {
            using var stub = ServerSettingsStub.Start();

            var server   = ServerSettingsStub.Server(stub);
            var token    = TestContext.Current.CancellationToken;
            var scanner  = new EssFileScannerSettings() { Host = "av.example.test", Port = 1344 };
            var analyzer = new EssPerformanceAnalyzerSettings() { Interval = 30 };

            await Assert.ThrowsAsync<ArgumentException>(() => server.SetFileScannerSettingsAsync(scanner, token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.ValidateFileScannerSettingsAsync(scanner, token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.SetPerformanceAnalyzerSettingsAsync(analyzer, token));

            Assert.Empty(stub.Requests);
        }

        [Fact(DisplayName = "ServerSettingsValueTests - Changes_WithoutWhatToChange_Throw_AndSendNothing")]
        public async Task Changes_WithoutWhatToChange_Throw_AndSendNothing()
        {
            using var stub = ServerSettingsStub.Start();

            var server = ServerSettingsStub.Server(stub);
            var token  = TestContext.Current.CancellationToken;

            await Assert.ThrowsAsync<ArgumentNullException>(() => server.SetSmtpSettingsAsync(null, token));
            await Assert.ThrowsAsync<ArgumentNullException>(() => server.SetImapSettingsAsync(null, token));
            await Assert.ThrowsAsync<ArgumentNullException>(() => server.SetFileScannerSettingsAsync(null, token));
            await Assert.ThrowsAsync<ArgumentNullException>(() => server.ValidateFileScannerSettingsAsync(null, token));
            await Assert.ThrowsAsync<ArgumentNullException>(() => server.SetCloudStorageSettingsAsync(null, token));
            await Assert.ThrowsAsync<ArgumentNullException>(() => server.TestCloudStorageSettingsAsync(null, token));
            await Assert.ThrowsAsync<ArgumentNullException>(() => server.SetPerformanceAnalyzerSettingsAsync(null, token));
            await Assert.ThrowsAsync<ArgumentNullException>(() => server.SetDiagnosticLogSettingsAsync(null, token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.SetDiagnosticLogSettingsAsync(Array.Empty<EssLogHandlerSettings>(), token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.SetDiagnosticLogSettingsAsync(new EssLogHandlerSettings[] { null }, token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.SetDiagnosticLogSettingsAsync(new[] { new EssLogHandlerSettings() }, token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.GetPropertyAsync(" ", token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.CreatePropertyAsync(null, "1", token));
            await Assert.ThrowsAsync<ArgumentNullException>(() => server.CreatePropertyAsync("added", null, token));
            await Assert.ThrowsAsync<ArgumentNullException>(() => server.UpdatePropertiesAsync(null, token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.UpdatePropertiesAsync(new Dictionary<string, string>(), token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.UpdatePropertiesAsync(new Dictionary<string, string>() { [" "] = "1" }, token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.UpdatePropertiesAsync(new Dictionary<string, string>() { ["added"] = null }, token));

            Assert.Empty(stub.Requests);

            var property = await server.GetPropertyAsync("olap.server.netRetryCount", token);

            await Assert.ThrowsAsync<ArgumentNullException>(() => property.UpdateAsync(null, token));
            Assert.Single(stub.Requests);
        }

        #endregion
    }
}
