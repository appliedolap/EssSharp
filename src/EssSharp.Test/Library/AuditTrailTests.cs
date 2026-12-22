using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using Xunit;

using static EssSharp.Test.Library.CubeOperationStub;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of the audit trail of a cube against a loopback stub that scripts the server's responses and keeps the
    /// requests it receives.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class AuditTrailTests
    {
        private const string _data = Cube + "/audittrail/data";
        private const string _csv  = "Number of Dimensions,Operation Type,User,Time,Members,Scenario,Old Value,New Value,Display Text,Cell Note \n";

        [Theory(DisplayName = "AuditTrailTests - GetAuditDataAsync_ReturnsTheCsvTheServerAnswers")]
        [InlineData(null, _data)]
        [InlineData(5L,   _data + "?fetchCount=5")]
        public async Task GetAuditDataAsync_ReturnsTheCsvTheServerAnswers( long? fetchCount, string path )
        {
            using var stub = Stub();

            var csv = await (await CubeAsync(stub)).GetAuditDataAsync(fetchCount, TestContext.Current.CancellationToken);

            Assert.Equal($"GET {path}", Sent(stub));
            Assert.Equal(_csv, csv);
        }

        [Fact(DisplayName = "AuditTrailTests - PurgeAuditDataAsync_SendsTheTimeInMilliseconds")]
        public async Task PurgeAuditDataAsync_SendsTheTimeInMilliseconds()
        {
            using var stub = Stub();

            await (await CubeAsync(stub)).PurgeAuditDataAsync(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.FromHours(2)), TestContext.Current.CancellationToken);

            Assert.Equal($"DELETE {_data}?olderthan=1767315845000", Sent(stub));
        }

        [Fact(DisplayName = "AuditTrailTests - GetAuditDataAsync_WithACountBelowOne_ThrowsAndSendsNothing")]
        public async Task GetAuditDataAsync_WithACountBelowOne_ThrowsAndSendsNothing()
        {
            using var stub = Stub();

            var cube     = await CubeAsync(stub);
            var requests = stub.Requests.Count;

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cube.GetAuditDataAsync(0, TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "AuditTrailTests - Members_WhenRefusedOrCancelled_Throw")]
        public async Task Members_WhenRefusedOrCancelled_Throw()
        {
            using var stub = Create(( method, path ) => path.Contains("/audittrail/")
                ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Database \""Basic\"" does not exist.""}")
                : null);
            using var cancelled = new CancellationTokenSource();

            cancelled.Cancel();

            var cube  = await CubeAsync(stub);
            var token = TestContext.Current.CancellationToken;

            foreach ( var call in new Func<Task>[] { () => cube.GetAuditDataAsync(cancellationToken: token), () => cube.PurgeAuditDataAsync(DateTimeOffset.UtcNow, token) } )
                Assert.Contains("does not exist", (await Assert.ThrowsAsync<Exception>(call)).Message);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.GetAuditDataAsync(cancellationToken: cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.PurgeAuditDataAsync(DateTimeOffset.UtcNow, cancelled.Token));
        }

        [Fact(DisplayName = "AuditTrailTests - SynchronousMembers_DoNotDeadlockACallerWithASynchronizationContext")]
        public async Task SynchronousMembers_DoNotDeadlockACallerWithASynchronizationContext()
        {
            using var stub = Stub();

            var cube = await CubeAsync(stub);

            await BlockedContext.RunAsync(() =>
            {
                Assert.Equal(_csv, cube.GetAuditData());
                cube.PurgeAuditData(DateTimeOffset.UtcNow);
            });
        }

        /// <summary>
        /// Returns a stub that answers the audit trail with a row of headings.
        /// </summary>
        private static LoopbackEssbaseStub Stub() => Create(( method, path ) => path.Contains("/audittrail/")
            ? method == "GET" ? (HttpStatusCode.OK, _csv) : (HttpStatusCode.NoContent, string.Empty)
            : null);
    }
}
