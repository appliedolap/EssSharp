using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// The loopback stub that the tests of the operations on a server, an application and a cube share: it answers for the
    /// application Sample and its cube Basic, and leaves every other request to the test.
    /// </summary>
    internal static class CubeOperationStub
    {
        /// <summary>
        /// The path of the application, after the base path.
        /// </summary>
        public const string Application = "/essbase/rest/v1/applications/Sample";

        /// <summary>
        /// The path of the cube, after the base path.
        /// </summary>
        public const string Cube = "/essbase/rest/v1/applications/Sample/databases/Basic";

        /// <summary>
        /// Returns a stub that answers as the given function says, given the HTTP method and the path (with any query) of a
        /// request, and a request that it gives no answer for with a 404.
        /// </summary>
        /// <param name="answer">The status code and body to answer with, or null for none.</param>
        public static LoopbackEssbaseStub Create( Func<string, string, (HttpStatusCode StatusCode, string Body)?> answer = null ) => new LoopbackEssbaseStub()
        {
            ResponseProvider = requestLine =>
            {
                var parts = requestLine.Split(' ');

                return answer?.Invoke(parts[0], parts[1])
                    ?? (parts[0], parts[1]) switch
                    {
                        ("GET", Application) => (HttpStatusCode.OK, @"{""name"":""Sample""}"),
                        ("GET", Cube)        => (HttpStatusCode.OK, @"{""name"":""Basic""}"),
                        _                    => (HttpStatusCode.NotFound, @"{""message"":""Not Found""}")
                    };
            }
        };

        /// <summary />
        public static EssServer Server( LoopbackEssbaseStub stub ) => new EssServer(stub.BasePath, "admin", "password");

        /// <summary />
        public static Task<IEssApplication> ApplicationAsync( LoopbackEssbaseStub stub ) =>
            Server(stub).GetApplicationAsync("Sample", TestContext.Current.CancellationToken);

        /// <summary />
        public static async Task<IEssCube> CubeAsync( LoopbackEssbaseStub stub ) =>
            await (await ApplicationAsync(stub)).GetCubeAsync("Basic", TestContext.Current.CancellationToken);

        /// <summary>
        /// Returns the first line of the last request, without the protocol: the method and the path with any query.
        /// </summary>
        public static string Sent( LoopbackEssbaseStub stub )
        {
            var line = stub.Requests.Last().Split("\r\n")[0];

            return line.Substring(0, line.LastIndexOf(' '));
        }

        /// <summary>
        /// Returns the body of the last request, as it arrived.
        /// </summary>
        public static string Body( LoopbackEssbaseStub stub )
        {
            var request = stub.Requests.Last();

            return request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);
        }
    }
}
