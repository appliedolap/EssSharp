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
    /// Client-side tests of rules files (get, save, import, preview and the two checks) against a loopback stub that scripts the server's
    /// responses and keeps the requests it receives.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class RulesTests
    {
        private const string _base  = "/essbase/rest/v1/utils/rules";
        private const string _path  = "/applications/Sample/Basic/Data.rul";
        private const string _rules = "{\n  \"fields\" : [ { \"name\" : \"A\" } ]\n}";
        private const string _query = "%2fapplications%2fSample%2fBasic%2fData.rul";

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact(DisplayName = "RulesTests - GetRulesAsync_ReturnsTheJsonAsTheServerWritesIt")]
        public async Task GetRulesAsync_ReturnsTheJsonAsTheServerWritesIt()
        {
            using var stub = Stub(_ => (HttpStatusCode.OK, _rules));

            Assert.Equal(_rules, await Server(stub).GetRulesAsync(_path, Token));
            Assert.StartsWith($"GET {_base}?path={_query} HTTP", stub.Requests.Last());
        }

        [Theory(DisplayName = "RulesTests - SaveRulesAsync_SendsTheTextOfTheRules")]
        [InlineData(false, "false")]
        [InlineData(true, "true")]
        public async Task SaveRulesAsync_SendsTheTextOfTheRules( bool overwrite, string query )
        {
            using var stub = Stub(_ => (HttpStatusCode.OK, ""));

            await Server(stub).SaveRulesAsync(_path, _rules, overwrite, Token);

            Assert.StartsWith($"POST {_base}?path={_query}&overwrite={query} HTTP", stub.Requests.Last());
            Assert.Contains("Content-Type: application/json", stub.Requests.Last());
            Assert.Equal(_rules, Body(stub.Requests.Last()));
        }

        [Fact(DisplayName = "RulesTests - ImportRulesAsync_SendsTheTwoPaths")]
        public async Task ImportRulesAsync_SendsTheTwoPaths()
        {
            using var stub = Stub(_ => (HttpStatusCode.OK, ""));

            await Server(stub).ImportRulesAsync("/shared/rules.json", _path, overwrite: true, Token);

            Assert.StartsWith($"POST {_base}/actions/import?overwrite=true HTTP", stub.Requests.Last());

            var body = JObject.Parse(Body(stub.Requests.Last()));

            Assert.Equal("/shared/rules.json", (string)body["from"]);
            Assert.Equal(_path, (string)body["to"]);
        }

        [Fact(DisplayName = "RulesTests - PreviewRulesAsync_SendsTheRulesAndTheRows_AndReadsTheRows")]
        public async Task PreviewRulesAsync_SendsTheRulesAndTheRows_AndReadsTheRows()
        {
            using var stub = Stub(_ => (HttpStatusCode.OK, @"{""data"":[[""P-a"",""b""],[""P-c"",""""]]}"));

            var preview = await Server(stub).PreviewRulesAsync(_rules, new[] { new[] { "a", "b" }, new[] { "c", null } }, Token);

            Assert.StartsWith($"POST {_base}/preview HTTP", stub.Requests.Last());

            var body = JObject.Parse(Body(stub.Requests.Last()));

            Assert.True(JToken.DeepEquals(JToken.Parse(@"[[""a"",""b""],[""c"",null]]"), body["data"]));
            Assert.True(JToken.DeepEquals(JToken.Parse(_rules), body["rules"]));
            Assert.Equal(new[] { "P-a", "b" }, preview[0]);
            Assert.Equal(new[] { "P-c", "" }, preview[1]);
        }

        [Fact(DisplayName = "RulesTests - VerifyRulesAsync_OfACube_ReturnsTheErrorsTheServerLists")]
        public async Task VerifyRulesAsync_OfACube_ReturnsTheErrorsTheServerLists()
        {
            (HttpStatusCode, string) answer = (HttpStatusCode.OK, "");
            using var stub = Stub(_ => answer);
            var cube = await CubeAsync(stub);

            Assert.Empty(await cube.VerifyRulesAsync(_rules, Token));
            Assert.StartsWith($"POST {_base}/verifyRule?application=Sample&database=Basic HTTP", stub.Requests.Last());
            Assert.Equal(_rules, Body(stub.Requests.Last()));

            answer = (HttpStatusCode.BadRequest, @"{""items"":[{""field"":""1"",""error"":""No child""},{""field"":""0"",""error"":""No rules""}],""count"":2}");

            var errors = await cube.VerifyRulesAsync(_rules, Token);

            Assert.Equal(new[] { ("1", "No child"), ("0", "No rules") }, errors.Select(error => (error.Field, error.Error)));
            Assert.Equal("Field 1: No child", errors[0].ToString());

            // A refusal that lists no errors is a refusal of the request itself.
            answer = (HttpStatusCode.BadRequest, @"{""errorMessage"":""Cannot get olap application""}");

            var refused = await Assert.ThrowsAsync<Exception>(() => cube.VerifyRulesAsync(_rules, Token));

            Assert.StartsWith(@"Unable to verify rules for the cube ""Basic"".", refused.Message);
            Assert.Contains("Cannot get olap application", refused.Message);
        }

        [Fact(DisplayName = "RulesTests - VerifyRulesAsync_OfTheServer_ReturnsTheErrorsTheServerLists")]
        public async Task VerifyRulesAsync_OfTheServer_ReturnsTheErrorsTheServerLists()
        {
            (HttpStatusCode, string) answer = (HttpStatusCode.OK, "");
            using var stub = Stub(_ => answer);
            var server = Server(stub);

            Assert.Empty(await server.VerifyRulesAsync(_rules, Token));
            Assert.StartsWith($"POST {_base}/verify HTTP", stub.Requests.Last());
            Assert.Equal(_rules, Body(stub.Requests.Last()));

            answer = (HttpStatusCode.BadRequest, @"{""items"":[""Something is wrong""]}");

            var error = Assert.Single(await server.VerifyRulesAsync(_rules, Token));

            Assert.Null(error.Field);
            Assert.Equal("Something is wrong", error.ToString());
        }

        [Fact(DisplayName = "RulesTests - BadArguments_Throw_AndAskTheServerForNothing")]
        public async Task BadArguments_Throw_AndAskTheServerForNothing()
        {
            using var stub = Stub(_ => (HttpStatusCode.OK, ""));
            var cube   = await CubeAsync(stub);
            var server = Server(stub);
            var sent   = stub.Requests.Count;
            var rows   = new[] { new[] { "a" } };

            await Assert.ThrowsAsync<ArgumentException>(() => server.GetRulesAsync(" ", Token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.SaveRulesAsync("", _rules, cancellationToken: Token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.SaveRulesAsync(_path, null, cancellationToken: Token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.ImportRulesAsync(null, _path, cancellationToken: Token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.ImportRulesAsync(_path, " ", cancellationToken: Token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.PreviewRulesAsync("", rows, Token));
            await Assert.ThrowsAsync<ArgumentNullException>(() => server.PreviewRulesAsync(_rules, null, Token));
            await Assert.ThrowsAsync<ArgumentNullException>(() => server.PreviewRulesAsync(_rules, new string[][] { null }, Token));
            await Assert.ThrowsAsync<ArgumentException>(() => server.VerifyRulesAsync(" ", Token));
            await Assert.ThrowsAsync<ArgumentException>(() => cube.VerifyRulesAsync(null, Token));

            Assert.Equal(sent, stub.Requests.Count);
        }

        [Fact(DisplayName = "RulesTests - ARefusal_ThrowsWithTheServersMessage")]
        public async Task ARefusal_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(_ => (HttpStatusCode.BadRequest, @"{""errorMessage"":""Refused by the server""}"));
            var server = Server(stub);

            var errors = new[]
            {
                (await Assert.ThrowsAsync<Exception>(() => server.GetRulesAsync(_path, Token)),                       $@"Unable to get the rules file ""{_path}""."),
                (await Assert.ThrowsAsync<Exception>(() => server.SaveRulesAsync(_path, _rules, cancellationToken: Token)), $@"Unable to save the rules file ""{_path}""."),
                (await Assert.ThrowsAsync<Exception>(() => server.ImportRulesAsync("/a.json", _path, cancellationToken: Token)), $@"Unable to import the rules file ""{_path}"" from ""/a.json""."),
                (await Assert.ThrowsAsync<Exception>(() => server.PreviewRulesAsync(_rules, new[] { new[] { "a" } }, Token)), "Unable to preview data with the rules."),
                (await Assert.ThrowsAsync<Exception>(() => server.VerifyRulesAsync(_rules, Token)),                   "Unable to verify rules.")
            };

            Assert.All(errors, error =>
            {
                Assert.StartsWith(error.Item2, error.Item1.Message);
                Assert.Contains("Refused by the server", error.Item1.Message);
            });
        }

        [Fact(DisplayName = "RulesTests - ACancelledRequest_ThrowsAsCancelled")]
        public async Task ACancelledRequest_ThrowsAsCancelled()
        {
            using var stub = Stub(_ => (HttpStatusCode.OK, ""));
            var cube      = await CubeAsync(stub);
            var server    = Server(stub);
            var cancelled = new CancellationToken(canceled: true);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => server.GetRulesAsync(_path, cancelled));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => server.SaveRulesAsync(_path, _rules, cancellationToken: cancelled));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => server.ImportRulesAsync("/a.json", _path, cancellationToken: cancelled));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => server.PreviewRulesAsync(_rules, new[] { new[] { "a" } }, cancelled));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => server.VerifyRulesAsync(_rules, cancelled));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.VerifyRulesAsync(_rules, cancelled));
        }

        [Fact(DisplayName = "RulesTests - SynchronousForms_DoNotDeadlockACallerOnAWindowsThread")]
        public async Task SynchronousForms_DoNotDeadlockACallerOnAWindowsThread()
        {
            using var stub = Stub(line => (HttpStatusCode.OK, line.Contains("/preview") ? @"{""data"":[]}" : ""));
            var cube   = await CubeAsync(stub);
            var server = Server(stub);

            await BlockedContext.RunAsync(() =>
            {
                server.GetRules(_path);
                server.SaveRules(_path, _rules);
                server.ImportRules("/a.json", _path);
                server.PreviewRules(_rules, new[] { new[] { "a" } });
                server.VerifyRules(_rules);
                cube.VerifyRules(_rules);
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

        private static IEssServer Server( LoopbackEssbaseStub stub ) => new EssServer(stub.BasePath, "admin", "password");

        private static async Task<IEssCube> CubeAsync( LoopbackEssbaseStub stub ) =>
            await (await Server(stub).GetApplicationAsync("Sample", Token)).GetCubeAsync("Basic", Token);

        private static string Body( string request ) => request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);

        #endregion
    }
}
