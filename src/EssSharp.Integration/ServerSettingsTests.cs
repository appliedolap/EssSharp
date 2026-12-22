using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using EssSharp.Integration.Setup;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// Tests collection definition with <see cref="CollectionPriorityAttribute" /> for <see cref="TestCollectionOrderer" />
    /// </summary>
    [CollectionDefinition(nameof(ServerSettingsTests), DisableParallelization = true), CollectionPriority(21)]
    public class ServerSettingsTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// The server-wide settings against Essbase. Each of them applies to the whole server, which others may share, so these tests
    /// only read them: nothing is created, changed, tested or deleted. They expect what the test stack is like, which has no mail
    /// server, file scanner or object storage.
    /// </summary>
    [Collection(nameof(ServerSettingsTests)), Trait("type", "execute")]
    public class ServerSettingsTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public ServerSettingsTests( ITestOutputHelper output ) : base(output) { }

        [Fact(DisplayName = @"ServerSettingsTests - 01 - Essbase_CentralizedUrls_ListTheServersOwnEntry_AndItsCubes"), Priority(01)]
        public async Task Essbase_CentralizedUrls_ListTheServersOwnEntry_AndItsCubes()
        {
            var server = GetEssServer();
            var added  = await server.GetCentralizedUrlsAsync(cancellationToken: TestContext.Current.CancellationToken);
            var all    = await server.GetCentralizedUrlsAsync(includeLocalServer: true, TestContext.Current.CancellationToken);

            var local = Assert.Single(all, url => !added.Any(other => other.Name == url.Name));

            Assert.EndsWith("/essbase/agent", local.Url);

            var cubes = await local.GetApplicationCubesAsync(TestContext.Current.CancellationToken);

            Assert.Contains("Basic", cubes["Sample"], StringComparer.OrdinalIgnoreCase);
        }

        [Fact(DisplayName = @"ServerSettingsTests - 02 - Essbase_ReadOnlyClusters_AreListed_AndAMissingOneIsRefused"), Priority(02)]
        public async Task Essbase_ReadOnlyClusters_AreListed_AndAMissingOneIsRefused()
        {
            var server = GetEssServer();

            foreach ( var cluster in await server.GetReadOnlyClustersAsync(TestContext.Current.CancellationToken) )
                Assert.NotEmpty(cluster.Name);

            var refusal = await Assert.ThrowsAsync<Exception>(() => server.GetReadOnlyClusterAsync("esssharp_c13_none", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to get the read-only cluster ""esssharp_c13_none"" of", refusal.Message);
        }

        [Fact(DisplayName = @"ServerSettingsTests - 03 - Essbase_EmailFileScannerAndObjectStorage_AreNotSetUp"), Priority(03)]
        public async Task Essbase_EmailFileScannerAndObjectStorage_AreNotSetUp()
        {
            var server = GetEssServer();
            var links  = await server.GetEmailLinksAsync(TestContext.Current.CancellationToken);

            Assert.EndsWith("/email/smtp", links["smtp"].AbsolutePath);
            Assert.EndsWith("/email/imap", links["imap"].AbsolutePath);

            Assert.True(await server.GetSmtpSettingsAsync(TestContext.Current.CancellationToken) is null, "SMTP settings are configured.");
            Assert.True(await server.GetImapSettingsAsync(TestContext.Current.CancellationToken) is null, "IMAP settings are configured.");
            Assert.True(await server.GetCloudStorageSettingsAsync(TestContext.Current.CancellationToken) is null, "Object storage settings are configured.");

            Assert.False((await server.GetFileScannerSettingsAsync(TestContext.Current.CancellationToken)).Enabled);
        }

        [Fact(DisplayName = @"ServerSettingsTests - 04 - Essbase_PerformanceAnalyzer_GivesItsSettingsAndFiles"), Priority(04)]
        public async Task Essbase_PerformanceAnalyzer_GivesItsSettingsAndFiles()
        {
            var server   = GetEssServer();
            var settings = await server.GetPerformanceAnalyzerSettingsAsync(TestContext.Current.CancellationToken);

            Assert.True(settings.Interval > 0);
            Assert.True(settings.MaxFileCount > 0);

            var files = await server.GetPerformanceFilesAsync(TestContext.Current.CancellationToken);

            if ( files.Count == 0 )
                Assert.Skip("The server has collected no performance files.");

            var file = files.OrderBy(candidate => candidate.Size).First();

            Assert.True(file.LastModified > new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero));

            using ( var content = await file.DownloadAsync(TestContext.Current.CancellationToken) )
                Assert.True(content.ReadByte() >= 0);

            using ( var zip = await server.DownloadPerformanceFilesAsync(TestContext.Current.CancellationToken) )
            using ( var reader = new BinaryReader(zip) )
                Assert.Equal("PK"u8.ToArray(), reader.ReadBytes(2));
        }

        [Fact(DisplayName = @"ServerSettingsTests - 05 - Essbase_PlatformSettings_GiveTheLimitsAndLogHandlers"), Priority(05)]
        public async Task Essbase_PlatformSettings_GiveTheLimitsAndLogHandlers()
        {
            var server = GetEssServer();

            Assert.Contains("maintenance", (await server.GetPlatformSettingsLinksAsync(TestContext.Current.CancellationToken)).Keys);

            var maintenance = await server.GetMaintenanceSettingsAsync(TestContext.Current.CancellationToken);

            Assert.Equal("DISK", maintenance.Disk.Id);
            Assert.Equal("RAM", maintenance.Ram.Id);
            Assert.True(maintenance.Disk.Available > 0);
            Assert.True(maintenance.Ram.Available > 0);

            var handlers = await server.GetDiagnosticLogSettingsAsync(TestContext.Current.CancellationToken);

            Assert.NotEmpty(handlers);
            Assert.All(handlers, handler => Assert.NotEmpty(handler.HandlerName));
            Assert.All(handlers, handler => Assert.NotEmpty(handler.LogType));
        }

        [Fact(DisplayName = @"ServerSettingsTests - 06 - Essbase_ServerProperties_AreListedAndGotByName"), Priority(06)]
        public async Task Essbase_ServerProperties_AreListedAndGotByName()
        {
            var server     = GetEssServer();
            var properties = await server.GetPropertiesAsync(TestContext.Current.CancellationToken);

            foreach ( var property in properties )
                Assert.Equal(property.Value, (await server.GetPropertyAsync(property.Name, TestContext.Current.CancellationToken)).Value);

            var refusal = await Assert.ThrowsAsync<Exception>(() => server.GetPropertyAsync("esssharp_c13_none", TestContext.Current.CancellationToken));

            Assert.Contains("does not exist", refusal.Message);

            if ( properties.Count == 0 )
                Assert.Skip("The server has no properties to get by name.");
        }
    }
}
