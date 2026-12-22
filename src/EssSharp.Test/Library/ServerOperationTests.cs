using System;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Newtonsoft.Json.Linq;

using Xunit;

using static EssSharp.Test.Library.CubeOperationStub;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of the server's sizes, configuration, roles, job statistics, job purge and password change against a
    /// loopback stub that scripts the server's responses and keeps the requests it receives.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class ServerOperationTests
    {
        private const string _base = "/essbase/rest/v1";

        [Fact(DisplayName = "ServerOperationTests - GetDatabaseSizesAsync_ReadsTheSizeOfEachCube")]
        public async Task GetDatabaseSizesAsync_ReadsTheSizeOfEachCube()
        {
            using var stub = Stub();

            var sizes = await Server(stub).GetDatabaseSizesAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_base}/databasesizestatistics", Sent(stub));

            var size = Assert.Single(sizes);

            Assert.Equal("Sample.Basic", size.Name);
            Assert.Equal("Sample", size.ApplicationName);
            Assert.Equal("Basic", size.CubeName);
            Assert.Equal(5_000_000_000, size.PageSize);
            Assert.Equal(8192, size.IndexSize);
        }

        [Fact(DisplayName = "ServerOperationTests - GetEssbaseConfigurationAsync_ReadsTheText")]
        public async Task GetEssbaseConfigurationAsync_ReadsTheText()
        {
            using var stub = Stub();

            stub.ContentType = "text/plain";

            Assert.Equal("AGENTPORT 1423\n", await Server(stub).GetEssbaseConfigurationAsync(TestContext.Current.CancellationToken));
            Assert.Equal($"GET {_base}/cfg", Sent(stub));
        }

        [Theory(DisplayName = "ServerOperationTests - GetRolesAsync_AsksForTheType_AndReadsTheRoles")]
        [InlineData(null,                    "/roles")]
        [InlineData(EssRoleType.Server,      "/roles?type=server")]
        [InlineData(EssRoleType.Application, "/roles?type=application")]
        public async Task GetRolesAsync_AsksForTheType_AndReadsTheRoles( EssRoleType? type, string path )
        {
            using var stub = Stub();

            var sets = await Server(stub).GetRolesAsync(type, TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_base}{path}", Sent(stub));
            Assert.Equal(new[] { EssRoleType.Server, EssRoleType.Application }, sets.Select(set => set.Type));
            Assert.Equal(new[] { "Service Administrator", "User" }, sets[0].Roles);
            Assert.Equal("User", sets[0].DefaultRole);
            Assert.Null(sets[1].DefaultRole);
        }

        [Fact(DisplayName = "ServerOperationTests - GetJobStatisticsAsync_ReadsTheCounts")]
        public async Task GetJobStatisticsAsync_ReadsTheCounts()
        {
            using var stub = Stub();

            var statistics = await Server(stub).GetJobStatisticsAsync("a user", TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_base}/jobs/statistics/a%20user", Sent(stub), StringComparer.OrdinalIgnoreCase);
            Assert.Equal(new long[] { 2, 1, 3, 4 }, new[] { statistics.Succeeded, statistics.Failed, statistics.Warnings, statistics.Running });
        }

        [Fact(DisplayName = "ServerOperationTests - PurgeJobsAsync_SendsEveryOption")]
        public async Task PurgeJobsAsync_SendsEveryOption()
        {
            using var stub = Stub();

            await Server(stub).PurgeJobsAsync(new EssJobPurgeOptions()
            {
                OlderThan       = DateTimeOffset.FromUnixTimeMilliseconds(3000),
                From            = DateTimeOffset.FromUnixTimeMilliseconds(1000),
                To              = DateTimeOffset.FromUnixTimeMilliseconds(2000),
                ApplicationName = "Sample",
                CubeName        = "Basic",
                JobType         = EssJobType.ImportExcel,
                Status          = EssJobStatus.CompletedWithWarnings
            }, TestContext.Current.CancellationToken);

            var sent = Sent(stub);

            Assert.StartsWith($"DELETE {_base}/jobs/purge?", sent);
            Assert.Equal(new[] { "application=Sample", "database=Basic", "jobstatus=300", "jobtype=importExcel", "olderthan=3000", "rangeEndTime=2000", "rangeStartTime=1000" },
                sent.Substring(sent.IndexOf('?') + 1).Split('&').OrderBy(part => part, StringComparer.Ordinal));
        }

        [Theory(DisplayName = "ServerOperationTests - PurgeJobsAsync_SendsTheCodeOfAStatus")]
        [InlineData(EssJobStatus.InProgress, 100)]
        [InlineData(EssJobStatus.Completed,  200)]
        [InlineData(EssJobStatus.Failed,     400)]
        public async Task PurgeJobsAsync_SendsTheCodeOfAStatus( EssJobStatus status, int code )
        {
            using var stub = Stub();

            await Server(stub).PurgeJobsAsync(new EssJobPurgeOptions() { Status = status }, TestContext.Current.CancellationToken);

            Assert.Equal($"DELETE {_base}/jobs/purge?jobstatus={code}", Sent(stub));
        }

        [Theory(DisplayName = "ServerOperationTests - PurgeJobsAsync_WithABlankNameOrHalfOfAPair_ThrowsAndSendsNothing")]
        [InlineData("",       null,    false, false)]
        [InlineData("  ",     null,    false, false)]
        [InlineData("Sample", "",      false, false)]
        [InlineData(null,     "Basic", false, false)]
        [InlineData(null,     null,    true,  false)]
        [InlineData(null,     null,    false, true)]
        public async Task PurgeJobsAsync_WithABlankNameOrHalfOfAPair_ThrowsAndSendsNothing( string application, string cube, bool from, bool to )
        {
            using var stub = Stub();

            // The options name records to delete besides what is wrong with them.
            var options = new EssJobPurgeOptions()
            {
                OlderThan       = DateTimeOffset.FromUnixTimeMilliseconds(3000),
                ApplicationName = application,
                CubeName        = cube,
                From            = from ? DateTimeOffset.FromUnixTimeMilliseconds(1000) : null,
                To              = to   ? DateTimeOffset.FromUnixTimeMilliseconds(2000) : null
            };

            await Assert.ThrowsAsync<ArgumentException>(() => Server(stub).PurgeJobsAsync(options, TestContext.Current.CancellationToken));

            Assert.Empty(stub.Requests);
        }

        [Fact(DisplayName = "ServerOperationTests - ChangePasswordAsync_ConnectsWithTheNewPasswordFromThenOn")]
        public async Task ChangePasswordAsync_ConnectsWithTheNewPasswordFromThenOn()
        {
            using var stub = Stub();

            var server      = Server(stub);
            var application = await server.GetApplicationAsync("Sample", TestContext.Current.CancellationToken);

            await server.ChangePasswordAsync("password", "newpassword", TestContext.Current.CancellationToken);

            Assert.Equal($"PUT {_base}/session/password", Sent(stub));
            Assert.Equal(Basic("password"), Authorization(stub));
            Assert.Equal("password", (string)JObject.Parse(Body(stub))["oldPassword"]);
            Assert.Equal("newpassword", (string)JObject.Parse(Body(stub))["newPassword"]);

            // An object that the server had given before signs in with the new password too.
            await application.GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            Assert.Equal(Basic("newpassword"), Authorization(stub));
        }

        [Theory(DisplayName = "ServerOperationTests - ChangePasswordAsync_ThatIsRefusedOrOfAnotherPassword_KeepsTheOneItConnectsWith")]
        [InlineData(true,  "password")]
        [InlineData(false, "another one")]
        public async Task ChangePasswordAsync_ThatIsRefusedOrOfAnotherPassword_KeepsTheOneItConnectsWith( bool refuse, string current )
        {
            using var stub = Stub(refuse);

            var server = Server(stub);
            var change = server.ChangePasswordAsync(current, "newpassword", TestContext.Current.CancellationToken);

            if ( refuse )
                Assert.StartsWith(@"Unable to change the password of user ""admin"".", (await Assert.ThrowsAsync<Exception>(() => change)).Message);
            else
                await change;

            await server.GetApplicationAsync("Sample", TestContext.Current.CancellationToken);

            Assert.Equal(Basic("password"), Authorization(stub));
        }

        [Fact(DisplayName = "ServerOperationTests - Members_WithAMissingArgument_ThrowAndSendNothing")]
        public async Task Members_WithAMissingArgument_ThrowAndSendNothing()
        {
            using var stub = Stub();

            var server = Server(stub);
            var token  = TestContext.Current.CancellationToken;

            await Assert.ThrowsAsync<ArgumentException>(() => server.GetJobStatisticsAsync(" ", token));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => server.GetRolesAsync((EssRoleType)7, token));
            await Assert.ThrowsAsync<ArgumentNullException>(() => server.PurgeJobsAsync(null, token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.PurgeJobsAsync(new EssJobPurgeOptions(), token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.PurgeJobsAsync(new EssJobPurgeOptions() { ApplicationName = " ", CubeName = "" }, token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.PurgeJobsAsync(new EssJobPurgeOptions() { Status = EssJobStatus.New }, token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.PurgeJobsAsync(new EssJobPurgeOptions() { Status = EssJobStatus.Unknown }, token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.PurgeJobsAsync(new EssJobPurgeOptions() { JobType = EssJobType.Unknown }, token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.ChangePasswordAsync(null, "newpassword", token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.ChangePasswordAsync("password", " ", token));

            Assert.Empty(stub.Requests);
        }

        [Fact(DisplayName = "ServerOperationTests - Members_WhenRefusedOrCancelled_Throw")]
        public async Task Members_WhenRefusedOrCancelled_Throw()
        {
            using var stub      = Stub(refuse: true);
            using var cancelled = new CancellationTokenSource();

            var server = Server(stub);

            Func<CancellationToken, Task>[] calls =
            {
                token => server.GetDatabaseSizesAsync(token),
                token => server.GetEssbaseConfigurationAsync(token),
                token => server.GetRolesAsync(cancellationToken: token),
                token => server.GetJobStatisticsAsync("admin", token),
                token => server.PurgeJobsAsync(new EssJobPurgeOptions() { ApplicationName = "Sample" }, token),
                token => server.ChangePasswordAsync("password", "newpassword", token)
            };

            foreach ( var call in calls )
                Assert.Contains("Refused by the server", (await Assert.ThrowsAsync<Exception>(() => call(TestContext.Current.CancellationToken))).Message);

            cancelled.Cancel();

            foreach ( var call in calls )
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => call(cancelled.Token));
        }

        [Fact(DisplayName = "ServerOperationTests - SynchronousMembers_DoNotDeadlockACallerWithASynchronizationContext")]
        public async Task SynchronousMembers_DoNotDeadlockACallerWithASynchronizationContext()
        {
            using var stub = Stub();

            var server = Server(stub);

            await BlockedContext.RunAsync(() =>
            {
                Assert.Single(server.GetDatabaseSizes());
                Assert.Equal(2, server.GetRoles().Count);
                Assert.Equal(2, server.GetJobStatistics("admin").Succeeded);
                server.PurgeJobs(new EssJobPurgeOptions() { ApplicationName = "Sample" });
                server.ChangePassword("password", "newpassword");
                Assert.NotNull(server.GetEssbaseConfiguration());
            });
        }

        /// <summary />
        private static string Basic( string password ) => "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"admin:{password}"));

        /// <summary>
        /// Returns the authorization that the last request was sent with.
        /// </summary>
        private static string Authorization( LoopbackEssbaseStub stub ) =>
            stub.Requests.Last().Split("\r\n").Single(line => line.StartsWith("Authorization:", StringComparison.OrdinalIgnoreCase)).Substring("Authorization:".Length).Trim();

        /// <summary>
        /// Returns a stub that answers the requests of this class, or refuses them.
        /// </summary>
        private static LoopbackEssbaseStub Stub( bool refuse = false ) => Create(( method, path ) =>
        {
            var answer = path.EndsWith("/databasesizestatistics") ? @"{""items"":[{""name"":""Sample.Basic"",""pageSize"":5000000000,""indexSize"":8192}]}"
                       : path.EndsWith("/cfg")                    ? "AGENTPORT 1423\n"
                       : path.Contains("/roles")                  ? @"{""items"":[{""type"":""server"",""roles"":[""Service Administrator"",""User""],""defaultRole"":""User""},{""type"":""application"",""roles"":[""Database Manager""]}]}"
                       : path.Contains("/jobs/statistics/")       ? @"{""succesCt"":2,""errCt"":1,""warningCt"":3,""runningCt"":4}"
                       : path.Contains("/jobs/purge")             ? string.Empty
                       : path.EndsWith("/session/password")       ? string.Empty
                       : null;

            if ( answer is null )
                return null;

            return refuse ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Refused by the server""}") : (HttpStatusCode.OK, answer);
        });
    }
}
