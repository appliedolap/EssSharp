using System;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using Xunit;

using static EssSharp.Test.Library.CubeOperationStub;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of counting a member's descendants, getting a cube's pivot dimension and reading the data format of a
    /// workbook against a loopback stub that scripts the server's responses and keeps the requests it receives.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class OutlineAndWorkbookTests
    {
        private const string _base = "/essbase/rest/v1";

        [Fact(DisplayName = "OutlineAndWorkbookTests - GetDescendantsCountAsync_ReadsTheNumberTheServerAnswersInText")]
        public async Task GetDescendantsCountAsync_ReadsTheNumberTheServerAnswersInText()
        {
            using var stub = Stub();

            var member = await (await CubeAsync(stub)).GetMemberAsync("New York", cancellationToken: TestContext.Current.CancellationToken);

            stub.ContentType = "text/plain";

            Assert.Equal(24, await member.GetDescendantsCountAsync(TestContext.Current.CancellationToken));
            Assert.Equal($"GET {_base}/outline/Sample/Basic/descendantsCount/%5BEast%5D.%5BNew%20York%5D", Sent(stub), StringComparer.OrdinalIgnoreCase);
        }

        [Theory(DisplayName = "OutlineAndWorkbookTests - GetPivotDimensionAsync_ReadsTheName_AsTextOrAsAJsonString")]
        [InlineData("Measures")]
        [InlineData("\"Measures\"")]
        public async Task GetPivotDimensionAsync_ReadsTheName_AsTextOrAsAJsonString( string answer )
        {
            using var stub = Stub(pivot: answer);

            var cube = await CubeAsync(stub);

            stub.ContentType = "text/plain";

            Assert.Equal("Measures", await cube.GetPivotDimensionAsync(TestContext.Current.CancellationToken));
            Assert.Equal($"GET {_base}/outline/Sample/Basic/pivotDimension", Sent(stub));
        }

        [Fact(DisplayName = "OutlineAndWorkbookTests - GetWorkbookDataFormatAsync_ReadsTheFormat")]
        public async Task GetWorkbookDataFormatAsync_ReadsTheFormat()
        {
            using var stub = Stub();

            var file = await Server(stub).GetFileAsync("/shared/W.xlsx", TestContext.Current.CancellationToken);

            var format = await file.GetWorkbookDataFormatAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_base}/excel/utils/dataformat?path=%2Fshared%2FW.xlsx", Sent(stub), StringComparer.OrdinalIgnoreCase);
            Assert.Equal("unstructured", format.DataFormat);
            Assert.Equal("App", format.ApplicationName);
            Assert.Equal("Cube", format.CubeName);
            Assert.Equal(new[] { "Sheet1", "Sheet2" }, format.SheetNames);
        }

        [Fact(DisplayName = "OutlineAndWorkbookTests - Members_WhenRefusedOrCancelled_Throw")]
        public async Task Members_WhenRefusedOrCancelled_Throw()
        {
            using var stub      = Stub(refuse: true);
            using var cancelled = new CancellationTokenSource();

            var cube   = await CubeAsync(stub);
            var member = await cube.GetMemberAsync("New York", cancellationToken: TestContext.Current.CancellationToken);
            var file   = await Server(stub).GetFileAsync("/shared/W.xlsx", TestContext.Current.CancellationToken);

            Func<CancellationToken, Task>[] calls =
            {
                token => member.GetDescendantsCountAsync(token),
                token => cube.GetPivotDimensionAsync(token),
                token => file.GetWorkbookDataFormatAsync(token)
            };

            foreach ( var call in calls )
                Assert.Contains("Refused by the server", (await Assert.ThrowsAsync<Exception>(() => call(TestContext.Current.CancellationToken))).Message);

            cancelled.Cancel();

            foreach ( var call in calls )
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => call(cancelled.Token));
        }

        [Fact(DisplayName = "OutlineAndWorkbookTests - SynchronousMembers_DoNotDeadlockACallerWithASynchronizationContext")]
        public async Task SynchronousMembers_DoNotDeadlockACallerWithASynchronizationContext()
        {
            using var stub = Stub();

            var cube   = await CubeAsync(stub);
            var member = await cube.GetMemberAsync("New York", cancellationToken: TestContext.Current.CancellationToken);
            var file   = await Server(stub).GetFileAsync("/shared/W.xlsx", TestContext.Current.CancellationToken);

            await BlockedContext.RunAsync(() =>
            {
                Assert.Equal(24, member.GetDescendantsCount());
                Assert.NotNull(cube.GetPivotDimension());
                Assert.NotNull(file.GetWorkbookDataFormat());
            });
        }

        /// <summary>
        /// Returns a stub with a member and a file, which answers the three reads of this class or refuses them.
        /// </summary>
        private static LoopbackEssbaseStub Stub( bool refuse = false, string pivot = "Measures" ) => Create(( method, path ) =>
        {
            var read = path.Contains("/descendantsCount/") ? "24"
                     : path.EndsWith("/pivotDimension")     ? pivot
                     : path.Contains("/dataformat?")        ? @"{""dataFormat"":""unstructured"",""appName"":""App"",""cubeName"":""Cube"",""sheetNames"":[""Sheet1"",""Sheet2""]}"
                     : null;

            if ( read is not null )
                return refuse ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Refused by the server""}") : (HttpStatusCode.OK, read);

            return path.Contains("/outline/")  ? (HttpStatusCode.OK, @"{""name"":""New York"",""uniqueName"":""[East].[New York]""}")
                 : path.EndsWith("/files/") || path.Contains("/files/shared") ? (HttpStatusCode.OK, @"{""items"":[{""name"":""W.xlsx"",""fullPath"":""/shared/W.xlsx"",""type"":""file""}]}")
                 : null;
        });
    }
}
