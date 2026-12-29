using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Tests of exporting a cube's outline to XML, against a loopback stub. The export leaves its cube active on the server
    /// session, which then refuses to export any other cube until an outline request releases it, so the client has to make
    /// that request on the session that exported.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class OutlineExportTests
    {
        [Fact(DisplayName = "OutlineExportTests - ExportOutlineToXmlAsync_WhenAnotherSessionComesFree_ReleasesTheCubeOnTheSessionThatExported")]
        public async Task ExportOutlineToXmlAsync_WhenAnotherSessionComesFree_ReleasesTheCubeOnTheSessionThatExported()
        {
            // The first request opens the session the export runs on; the one made while it exports opens a second.
            using var stub = new LoopbackEssbaseStub(index => index switch
            {
                0 => new[] { @"JSESSIONID=Exporter; Path=/; HttpOnly" },
                4 => new[] { @"JSESSIONID=Bystander; Path=/; HttpOnly" },
                _ => Array.Empty<string>()
            });

            var server = new EssServer(stub.BasePath, "admin", "password");

            stub.ResponseProvider = requestLine =>
            {
                // While the export runs, another request opens a session and leaves it free.
                if ( requestLine.StartsWith("POST ") )
                    server.GetAboutAsync().GetAwaiter().GetResult();

                return Answer(requestLine);
            };

            var cube = await CubeAsync(server);

            // A grid request makes the session a grid session, which other requests pass over while another is free.
            await cube.GetDefaultGridAsync(cancellationToken: TestContext.Current.CancellationToken);

            using var outlineXml = await cube.ExportOutlineToXmlAsync(cancellationToken: TestContext.Current.CancellationToken);

            var release = Assert.Single(stub.Requests, request => request.StartsWith("GET /essbase/rest/v1/outline/Sample/Basic?"));

            Assert.Contains("limit=1", release);
            Assert.Contains("JSESSIONID=Exporter", release);

            // The session is free again afterwards, so the next grid request rides it.
            await cube.GetDefaultGridAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Contains("JSESSIONID=Exporter", stub.Requests.Last());
        }

        [Fact(DisplayName = "OutlineExportTests - ExportOutlineToXmlAsync_WhenTheReleaseFails_ReturnsTheOutlineAndDropsTheSession")]
        public async Task ExportOutlineToXmlAsync_WhenTheReleaseFails_ReturnsTheOutlineAndDropsTheSession()
        {
            using var stub = new LoopbackEssbaseStub(index => index is 0 ? new[] { @"JSESSIONID=Exporter; Path=/; HttpOnly" } : Array.Empty<string>())
            {
                ResponseProvider = requestLine => requestLine.StartsWith("GET /essbase/rest/v1/outline/")
                    ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""No.""}")
                    : Answer(requestLine)
            };

            var server = new EssServer(stub.BasePath, "admin", "password");
            var cube   = await CubeAsync(server);

            using var outlineXml = await cube.ExportOutlineToXmlAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal("<application/>", new StreamReader(outlineXml).ReadToEnd());

            // The session still has the cube active, so no later request rides it.
            await server.GetAboutAsync(TestContext.Current.CancellationToken);

            Assert.DoesNotContain("JSESSIONID=Exporter", stub.Requests.Last());
        }

        /// <summary>
        /// Returns the stub's answer to the given request, or null for its default.
        /// </summary>
        /// <param name="requestLine">The request line.</param>
        private static (HttpStatusCode, string)? Answer( string requestLine ) => requestLine.Split(' ') switch
        {
            [ "GET",  var path, .. ] when path.EndsWith("/applications/Sample")                 => (HttpStatusCode.OK, @"{""name"":""Sample""}"),
            [ "GET",  var path, .. ] when path.EndsWith("/applications/Sample/databases/Basic") => (HttpStatusCode.OK, @"{""name"":""Basic""}"),
            [ "POST", var path, .. ] when path.EndsWith("/outline/Sample/Basic/xml")            => (HttpStatusCode.OK, "<application/>"),
            _ => null
        };

        /// <summary>
        /// Returns Sample.Basic from the given server.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task<IEssCube> CubeAsync( EssServer server ) =>
            await server.GetApplicationAsync("Sample", TestContext.Current.CancellationToken).GetCubeAsync("Basic", TestContext.Current.CancellationToken);
    }
}
