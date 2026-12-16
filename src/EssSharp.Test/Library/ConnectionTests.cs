using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Newtonsoft.Json.Linq;
using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of the connections of a server and of an application, against a loopback stub that answers as the server does: nothing
    /// for a connection that was made or tested, the connection as it keeps it for a change, the path of a wallet, the names of the connections
    /// that depend on another, and a refusal with the server's message.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class ConnectionTests
    {
        private const string _root        = "/essbase/rest/v1";
        private const string _connections = _root + "/connections";
        private const string _appRoot     = _root + "/applications/Sample/connections";

        #region Make And Test

        [Theory(DisplayName = "ConnectionTests - CreateConnectionAsync_PostsTheOptions_AndGivesTheConnectionByTheTrimmedName"), InlineData(false), InlineData(true)]
        public async Task CreateConnectionAsync_PostsTheOptions_AndGivesTheConnectionByTheTrimmedName( bool application )
        {
            using var stub = Stub();

            var options = new EssDatasourceConnectionOptions(" Made ", EssDatasourceConnectionType.DB, EssDatasourceConnectionSubtype.ORACLE)
            {
                Description = "A description",
                Host        = "db.example.com",
                Port        = 1521,
                User        = "scott",
                Password    = "tiger",
                Sid         = "ORCL"
            };

            var connection = application
                ? await (await GetApplicationAsync(stub)).CreateConnectionAsync(options, TestContext.Current.CancellationToken)
                : await GetServer(stub).CreateConnectionAsync(options, TestContext.Current.CancellationToken);

            var root     = application ? _appRoot : _connections;
            var requests = stub.Requests.Where(request => !RequestLine(request).StartsWith("GET " + _root + "/applications/Sample HTTP")).ToList();
            var body     = JObject.Parse(Body(requests[0]));

            Assert.Equal($"POST {root} HTTP/1.1", RequestLine(requests[0]));
            Assert.Contains("Content-Type: application/json", requests[0]);
            Assert.Equal(" Made ", (string)body["name"]);
            Assert.Equal("DB",             (string)body["type"]);
            Assert.Equal("ORACLE",         (string)body["subtype"]);
            Assert.Equal("A description",  (string)body["description"]);
            Assert.Equal("db.example.com", (string)body["host"]);
            Assert.Equal(1521,             (int)body["port"]);
            Assert.Equal("scott",          (string)body["user"]);
            Assert.Equal("tiger",          (string)body["password"]);
            Assert.Equal("ORCL",           (string)body["sid"]);

            // The server answers nothing and keeps the name trimmed, so the connection is read by that name.
            Assert.Equal($"GET {root}/Made HTTP/1.1", RequestLine(requests[1]));
            Assert.Equal("Made", connection.Name);
            Assert.Equal(EssType.DatasourceConnection, connection.Type);
        }

        [Fact(DisplayName = "ConnectionTests - CreateConnectionAsync_OfAnApplication_GivesAConnectionOfTheApplication")]
        public async Task CreateConnectionAsync_OfAnApplication_GivesAConnectionOfTheApplication()
        {
            using var stub = Stub();

            var application = await GetApplicationAsync(stub);
            var connection  = await application.CreateConnectionAsync(FileOptions("Made"), TestContext.Current.CancellationToken);

            Assert.Same(application, connection.Application);
        }

        [Fact(DisplayName = "ConnectionTests - CreateConnectionAsync_WithNoSubtype_SendsNone_AndWithAnotherType_SendsItByName")]
        public async Task CreateConnectionAsync_WithNoSubtype_SendsNone_AndWithAnotherType_SendsItByName()
        {
            using var stub = Stub();

            var server = GetServer(stub);

            await server.CreateConnectionAsync(FileOptions("a"), TestContext.Current.CancellationToken);

            Assert.False(JObject.Parse(Body(stub.Requests.First(request => request.StartsWith("POST ")))).ContainsKey("subtype"));

            stub.Requests.Clear();

            await server.CreateConnectionAsync(new EssDatasourceConnectionOptions("b", EssDatasourceConnectionType.AI, EssDatasourceConnectionSubtype.AI), TestContext.Current.CancellationToken);

            var body = JObject.Parse(Body(stub.Requests.First(request => request.StartsWith("POST "))));

            Assert.Equal("AI", (string)body["type"]);
            Assert.Equal("AI", (string)body["subtype"]);
        }

        [Fact(DisplayName = "ConnectionTests - EveryTypeAndSubtype_IsSentByItsName_AsTheServerKnowsIt")]
        public async Task EveryTypeAndSubtype_IsSentByItsName_AsTheServerKnowsIt()
        {
            using var stub = Stub();

            var server = GetServer(stub);

            foreach ( var type in Enum.GetValues(typeof(EssDatasourceConnectionType)).Cast<EssDatasourceConnectionType>().Where(type => type != EssDatasourceConnectionType.UNKNOWN) )
            {
                stub.Requests.Clear();

                await server.TestConnectionAsync(new EssDatasourceConnectionOptions("t", type), cancellationToken: TestContext.Current.CancellationToken);

                Assert.Equal(type.ToString(), (string)JObject.Parse(Body(stub.Requests.Last()))["type"]);
            }

            // The server knows the subtype MSSQL as MS_SQL, and every other by the name that it has here.
            foreach ( var subtype in Enum.GetValues(typeof(EssDatasourceConnectionSubtype)).Cast<EssDatasourceConnectionSubtype>().Where(subtype => subtype != EssDatasourceConnectionSubtype.UNKNOWN) )
            {
                stub.Requests.Clear();

                await server.TestConnectionAsync(new EssDatasourceConnectionOptions("t", EssDatasourceConnectionType.DB, subtype), cancellationToken: TestContext.Current.CancellationToken);

                Assert.Equal(Wire(subtype), (string)JObject.Parse(Body(stub.Requests.Last()))["subtype"]);
            }
        }

        [Theory(DisplayName = "ConnectionTests - TestConnectionAsync_PostsTheOptionsToTheTestEndpoint_AndMakesNothing"), InlineData(false, false), InlineData(false, true), InlineData(true, false), InlineData(true, true)]
        public async Task TestConnectionAsync_PostsTheOptionsToTheTestEndpoint_AndMakesNothing( bool application, bool validateName )
        {
            using var stub = Stub();

            var options = FileOptions("Tested");

            if ( application )
                await (await GetApplicationAsync(stub)).TestConnectionAsync(options, validateName, TestContext.Current.CancellationToken);
            else
                await GetServer(stub).TestConnectionAsync(options, validateName, TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();
            var root    = application ? _appRoot : _connections;

            Assert.Equal($"POST {root}/actions/test?validateName={(validateName ? "true" : "false")} HTTP/1.1", RequestLine(request));
            Assert.Equal("Tested", (string)JObject.Parse(Body(request))["name"]);
            Assert.Equal("/shared", (string)JObject.Parse(Body(request))["path"]);
            Assert.DoesNotContain(stub.Requests, other => other.StartsWith("GET " + root + "/Tested"));
        }

        [Theory(DisplayName = "ConnectionTests - CreateAndTestConnectionAsync_WhenTheServerRefuses_ThrowWithTheServersMessage"), InlineData(false), InlineData(true)]
        public async Task CreateAndTestConnectionAsync_WhenTheServerRefuses_ThrowWithTheServersMessage( bool application )
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Specified path '/nowhere' does not exist."",""errorCode"":1}") : null);

            var ct      = TestContext.Current.CancellationToken;
            var options = FileOptions("Refused");

            var create = application ? (Func<Task>)(async () => await (await GetApplicationAsync(stub)).CreateConnectionAsync(options, ct)) : async () => await GetServer(stub).CreateConnectionAsync(options, ct);
            var test   = application ? (Func<Task>)(async () => await (await GetApplicationAsync(stub)).TestConnectionAsync(options, false, ct)) : async () => await GetServer(stub).TestConnectionAsync(options, false, ct);

            var created = await Assert.ThrowsAsync<Exception>(create);
            var tested  = await Assert.ThrowsAsync<Exception>(test);

            Assert.Contains(@"Unable to create connection ""Refused""", created.Message);
            Assert.Contains("Specified path '/nowhere' does not exist.", created.Message);
            Assert.Contains(@"Unable to test connection ""Refused""", tested.Message);
            Assert.Contains("Specified path '/nowhere' does not exist.", tested.Message);
        }

        [Fact(DisplayName = "ConnectionTests - CreateConnectionAsync_WhenCancelled_ThrowsTheCancellationAsItIs")]
        public async Task CreateConnectionAsync_WhenCancelled_ThrowsTheCancellationAsItIs()
        {
            using var stub = Stub();
            using var source = new CancellationTokenSource();

            var server = GetServer(stub);

            source.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => server.CreateConnectionAsync(FileOptions("Cancelled"), source.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => server.TestConnectionAsync(FileOptions("Cancelled"), false, source.Token));
        }

        [Theory(DisplayName = "ConnectionTests - CreateConnectionAsync_WhenTheServerMadeTheConnectionButItCannotBeRead_SaysItWasMade_AndNotThatItFailed"), InlineData(false), InlineData(true)]
        public async Task CreateConnectionAsync_WhenTheServerMadeTheConnectionButItCannotBeRead_SaysItWasMade_AndNotThatItFailed( bool application )
        {
            using var stub = Stub(refuse: line => line.StartsWith("GET " + (application ? _appRoot : _connections) + "/") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""No connection exists with name 'Made'."",""errorCode"":1}") : null);

            var ct = TestContext.Current.CancellationToken;

            var exception = await Assert.ThrowsAsync<Exception>(async () =>
            {
                if ( application )
                    await (await GetApplicationAsync(stub)).CreateConnectionAsync(FileOptions("Made"), ct);
                else
                    await GetServer(stub).CreateConnectionAsync(FileOptions("Made"), ct);
            });

            // The server has the connection, so a caller who read "Unable to create" would try again and be refused for the name.
            Assert.StartsWith(@"The connection ""Made"" ", exception.Message);
            Assert.Contains("was made, but it cannot be read.", exception.Message);
            Assert.Contains("No connection exists with name 'Made'.", exception.Message);
            Assert.DoesNotContain("Unable to create", exception.Message);
            Assert.Single(stub.Requests, request => request.StartsWith("POST "));
        }

        [Fact(DisplayName = "ConnectionTests - CreateConnection_AndTestConnection_AreTheSyncCountersOfTheAsyncMembers")]
        public async Task CreateConnection_AndTestConnection_AreTheSyncCountersOfTheAsyncMembers()
        {
            using var stub = Stub();

            var application = await GetApplicationAsync(stub);
            var server      = GetServer(stub);

            await Task.Run(() =>
            {
                Assert.Equal("a", server.CreateConnection(FileOptions("a")).Name);
                Assert.Equal("b", application.CreateConnection(FileOptions("b")).Name);

                server.TestConnection(FileOptions("c"), true);
                application.TestConnection(FileOptions("d"), true);
            }, TestContext.Current.CancellationToken);

            Assert.Contains(stub.Requests, request => RequestLine(request) == $"POST {_connections}/actions/test?validateName=true HTTP/1.1");
            Assert.Contains(stub.Requests, request => RequestLine(request) == $"POST {_appRoot}/actions/test?validateName=true HTTP/1.1");
        }

        #endregion

        #region Names

        [Theory(DisplayName = "ConnectionTests - AConnectionName_WithSpacesAndSymbols_IsEscapedInThePath_AndGivenBackAsTheServerAnswersIt")]
        [InlineData("a b",     "a%20b")]
        [InlineData("a#b",     "a%23b")]
        [InlineData("a%b",     "a%25b")]
        [InlineData("café", "caf%C3%A9")]
        public async Task AConnectionName_WithSpacesAndSymbols_IsEscapedInThePath_AndGivenBackAsTheServerAnswersIt( string name, string escaped )
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT " + _connections + "/" + escaped + " ") ? (HttpStatusCode.OK, $@"{{""name"":{JToken.FromObject(name).ToString(Newtonsoft.Json.Formatting.None)},""type"":""FILE""}}") : line.StartsWith("PUT ") ? (HttpStatusCode.OK, @"{""path"":""/system/wallets/x""}") : null);

            var connection = await GetServer(stub).CreateConnectionAsync(FileOptions(name), TestContext.Current.CancellationToken);

            Assert.Contains(stub.Requests, request => RequestLine(request) == $"GET {_connections}/{escaped} HTTP/1.1");
            Assert.Equal(name, connection.Name);

            await connection.UploadWalletAsync(new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken);
            await connection.UpdateAsync(FileOptions(name), TestContext.Current.CancellationToken);

            Assert.Contains(stub.Requests, request => RequestLine(request) == $"PUT {_connections}/{escaped}/wallet HTTP/1.1");
            Assert.Contains(stub.Requests, request => RequestLine(request) == $"PUT {_connections}/{escaped} HTTP/1.1");
        }

        #endregion

        #region Validation

        public static IEnumerable<object[]> BadOptions()
        {
            yield return new object[] { null,                                                                                                          typeof(ArgumentNullException), "Options are required" };
            yield return new object[] { new EssDatasourceConnectionOptions { Type = EssDatasourceConnectionType.FILE },                                  typeof(ArgumentException),     "A name is required" };
            yield return new object[] { new EssDatasourceConnectionOptions("",     EssDatasourceConnectionType.FILE),                                  typeof(ArgumentException),     "A name is required" };
            yield return new object[] { new EssDatasourceConnectionOptions("   ",  EssDatasourceConnectionType.FILE),                                  typeof(ArgumentException),     "A name is required" };
            yield return new object[] { new EssDatasourceConnectionOptions("a",    EssDatasourceConnectionType.UNKNOWN),                               typeof(ArgumentException),     "is not a type that the server makes a connection of" };
            yield return new object[] { new EssDatasourceConnectionOptions("a",    (EssDatasourceConnectionType)99),                                   typeof(ArgumentException),     "is not a type that the server makes a connection of" };
            yield return new object[] { new EssDatasourceConnectionOptions("a",    EssDatasourceConnectionType.DB, (EssDatasourceConnectionSubtype)99), typeof(ArgumentException),     "is not one of EssDatasourceConnectionSubtype" };
        }

        [Theory(DisplayName = "ConnectionTests - EveryMemberThatTakesOptions_GivenBadOptions_Throws_AndAsksTheServerNothing")]
        [MemberData(nameof(BadOptions))]
        public async Task EveryMemberThatTakesOptions_GivenBadOptions_Throws_AndAsksTheServerNothing( EssDatasourceConnectionOptions options, Type type, string message )
        {
            using var stub = Stub();

            var application = await GetApplicationAsync(stub);
            var server      = GetServer(stub);
            var connection  = await server.GetConnectionAsync("a", TestContext.Current.CancellationToken);
            var requests    = stub.Requests.Count;
            var ct          = TestContext.Current.CancellationToken;

            var calls = new List<Func<Task>>
            {
                () => server.CreateConnectionAsync(options, ct),
                () => server.TestConnectionAsync(options, false, ct),
                () => application.CreateConnectionAsync(options, ct),
                () => application.TestConnectionAsync(options, false, ct)
            };

            // The name of a change is the connection's own, so it is not refused for having none.
            if ( !message.StartsWith("A name") )
                calls.Add(() => connection.UpdateAsync(options, ct));

            foreach ( var call in calls )
            {
                var exception = await Assert.ThrowsAnyAsync<ArgumentException>(call);

                Assert.Equal(type, exception.GetType());
                Assert.Contains(message, exception.Message);
                Assert.Equal("options", exception.ParamName);
            }

            Assert.Equal(requests, stub.Requests.Count);
        }

        #endregion

        #region Change

        [Fact(DisplayName = "ConnectionTests - UpdateAsync_PutsTheWholeConnection_AndTakesTheConnectionTheServerAnswers")]
        public async Task UpdateAsync_PutsTheWholeConnection_AndTakesTheConnectionTheServerAnswers()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.OK, @"{""name"":""Existing"",""type"":""FILE"",""path"":""/gallery"",""description"":""Changed"",""minPoolSize"":5,""maxPoolSize"":50}") : null);

            var connection = await GetServer(stub).GetConnectionAsync("Existing", TestContext.Current.CancellationToken);

            Assert.Equal("/shared", connection.Path);

            await connection.UpdateAsync(new EssDatasourceConnectionOptions { Type = EssDatasourceConnectionType.FILE, Path = "/gallery", Description = "Changed" }, TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();
            var body    = JObject.Parse(Body(request));

            Assert.Equal($"PUT {_connections}/Existing HTTP/1.1", RequestLine(request));
            Assert.Equal("Existing", (string)body["name"]);
            Assert.Equal("FILE",     (string)body["type"]);
            Assert.Equal("/gallery", (string)body["path"]);

            // The object has what the server answered, and is the same object.
            Assert.Equal("Existing", connection.Name);
            Assert.Equal("/gallery", connection.Path);
            Assert.Equal("Changed",  connection.Description);
        }

        [Fact(DisplayName = "ConnectionTests - UpdateAsync_OfAConnectionOfAnApplication_PutsToTheApplicationsConnection")]
        public async Task UpdateAsync_OfAConnectionOfAnApplication_PutsToTheApplicationsConnection()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.OK, @"{""name"":""Existing"",""type"":""FILE"",""path"":""/gallery""}") : null);

            var connection = await (await GetApplicationAsync(stub)).GetConnectionAsync("Existing", TestContext.Current.CancellationToken);

            await connection.UpdateAsync(new EssDatasourceConnectionOptions("Existing", EssDatasourceConnectionType.FILE) { Path = "/gallery" }, TestContext.Current.CancellationToken);

            Assert.Equal($"PUT {_appRoot}/Existing HTTP/1.1", RequestLine(stub.Requests.Last()));
            Assert.Equal("/gallery", connection.Path);
        }

        [Fact(DisplayName = "ConnectionTests - UpdateAsync_GivenAnotherName_Throws_AndAsksTheServerNothing_BecauseTheServerNeverRenames")]
        public async Task UpdateAsync_GivenAnotherName_Throws_AndAsksTheServerNothing_BecauseTheServerNeverRenames()
        {
            using var stub = Stub();

            var connection = await GetServer(stub).GetConnectionAsync("Existing", TestContext.Current.CancellationToken);
            var requests   = stub.Requests.Count;

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => connection.UpdateAsync(FileOptions("Other"), TestContext.Current.CancellationToken));

            Assert.Contains(@"""Other"" of the options is not the name of connection ""Existing""", exception.Message);
            Assert.Equal("options", exception.ParamName);
            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "ConnectionTests - UpdateAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage_AndKeepsTheConnectionAsItWas")]
        public async Task UpdateAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage_AndKeepsTheConnectionAsItWas()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Path is empty/null."",""errorCode"":1}") : null);

            var connection = await GetServer(stub).GetConnectionAsync("Existing", TestContext.Current.CancellationToken);

            var exception = await Assert.ThrowsAsync<Exception>(() => connection.UpdateAsync(new EssDatasourceConnectionOptions("Existing", EssDatasourceConnectionType.FILE), TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to change connection ""Existing""", exception.Message);
            Assert.Contains("Path is empty/null.", exception.Message);
            Assert.Equal("/shared", connection.Path);
        }

        [Fact(DisplayName = "ConnectionTests - UpdateAsync_OfAConnectionOfAnApplication_NamesTheApplicationWhenTheServerRefuses")]
        public async Task UpdateAsync_OfAConnectionOfAnApplication_NamesTheApplicationWhenTheServerRefuses()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Refused."",""errorCode"":1}") : null);

            var connection = await (await GetApplicationAsync(stub)).GetConnectionAsync("Existing", TestContext.Current.CancellationToken);

            var exception = await Assert.ThrowsAsync<Exception>(() => connection.UpdateAsync(FileOptions("Existing"), TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to change connection ""Existing"" of application ""Sample""", exception.Message);
        }

        [Fact(DisplayName = "ConnectionTests - Update_IsTheSyncCounterOfUpdateAsync")]
        public async Task Update_IsTheSyncCounterOfUpdateAsync()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.OK, @"{""name"":""Existing"",""type"":""FILE"",""path"":""/gallery""}") : null);

            var connection = await GetServer(stub).GetConnectionAsync("Existing", TestContext.Current.CancellationToken);

            await Task.Run(() => connection.Update(FileOptions("Existing")), TestContext.Current.CancellationToken);

            Assert.Equal("/gallery", connection.Path);
        }

        #endregion

        #region Wallet

        [Theory(DisplayName = "ConnectionTests - UploadWalletAsync_PutsTheBytesAsAnOctetStream_AndGivesThePathTheServerKeepsThemAt"), InlineData(false), InlineData(true)]
        public async Task UploadWalletAsync_PutsTheBytesAsAnOctetStream_AndGivesThePathTheServerKeepsThemAt( bool application )
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.OK, @"{""path"":""/system/wallets/Existing""}") : null);

            var connection = application
                ? (IEssDatasourceConnection) await (await GetApplicationAsync(stub)).GetConnectionAsync("Existing", TestContext.Current.CancellationToken)
                : await GetServer(stub).GetConnectionAsync("Existing", TestContext.Current.CancellationToken);

            var path = await connection.UploadWalletAsync(new MemoryStream(new byte[] { 80, 75, 3, 4, 119, 97 }), TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();

            Assert.Equal($"PUT {(application ? _appRoot : _connections)}/Existing/wallet HTTP/1.1", RequestLine(request));
            Assert.Contains("Content-Type: application/octet-stream", request);
            Assert.Equal("/system/wallets/Existing", path);
            // The stub reads text, so the bytes that are sent are ones that it reads as they are.
            Assert.Equal(new[] { 80, 75, 3, 4, 119, 97 }, Encoding.ASCII.GetBytes(Body(request)).Select(b => (int)b));
        }

        [Fact(DisplayName = "ConnectionTests - UploadWalletAsync_GivenNoStream_Throws_AndAsksTheServerNothing")]
        public async Task UploadWalletAsync_GivenNoStream_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            var connection = await GetServer(stub).GetConnectionAsync("Existing", TestContext.Current.CancellationToken);
            var requests   = stub.Requests.Count;

            var exception = await Assert.ThrowsAsync<ArgumentNullException>(() => connection.UploadWalletAsync(null, TestContext.Current.CancellationToken));

            Assert.Equal("wallet", exception.ParamName);
            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "ConnectionTests - UploadWalletAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage")]
        public async Task UploadWalletAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.UnsupportedMediaType, @"{""errorMessage"":""Unsupported."",""errorCode"":1}") : null);

            var connection = await GetServer(stub).GetConnectionAsync("Existing", TestContext.Current.CancellationToken);

            var exception = await Assert.ThrowsAsync<Exception>(() => connection.UploadWalletAsync(new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to upload the wallet of connection ""Existing""", exception.Message);
        }

        [Fact(DisplayName = "ConnectionTests - UploadWallet_IsTheSyncCounterOfUploadWalletAsync")]
        public async Task UploadWallet_IsTheSyncCounterOfUploadWalletAsync()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.OK, @"{""path"":""/system/wallets/Existing""}") : null);

            var connection = await GetServer(stub).GetConnectionAsync("Existing", TestContext.Current.CancellationToken);

            Assert.Equal("/system/wallets/Existing", await Task.Run(() => connection.UploadWallet(new MemoryStream(new byte[] { 1 })), TestContext.Current.CancellationToken));
        }

        #endregion

        #region Dependents

        [Fact(DisplayName = "ConnectionTests - GetDependentConnectionsAsync_GetsEachNameTheServerGives_AsAConnection")]
        public async Task GetDependentConnectionsAsync_GetsEachNameTheServerGives_AsAConnection()
        {
            using var stub = Stub(refuse: line => line.StartsWith("GET " + _connections + "/Existing/getdependentconnections") ? (HttpStatusCode.OK, @"[""One"",""Two three""]") : null);

            var connection = await GetServer(stub).GetConnectionAsync("Existing", TestContext.Current.CancellationToken);
            var dependents = await connection.GetDependentConnectionsAsync(TestContext.Current.CancellationToken);

            Assert.Equal(new[] { "One", "Two three" }, dependents.Select(dependent => dependent.Name));
            Assert.Contains(stub.Requests, request => RequestLine(request) == $"GET {_connections}/Two%20three HTTP/1.1");
        }

        [Fact(DisplayName = "ConnectionTests - GetDependentConnectionsAsync_WhenNothingDependsOnTheConnection_GivesNoConnection")]
        public async Task GetDependentConnectionsAsync_WhenNothingDependsOnTheConnection_GivesNoConnection()
        {
            using var stub = Stub(refuse: line => line.StartsWith("GET " + _connections + "/Existing/getdependentconnections") ? (HttpStatusCode.OK, "[]") : null);

            var connection = await GetServer(stub).GetConnectionAsync("Existing", TestContext.Current.CancellationToken);

            Assert.Empty(await connection.GetDependentConnectionsAsync(TestContext.Current.CancellationToken));
            Assert.Empty(await Task.Run(() => connection.GetDependentConnections(), TestContext.Current.CancellationToken));
        }

        [Fact(DisplayName = "ConnectionTests - GetDependentConnectionsAsync_OfAConnectionOfAnApplication_IsNotSupported_AndAsksTheServerNothing")]
        public async Task GetDependentConnectionsAsync_OfAConnectionOfAnApplication_IsNotSupported_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            var connection = await (await GetApplicationAsync(stub)).GetConnectionAsync("Existing", TestContext.Current.CancellationToken);
            var requests   = stub.Requests.Count;

            await Assert.ThrowsAsync<NotSupportedException>(() => connection.GetDependentConnectionsAsync(TestContext.Current.CancellationToken));
            Assert.Throws<NotSupportedException>(() => connection.GetDependentConnections());

            Assert.Equal(requests, stub.Requests.Count);
        }

        #endregion

        #region Reads

        [Fact(DisplayName = "ConnectionTests - MaxPoolSize_GivesTheMaximumAndMinPoolSize_TheMinimum")]
        public async Task MaxPoolSize_GivesTheMaximumAndMinPoolSize_TheMinimum()
        {
            using var stub = Stub();

            var connection = await GetServer(stub).GetConnectionAsync("Existing", TestContext.Current.CancellationToken);

            Assert.Equal(5,  connection.MinPoolSize);
            Assert.Equal(50, connection.MaxPoolSize);
        }

        [Fact(DisplayName = "ConnectionTests - AnOptionsToString_GivesNoPassword")]
        public void AnOptionsToString_GivesNoPassword() =>
            Assert.DoesNotContain("tiger", new EssDatasourceConnectionOptions("a", EssDatasourceConnectionType.DB) { Password = "tiger", Token = "tiger" }.ToString());

        #endregion

        #region Answers And Options

        [Theory(DisplayName = "ConnectionTests - CreateConnectionAsync_SendsEveryOptionUnderTheNameTheServerKnowsIt"), InlineData(false), InlineData(true)]
        public async Task CreateConnectionAsync_SendsEveryOptionUnderTheNameTheServerKnowsIt( bool application )
        {
            using var stub = Stub();

            var options = new EssDatasourceConnectionOptions("Db", EssDatasourceConnectionType.DB, EssDatasourceConnectionSubtype.ORACLE)
            {
                Description = "d", Path = "/p", Host = "h", Port = 1521, User = "u", Password = "pw", Token = "t", Sid = "s", Service = "sv", Schema = "sc",
                DbURL = "jdbc:x", DbDriver = "drv", WalletPath = "/w", RepoWallet = true
            };

            if ( application )
                await (await GetApplicationAsync(stub)).CreateConnectionAsync(options, TestContext.Current.CancellationToken);
            else
                await GetServer(stub).CreateConnectionAsync(options, TestContext.Current.CancellationToken);

            var body     = JObject.Parse(Body(stub.Requests.First(request => request.StartsWith("POST "))));
            var expected = new Dictionary<string, string>
            {
                ["name"] = "Db", ["type"] = "DB", ["subtype"] = "ORACLE", ["description"] = "d", ["path"] = "/p", ["host"] = "h", ["port"] = "1521", ["user"] = "u", ["password"] = "pw",
                ["token"] = "t", ["sid"] = "s", ["service"] = "sv", ["schema"] = "sc", ["dbURL"] = "jdbc:x", ["dbDriver"] = "drv", ["walletPath"] = "/w", ["repoWallet"] = "True"
            };

            foreach ( var pair in expected )
                Assert.Equal(pair.Value, (string)body[pair.Key]);
        }

        [Fact(DisplayName = "ConnectionTests - TheTypeAndSubtype_OfAConnectionTheServerGivesNoSubtype_AreReadWithoutFailing_AndByName")]
        public async Task TheTypeAndSubtype_OfAConnectionTheServerGivesNoSubtype_AreReadWithoutFailing_AndByName()
        {
            using var stub = Stub(refuse: line => line.StartsWith("GET " + _connections + "/Mssql ") ? (HttpStatusCode.OK, @"{""name"":""Mssql"",""type"":""DB"",""subtype"":""MS_SQL""}") : null);

            var server = GetServer(stub);

            // A connection without a subtype, as the server answers for one it has none for, is of the unknown subtype, not a failure to read it.
            var none = await server.GetConnectionAsync("Existing", TestContext.Current.CancellationToken);

            Assert.Equal(EssDatasourceConnectionType.FILE,       none.ConnectionType);
            Assert.Equal(EssDatasourceConnectionSubtype.UNKNOWN, none.ConnectionSubtype);

            // The server spells the subtype of a Microsoft SQL Server connection with an underscore, which EssSharp's enumeration does not.
            var mssql = await server.GetConnectionAsync("Mssql", TestContext.Current.CancellationToken);

            Assert.Equal(EssDatasourceConnectionType.DB,        mssql.ConnectionType);
            Assert.Equal(EssDatasourceConnectionSubtype.MSSQL, mssql.ConnectionSubtype);
        }

        [Fact(DisplayName = "ConnectionTests - GetDependentConnections_IsTheSyncCounterOfGetDependentConnectionsAsync")]
        public async Task GetDependentConnections_IsTheSyncCounterOfGetDependentConnectionsAsync()
        {
            using var stub = Stub(refuse: line => line.Contains("/getdependentconnections") ? (HttpStatusCode.OK, @"[""One"",""Two""]") : null);

            var connection = await GetServer(stub).GetConnectionAsync("Existing", TestContext.Current.CancellationToken);

            Assert.Equal(new[] { "One", "Two" }, (await Task.Run(() => connection.GetDependentConnections(), TestContext.Current.CancellationToken)).Select(dependent => dependent.Name));
        }

        [Fact(DisplayName = "ConnectionTests - GetDependentConnectionsAsync_WhenTheServerAnswersNothing_GivesNoConnection")]
        public async Task GetDependentConnectionsAsync_WhenTheServerAnswersNothing_GivesNoConnection()
        {
            using var stub = Stub(refuse: line => line.Contains("/getdependentconnections") ? (HttpStatusCode.OK, string.Empty) : null);

            var connection = await GetServer(stub).GetConnectionAsync("Existing", TestContext.Current.CancellationToken);

            Assert.Empty(await connection.GetDependentConnectionsAsync(TestContext.Current.CancellationToken));
        }

        [Fact(DisplayName = "ConnectionTests - UpdateAsync_WhenTheServerAnswersNothing_Throws_AndKeepsTheConnectionAsItWas")]
        public async Task UpdateAsync_WhenTheServerAnswersNothing_Throws_AndKeepsTheConnectionAsItWas()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.OK, string.Empty) : null);

            var connection = await GetServer(stub).GetConnectionAsync("Existing", TestContext.Current.CancellationToken);
            var exception  = await Assert.ThrowsAsync<Exception>(() => connection.UpdateAsync(new EssDatasourceConnectionOptions { Type = EssDatasourceConnectionType.FILE, Path = "/gallery" }, TestContext.Current.CancellationToken));

            Assert.Contains("Received an empty or invalid response.", exception.Message);
            Assert.Equal("/shared", connection.Path);
        }

        [Fact(DisplayName = "ConnectionTests - UploadWalletAsync_WhenTheServerAnswersNothing_Throws")]
        public async Task UploadWalletAsync_WhenTheServerAnswersNothing_Throws()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.OK, string.Empty) : null);

            var connection = await GetServer(stub).GetConnectionAsync("Existing", TestContext.Current.CancellationToken);
            var exception  = await Assert.ThrowsAsync<Exception>(() => connection.UploadWalletAsync(new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken));

            Assert.Contains("Received an empty or invalid response.", exception.Message);
        }

        [Fact(DisplayName = "ConnectionTests - UploadWalletAsync_OfAConnectionOfAnApplication_WhenTheServerRefuses_NamesTheApplication")]
        public async Task UploadWalletAsync_OfAConnectionOfAnApplication_WhenTheServerRefuses_NamesTheApplication()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Refused."",""errorCode"":1}") : null);

            var connection = await (await GetApplicationAsync(stub)).GetConnectionAsync("Existing", TestContext.Current.CancellationToken);
            var exception  = await Assert.ThrowsAsync<Exception>(() => connection.UploadWalletAsync(new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to upload the wallet of connection ""Existing"" of application ""Sample""", exception.Message);
            Assert.Contains("Refused.", exception.Message);
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Gives the name that the server knows a subtype by.
        /// </summary>
        /// <param name="subtype">The subtype.</param>
        private static string Wire( EssDatasourceConnectionSubtype subtype ) => subtype == EssDatasourceConnectionSubtype.MSSQL ? "MS_SQL" : subtype.ToString();

        /// <summary>
        /// Gives options of a connection to files.
        /// </summary>
        /// <param name="name">The name of the connection.</param>
        private static EssDatasourceConnectionOptions FileOptions( string name ) =>
            new EssDatasourceConnectionOptions(name, EssDatasourceConnectionType.FILE) { Path = "/shared" };

        /// <summary>
        /// Gets a server for the stub.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static IEssServer GetServer( LoopbackEssbaseStub stub ) => new EssServer(stub.BasePath, "admin", "password");

        /// <summary>
        /// Gets the application Sample from the stub.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static async Task<IEssApplication> GetApplicationAsync( LoopbackEssbaseStub stub ) =>
            await GetServer(stub).GetApplicationAsync("Sample", TestContext.Current.CancellationToken);

        /// <summary>
        /// Returns the request line of a request as it arrived.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static string RequestLine( string request ) => request.Substring(0, request.IndexOf("\r\n", StringComparison.Ordinal));

        /// <summary>
        /// Returns the body of a request as it arrived.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static string Body( string request ) => request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);

        /// <summary>
        /// Starts a stub that answers as the server does for the application Sample and for its connections and those of the server, which
        /// all are connections to files by the name they are asked for, and answers what the function gives it a different answer for.
        /// </summary>
        /// <param name="refuse">Gives the status and the body to answer a request line with, or null to answer as the stub does.</param>
        private static LoopbackEssbaseStub Stub( Func<string, (HttpStatusCode StatusCode, string Body)?> refuse = null ) => new LoopbackEssbaseStub()
        {
            ResponseProvider = requestLine =>
            {
                if ( refuse?.Invoke(requestLine) is { } answer )
                    return answer;

                var parts = requestLine.Split(' ');
                var path  = parts[1].Split('?')[0];

                switch ( parts[0] )
                {
                    case "GET":
                        if ( path == _root + "/applications/Sample" )
                            return (HttpStatusCode.OK, @"{""name"":""Sample"",""status"":""started""}");

                        // A connection by the name it is asked for, as the server gives it: the pool sizes are its own.
                        if ( path.StartsWith(_connections + "/") || path.StartsWith(_appRoot + "/") )
                            return (HttpStatusCode.OK, $@"{{""name"":{JToken.FromObject(Uri.UnescapeDataString(path.Substring(path.LastIndexOf('/') + 1))).ToString(Newtonsoft.Json.Formatting.None)},""type"":""FILE"",""path"":""/shared"",""minPoolSize"":5,""maxPoolSize"":50}}");

                        break;
                }

                return (HttpStatusCode.OK, "{}");
            }
        };

        #endregion
    }
}
