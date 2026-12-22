using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using Newtonsoft.Json.Linq;
using Xunit;

using static EssSharp.Test.Library.CubeOperationStub;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of the sandbox dimension of a cube against a loopback stub that scripts the server's responses and keeps
    /// the requests it receives.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class SandboxTests
    {
        private const string _sandbox = Cube + "/sandbox";

        [Fact(DisplayName = "SandboxTests - GetSandboxAsync_ReadsTheCounts")]
        public async Task GetSandboxAsync_ReadsTheCounts()
        {
            using var stub = Stub();

            var sandbox = await (await CubeAsync(stub)).GetSandboxAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_sandbox}", Sent(stub));
            Assert.Equal(5, sandbox.Total);
            Assert.Equal(3, sandbox.Available);
            Assert.Equal(2, sandbox.Assigned);
        }

        [Theory(DisplayName = "SandboxTests - CreateAndAddAsync_PostTheSizeThatIsGiven")]
        [InlineData(false, null, _sandbox)]
        [InlineData(false, 3,    _sandbox)]
        [InlineData(true,  null, _sandbox + "/members")]
        [InlineData(true,  3,    _sandbox + "/members")]
        public async Task CreateAndAddAsync_PostTheSizeThatIsGiven( bool add, int? size, string path )
        {
            using var stub = Stub();

            var cube = await CubeAsync(stub);

            if ( add )
                await cube.AddSandboxMembersAsync(size, TestContext.Current.CancellationToken);
            else
                await cube.CreateSandboxAsync(size, TestContext.Current.CancellationToken);

            Assert.Equal($"POST {path}", Sent(stub));

            if ( size is null )
                Assert.Empty(Body(stub));
            else
                Assert.True(JToken.DeepEquals(new JObject { ["size"] = size }, JToken.Parse(Body(stub))), Body(stub));
        }

        [Fact(DisplayName = "SandboxTests - DeleteSandboxAsync_DeletesTheSandbox")]
        public async Task DeleteSandboxAsync_DeletesTheSandbox()
        {
            using var stub = Stub();

            await (await CubeAsync(stub)).DeleteSandboxAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"DELETE {_sandbox}", Sent(stub));
        }

        [Theory(DisplayName = "SandboxTests - CreateAndAddAsync_WithASizeBelowOne_ThrowAndSendNothing")]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task CreateAndAddAsync_WithASizeBelowOne_ThrowAndSendNothing( int size )
        {
            using var stub = Stub();

            var cube     = await CubeAsync(stub);
            var requests = stub.Requests.Count;

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cube.CreateSandboxAsync(size, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cube.AddSandboxMembersAsync(size, TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "SandboxTests - Members_WhenRefused_ThrowWithTheServersMessage")]
        public async Task Members_WhenRefused_ThrowWithTheServersMessage()
        {
            using var stub = Create(( method, path ) => path.Contains("/sandbox")
                ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Sandbox dimension already exist""}")
                : null);

            var cube  = await CubeAsync(stub);
            var token = TestContext.Current.CancellationToken;

            foreach ( var call in new Func<Task>[] { () => cube.GetSandboxAsync(token), () => cube.CreateSandboxAsync(3, token), () => cube.AddSandboxMembersAsync(3, token), () => cube.DeleteSandboxAsync(token) } )
            {
                var exception = await Assert.ThrowsAsync<Exception>(call);

                Assert.Contains(@"cube ""Basic""", exception.Message);
                Assert.Contains("Sandbox dimension already exist", exception.Message);
            }
        }

        [Fact(DisplayName = "SandboxTests - Members_WhenCancelled_ThrowTheCancellationUnwrapped")]
        public async Task Members_WhenCancelled_ThrowTheCancellationUnwrapped()
        {
            using var stub = Stub();
            using var cancelled = new CancellationTokenSource();

            cancelled.Cancel();

            var cube = await CubeAsync(stub);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.GetSandboxAsync(cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.CreateSandboxAsync(3, cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.AddSandboxMembersAsync(3, cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.DeleteSandboxAsync(cancelled.Token));
        }

        [Fact(DisplayName = "SandboxTests - SynchronousMembers_DoNotDeadlockACallerWithASynchronizationContext")]
        public async Task SynchronousMembers_DoNotDeadlockACallerWithASynchronizationContext()
        {
            using var stub = Stub();

            var cube = await CubeAsync(stub);

            await BlockedContext.RunAsync(() =>
            {
                Assert.Equal(5, cube.GetSandbox().Total);
                cube.CreateSandbox(3);
                cube.AddSandboxMembers();
                cube.DeleteSandbox();
            });

            Assert.Equal($"DELETE {_sandbox}", Sent(stub));
        }

        /// <summary>
        /// Returns a stub that answers every sandbox request.
        /// </summary>
        private static LoopbackEssbaseStub Stub() => Create(( method, path ) => path.Contains("/sandbox")
            ? (HttpStatusCode.OK, method == "GET" ? @"{""total"":5,""available"":3,""assigned"":2,""links"":[]}" : @"{""links"":[]}")
            : null);
    }
}
