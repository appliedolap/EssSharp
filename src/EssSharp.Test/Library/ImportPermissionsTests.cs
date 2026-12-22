using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Xunit;

using static EssSharp.Test.Library.CubeOperationStub;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of importing the roles of users and groups in an application against a loopback stub that scripts the
    /// server's responses and keeps the requests it receives.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class ImportPermissionsTests
    {
        private const string _csv     = "u1,db_access\ng1,db_update,TRUE\nadmin,db_access\n";
        private const string _results = "admin,Error,\"User [admin] is not allowed to say \"\"yes\"\". \"\nu1,Info,Provisioned successfully\n4,Error,Insufficient number of values\n";

        [Fact(DisplayName = "ImportPermissionsTests - ImportPermissionsAsync_PostsTheCsv_AndReadsAResultForEachLine")]
        public async Task ImportPermissionsAsync_PostsTheCsv_AndReadsAResultForEachLine()
        {
            using var stub = Stub();

            var results = await (await ApplicationAsync(stub)).ImportPermissionsAsync(Csv(), TestContext.Current.CancellationToken);

            Assert.Equal($"POST {Application}/permissions", Sent(stub));
            Assert.Contains("Content-Type: application/octet-stream", stub.Requests.Last(), StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Accept: application/octet-stream", stub.Requests.Last(), StringComparison.OrdinalIgnoreCase);
            Assert.Equal(_csv, Body(stub));

            Assert.Equal(new[] { "admin", "u1", "4" }, results.Select(result => result.Id));
            Assert.Equal(new[] { false, true, false }, results.Select(result => result.Succeeded));
            Assert.Equal("User [admin] is not allowed to say \"yes\". ", results[0].Message);
            Assert.Equal("Provisioned successfully", results[1].Message);
        }

        [Fact(DisplayName = "ImportPermissionsTests - ImportPermissionsAsync_WithoutACsvOrRefusedOrCancelled_Throws")]
        public async Task ImportPermissionsAsync_WithoutACsvOrRefusedOrCancelled_Throws()
        {
            using var stub = Create(( method, path ) => path.EndsWith("/permissions")
                ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Application Sample does not exist""}")
                : null);
            using var cancelled = new CancellationTokenSource();

            cancelled.Cancel();

            var application = await ApplicationAsync(stub);
            var requests    = stub.Requests.Count;

            await Assert.ThrowsAsync<ArgumentNullException>(() => application.ImportPermissionsAsync(null, TestContext.Current.CancellationToken));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => application.ImportPermissionsAsync(Csv(), cancelled.Token));

            Assert.Equal(requests, stub.Requests.Count);

            var refused = await Assert.ThrowsAsync<Exception>(() => application.ImportPermissionsAsync(Csv(), TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to import permissions to application ""Sample"".", refused.Message);
            Assert.Contains("does not exist", refused.Message);
        }

        [Fact(DisplayName = "ImportPermissionsTests - ImportPermissions_DoesNotDeadlockACallerWithASynchronizationContext")]
        public async Task ImportPermissions_DoesNotDeadlockACallerWithASynchronizationContext()
        {
            using var stub = Stub();

            var application = await ApplicationAsync(stub);

            await BlockedContext.RunAsync(() => Assert.Equal(3, application.ImportPermissions(Csv()).Count));
        }

        /// <summary />
        private static Stream Csv() => new MemoryStream(Encoding.UTF8.GetBytes(_csv));

        /// <summary />
        private static LoopbackEssbaseStub Stub() => Create(( method, path ) => path.EndsWith("/permissions") ? (HttpStatusCode.OK, _results) : null);
    }
}
