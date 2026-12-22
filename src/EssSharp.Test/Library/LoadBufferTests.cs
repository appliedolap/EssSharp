using System;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using Newtonsoft.Json.Linq;
using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of the data load buffers and the data slices of an aggregate storage cube against a loopback stub that scripts the
    /// server's responses and keeps the requests it receives.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class LoadBufferTests
    {
        private const string _path = "/essbase/rest/v1/applications/Sample/databases/Basic/asodataload";

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact(DisplayName = "LoadBufferTests - GetLoadBuffersAsync_ReadsTheBuffers")]
        public async Task GetLoadBuffersAsync_ReadsTheBuffers()
        {
            var body = @"{""items"":[{""bufferId"":1,""duplicateAggregationMethod"":""ASSUME_EQUAL"",""loadBufferOptions"":""IGNORE_MISSING_AND_ZERO_VALUES"",""resourceUsage"":40},"
                     + @"{""bufferId"":2,""duplicateAggregationMethod"":""USE_LAST"",""loadBufferOptions"":""IGNORE_ZERO_VALUES"",""resourceUsage"":10}],""totalResults"":2}";

            using var stub = Stub(_ => (HttpStatusCode.OK, body));
            var cube = await CubeAsync(stub);

            var buffers = await cube.GetLoadBuffersAsync(Token);

            Assert.StartsWith($"GET {_path}/buffers HTTP", stub.Requests.Last());
            Assert.Equal(new long[] { 1, 2 }, buffers.Select(buffer => buffer.BufferId));
            Assert.Equal(EssLoadBufferDuplicates.AssumeEqual, buffers[0].Duplicates);
            Assert.Equal(EssLoadBufferIgnore.MissingAndZeroValues, buffers[0].Ignore);
            Assert.Equal(40, buffers[0].ResourceUsage);
            Assert.Equal(EssLoadBufferDuplicates.UseLast, buffers[1].Duplicates);
            Assert.Equal(EssLoadBufferIgnore.ZeroValues, buffers[1].Ignore);

            body = @"{""items"":[],""totalResults"":0}";
            Assert.Empty(await cube.GetLoadBuffersAsync(Token));
        }

        [Theory(DisplayName = "LoadBufferTests - CreateLoadBufferAsync_SendsTheBuffer")]
        [InlineData(EssLoadBufferDuplicates.Add, EssLoadBufferIgnore.None, 0, @"{""bufferId"":3,""duplicateAggregationMethod"":""ADD"",""loadBufferOptions"":""IGNORE_NONE""}")]
        [InlineData(EssLoadBufferDuplicates.AssumeEqual, EssLoadBufferIgnore.MissingValues, 40, @"{""bufferId"":3,""duplicateAggregationMethod"":""ASSUME_EQUAL"",""loadBufferOptions"":""IGNORE_MISSING_VALUES"",""resourceUsage"":40}")]
        [InlineData(EssLoadBufferDuplicates.UseLast, EssLoadBufferIgnore.ZeroValues, 100, @"{""bufferId"":3,""duplicateAggregationMethod"":""USE_LAST"",""loadBufferOptions"":""IGNORE_ZERO_VALUES"",""resourceUsage"":100}")]
        [InlineData(EssLoadBufferDuplicates.Add, EssLoadBufferIgnore.MissingAndZeroValues, 0, @"{""bufferId"":3,""duplicateAggregationMethod"":""ADD"",""loadBufferOptions"":""IGNORE_MISSING_AND_ZERO_VALUES""}")]
        public async Task CreateLoadBufferAsync_SendsTheBuffer( EssLoadBufferDuplicates duplicates, EssLoadBufferIgnore ignore, int usage, string body )
        {
            using var stub = Stub(_ => (HttpStatusCode.OK, ""));

            await (await CubeAsync(stub)).CreateLoadBufferAsync(3, duplicates, ignore, usage, Token);

            Assert.StartsWith($"POST {_path}/buffers HTTP", stub.Requests.Last());
            Assert.True(JToken.DeepEquals(JToken.Parse(body), JToken.Parse(Body(stub.Requests.Last()))), Body(stub.Requests.Last()));
        }

        [Fact(DisplayName = "LoadBufferTests - DestroyLoadBuffersAsync_SendsTheIds_AndAsksNothingWithoutAny")]
        public async Task DestroyLoadBuffersAsync_SendsTheIds_AndAsksNothingWithoutAny()
        {
            using var stub = Stub(_ => (HttpStatusCode.OK, ""));
            var cube = await CubeAsync(stub);

            await cube.DestroyLoadBuffersAsync(new long[] { 1, 2 }, Token);

            Assert.StartsWith($"DELETE {_path}/buffers HTTP", stub.Requests.Last());
            Assert.Equal(@"{""bufferIds"":[1,2]}", Body(stub.Requests.Last()));

            var sent = stub.Requests.Count;
            await cube.DestroyLoadBuffersAsync(Array.Empty<long>(), Token);

            Assert.Equal(sent, stub.Requests.Count);
        }

        [Theory(DisplayName = "LoadBufferTests - MergeDataSlicesAsync_SendsTheOption")]
        [InlineData(EssSliceMergeOption.All, @"{""mergeOption"":""ALL""}")]
        [InlineData(EssSliceMergeOption.Incremental, @"{""mergeOption"":""INCREMENTAL""}")]
        public async Task MergeDataSlicesAsync_SendsTheOption( EssSliceMergeOption option, string body )
        {
            using var stub = Stub(_ => (HttpStatusCode.OK, ""));

            await (await CubeAsync(stub)).MergeDataSlicesAsync(option, Token);

            Assert.StartsWith($"POST {_path}/actions/merge HTTP", stub.Requests.Last());
            Assert.Equal(body, Body(stub.Requests.Last()));
        }

        [Fact(DisplayName = "LoadBufferTests - BadArguments_Throw_AndAskTheServerForNothing")]
        public async Task BadArguments_Throw_AndAskTheServerForNothing()
        {
            using var stub = Stub(_ => (HttpStatusCode.OK, ""));
            var cube = await CubeAsync(stub);
            var sent = stub.Requests.Count;

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cube.CreateLoadBufferAsync(0, cancellationToken: Token));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cube.CreateLoadBufferAsync(1, resourceUsage: -1, cancellationToken: Token));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cube.CreateLoadBufferAsync(1, resourceUsage: 101, cancellationToken: Token));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cube.CreateLoadBufferAsync(1, (EssLoadBufferDuplicates)9, cancellationToken: Token));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cube.CreateLoadBufferAsync(1, ignore: (EssLoadBufferIgnore)9, cancellationToken: Token));
            await Assert.ThrowsAsync<ArgumentNullException>(() => cube.DestroyLoadBuffersAsync(null, Token));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cube.DestroyLoadBuffersAsync(new long[] { 1, 0 }, Token));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cube.MergeDataSlicesAsync((EssSliceMergeOption)9, Token));

            Assert.Equal(sent, stub.Requests.Count);
        }

        [Fact(DisplayName = "LoadBufferTests - ARefusal_ThrowsWithTheServersMessage")]
        public async Task ARefusal_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(_ => (HttpStatusCode.BadRequest, @"{""errorMessage"":""Refused by the server""}"));
            var cube = await CubeAsync(stub);

            var errors = new[]
            {
                (await Assert.ThrowsAsync<Exception>(() => cube.GetLoadBuffersAsync(Token)),                         @"Unable to get the load buffers of the cube ""Basic""."),
                (await Assert.ThrowsAsync<Exception>(() => cube.CreateLoadBufferAsync(1, cancellationToken: Token)), @"Unable to create the load buffer 1 in the cube ""Basic""."),
                (await Assert.ThrowsAsync<Exception>(() => cube.DestroyLoadBuffersAsync(new long[] { 1 }, Token)),   @"Unable to destroy load buffers of the cube ""Basic""."),
                (await Assert.ThrowsAsync<Exception>(() => cube.MergeDataSlicesAsync(EssSliceMergeOption.All, Token)), @"Unable to merge the data slices of the cube ""Basic"".")
            };

            Assert.All(errors, error =>
            {
                Assert.StartsWith(error.Item2, error.Item1.Message);
                Assert.Contains("Refused by the server", error.Item1.Message);
            });
        }

        [Fact(DisplayName = "LoadBufferTests - ACancelledRequest_ThrowsAsCancelled")]
        public async Task ACancelledRequest_ThrowsAsCancelled()
        {
            using var stub = Stub(_ => (HttpStatusCode.OK, ""));
            var cube = await CubeAsync(stub);
            var cancelled = new CancellationToken(canceled: true);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.GetLoadBuffersAsync(cancelled));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.CreateLoadBufferAsync(1, cancellationToken: cancelled));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.DestroyLoadBuffersAsync(new long[] { 1 }, cancelled));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.MergeDataSlicesAsync(EssSliceMergeOption.All, cancelled));
        }

        [Fact(DisplayName = "LoadBufferTests - SynchronousForms_DoNotDeadlockACallerOnAWindowsThread")]
        public async Task SynchronousForms_DoNotDeadlockACallerOnAWindowsThread()
        {
            using var stub = Stub(line => (HttpStatusCode.OK, line.StartsWith("GET") ? @"{""items"":[]}" : ""));
            var cube = await CubeAsync(stub);

            await BlockedContext.RunAsync(() =>
            {
                cube.CreateLoadBuffer(1);
                cube.GetLoadBuffers();
                cube.DestroyLoadBuffers(new long[] { 1 });
                cube.MergeDataSlices(EssSliceMergeOption.All);
            });
        }

        #region Helpers

        private static LoopbackEssbaseStub Stub( Func<string, (HttpStatusCode, string)> answer ) =>
            new LoopbackEssbaseStub()
            {
                ResponseProvider = line =>
                {
                    var path = line.Split(' ')[1];

                    if (path.EndsWith("/applications/Sample"))
                        return (HttpStatusCode.OK, @"{""name"":""Sample""}");

                    return path.EndsWith("/databases/Basic") ? (HttpStatusCode.OK, @"{""name"":""Basic""}") : answer(line);
                }
            };

        private static async Task<IEssCube> CubeAsync( LoopbackEssbaseStub stub ) =>
            await (await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", Token)).GetCubeAsync("Basic", Token);

        private static string Body( string request ) => request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);

        #endregion
    }
}
