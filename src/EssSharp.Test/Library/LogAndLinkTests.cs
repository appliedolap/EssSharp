using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using Xunit;

using static EssSharp.Test.Library.CubeOperationStub;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of the logs of a server and an application, and of the members that return the links the server gives,
    /// against a loopback stub that scripts the server's responses and keeps the requests it receives.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class LogAndLinkTests
    {
        private const string _base  = "/essbase/rest/v1";
        private const string _links = @"[{""rel"":""all"",""href"":""http://example.com/all"",""method"":""GET""},{""rel"":""latest"",""href"":""http://example.com/latest"",""method"":""GET""}]";

        [Fact(DisplayName = "LogAndLinkTests - GetLogLinksAsync_OfAnApplication_ReadsTheLinks")]
        public async Task GetLogLinksAsync_OfAnApplication_ReadsTheLinks()
        {
            using var stub = Stub(_links);

            var links = await (await ApplicationAsync(stub)).GetLogLinksAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"GET {Application}/logs", Sent(stub));
            Assert.Equal(new[] { "all", "latest" }, links.Select(link => link.Rel));
            Assert.Equal("http://example.com/latest", links[1].Href);
            Assert.Equal("GET", links[1].Method);
        }

        /// <summary>
        /// The forms that the server's own log links are read from, and how many links each has.
        /// </summary>
        [Theory(DisplayName = "LogAndLinkTests - GetLogLinksAsync_OfTheServer_ReadsTheLinksInAnyForm")]
        [InlineData(null,       "/logs",          _links,                                              2)]
        [InlineData("platform", "/logs/platform", @"{""links"":" + _links + "}",                       2)]
        [InlineData("platform", "/logs/platform", @"{""rel"":""latest"",""href"":""http://x/""}",       1)]
        [InlineData(null,       "/logs",          "{}",                                                 0)]
        public async Task GetLogLinksAsync_OfTheServer_ReadsTheLinksInAnyForm( string serverType, string path, string answer, int count )
        {
            using var stub = Stub(answer);

            var links = await Server(stub).GetLogLinksAsync(serverType, TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_base}{path}", Sent(stub));
            Assert.Equal(count, links.Count);
        }

        [Fact(DisplayName = "LogAndLinkTests - GetLogLinksAsync_OfAnAnswerWithoutLinks_Throws")]
        public async Task GetLogLinksAsync_OfAnAnswerWithoutLinks_Throws()
        {
            using var stub = Stub(@"{""items"":3}");

            await Assert.ThrowsAsync<Exception>(() => Server(stub).GetLogLinksAsync(cancellationToken: TestContext.Current.CancellationToken));
        }

        [Fact(DisplayName = "LogAndLinkTests - Downloads_ReturnWhatTheServerSends")]
        public async Task Downloads_ReturnWhatTheServerSends()
        {
            using var stub = Stub("the log");

            stub.ContentType = "application/octet-stream";

            var server      = Server(stub);
            var application = await ApplicationAsync(stub);
            var token       = TestContext.Current.CancellationToken;

            var calls = new (Func<Task<Stream>> Download, string Path)[]
            {
                (() => application.DownloadLogFilesAsync(token),          "/applications/Sample/logs/all"),
                (() => server.DownloadLogFilesAsync("platform", token),   "/logs/platform/all"),
                (() => server.DownloadLatestLogFileAsync("agent", token), "/logs/agent/latest"),
                (() => server.DownloadFilteredLogsAsync(null, token),     "/logs/stream")
            };

            foreach ( var (download, path) in calls )
            {
                using var reader = new StreamReader(await download());

                Assert.Equal($"GET {_base}{path}", Sent(stub));
                Assert.Equal("the log", reader.ReadToEnd());
            }
        }

        [Fact(DisplayName = "LogAndLinkTests - DownloadFilteredLogsAsync_SendsTheFilter")]
        public async Task DownloadFilteredLogsAsync_SendsTheFilter()
        {
            using var stub = Stub("log");

            await Server(stub).DownloadFilteredLogsAsync(new EssServerLogFilter()
            {
                MessageTypes     = new List<string>() { "ERROR", "WARNING" },
                UserId           = "admin",
                After            = DateTimeOffset.FromUnixTimeMilliseconds(1000),
                Before           = DateTimeOffset.FromUnixTimeMilliseconds(2000),
                Tail             = 5,
                FileTypes        = new List<string>() { "APPLICATION" },
                ApplicationNames = new List<string>() { "Sample" },
                Contains         = "a b",
                IncludeDetails   = true
            }, TestContext.Current.CancellationToken);

            var sent = Sent(stub);

            Assert.StartsWith($"GET {_base}/logs/stream?", sent);
            Assert.Equal(new[] { "after=1000", "application=Sample", "before=2000", "contains=a%20b", "details=true", "filetype=APPLICATION", "msgtype=ERROR", "msgtype=WARNING", "tail=5", "user=admin" },
                sent.Substring(sent.IndexOf('?') + 1).Split('&').OrderBy(part => part, StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);
        }

        [Fact(DisplayName = "LogAndLinkTests - LinkMembersOfAGroupACubeAndTheServer_ReadTheLinks")]
        public async Task LinkMembersOfAGroupACubeAndTheServer_ReadTheLinks()
        {
            using var stub = Stub(@"{""links"":" + _links + "}");

            var server = Server(stub);
            var cube   = await CubeAsync(stub);
            var group  = await server.GetGroupAsync("g1", TestContext.Current.CancellationToken);

            Assert.Equal(2, (await group.GetMemberLinksAsync(TestContext.Current.CancellationToken)).Count);
            Assert.Equal($"GET {_base}/groups/g1/members", Sent(stub));

            Assert.Equal(2, (await cube.GetLockLinksAsync(TestContext.Current.CancellationToken)).Count);
            Assert.Equal($"GET {Cube}/locks", Sent(stub));

            Assert.Equal(2, (await server.GetPreferenceLinksAsync(TestContext.Current.CancellationToken)).Count);
            Assert.Equal($"GET {_base}/preferences", Sent(stub));
        }

        [Fact(DisplayName = "LogAndLinkTests - Members_WithABlankTypeOrATailBelowOne_ThrowAndSendNothing")]
        public async Task Members_WithABlankTypeOrATailBelowOne_ThrowAndSendNothing()
        {
            using var stub = Stub(_links);

            var server = Server(stub);
            var token  = TestContext.Current.CancellationToken;

            await Assert.ThrowsAsync<ArgumentException>(() => server.GetLogLinksAsync(" ", token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.DownloadLogFilesAsync(null, token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.DownloadLatestLogFileAsync(" ", token));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => server.DownloadFilteredLogsAsync(new EssServerLogFilter() { Tail = 0 }, token));

            Assert.Empty(stub.Requests);
        }

        [Fact(DisplayName = "LogAndLinkTests - Members_WhenRefusedOrCancelled_Throw")]
        public async Task Members_WhenRefusedOrCancelled_Throw()
        {
            using var stub = Create(( method, path ) => path.EndsWith("/Sample") || path.EndsWith("/Basic")
                ? null
                : path.EndsWith("/groups/g1")
                    ? (HttpStatusCode.OK, @"{""name"":""g1""}")
                    : (HttpStatusCode.BadRequest, @"{""errorMessage"":""Refused by the server""}"));
            using var cancelled = new CancellationTokenSource();

            var server      = Server(stub);
            var application = await ApplicationAsync(stub);
            var cube        = await CubeAsync(stub);
            var group       = await server.GetGroupAsync("g1", TestContext.Current.CancellationToken);

            Func<CancellationToken, Task>[] calls =
            {
                token => application.GetLogLinksAsync(token),
                token => application.DownloadLogFilesAsync(token),
                token => server.GetLogLinksAsync(cancellationToken: token),
                token => server.DownloadLogFilesAsync("platform", token),
                token => server.DownloadLatestLogFileAsync("platform", token),
                token => server.DownloadFilteredLogsAsync(null, token),
                token => server.GetPreferenceLinksAsync(token),
                token => cube.GetLockLinksAsync(token),
                token => group.GetMemberLinksAsync(token)
            };

            foreach ( var call in calls )
                Assert.Contains("Refused by the server", (await Assert.ThrowsAsync<Exception>(() => call(TestContext.Current.CancellationToken))).Message);

            cancelled.Cancel();

            foreach ( var call in calls )
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => call(cancelled.Token));
        }

        [Fact(DisplayName = "LogAndLinkTests - SynchronousMembers_DoNotDeadlockACallerWithASynchronizationContext")]
        public async Task SynchronousMembers_DoNotDeadlockACallerWithASynchronizationContext()
        {
            using var stub = Stub(@"{""links"":" + _links + "}");

            var server      = Server(stub);
            var application = await ApplicationAsync(stub);
            var cube        = await CubeAsync(stub);
            var group       = await server.GetGroupAsync("g1", TestContext.Current.CancellationToken);

            await BlockedContext.RunAsync(() =>
            {
                server.GetLogLinks();
                server.GetPreferenceLinks();
                server.DownloadLogFiles("platform").Dispose();
                server.DownloadLatestLogFile("platform").Dispose();
                server.DownloadFilteredLogs().Dispose();
                application.DownloadLogFiles().Dispose();
                cube.GetLockLinks();
                group.GetMemberLinks();
            });

            using var listed = Stub(_links);

            var other = await ApplicationAsync(listed);

            await BlockedContext.RunAsync(() => Assert.Equal(2, other.GetLogLinks().Count));
        }

        /// <summary>
        /// Returns a stub that gives the one answer to every request but those for the application, its cube and a group.
        /// </summary>
        private static LoopbackEssbaseStub Stub( string answer ) => Create(( method, path ) => path.EndsWith("/Sample") || path.EndsWith("/Basic")
            ? null
            : (HttpStatusCode.OK, path.EndsWith("/groups/g1") ? @"{""name"":""g1""}" : answer));
    }
}
