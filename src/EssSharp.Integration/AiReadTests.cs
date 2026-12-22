using System;
using System.Threading.Tasks;

using EssSharp.Integration.Setup;

using Newtonsoft.Json.Linq;
using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// Tests collection definition with <see cref="CollectionPriorityAttribute" /> for <see cref="TestCollectionOrderer" />
    /// </summary>
    [CollectionDefinition(nameof(AiReadTests), DisableParallelization = true), CollectionPriority(37)]
    public class AiReadTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// The AI members that only read, against Essbase. They change nothing, so they use Sample.Basic, and they are skipped on a server
    /// that does not report AI as enabled. <see cref="AiWriteTests" /> has the members that change something.
    /// </summary>
    [Collection(nameof(AiReadTests)), Trait("type", "execute")]
    public class AiReadTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public AiReadTests( ITestOutputHelper output ) : base(output) { }

        [Fact(DisplayName = @"AiReadTests - 01 - Essbase_AiStateOfTheServerAndAnApplication_CanBeRead"), Priority(01)]
        public async Task Essbase_AiStateOfTheServerAndAnApplication_CanBeRead()
        {
            var server = await GetAiServerAsync();

            var index = JObject.Parse(await server.GetAiVectorIndexAsync(TestContext.Current.CancellationToken));

            Assert.NotNull(index["status_code"]);

            // The server answers a name alone, or nothing at all.
            var application = await server.GetApplicationAsync(@"Sample", TestContext.Current.CancellationToken);
            var connection  = await application.GetAiConnectionNameAsync(TestContext.Current.CancellationToken);

            if ( connection is not null )
            {
                Assert.NotEmpty(connection);
                Assert.DoesNotContain(@"""", connection);
            }
        }

        [Fact(DisplayName = @"AiReadTests - 02 - Essbase_AiStateOfACube_CanBeRead"), Priority(02)]
        public async Task Essbase_AiStateOfACube_CanBeRead()
        {
            var server = await GetAiServerAsync();
            var cube   = await server.GetApplicationAsync(@"Sample", TestContext.Current.CancellationToken).GetCubeAsync(@"Basic", TestContext.Current.CancellationToken);

            // The time is null for a cube whose outline has not been vectorized.
            if ( await cube.GetOutlineVectorizationDateAsync(TestContext.Current.CancellationToken) is { } vectorized )
            {
                Assert.Equal(DateTimeKind.Utc, vectorized.Kind);
                Assert.InRange(vectorized, new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc), DateTime.UtcNow.AddDays(1));
            }

            JObject.Parse(await cube.GetAiCalcConversationsAsync(TestContext.Current.CancellationToken));

            // An ID that the server does not have is answered with an empty object rather than an error.
            Assert.Empty(JObject.Parse(await cube.GetAiCalcConversationAsync(@"esssharp_c17_none", TestContext.Current.CancellationToken)));
        }

        [Fact(DisplayName = @"AiReadTests - 03 - Essbase_NearestNeighbourSearch_WithAResponseParameterItDoesNotKnow_IsRefused"), Priority(03)]
        public async Task Essbase_NearestNeighbourSearch_WithAResponseParameterItDoesNotKnow_IsRefused()
        {
            var server = await GetAiServerAsync();
            var cube   = await server.GetApplicationAsync(@"Sample", TestContext.Current.CancellationToken).GetCubeAsync(@"Basic", TestContext.Current.CancellationToken);

            var exception = await Assert.ThrowsAsync<Exception>(() => cube.SearchNearestNeighborsAsync(new(), @"esssharp_c17_none", cancellationToken: TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to run a nearest neighbour search on cube ""Basic"".", exception.Message);
            Assert.Contains(@"Invalid responseParam: esssharp_c17_none", exception.Message);
        }

        /// <summary>
        /// Returns the server, or skips the test when the server does not report AI as enabled.
        /// </summary>
        private async Task<IEssServer> GetAiServerAsync()
        {
            var server = GetEssServer();

            Assert.SkipUnless(await server.SupportsAsync(EssFeature.AI, TestContext.Current.CancellationToken), "The server does not report AI as enabled.");

            return server;
        }
    }
}
