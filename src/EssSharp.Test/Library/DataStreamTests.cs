using System;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of the streaming data load (<see cref="IEssDataLoadStream"/>) and the streaming dimension build
    /// (<see cref="IEssDimensionBuildStream"/>) against a loopback stub that scripts the server's responses and keeps the requests
    /// it receives.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class DataStreamTests
    {
        private const string _cubePath = "/essbase/rest/v1/applications/Sample/databases/Basic";

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        #region Data Load

        [Fact(DisplayName = "DataStreamTests - StartDataLoadStreamAsync_SendsTheRulesFileAndTheDelimiter")]
        public async Task StartDataLoadStreamAsync_SendsTheRulesFileAndTheDelimiter()
        {
            using var stub = Stub();
            var cube = await CubeAsync(stub);

            var stream = await cube.StartDataLoadStreamAsync("Data", ",", Token);

            Assert.StartsWith($"POST {_cubePath}/dataload HTTP", stub.Requests.Last());
            Assert.Equal(@"{""ruleFileName"":""Data"",""delimiter"":"",""}", Body(stub.Requests.Last()));
            Assert.Equal("123", stream.StreamId);
            Assert.Equal("123", stream.Name);
            Assert.Equal(EssType.DataLoadStream, stream.Type);
            Assert.Same(cube, stream.Cube);
            Assert.False(stream.IsEnded);

            await cube.StartDataLoadStreamAsync(cancellationToken: Token);

            Assert.Equal("{}", Body(stub.Requests.Last()));
        }

        [Fact(DisplayName = "DataStreamTests - DataLoadStream_SendsTheDataAsItIsAndEnds")]
        public async Task DataLoadStream_SendsTheDataAsItIsAndEnds()
        {
            using var stub = Stub();
            var stream = await (await CubeAsync(stub)).StartDataLoadStreamAsync(cancellationToken: Token);

            await stream.SendAsync("\"Jan\" \"Sales\" 1\nFeb,2", Token);

            Assert.StartsWith($"POST {_cubePath}/dataload/123 HTTP", stub.Requests.Last());
            Assert.Contains("Content-Type: text/", stub.Requests.Last());
            Assert.Equal("\"Jan\" \"Sales\" 1\nFeb,2", Body(stub.Requests.Last()));

            var status = await stream.EndAsync(Token);

            Assert.StartsWith($"DELETE {_cubePath}/dataload/123 HTTP", stub.Requests.Last());
            Assert.Equal("Data load completed with warnings. see file 'dataload_err.txt' for detail", status);
            Assert.True(stream.IsEnded);

            var sent = stub.Requests.Count;

            await Assert.ThrowsAsync<InvalidOperationException>(() => stream.SendAsync("more", Token));
            await Assert.ThrowsAsync<InvalidOperationException>(() => stream.EndAsync(Token));
            await Assert.ThrowsAsync<InvalidOperationException>(() => stream.AbortAsync(Token));
            Assert.Equal(sent, stub.Requests.Count);
        }

        [Fact(DisplayName = "DataStreamTests - Stream_KeepsItsSessionToItselfUntilItEnds")]
        public async Task Stream_KeepsItsSessionToItselfUntilItEnds()
        {
            using var stub = Stub();
            var cube = await CubeAsync(stub);

            // The connection holds the one session that reading the cube opened, and the stream takes it.
            var stream = await cube.StartDataLoadStreamAsync(cancellationToken: Token);
            var session = Cookie(stub.Requests.Last());

            Assert.Equal("JSESSIONID=session0", session);
            Assert.DoesNotContain("Authorization:", stub.Requests.Last());

            // A request made while the stream is open rides another session.
            await cube.Application.GetCubeAsync("Basic", Token);
            var other = stub.Requests.Count - 1;

            Assert.Contains("Authorization:", stub.Requests[other]);

            await stream.SendAsync("data", Token);
            Assert.Equal(session, Cookie(stub.Requests.Last()));

            await stream.EndAsync(Token);
            Assert.Equal(session, Cookie(stub.Requests.Last()));

            // The session is the connection's again: of two requests made at once, one rides it.
            var sent = stub.Requests.Count;
            stub.HoldResponsesUntilRequestCount = sent + 2;

            await Task.WhenAll(cube.Application.GetCubeAsync("Basic", Token), cube.Application.GetCubeAsync("Basic", Token));

            Assert.Equal(new[] { session, $"JSESSIONID=session{other}" }, stub.Requests.Skip(sent).Select(Cookie).OrderBy(cookie => cookie));
        }

        [Fact(DisplayName = "DataStreamTests - DataLoadStream_KeepsItsSessionAfterARefusedSend")]
        public async Task DataLoadStream_KeepsItsSessionAfterARefusedSend()
        {
            var refuse = false;
            using var stub = Stub(line => refuse && line.StartsWith("POST") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Data is empty""}") : null);
            var stream = await (await CubeAsync(stub)).StartDataLoadStreamAsync(cancellationToken: Token);

            refuse = true;
            var error = await Assert.ThrowsAsync<Exception>(() => stream.SendAsync(" ", Token));

            Assert.StartsWith(@"Unable to send data to the data load stream ""123"" of the cube ""Basic"".", error.Message);
            Assert.Contains("Data is empty", error.Message);
            Assert.False(stream.IsEnded);

            refuse = false;
            await stream.SendAsync("data", Token);

            Assert.Equal("JSESSIONID=session0", Cookie(stub.Requests.Last()));
        }

        [Fact(DisplayName = "DataStreamTests - DataLoadStream_IsOverWhenTheServerRefusesToEndIt")]
        public async Task DataLoadStream_IsOverWhenTheServerRefusesToEndIt()
        {
            using var stub = Stub(line => line.StartsWith("DELETE") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Cannot end dataload. Unknown item""}") : null);
            var stream = await (await CubeAsync(stub)).StartDataLoadStreamAsync(cancellationToken: Token);

            var error = await Assert.ThrowsAsync<Exception>(() => stream.EndAsync(Token));

            Assert.Contains("Unknown item", error.Message);
            Assert.True(stream.IsEnded);
        }

        [Fact(DisplayName = "DataStreamTests - DataLoadStream_StaysOpenWhenEndingItFailsAndIsNotRefused")]
        public async Task DataLoadStream_StaysOpenWhenEndingItFailsAndIsNotRefused()
        {
            using var stub = Stub(line => line.StartsWith("DELETE") ? (HttpStatusCode.ServiceUnavailable, "{}") : null);
            var stream = await (await CubeAsync(stub)).StartDataLoadStreamAsync(cancellationToken: Token);

            await Assert.ThrowsAsync<Exception>(() => stream.EndAsync(Token));

            Assert.False(stream.IsEnded);
        }

        [Fact(DisplayName = "DataStreamTests - AbortAsync_SignsOutOfTheSessionOfTheStream")]
        public async Task AbortAsync_SignsOutOfTheSessionOfTheStream()
        {
            using var stub = Stub();
            var cube = await CubeAsync(stub);
            var stream = await cube.StartDataLoadStreamAsync(cancellationToken: Token);

            await stream.AbortAsync(Token);

            Assert.StartsWith("DELETE /essbase/rest/v1/session HTTP", stub.Requests.Last());
            Assert.Equal("JSESSIONID=session0", Cookie(stub.Requests.Last()));
            Assert.True(stream.IsEnded);

            // The session that was signed out of is not used again.
            await cube.Application.GetCubeAsync("Basic", Token);

            Assert.Contains("Authorization:", stub.Requests.Last());
        }

        [Fact(DisplayName = "DataStreamTests - Stream_LeavesASessionThatHasCrossedIntoTheGridToTheGrid")]
        public async Task Stream_LeavesASessionThatHasCrossedIntoTheGridToTheGrid()
        {
            using var stub = Stub();
            var cube = await CubeAsync(stub);

            // The one session that the connection holds crosses into the grid. The stub's answer is not a grid, which does not matter here.
            await Record.ExceptionAsync(() => cube.GetDefaultGridAsync(cancellationToken: Token));
            Assert.Contains("/grid", stub.Requests.Last());
            Assert.Equal("JSESSIONID=session0", Cookie(stub.Requests.Last()));

            await cube.StartDataLoadStreamAsync(cancellationToken: Token);

            Assert.Contains("Authorization:", stub.Requests.Last());
        }

        [Theory(DisplayName = "DataStreamTests - AStartCancelledWhileTheServerStartsTheStream_ReturnsTheStream_AndEndsNothing")]
        [InlineData(false)]
        [InlineData(true)]
        public async Task AStartCancelledWhileTheServerStartsTheStream_ReturnsTheStream_AndEndsNothing( bool build )
        {
            using var cancelled = CancellationTokenSource.CreateLinkedTokenSource(Token);
            using var stub = Stub(line =>
            {
                if (line.StartsWith("POST"))
                    cancelled.Cancel();

                return null;
            });
            var cube = await CubeAsync(stub);

            IEssStream stream = build
                ? await cube.StartDimensionBuildStreamAsync(cancellationToken: cancelled.Token)
                : await cube.StartDataLoadStreamAsync(cancellationToken: cancelled.Token);

            // Ending a stream would restructure or load the cube, so that is left to the caller.
            Assert.False(stream.IsEnded);
            Assert.StartsWith("POST", stub.Requests.Last());
        }

        #endregion

        #region Dimension Build

        [Theory(DisplayName = "DataStreamTests - StartDimensionBuildStreamAsync_SendsTheRestructureOption")]
        [InlineData(null, "{}")]
        [InlineData(EssRestructureOption.PRESERVE_ALL_DATA, @"{""restructureOption"":""PRESERVE_ALL_DATA""}")]
        [InlineData(EssRestructureOption.PRESERVE_NO_DATA, @"{""restructureOption"":""PRESERVE_NO_DATA""}")]
        [InlineData(EssRestructureOption.PRESERVE_LEAFLEVEL_DATA, @"{""restructureOption"":""PRESERVE_LEAFLEVEL_DATA""}")]
        [InlineData(EssRestructureOption.PRESERVE_INPUT_DATA, @"{""restructureOption"":""PRESERVE_INPUT_DATA""}")]
        public async Task StartDimensionBuildStreamAsync_SendsTheRestructureOption( EssRestructureOption? option, string body )
        {
            using var stub = Stub();

            var stream = await (await CubeAsync(stub)).StartDimensionBuildStreamAsync(option, Token);

            Assert.StartsWith($"POST {_cubePath}/dimbuild HTTP", stub.Requests.Last());
            Assert.Equal(body, Body(stub.Requests.Last()));
            Assert.Equal("123", stream.StreamId);
            Assert.Equal(EssType.DimensionBuildStream, stream.Type);
            Assert.Null(stream.RuleFileName);
        }

        [Fact(DisplayName = "DataStreamTests - DimensionBuildStream_BuildsARulesFileAndEnds")]
        public async Task DimensionBuildStream_BuildsARulesFileAndEnds()
        {
            using var stub = Stub();
            var stream = await (await CubeAsync(stub)).StartDimensionBuildStreamAsync(cancellationToken: Token);

            await stream.StartRuleBuildAsync("Market", Token);

            Assert.StartsWith($"POST {_cubePath}/dimbuild/123/Market HTTP", stub.Requests.Last());
            Assert.Equal("Market", stream.RuleFileName);

            await stream.SendAsync("East,New York", Token);

            Assert.StartsWith($"POST {_cubePath}/dimbuild/123 HTTP", stub.Requests.Last());
            Assert.Equal("East,New York", Body(stub.Requests.Last()));

            Assert.Equal("Dimension build completed successfully", await stream.EndRuleBuildAsync(Token));
            Assert.StartsWith($"DELETE {_cubePath}/dimbuild/123/Market HTTP", stub.Requests.Last());
            Assert.Null(stream.RuleFileName);

            await Assert.ThrowsAsync<InvalidOperationException>(() => stream.EndRuleBuildAsync(Token));

            Assert.Equal("Cube restructure completed successfully", await stream.EndAsync(Token));
            Assert.StartsWith($"DELETE {_cubePath}/dimbuild/123 HTTP", stub.Requests.Last());
            Assert.True(stream.IsEnded);

            await Assert.ThrowsAsync<InvalidOperationException>(() => stream.StartRuleBuildAsync("Market", Token));
            await Assert.ThrowsAsync<InvalidOperationException>(() => stream.SendAsync("more", Token));
        }

        [Fact(DisplayName = "DataStreamTests - DimensionBuildStream_ThrowsTheFailureThatASuccessfulAnswerReports")]
        public async Task DimensionBuildStream_ThrowsTheFailureThatASuccessfulAnswerReports()
        {
            using var stub = Stub(line => line.StartsWith("DELETE") ? (HttpStatusCode.OK, @"{""status"":""Cube restructure failed with message: Cannot end incremental build.""}") : null);
            var stream = await (await CubeAsync(stub)).StartDimensionBuildStreamAsync(cancellationToken: Token);
            await stream.StartRuleBuildAsync("Market", Token);

            var build = await Assert.ThrowsAsync<Exception>(() => stream.EndRuleBuildAsync(Token));
            var end   = await Assert.ThrowsAsync<Exception>(() => stream.EndAsync(Token));

            Assert.Contains("Cube restructure failed", build.Message);
            Assert.Contains("Cube restructure failed", end.Message);
            Assert.Null(stream.RuleFileName);
            Assert.True(stream.IsEnded);
        }

        [Fact(DisplayName = "DataStreamTests - DimensionBuildStream_StaysOpenWhenTheServerRefuses")]
        public async Task DimensionBuildStream_StaysOpenWhenTheServerRefuses()
        {
            var status = HttpStatusCode.OK;
            using var stub = Stub(line => status is not HttpStatusCode.OK ? (status, @"{""errorMessage"":""refused""}") : null);
            var stream = await (await CubeAsync(stub)).StartDimensionBuildStreamAsync(cancellationToken: Token);

            status = HttpStatusCode.BadRequest;

            await Assert.ThrowsAsync<Exception>(() => stream.StartRuleBuildAsync("Missing", Token));
            Assert.Null(stream.RuleFileName);
            await Assert.ThrowsAsync<Exception>(() => stream.EndAsync(Token));
            Assert.False(stream.IsEnded);

            // Without an answer to a start, the build may be running, so it can still be ended by name.
            status = HttpStatusCode.ServiceUnavailable;

            await Assert.ThrowsAsync<Exception>(() => stream.StartRuleBuildAsync("Market", Token));
            Assert.Equal("Market", stream.RuleFileName);

            status = HttpStatusCode.OK;
            await stream.EndRuleBuildAsync(Token);

            Assert.StartsWith($"DELETE {_cubePath}/dimbuild/123/Market HTTP", stub.Requests.Last());
            Assert.Equal("JSESSIONID=session0", Cookie(stub.Requests.Last()));
        }

        [Fact(DisplayName = "DataStreamTests - DimensionBuildStream_IsOverWhenTheServerNoLongerHasIt")]
        public async Task DimensionBuildStream_IsOverWhenTheServerNoLongerHasIt()
        {
            using var stub = Stub(line => line.StartsWith("DELETE") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Stream id does not exist""}") : null);
            var stream = await (await CubeAsync(stub)).StartDimensionBuildStreamAsync(cancellationToken: Token);

            var error = await Assert.ThrowsAsync<Exception>(() => stream.EndAsync(Token));

            Assert.Contains("Stream id does not exist", error.Message);
            Assert.True(stream.IsEnded);
            Assert.Null(stream.RuleFileName);
            await Assert.ThrowsAsync<InvalidOperationException>(() => stream.EndAsync(Token));
        }

        #endregion

        #region Guards, Refusals, Cancellation and Synchronous Forms

        [Fact(DisplayName = "DataStreamTests - BadArguments_Throw_AndAskTheServerForNothing")]
        public async Task BadArguments_Throw_AndAskTheServerForNothing()
        {
            using var stub = Stub();
            var cube  = await CubeAsync(stub);
            var load  = await cube.StartDataLoadStreamAsync(cancellationToken: Token);
            var build = await cube.StartDimensionBuildStreamAsync(cancellationToken: Token);
            var sent  = stub.Requests.Count;

            await Assert.ThrowsAsync<ArgumentException>(() => cube.StartDataLoadStreamAsync(" ", cancellationToken: Token));
            await Assert.ThrowsAsync<ArgumentException>(() => cube.StartDataLoadStreamAsync(delimiter: "", cancellationToken: Token));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cube.StartDimensionBuildStreamAsync((EssRestructureOption)99, Token));
            await Assert.ThrowsAsync<ArgumentException>(() => load.SendAsync("", Token));
            await Assert.ThrowsAsync<ArgumentException>(() => load.SendAsync(null, Token));
            await Assert.ThrowsAsync<ArgumentException>(() => build.StartRuleBuildAsync(" ", Token));

            Assert.Equal(sent, stub.Requests.Count);
        }

        [Fact(DisplayName = "DataStreamTests - Start_ThrowsWithTheServersMessage")]
        public async Task Start_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(line => line.StartsWith("POST") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Rule file 'No' does not exist""}") : null);
            var cube = await CubeAsync(stub);

            var load  = await Assert.ThrowsAsync<Exception>(() => cube.StartDataLoadStreamAsync("No", cancellationToken: Token));
            var build = await Assert.ThrowsAsync<Exception>(() => cube.StartDimensionBuildStreamAsync(cancellationToken: Token));

            Assert.StartsWith(@"Unable to start a data load stream of the cube ""Basic"".", load.Message);
            Assert.Contains("Rule file 'No' does not exist", load.Message);
            Assert.StartsWith(@"Unable to start a dimension build stream of the cube ""Basic"".", build.Message);
        }

        [Fact(DisplayName = "DataStreamTests - ACancelledRequest_ThrowsAsCancelled")]
        public async Task ACancelledRequest_ThrowsAsCancelled()
        {
            using var stub = Stub();
            var cube  = await CubeAsync(stub);
            var load  = await cube.StartDataLoadStreamAsync(cancellationToken: Token);
            var build = await cube.StartDimensionBuildStreamAsync(cancellationToken: Token);

            var cancelled = new CancellationToken(canceled: true);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.StartDataLoadStreamAsync(cancellationToken: cancelled));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.StartDimensionBuildStreamAsync(cancellationToken: cancelled));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => load.SendAsync("data", cancelled));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => load.EndAsync(cancelled));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => load.AbortAsync(cancelled));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => build.StartRuleBuildAsync("Market", cancelled));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => build.EndAsync(cancelled));
            Assert.False(load.IsEnded);
            Assert.False(build.IsEnded);
        }

        [Fact(DisplayName = "DataStreamTests - SynchronousForms_DoNotDeadlockACallerOnAWindowsThread")]
        public async Task SynchronousForms_DoNotDeadlockACallerOnAWindowsThread()
        {
            using var stub = Stub();
            var cube = await CubeAsync(stub);

            await BlockedContext.RunAsync(() =>
            {
                var load = cube.StartDataLoadStream("Data");
                load.Send("data");
                load.End();
                cube.StartDataLoadStream().Abort();

                var build = cube.StartDimensionBuildStream();
                build.StartRuleBuild("Market");
                build.Send("data");
                build.EndRuleBuild();
                build.End();
            });
        }

        #endregion

        #region Helpers

        /// <summary>
        /// A stub that gives a session to each request that signs in, and answers the requests of the streams.
        /// </summary>
        /// <param name="answer">The answer to a request after the cube has been read, or null for the usual one.</param>
        private static LoopbackEssbaseStub Stub( Func<string, (HttpStatusCode, string)?> answer = null )
        {
            LoopbackEssbaseStub stub = null;

            stub = new LoopbackEssbaseStub(index => stub.Requests[index].Contains("Authorization:") ? new[] { $"JSESSIONID=session{index}; Path=/" } : Array.Empty<string>())
            {
                ResponseProvider = line =>
                {
                    var (method, path) = (line.Split(' ')[0], line.Split(' ')[1]);

                    if (method == "GET")
                        return (HttpStatusCode.OK, path.EndsWith("/Sample") ? @"{""name"":""Sample""}" : @"{""name"":""Basic""}");

                    if (answer?.Invoke(line) is { } scripted)
                        return scripted;

                    if (path.EndsWith("/session"))
                        return (HttpStatusCode.OK, "");

                    if (method == "POST")
                        return (HttpStatusCode.OK, path.EndsWith("/dataload") || path.EndsWith("/dimbuild") ? @"{""streamId"":""123""}" : "{}");

                    var status = path.Contains("/dataload/") ? "Data load completed with warnings. see file 'dataload_err.txt' for detail" :
                        path.EndsWith("/123") ? "Cube restructure completed successfully" : "Dimension build completed successfully";

                    return (HttpStatusCode.OK, $@"{{""status"":""{status}""}}");
                }
            };

            return stub;
        }

        private static async Task<IEssCube> CubeAsync( LoopbackEssbaseStub stub ) =>
            await (await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", Token)).GetCubeAsync("Basic", Token);

        private static string Body( string request ) => request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);

        private static string Cookie( string request ) =>
            request.Split(new[] { "\r\n" }, StringSplitOptions.None)
                .FirstOrDefault(line => line.StartsWith("Cookie:", StringComparison.OrdinalIgnoreCase))?.Substring("Cookie:".Length).Trim();

        #endregion
    }
}
