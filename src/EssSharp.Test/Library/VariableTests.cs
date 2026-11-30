using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

using Newtonsoft.Json.Linq;
using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of getting and editing the substitution variables of a server, an application and a cube
    /// (<see cref="IEssServer.GetVariable(string)"/>, <see cref="IEssApplication.GetVariable(string)"/>,
    /// <see cref="IEssCube.GetVariable(string)"/> and <see cref="IEssServerVariable.Edit(string)"/>) against a loopback stub
    /// that scripts the server's responses and keeps the requests it receives.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class VariableTests
    {
        private const string _name = "CurrMonth";

        // What the server holds, and what it answers an edit with: the stored value, which a test tells apart from the one sent.
        private const string _current = @"{""name"":""CurrMonth"",""value"":""Dec""}";
        private const string _stored  = @"{""name"":""CurrMonth"",""value"":""Stored""}";

        /// <summary>
        /// Each scope, and the path (after the base path) of its variable.
        /// </summary>
        public static TheoryData<VariableScope, string> Scopes => new()
        {
            { VariableScope.Server,      "/variables/CurrMonth" },
            { VariableScope.Application, "/applications/Sample/variables/CurrMonth" },
            { VariableScope.Cube,        "/applications/Sample/databases/Basic/variables/CurrMonth" }
        };

        #region Get

        [Theory(DisplayName = "VariableTests - GetVariableAsync_GetsTheVariableOfTheScopeByName"), MemberData(nameof(Scopes))]
        public async Task GetVariableAsync_GetsTheVariableOfTheScopeByName( VariableScope scope, string path )
        {
            using var stub = Stub();

            var variable = await GetAsync(new EssServer(stub.BasePath, "admin", "password"), scope);

            Assert.StartsWith($"GET /essbase/rest/v1{path} ", stub.Requests.Last());

            Assert.Equal(_name,  variable.Name);
            Assert.Equal("Dec",  variable.Value);
            Assert.Equal(scope,  variable.Scope);
            Assert.Equal(EssType.Variable, variable.Type);

            // The variable belongs to the object it was asked of.
            if ( variable is IEssApplicationVariable applicationVariable )
                Assert.Equal("Sample", applicationVariable.Application.Name);

            if ( variable is IEssCubeVariable cubeVariable )
                Assert.Equal("Basic", cubeVariable.Cube.Name);
        }

        [Fact(DisplayName = "VariableTests - GetVariable_IsTheSynchronousFormOfGetVariableAsync")]
        public async Task GetVariable_IsTheSynchronousFormOfGetVariableAsync()
        {
            using var stub = Stub();

            var server       = new EssServer(stub.BasePath, "admin", "password");
            var application  = await server.GetApplicationAsync("Sample", TestContext.Current.CancellationToken);
            var cube         = await application.GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            Assert.Equal(VariableScope.Server,      server.GetVariable(_name).Scope);
            Assert.Equal(VariableScope.Application, application.GetVariable(_name).Scope);
            Assert.Equal(VariableScope.Cube,        cube.GetVariable(_name).Scope);
        }

        [Theory(DisplayName = "VariableTests - GetVariableAsync_WithABlankName_Throws_AndAsksTheServerNothing")]
        [InlineData("")]
        [InlineData("  ")]
        [InlineData(null)]
        public async Task GetVariableAsync_WithABlankName_Throws_AndAsksTheServerNothing( string name )
        {
            using var stub = Stub();

            var server = new EssServer(stub.BasePath, "admin", "password");

            await Assert.ThrowsAsync<ArgumentException>(() => server.GetVariableAsync(name, TestContext.Current.CancellationToken));

            Assert.Empty(stub.Requests);
        }

        [Fact(DisplayName = "VariableTests - GetVariableAsync_OfAMissingVariable_ThrowsWithTheServersMessage")]
        public async Task GetVariableAsync_OfAMissingVariable_ThrowsWithTheServersMessage()
        {
            // The server refuses a variable that does not exist with HTTP 400, not 404.
            using var stub = Stub(( method, path ) => (HttpStatusCode.BadRequest, @"{""errorMessage"":""Variable 'CurrMonth' does not exist in server""}"));

            var server    = new EssServer(stub.BasePath, "admin", "password");
            var exception = await Assert.ThrowsAsync<Exception>(() => server.GetVariableAsync(_name, TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to get the server variable ""CurrMonth"".", exception.Message);
            Assert.Contains("Variable 'CurrMonth' does not exist in server", exception.Message);
        }

        #endregion

        #region Edit

        [Theory(DisplayName = "VariableTests - EditAsync_PutsTheValueToTheVariable_AndReportsWhatTheServerStored"), MemberData(nameof(Scopes))]
        public async Task EditAsync_PutsTheValueToTheVariable_AndReportsWhatTheServerStored( VariableScope scope, string path )
        {
            using var stub = Stub();

            var variable = await GetAsync(new EssServer(stub.BasePath, "admin", "password"), scope);
            var edited   = await variable.EditAsync("Jan", TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();

            Assert.StartsWith($"PUT /essbase/rest/v1{path} ", request);

            var body = JObject.Parse(Body(request));

            Assert.Equal(_name, (string)body["name"]);
            Assert.Equal("Jan", (string)body["value"]);

            // The variable is the one edited, and reports the value the server stored rather than the one sent.
            Assert.Same(variable, edited);
            Assert.Equal("Stored", variable.Value);
            Assert.Equal(scope, variable.Scope);
        }

        [Fact(DisplayName = "VariableTests - Edit_IsTheSynchronousFormOfEditAsync")]
        public async Task Edit_IsTheSynchronousFormOfEditAsync()
        {
            using var stub = Stub();

            var variable = await new EssServer(stub.BasePath, "admin", "password").GetVariableAsync(_name, TestContext.Current.CancellationToken);

            Assert.Same(variable, variable.Edit("Jan"));
            Assert.Equal("Stored", variable.Value);
            Assert.StartsWith("PUT /essbase/rest/v1/variables/CurrMonth ", stub.Requests.Last());
        }

        [Fact(DisplayName = "VariableTests - EditAsync_WithAnEmptyValue_SendsItAndReportsNoValue")]
        public async Task EditAsync_WithAnEmptyValue_SendsItAndReportsNoValue()
        {
            // The server clears a variable sent an empty value, and then leaves the value out of what it reports.
            using var stub = Stub(( method, path ) => method == "PUT" ? (HttpStatusCode.OK, @"{""name"":""CurrMonth""}") : (HttpStatusCode.OK, _current));

            var variable = await new EssServer(stub.BasePath, "admin", "password").GetVariableAsync(_name, TestContext.Current.CancellationToken);

            Assert.Equal("Dec", variable.Value);

            await variable.EditAsync(string.Empty, TestContext.Current.CancellationToken);

            Assert.Equal(string.Empty, (string)JObject.Parse(Body(stub.Requests.Last()))["value"]);
            Assert.Null(variable.Value);
        }

        [Fact(DisplayName = "VariableTests - EditAsync_WithNoValue_Throws_AndAsksTheServerNothing")]
        public async Task EditAsync_WithNoValue_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            var variable = await new EssServer(stub.BasePath, "admin", "password").GetVariableAsync(_name, TestContext.Current.CancellationToken);
            var requests = stub.Requests.Count;

            await Assert.ThrowsAsync<ArgumentNullException>(() => variable.EditAsync(null, TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
            Assert.Equal("Dec", variable.Value);
        }

        [Fact(DisplayName = "VariableTests - EditAsync_OfAMissingVariable_ThrowsWithTheServersMessage_AndKeepsTheValue")]
        public async Task EditAsync_OfAMissingVariable_ThrowsWithTheServersMessage_AndKeepsTheValue()
        {
            // The variable is deleted, by someone else, between the get and the edit.
            using var stub = Stub(( method, path ) => method == "PUT"
                ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Variable 'CurrMonth' does not exist in server""}")
                : (HttpStatusCode.OK, _current));

            var variable  = await new EssServer(stub.BasePath, "admin", "password").GetVariableAsync(_name, TestContext.Current.CancellationToken);
            var exception = await Assert.ThrowsAsync<Exception>(() => variable.EditAsync("Jan", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to edit the variable ""CurrMonth"".", exception.Message);
            Assert.Contains("Variable 'CurrMonth' does not exist in server", exception.Message);

            Assert.Equal("Dec", variable.Value);
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Gets the variable of the given scope, the variable of the server, of the application Sample or of the cube Sample.Basic.
        /// </summary>
        /// <param name="server">The server.</param>
        /// <param name="scope">The scope of the variable.</param>
        private static async Task<IEssServerVariable> GetAsync( EssServer server, VariableScope scope )
        {
            var token = TestContext.Current.CancellationToken;

            switch ( scope )
            {
                case VariableScope.Server:
                    return await server.GetVariableAsync(_name, token);

                case VariableScope.Application:
                    return await (await server.GetApplicationAsync("Sample", token)).GetVariableAsync(_name, token);

                default:
                    return await (await server.GetApplicationAsync("Sample", token).GetCubeAsync("Basic", token)).GetVariableAsync(_name, token);
            }
        }

        /// <summary>
        /// Returns the body of a request, as it arrived.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static string Body( string request ) => request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);

        /// <summary>
        /// Returns a stub that answers the requests for the application Sample and its cube Basic, and a get or put of the
        /// variable CurrMonth at any scope with the given answer (by default, the variable as the server holds it, and as it
        /// stores an edit), and every other request with a 404.
        /// </summary>
        /// <param name="variable">The status code and body to answer with, given the HTTP method and the path of the request.</param>
        private static LoopbackEssbaseStub Stub( Func<string, string, (HttpStatusCode StatusCode, string Body)> variable = null )
        {
            variable ??= ( method, path ) => (HttpStatusCode.OK, method == "PUT" ? _stored : _current);

            return new LoopbackEssbaseStub()
            {
                ResponseProvider = requestLine => requestLine.Split(' ') switch
                {
                    [ "GET", var path, .. ] when path.EndsWith("/applications/Sample")                 => (HttpStatusCode.OK, @"{""name"":""Sample""}"),
                    [ "GET", var path, .. ] when path.EndsWith("/applications/Sample/databases/Basic") => (HttpStatusCode.OK, @"{""name"":""Basic""}"),
                    [ var method, var path, .. ] when method is "GET" or "PUT" && path.Split('?')[0].EndsWith("/variables/CurrMonth") => variable(method, path.Split('?')[0]),
                    _ => (HttpStatusCode.NotFound, @"{""message"":""Not Found""}")
                }
            };
        }

        #endregion
    }
}
