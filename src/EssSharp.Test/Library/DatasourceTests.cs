using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using Newtonsoft.Json.Linq;
using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of the datasources of a server and of an application, against a loopback stub that answers as the server does: nothing
    /// for a datasource that was made or deleted, the datasource as it keeps it for a change, the records of a query as text that is a success
    /// even when the query failed, the names of the datasources in a list of pages, and a refusal with the server's message.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class DatasourceTests
    {
        private const string _root        = "/essbase/rest/v1";
        private const string _datasources = _root + "/datasources";
        private const string _appRoot     = _root + "/applications/Sample/datasources";

        private const string _full = @"{""name"":""Existing"",""description"":""About it"",""connection"":""Conn"",""type"":""DELIMITEDFILE"",""delimiter"":"";"",""headerRow"":1,""startRow"":3,""endRow"":9,""sheet"":""Data"",""application"":""Sample"",""cube"":""Basic"",""query"":""SELECT 1"","
                                    + @"""columns"":{""Column"":[{""name"":""STATE"",""type"":""STRING"",""index"":1,""format"":""x""},{""name"":""WHEN"",""type"":""TIMESTAMP"",""index"":-1}]},"
                                    + @"""queryParameters"":[{""index"":1,""name"":""p"",""defaultValue"":""d"",""required"":true,""useSubVariable"":true,""subVariableName"":""CurMonth"",""type"":""LONG""}]}";

        #region Make

        [Theory(DisplayName = "DatasourceTests - CreateDatasourceAsync_PostsTheOptions_AndGivesTheDatasourceByTheTrimmedName"), InlineData(false), InlineData(true)]
        public async Task CreateDatasourceAsync_PostsTheOptions_AndGivesTheDatasourceByTheTrimmedName( bool application )
        {
            using var stub = Stub();

            var options = new EssDatasourceOptions(" Made ", "Conn", EssDatasourceType.DELIMITEDFILE)
            {
                Description     = "About it",
                Delimiter       = ";",
                HeaderRow       = 0,
                StartRow        = 3,
                EndRow          = 9,
                Sheet           = "Data",
                Columns         = new List<EssDatasourceColumn> { new EssDatasourceColumn("STATE", EssDatasourceColumnType.STRING, 1, "x"), new EssDatasourceColumn("WHEN", EssDatasourceColumnType.TIMESTAMP) },
                QueryParameters = new List<EssDatasourceQueryParameter> { new EssDatasourceQueryParameter("p", EssDatasourceColumnType.LONG, "d", true, 1, "CurMonth") }
            };

            var datasource = application
                ? (IEssDatasource) await (await GetApplicationAsync(stub)).CreateDatasourceAsync(options, TestContext.Current.CancellationToken)
                : await GetServer(stub).CreateDatasourceAsync(options, TestContext.Current.CancellationToken);

            var root     = application ? _appRoot : _datasources;
            var requests = stub.Requests.Where(request => !RequestLine(request).StartsWith("GET " + _root + "/applications/Sample HTTP")).ToList();
            var body     = JObject.Parse(Body(requests[0]));

            Assert.Equal($"POST {root} HTTP/1.1", RequestLine(requests[0]));
            Assert.Contains("Content-Type: application/json", requests[0]);
            Assert.Equal(" Made ",          (string)body["name"]);
            Assert.Equal("Conn",            (string)body["connection"]);
            Assert.Equal("DELIMITEDFILE",   (string)body["type"]);
            Assert.Equal("About it",        (string)body["description"]);
            Assert.Equal(";",               (string)body["delimiter"]);
            Assert.Equal(0,                 (int)body["headerRow"]);
            Assert.Equal(3,                 (int)body["startRow"]);
            Assert.Equal(9,                 (int)body["endRow"]);
            Assert.Equal("Data",            (string)body["sheet"]);

            // The server reads the columns as {"Column": [...]}, and refuses the datasource for the name that the document gives them.
            Assert.Equal(new[] { ("STATE", "STRING", 1, "x"), ("WHEN", "TIMESTAMP", -1, (string)null) },
                         body["columns"]["Column"].Select(column => ((string)column["name"], (string)column["type"], (int)column["index"], (string)column["format"])));
            Assert.False(body.ContainsKey("delimeter"));

            var parameter = body["queryParameters"].Single();

            Assert.Equal(("p", "LONG", "d", true, 1, true, "CurMonth"),
                         ((string)parameter["name"], (string)parameter["type"], (string)parameter["defaultValue"], (bool)parameter["required"], (int)parameter["index"], (bool)parameter["useSubVariable"], (string)parameter["subVariableName"]));

            // The server answers nothing and keeps the name trimmed, so the datasource is read by that name.
            Assert.Equal($"GET {root}/Made HTTP/1.1", RequestLine(requests[1]));
            Assert.Equal("Made", datasource.Name);
            Assert.Equal(EssType.Datasource, datasource.Type);

            if ( application )
                Assert.NotNull(((IEssApplicationDatasource) datasource).Application);
        }

        [Fact(DisplayName = "DatasourceTests - CreateDatasourceAsync_WithNoHeaderRow_SendsNone_AndWithZero_SendsZero_ForTheServerRefusesAFileOfNeither")]
        public async Task CreateDatasourceAsync_WithNoHeaderRow_SendsNone_AndWithZero_SendsZero_ForTheServerRefusesAFileOfNeither()
        {
            using var stub = Stub();

            var server  = GetServer(stub);
            var options = new EssDatasourceOptions("a", "Conn", EssDatasourceType.DB) { QueryText = "SELECT STATE FROM MARKET" };

            await server.CreateDatasourceAsync(options, TestContext.Current.CancellationToken);

            // None is sent as nothing, or as null, and is not zero, which a datasource of files takes for a header row of none.
            Assert.True(JObject.Parse(Body(stub.Requests.First(request => request.StartsWith("POST ")))).TryGetValue("headerRow", out var none) ? none.Type == JTokenType.Null : true);

            stub.Requests.Clear();

            options.HeaderRow = 0;

            await server.CreateDatasourceAsync(options, TestContext.Current.CancellationToken);

            Assert.Equal(0, (int)JObject.Parse(Body(stub.Requests.First(request => request.StartsWith("POST "))))["headerRow"]);
        }

        [Fact(DisplayName = "DatasourceTests - EveryDatasourceTypeAndColumnType_IsSentByItsName_AsTheServerKnowsIt")]
        public async Task EveryDatasourceTypeAndColumnType_IsSentByItsName_AsTheServerKnowsIt()
        {
            using var stub = Stub();

            var server = GetServer(stub);

            foreach ( var type in Enum.GetValues(typeof(EssDatasourceType)).Cast<EssDatasourceType>().Where(type => type != EssDatasourceType.UNKNOWN) )
            {
                stub.Requests.Clear();

                await server.CreateDatasourceAsync(new EssDatasourceOptions("a", "Conn", type), TestContext.Current.CancellationToken);

                // The server knows the type MSSQL as MS_SQL, and every other by the name that it has here.
                Assert.Equal(type == EssDatasourceType.MSSQL ? "MS_SQL" : type.ToString(), (string)JObject.Parse(Body(stub.Requests.First(request => request.StartsWith("POST "))))["type"]);
            }

            foreach ( var type in Enum.GetValues(typeof(EssDatasourceColumnType)).Cast<EssDatasourceColumnType>().Where(type => type != EssDatasourceColumnType.UNKNOWN) )
            {
                stub.Requests.Clear();

                var options = new EssDatasourceOptions("a", "Conn", EssDatasourceType.DB)
                {
                    Columns         = new List<EssDatasourceColumn> { new EssDatasourceColumn("c", type) },
                    QueryParameters = new List<EssDatasourceQueryParameter> { new EssDatasourceQueryParameter("p", type) }
                };

                await server.CreateDatasourceAsync(options, TestContext.Current.CancellationToken);

                var body = JObject.Parse(Body(stub.Requests.First(request => request.StartsWith("POST "))));

                Assert.Equal(type.ToString(), (string)body["columns"]["Column"][0]["type"]);
                Assert.Equal(type.ToString(), (string)body["queryParameters"][0]["type"]);
            }
        }

        [Theory(DisplayName = "DatasourceTests - CreateDatasourceAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage"), InlineData(false), InlineData(true)]
        public async Task CreateDatasourceAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage( bool application )
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""No connection exists with name 'Conn'."",""errorCode"":1}") : null);

            var options = new EssDatasourceOptions("Refused", "Conn", EssDatasourceType.DB);
            var ct      = TestContext.Current.CancellationToken;
            var create  = application ? (Func<Task>)(async () => await (await GetApplicationAsync(stub)).CreateDatasourceAsync(options, ct)) : async () => await GetServer(stub).CreateDatasourceAsync(options, ct);

            var exception = await Assert.ThrowsAsync<Exception>(create);

            Assert.Contains(@"Unable to create datasource ""Refused""", exception.Message);
            Assert.Contains("No connection exists with name 'Conn'.", exception.Message);
        }

        [Fact(DisplayName = "DatasourceTests - CreateDatasourceAsync_WhenCancelled_ThrowsTheCancellationAsItIs")]
        public async Task CreateDatasourceAsync_WhenCancelled_ThrowsTheCancellationAsItIs()
        {
            using var stub   = Stub();
            using var source = new CancellationTokenSource();

            source.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => GetServer(stub).CreateDatasourceAsync(DbOptions("a"), source.Token));
        }

        [Fact(DisplayName = "DatasourceTests - CreateDatasource_IsTheSyncCounterOfCreateDatasourceAsync")]
        public async Task CreateDatasource_IsTheSyncCounterOfCreateDatasourceAsync()
        {
            using var stub = Stub();

            var application = await GetApplicationAsync(stub);
            var server      = GetServer(stub);

            await Task.Run(() =>
            {
                Assert.Equal("a", server.CreateDatasource(DbOptions("a")).Name);
                Assert.Equal("b", application.CreateDatasource(DbOptions("b")).Name);
            }, TestContext.Current.CancellationToken);
        }

        [Theory(DisplayName = "DatasourceTests - ADatasourceName_WithSpacesAndSymbols_IsEscapedInThePath")]
        [InlineData("a b",     "a%20b")]
        [InlineData("a#b",     "a%23b")]
        [InlineData("a%b",     "a%25b")]
        [InlineData("café", "caf%C3%A9")]
        public async Task ADatasourceName_WithSpacesAndSymbols_IsEscapedInThePath( string name, string escaped )
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.OK, $@"{{""name"":{JToken.FromObject(name).ToString(Newtonsoft.Json.Formatting.None)},""connection"":""Conn"",""type"":""DB""}}") : null);

            var datasource = await GetServer(stub).CreateDatasourceAsync(DbOptions(name), TestContext.Current.CancellationToken);

            Assert.Contains(stub.Requests, request => RequestLine(request) == $"GET {_datasources}/{escaped} HTTP/1.1");
            Assert.Equal(name, datasource.Name);

            await datasource.UpdateAsync(DbOptions(name), TestContext.Current.CancellationToken);
            await datasource.DeleteAsync(TestContext.Current.CancellationToken);

            Assert.Contains(stub.Requests, request => RequestLine(request) == $"PUT {_datasources}/{escaped} HTTP/1.1");
            Assert.Contains(stub.Requests, request => RequestLine(request) == $"DELETE {_datasources}/{escaped} HTTP/1.1");
        }

        #endregion

        #region Validation

        public static IEnumerable<object[]> BadOptions()
        {
            yield return new object[] { null,                                                                                                                                    typeof(ArgumentNullException), "Options are required" };
            yield return new object[] { new EssDatasourceOptions { ConnectionName = "Conn", Type = EssDatasourceType.DB },                                                                           typeof(ArgumentException),     "A name is required" };
            yield return new object[] { new EssDatasourceOptions("  ",  "Conn", EssDatasourceType.DB),                                                                           typeof(ArgumentException),     "A name is required" };
            yield return new object[] { new EssDatasourceOptions { Name = "a", Type = EssDatasourceType.DB },                                                                           typeof(ArgumentException),     "The name of a connection is required" };
            yield return new object[] { new EssDatasourceOptions("a",   " ",    EssDatasourceType.DB),                                                                           typeof(ArgumentException),     "The name of a connection is required" };
            yield return new object[] { new EssDatasourceOptions("a",   "Conn", EssDatasourceType.UNKNOWN),                                                                      typeof(ArgumentException),     "is not a type that the server makes a datasource of" };
            yield return new object[] { new EssDatasourceOptions("a",   "Conn", (EssDatasourceType)99),                                                                          typeof(ArgumentException),     "is not a type that the server makes a datasource of" };
            yield return new object[] { new EssDatasourceOptions("a",   "Conn", EssDatasourceType.DB) { Columns = new List<EssDatasourceColumn> { null } },                      typeof(ArgumentException),     "A column of datasource" };
            yield return new object[] { new EssDatasourceOptions("a",   "Conn", EssDatasourceType.DB) { Columns = new List<EssDatasourceColumn> { new EssDatasourceColumn("") } }, typeof(ArgumentException),     "needs a name" };
            yield return new object[] { new EssDatasourceOptions("a",   "Conn", EssDatasourceType.DB) { Columns = new List<EssDatasourceColumn> { new EssDatasourceColumn("c", EssDatasourceColumnType.UNKNOWN) } }, typeof(ArgumentException), "is not one of EssDatasourceColumnType" };
            yield return new object[] { new EssDatasourceOptions("a",   "Conn", EssDatasourceType.DB) { Columns = new List<EssDatasourceColumn> { new EssDatasourceColumn("c", (EssDatasourceColumnType)99) } }, typeof(ArgumentException), "is not one of EssDatasourceColumnType" };
            yield return new object[] { new EssDatasourceOptions("a",   "Conn", EssDatasourceType.DB) { QueryParameters = new List<EssDatasourceQueryParameter> { null } },     typeof(ArgumentException),     "A parameter of the query" };
            yield return new object[] { new EssDatasourceOptions("a",   "Conn", EssDatasourceType.DB) { QueryParameters = new List<EssDatasourceQueryParameter> { new EssDatasourceQueryParameter(" ") } }, typeof(ArgumentException), "needs a name" };
            yield return new object[] { new EssDatasourceOptions("a",   "Conn", EssDatasourceType.DB) { QueryParameters = new List<EssDatasourceQueryParameter> { new EssDatasourceQueryParameter("p", EssDatasourceColumnType.UNKNOWN) } }, typeof(ArgumentException), "is not one of EssDatasourceColumnType" };
        }

        [Theory(DisplayName = "DatasourceTests - EveryMemberThatTakesOptions_GivenBadOptions_Throws_AndAsksTheServerNothing")]
        [MemberData(nameof(BadOptions))]
        public async Task EveryMemberThatTakesOptions_GivenBadOptions_Throws_AndAsksTheServerNothing( EssDatasourceOptions options, Type type, string message )
        {
            using var stub = Stub();

            var application = await GetApplicationAsync(stub);
            var server      = GetServer(stub);
            var datasource  = await server.GetDatasourceAsync("a", TestContext.Current.CancellationToken);
            var requests    = stub.Requests.Count;
            var ct          = TestContext.Current.CancellationToken;

            var calls = new List<Func<Task>>
            {
                () => server.CreateDatasourceAsync(options, ct),
                () => application.CreateDatasourceAsync(options, ct)
            };

            // The name of a change is the datasource's own, so it is not refused for having none.
            if ( !message.StartsWith("A name") )
                calls.Add(() => datasource.UpdateAsync(options, ct));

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

        #region Reads

        [Fact(DisplayName = "DatasourceTests - TheProperties_GiveWhatTheServerKeepsOfTheDatasource")]
        public async Task TheProperties_GiveWhatTheServerKeepsOfTheDatasource()
        {
            using var stub = Stub();

            var datasource = await GetServer(stub).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);

            Assert.Equal(EssDatasourceType.DELIMITEDFILE, datasource.DatasourceType);
            Assert.Equal("About it",  datasource.Description);
            Assert.Equal("SELECT 1",  datasource.QueryText);
            Assert.Equal(";",         datasource.Delimiter);
            Assert.Equal(1,           datasource.HeaderRow);
            Assert.Equal(3,           datasource.StartRow);
            Assert.Equal(9,           datasource.EndRow);
            Assert.Equal("Data",      datasource.Sheet);
            Assert.Equal("Sample",    datasource.SourceApplicationName);
            Assert.Equal("Basic",     datasource.SourceCubeName);
            Assert.Equal("Conn",      datasource.ConnectionName);

            Assert.Equal(new[] { ("STATE", EssDatasourceColumnType.STRING, 1, "x"), ("WHEN", EssDatasourceColumnType.TIMESTAMP, -1, (string)null) },
                         datasource.Columns.Select(column => (column.Name, column.Type, column.Index, column.Format)));

            var parameter = Assert.Single(datasource.QueryParameters);

            Assert.Equal(("p", EssDatasourceColumnType.LONG, "d", true, 1, true, "CurMonth"),
                         (parameter.Name, parameter.Type, parameter.DefaultValue, parameter.Required, parameter.Index, parameter.UseSubVariable, parameter.SubVariableName));
        }

        [Fact(DisplayName = "DatasourceTests - TheProperties_OfADatasourceTheServerLists_AreEmptyOrNull_ExceptWhatTheListGives")]
        public async Task TheProperties_OfADatasourceTheServerLists_AreEmptyOrNull_ExceptWhatTheListGives()
        {
            using var stub = Stub();

            var datasource = Assert.Single(await GetServer(stub).GetDatasourcesAsync(TestContext.Current.CancellationToken));

            Assert.Equal("Listed", datasource.Name);
            Assert.Equal(EssDatasourceType.DB, datasource.DatasourceType);
            Assert.Null(datasource.Description);
            Assert.Null(datasource.QueryText);
            Assert.Null(datasource.HeaderRow);
            Assert.Equal(0, datasource.StartRow);
            Assert.Empty(datasource.Columns);
            Assert.Empty(datasource.QueryParameters);
        }

        [Fact(DisplayName = "DatasourceTests - EveryDatasourceTypeTheServerKnows_IsReadByItsName")]
        public async Task EveryDatasourceTypeTheServerKnows_IsReadByItsName()
        {
            foreach ( var type in Enum.GetValues(typeof(EssDatasourceType)).Cast<EssDatasourceType>().Where(type => type != EssDatasourceType.UNKNOWN) )
            {
                using var stub = Stub(refuse: line => line.StartsWith("GET " + _datasources + "/") ? (HttpStatusCode.OK, $@"{{""name"":""a"",""connection"":""Conn"",""type"":""{(type == EssDatasourceType.MSSQL ? "MS_SQL" : type.ToString())}""}}") : null);

                Assert.Equal(type, (await GetServer(stub).GetDatasourceAsync("a", TestContext.Current.CancellationToken)).DatasourceType);
            }
        }

        [Fact(DisplayName = "DatasourceTests - GetDatasourceAsync_OfAnApplication_GetsTheDatasourceOfTheApplication")]
        public async Task GetDatasourceAsync_OfAnApplication_GetsTheDatasourceOfTheApplication()
        {
            using var stub = Stub();

            var application = await GetApplicationAsync(stub);
            var datasource  = await application.GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_appRoot}/Existing HTTP/1.1", RequestLine(stub.Requests.Last()));
            Assert.Equal("Existing", datasource.Name);
            Assert.Same(application, datasource.Application);
            Assert.Equal("Sample.Existing", datasource.ToString());
        }

        [Fact(DisplayName = "DatasourceTests - GetDatasourceAsync_WhenTheServerRefuses_NamesTheDatasourceAndTheApplication")]
        public async Task GetDatasourceAsync_WhenTheServerRefuses_NamesTheDatasourceAndTheApplication()
        {
            using var stub = Stub(refuse: line => line.StartsWith("GET " + _appRoot + "/") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""No datasource exists with name 'Missing'."",""errorCode"":1}") : null);

            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await GetApplicationAsync(stub)).GetDatasourceAsync("Missing", TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to get datasource ""Missing"" of application ""Sample""", exception.Message);
            Assert.Contains("No datasource exists with name 'Missing'.", exception.Message);
        }

        [Fact(DisplayName = "DatasourceTests - GetDatasourcesAsync_OfAnApplication_GetsEveryPage_UntilTheServerHasNoMore")]
        public async Task GetDatasourcesAsync_OfAnApplication_GetsEveryPage_UntilTheServerHasNoMore()
        {
            using var stub = Stub(refuse: line =>
            {
                if ( !line.StartsWith("GET " + _appRoot + "?") )
                    return null;

                return line.Contains("offset=0")
                    ? (HttpStatusCode.OK, @"{""items"":[{""name"":""One"",""connection"":""Conn"",""type"":""DB""},{""name"":""Two"",""connection"":""Conn"",""type"":""DB""}],""offset"":0,""limit"":2,""count"":2,""totalResults"":3,""hasMore"":true}")
                    : (HttpStatusCode.OK, @"{""items"":[{""name"":""Three"",""connection"":""Conn"",""type"":""DB""}],""offset"":2,""limit"":2,""count"":1,""totalResults"":3,""hasMore"":false}");
            });

            var application = await GetApplicationAsync(stub);
            var datasources = await application.GetDatasourcesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(new[] { "One", "Two", "Three" }, datasources.Select(datasource => datasource.Name));
            Assert.All(datasources, datasource => Assert.Same(application, datasource.Application));

            var lines = stub.Requests.Select(RequestLine).Where(line => line.StartsWith("GET " + _appRoot)).ToList();

            Assert.Equal(2, lines.Count);
            Assert.Contains("offset=0", lines[0]);
            Assert.Contains("offset=2", lines[1]);
        }

        [Fact(DisplayName = "DatasourceTests - GetDatasourcesAsync_OfAnApplication_StopsWhenAPageIsEmpty_ThoughTheServerSaysThereIsMore")]
        public async Task GetDatasourcesAsync_OfAnApplication_StopsWhenAPageIsEmpty_ThoughTheServerSaysThereIsMore()
        {
            using var stub = Stub(refuse: line => line.StartsWith("GET " + _appRoot + "?") ? (HttpStatusCode.OK, @"{""items"":[],""offset"":0,""limit"":50,""count"":0,""totalResults"":9,""hasMore"":true}") : null);

            Assert.Empty(await (await GetApplicationAsync(stub)).GetDatasourcesAsync(TestContext.Current.CancellationToken));
            Assert.Single(stub.Requests, request => RequestLine(request).StartsWith("GET " + _appRoot));
        }

        [Fact(DisplayName = "DatasourceTests - GetDatasourcesAsync_OfTheServer_GetsEveryPage_UntilTheServerHasNoMore")]
        public async Task GetDatasourcesAsync_OfTheServer_GetsEveryPage_UntilTheServerHasNoMore()
        {
            using var stub = Stub(refuse: line =>
            {
                if ( !line.StartsWith("GET " + _datasources + "?") )
                    return null;

                return line.Contains("offset=0")
                    ? (HttpStatusCode.OK, @"{""items"":[{""name"":""One"",""connection"":""Conn"",""type"":""DB""},{""name"":""Two"",""connection"":""Conn"",""type"":""DB""}],""offset"":0,""limit"":2,""count"":2,""totalResults"":3,""hasMore"":true}")
                    : (HttpStatusCode.OK, @"{""items"":[{""name"":""Three"",""connection"":""Conn"",""type"":""DB""}],""offset"":2,""limit"":2,""count"":1,""totalResults"":3,""hasMore"":false}");
            });

            var datasources = await GetServer(stub).GetDatasourcesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(new[] { "One", "Two", "Three" }, datasources.Select(datasource => datasource.Name));

            var lines = stub.Requests.Select(RequestLine).Where(line => line.StartsWith("GET " + _datasources)).ToList();

            Assert.Equal(2, lines.Count);
            Assert.Contains("offset=0", lines[0]);
            Assert.Contains("offset=2", lines[1]);
        }

        [Fact(DisplayName = "DatasourceTests - GetDatasourcesAsync_OfTheServer_StopsWhenAPageIsEmpty_ThoughTheServerSaysThereIsMore")]
        public async Task GetDatasourcesAsync_OfTheServer_StopsWhenAPageIsEmpty_ThoughTheServerSaysThereIsMore()
        {
            using var stub = Stub(refuse: line => line.StartsWith("GET " + _datasources + "?") ? (HttpStatusCode.OK, @"{""items"":[],""offset"":0,""limit"":50,""count"":0,""totalResults"":9,""hasMore"":true}") : null);

            Assert.Empty(await GetServer(stub).GetDatasourcesAsync(TestContext.Current.CancellationToken));
            Assert.Single(stub.Requests, request => RequestLine(request).StartsWith("GET " + _datasources));
        }

        [Fact(DisplayName = "DatasourceTests - GetDatasourcesAsync_OfTheServer_WhenTheServerRefuses_NamesTheServer")]
        public async Task GetDatasourcesAsync_OfTheServer_WhenTheServerRefuses_NamesTheServer()
        {
            using var stub = Stub(refuse: line => line.StartsWith("GET " + _datasources + "?") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Not for you."",""errorCode"":1}") : null);

            var exception = await Assert.ThrowsAsync<Exception>(() => GetServer(stub).GetDatasourcesAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith("Unable to get the datasources of server", exception.Message);
            Assert.Contains("Not for you.", exception.Message);
        }

        [Theory(DisplayName = "DatasourceTests - GetDatasourceAsync_OfAnApplication_GivenABlankName_Throws_AndAsksTheServerNothing"), InlineData(null), InlineData(""), InlineData("  ")]
        public async Task GetDatasourceAsync_OfAnApplication_GivenABlankName_Throws_AndAsksTheServerNothing( string name )
        {
            using var stub = Stub();

            var application = await GetApplicationAsync(stub);

            stub.Requests.Clear();

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => application.GetDatasourceAsync(name, TestContext.Current.CancellationToken));

            Assert.Equal("datasourceName", exception.ParamName);
            Assert.Empty(stub.Requests);
        }

        [Theory(DisplayName = "DatasourceTests - CreateDatasourceAsync_WhenTheServerMadeTheDatasourceButItCannotBeRead_SaysItWasMade_AndNotThatItFailed"), InlineData(false), InlineData(true)]
        public async Task CreateDatasourceAsync_WhenTheServerMadeTheDatasourceButItCannotBeRead_SaysItWasMade_AndNotThatItFailed( bool application )
        {
            using var stub = Stub(refuse: line => line.StartsWith("GET " + (application ? _appRoot : _datasources) + "/") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""No datasource exists with name 'Made'."",""errorCode"":1}") : null);

            var ct = TestContext.Current.CancellationToken;

            var exception = await Assert.ThrowsAsync<Exception>(async () =>
            {
                if ( application )
                    await (await GetApplicationAsync(stub)).CreateDatasourceAsync(DbOptions("Made"), ct);
                else
                    await GetServer(stub).CreateDatasourceAsync(DbOptions("Made"), ct);
            });

            // The server has the datasource, so a caller who read "Unable to create" would try again and be refused for the name.
            Assert.StartsWith(@"The datasource ""Made"" ", exception.Message);
            Assert.Contains("was made, but it cannot be read.", exception.Message);
            Assert.Contains("No datasource exists with name 'Made'.", exception.Message);
            Assert.DoesNotContain("Unable to create", exception.Message);
            Assert.Single(stub.Requests, request => request.StartsWith("POST "));
        }

        [Fact(DisplayName = "DatasourceTests - GetDatasources_IsTheSyncCounterOfGetDatasourcesAsync_AndGetDatasource_OfGetDatasourceAsync")]
        public async Task GetDatasources_IsTheSyncCounterOfGetDatasourcesAsync_AndGetDatasource_OfGetDatasourceAsync()
        {
            using var stub = Stub();

            var application = await GetApplicationAsync(stub);

            await Task.Run(() =>
            {
                Assert.Single(application.GetDatasources());
                Assert.Equal("Existing", application.GetDatasource("Existing").Name);
            }, TestContext.Current.CancellationToken);
        }

        #endregion

        #region Change

        [Theory(DisplayName = "DatasourceTests - UpdateAsync_PutsTheWholeDatasource_AndTakesTheDatasourceTheServerAnswers"), InlineData(false), InlineData(true)]
        public async Task UpdateAsync_PutsTheWholeDatasource_AndTakesTheDatasourceTheServerAnswers( bool application )
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.OK, @"{""name"":""Existing"",""connection"":""Conn"",""type"":""DB"",""description"":""Changed"",""query"":""SELECT 2""}") : null);

            var datasource = application
                ? (IEssDatasource) await (await GetApplicationAsync(stub)).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken)
                : await GetServer(stub).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);

            Assert.Equal("SELECT 1", datasource.QueryText);

            await datasource.UpdateAsync(new EssDatasourceOptions { ConnectionName = "Conn", Type = EssDatasourceType.DB, Description = "Changed", QueryText = "SELECT 2" }, TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();
            var body    = JObject.Parse(Body(request));

            Assert.Equal($"PUT {(application ? _appRoot : _datasources)}/Existing HTTP/1.1", RequestLine(request));
            Assert.Equal("Existing", (string)body["name"]);
            Assert.Equal("SELECT 2", (string)body["query"]);

            // The object has what the server answered.
            Assert.Equal("Existing", datasource.Name);
            Assert.Equal("Changed",  datasource.Description);
            Assert.Equal("SELECT 2", datasource.QueryText);
            Assert.Null(datasource.Sheet);
            Assert.Empty(datasource.Columns);
        }

        [Fact(DisplayName = "DatasourceTests - UpdateAsync_WhenTheAnswerHasNoName_KeepsTheName")]
        public async Task UpdateAsync_WhenTheAnswerHasNoName_KeepsTheName()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.OK, @"{""connection"":""Conn"",""type"":""DB""}") : null);

            var datasource = await GetServer(stub).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);

            await datasource.UpdateAsync(DbOptions("Existing"), TestContext.Current.CancellationToken);

            Assert.Equal("Existing", datasource.Name);
        }

        [Fact(DisplayName = "DatasourceTests - UpdateAsync_GivenAnotherName_Throws_AndAsksTheServerNothing_BecauseTheServerNeverRenames")]
        public async Task UpdateAsync_GivenAnotherName_Throws_AndAsksTheServerNothing_BecauseTheServerNeverRenames()
        {
            using var stub = Stub();

            var datasource = await GetServer(stub).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);
            var requests   = stub.Requests.Count;

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => datasource.UpdateAsync(DbOptions("Other"), TestContext.Current.CancellationToken));

            Assert.Contains(@"""Other"" of the options is not the name of datasource ""Existing""", exception.Message);
            Assert.Equal("options", exception.ParamName);
            Assert.Equal(requests, stub.Requests.Count);
        }

        [Theory(DisplayName = "DatasourceTests - UpdateAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage_AndKeepsTheDatasourceAsItWas"), InlineData(false), InlineData(true)]
        public async Task UpdateAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage_AndKeepsTheDatasourceAsItWas( bool application )
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""No column information found for datasource 'Existing'."",""errorCode"":1}") : null);

            var datasource = application
                ? (IEssDatasource) await (await GetApplicationAsync(stub)).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken)
                : await GetServer(stub).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);

            var exception = await Assert.ThrowsAsync<Exception>(() => datasource.UpdateAsync(DbOptions("Existing"), TestContext.Current.CancellationToken));

            Assert.Contains(application ? @"Unable to change datasource ""Existing"" of application ""Sample""" : @"Unable to change datasource ""Existing""", exception.Message);
            Assert.Contains("No column information found", exception.Message);
            Assert.Equal("SELECT 1", datasource.QueryText);
        }

        [Fact(DisplayName = "DatasourceTests - Update_IsTheSyncCounterOfUpdateAsync")]
        public async Task Update_IsTheSyncCounterOfUpdateAsync()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.OK, @"{""name"":""Existing"",""connection"":""Conn"",""type"":""DB"",""query"":""SELECT 3""}") : null);

            var datasource = await GetServer(stub).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);

            await Task.Run(() => datasource.Update(DbOptions("Existing")), TestContext.Current.CancellationToken);

            Assert.Equal("SELECT 3", datasource.QueryText);
        }

        #endregion

        #region Delete

        [Theory(DisplayName = "DatasourceTests - DeleteAsync_DeletesTheDatasourceByItsName"), InlineData(false), InlineData(true)]
        public async Task DeleteAsync_DeletesTheDatasourceByItsName( bool application )
        {
            using var stub = Stub();

            var datasource = application
                ? (IEssDatasource) await (await GetApplicationAsync(stub)).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken)
                : await GetServer(stub).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);

            await datasource.DeleteAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"DELETE {(application ? _appRoot : _datasources)}/Existing HTTP/1.1", RequestLine(stub.Requests.Last()));

            await Task.Run(() => datasource.Delete(), TestContext.Current.CancellationToken);

            Assert.Equal(2, stub.Requests.Count(request => request.StartsWith("DELETE ")));
        }

        [Fact(DisplayName = "DatasourceTests - DeleteAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage")]
        public async Task DeleteAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(refuse: line => line.StartsWith("DELETE ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""No datasource exists with name 'Existing'."",""errorCode"":1}") : null);

            var datasource = await GetServer(stub).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);

            var exception = await Assert.ThrowsAsync<Exception>(() => datasource.DeleteAsync(TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to delete datasource ""Existing""", exception.Message);
            Assert.Contains("No datasource exists", exception.Message);
        }

        #endregion

        #region Streams

        [Theory(DisplayName = "DatasourceTests - QueryStreamAsync_PostsTheQuery_AndGivesTheTextTheServerAnswersAsAStream"), InlineData(false, false, false), InlineData(true, true, false), InlineData(true, false, true), InlineData(false, true, true)]
        public async Task QueryStreamAsync_PostsTheQuery_AndGivesTheTextTheServerAnswersAsAStream( bool application, bool includeHeaders, bool metadataOnly )
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.OK, "\"STATE\"\n\"Ohio\"\n\"café\"\n") : null);

            stub.ContentType = "text/plain";

            var datasource = application
                ? (IEssDatasource) await (await GetApplicationAsync(stub)).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken)
                : await GetServer(stub).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);

            using var stream = await datasource.QueryStreamAsync(new EssDatasourceQueryInfo("SELECT STATE FROM Existing", ";"), includeHeaders, metadataOnly, TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();
            var body    = JObject.Parse(Body(request));

            Assert.Equal($"POST {(application ? _appRoot : _datasources)}/query/stream?includeHeaders={(includeHeaders ? "true" : "false")}&metaDataOnly={(metadataOnly ? "true" : "false")} HTTP/1.1", RequestLine(request));
            Assert.Equal("SELECT STATE FROM Existing", (string)body["query"]);

            // The server separates the values with commas whatever the delimiter is, and refuses a delimiter of more than one character, so none is sent.
            Assert.False(body.ContainsKey("delimiter"));

            Assert.IsType<MemoryStream>(stream);
            Assert.False(stream.CanWrite);
            Assert.Equal("\"STATE\"\n\"Ohio\"\n\"café\"\n", new StreamReader(stream).ReadToEnd());
        }

        [Fact(DisplayName = "DatasourceTests - QueryStreamAsync_WhenTheServerFailsToRunTheQueryWithASuccess_Throws_WithWhatTheServerSays")]
        public async Task QueryStreamAsync_WhenTheServerFailsToRunTheQueryWithASuccess_Throws_WithWhatTheServerSays()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.OK, "Failed to stream...\nFailed to execute query.") : null);

            stub.ContentType = "text/plain";

            var datasource = await GetServer(stub).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);
            var query      = new EssDatasourceQueryInfo("SELECT nothing FROM nowhere");

            var streamed   = await Assert.ThrowsAsync<Exception>(() => datasource.QueryStreamAsync(query, cancellationToken: TestContext.Current.CancellationToken));
            var delimited  = await Assert.ThrowsAsync<Exception>(() => datasource.QueryDelimitedStreamAsync(query, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to stream the query of datasource ""Existing""", streamed.Message);
            Assert.Contains("Failed to stream...", streamed.Message);
            Assert.Contains("Failed to execute query.", streamed.Message);
            Assert.Contains(@"Unable to stream the delimited query of datasource ""Existing""", delimited.Message);
            Assert.Contains("Failed to stream...", delimited.Message);
        }

        [Fact(DisplayName = "DatasourceTests - QueryStreamAsync_WhenTheServerAnswersNothing_GivesAnEmptyStream")]
        public async Task QueryStreamAsync_WhenTheServerAnswersNothing_GivesAnEmptyStream()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.OK, string.Empty) : null);

            stub.ContentType = "text/plain";

            var datasource = await GetServer(stub).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);

            using var stream = await datasource.QueryStreamAsync(new EssDatasourceQueryInfo("SELECT 1"), cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(0, stream.Length);
        }

        [Fact(DisplayName = "DatasourceTests - QueryStreamAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage")]
        public async Task QueryStreamAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Refused."",""errorCode"":1}") : null);

            var datasource = await (await GetApplicationAsync(stub)).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);

            var exception = await Assert.ThrowsAsync<Exception>(() => datasource.QueryStreamAsync(new EssDatasourceQueryInfo("SELECT 1"), cancellationToken: TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to stream the query of datasource ""Existing"" of application ""Sample""", exception.Message);
            Assert.Contains("Refused.", exception.Message);
        }

        [Theory(DisplayName = "DatasourceTests - QueryDelimitedStreamAsync_PostsTheQueryWithItsDelimiter_AndGivesTheTextTheServerAnswersAsAStream"), InlineData(false, false), InlineData(true, true)]
        public async Task QueryDelimitedStreamAsync_PostsTheQueryWithItsDelimiter_AndGivesTheTextTheServerAnswersAsAStream( bool includeHeaders, bool metadataOnly )
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.OK, "STATE!+-CITY<ESS-EOL>Ohio!+-Dayton<ESS-EOL>") : null);

            stub.ContentType = "text/plain";

            var datasource = await GetServer(stub).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);

            using var stream = await datasource.QueryDelimitedStreamAsync(new EssDatasourceQueryInfo("SELECT STATE, CITY FROM Existing", "|"), includeHeaders, metadataOnly, TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();

            Assert.Equal($"POST {_datasources}/customdelimited/query/stream?includeHeaders={(includeHeaders ? "true" : "false")}&metaDataOnly={(metadataOnly ? "true" : "false")} HTTP/1.1", RequestLine(request));
            Assert.Equal("|", (string)JObject.Parse(Body(request))["delimiter"]);
            Assert.Equal("STATE!+-CITY<ESS-EOL>Ohio!+-Dayton<ESS-EOL>", new StreamReader(stream).ReadToEnd());
        }

        [Fact(DisplayName = "DatasourceTests - QueryDelimitedStreamAsync_OfADatasourceOfAnApplication_IsNotSupported_AndAsksTheServerNothing")]
        public async Task QueryDelimitedStreamAsync_OfADatasourceOfAnApplication_IsNotSupported_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            var datasource = await (await GetApplicationAsync(stub)).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);
            var requests   = stub.Requests.Count;

            await Assert.ThrowsAsync<NotSupportedException>(() => datasource.QueryDelimitedStreamAsync(new EssDatasourceQueryInfo("SELECT 1"), cancellationToken: TestContext.Current.CancellationToken));
            Assert.Throws<NotSupportedException>(() => datasource.QueryDelimitedStream(new EssDatasourceQueryInfo("SELECT 1")));

            Assert.Equal(requests, stub.Requests.Count);
        }

        public static IEnumerable<object[]> BadQueries()
        {
            yield return new object[] { null,                                typeof(ArgumentNullException), "Query information is required" };
            yield return new object[] { new EssDatasourceQueryInfo(null),    typeof(ArgumentException),     "A query is required" };
            yield return new object[] { new EssDatasourceQueryInfo(""),      typeof(ArgumentException),     "A query is required" };
            yield return new object[] { new EssDatasourceQueryInfo("  \t "), typeof(ArgumentException),     "A query is required" };
        }

        [Theory(DisplayName = "DatasourceTests - EveryQuery_SendsTheValueOfEachParameterByItsName_AndNoneWithoutAValue"), InlineData(false), InlineData(true)]
        public async Task EveryQuery_SendsTheValueOfEachParameterByItsName_AndNoneWithoutAValue( bool application )
        {
            // The results of a query are read by the link that the server answers to it.
            using var stub = Stub(refuse: line => line.StartsWith("POST " + _datasources + "/query HTTP") ? (HttpStatusCode.OK, $@"{{""links"":[{{""href"":""http://localhost{_datasources}/query/data/1""}}]}}") : null);

            var ct         = TestContext.Current.CancellationToken;
            var datasource = application
                ? (IEssDatasource) await (await GetApplicationAsync(stub)).GetDatasourceAsync("Existing", ct)
                : await GetServer(stub).GetDatasourceAsync("Existing", ct);

            var given = new EssDatasourceQueryInfo("SELECT STATE FROM Existing", parameters: new Dictionary<string, List<string>>
            {
                ["state"]  = new List<string> { "New York" },
                ["month"]  = new List<string> { "Jan" },
                ["empty"]  = new List<string>(),
                ["absent"] = null
            });
            var none  = new EssDatasourceQueryInfo("SELECT STATE FROM Existing", parameters: new Dictionary<string, List<string>> { ["empty"] = new List<string>() });

            var calls = new List<Func<IEssDatasourceQueryInfo, Task>> { query => datasource.QueryAsync(query, ct), query => datasource.QueryStreamAsync(query, cancellationToken: ct) };

            // The server has no delimited stream for the datasources of an application.
            if ( !application )
                calls.Add(query => datasource.QueryDelimitedStreamAsync(query, cancellationToken: ct));

            foreach ( var call in calls )
            {
                stub.Requests.Clear();
                await call(given);

                var body = JObject.Parse(Body(stub.Requests.Single(request => request.StartsWith("POST "))));

                Assert.True(JToken.DeepEquals(JObject.Parse(@"{""state"":""New York"",""month"":""Jan""}"), body["params"]), body.ToString());

                stub.Requests.Clear();
                await call(none);

                Assert.False(JObject.Parse(Body(stub.Requests.Single(request => request.StartsWith("POST ")))).ContainsKey("params"));
            }
        }

        [Fact(DisplayName = "DatasourceTests - EveryQuery_GivenTwoValuesForAParameter_Throws_AndAsksTheServerNothing")]
        public async Task EveryQuery_GivenTwoValuesForAParameter_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            var ct         = TestContext.Current.CancellationToken;
            var datasource = await GetServer(stub).GetDatasourceAsync("Existing", ct);
            var requests   = stub.Requests.Count;
            var query      = new EssDatasourceQueryInfo("SELECT STATE FROM Existing", parameters: new Dictionary<string, List<string>> { ["state"] = new List<string> { "New York", "Ohio" } });

            foreach ( var call in new Func<Task>[] { () => datasource.QueryStreamAsync(query, cancellationToken: ct), () => datasource.QueryDelimitedStreamAsync(query, cancellationToken: ct) } )
                Assert.Equal("queryInfo", (await Assert.ThrowsAsync<ArgumentException>(call)).ParamName);

            var thrown = await Assert.ThrowsAsync<Exception>(() => datasource.QueryAsync(query, ct));

            Assert.Contains(@"parameter ""state"" has 2", thrown.Message);
            Assert.Equal(requests, stub.Requests.Count);
        }

        [Theory(DisplayName = "DatasourceTests - EveryStream_GivenNoQuery_Throws_AndAsksTheServerNothing")]
        [MemberData(nameof(BadQueries))]
        public async Task EveryStream_GivenNoQuery_Throws_AndAsksTheServerNothing( EssDatasourceQueryInfo query, Type type, string message )
        {
            using var stub = Stub();

            var datasource = await GetServer(stub).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);
            var application = await (await GetApplicationAsync(stub)).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);
            var requests   = stub.Requests.Count;
            var ct         = TestContext.Current.CancellationToken;

            foreach ( var call in new Func<Task>[] { () => datasource.QueryStreamAsync(query, false, false, ct), () => datasource.QueryDelimitedStreamAsync(query, false, false, ct), () => application.QueryStreamAsync(query, false, false, ct) } )
            {
                var exception = await Assert.ThrowsAnyAsync<ArgumentException>(call);

                Assert.Equal(type, exception.GetType());
                Assert.Contains(message, exception.Message);
                Assert.Equal("queryInfo", exception.ParamName);
            }

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "DatasourceTests - QueryStream_AndQueryDelimitedStream_AreTheSyncCountersOfTheAsyncMembers")]
        public async Task QueryStream_AndQueryDelimitedStream_AreTheSyncCountersOfTheAsyncMembers()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.OK, "\"1\"\n") : null);

            stub.ContentType = "text/plain";

            var datasource = await GetServer(stub).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);

            await Task.Run(() =>
            {
                using var streamed   = datasource.QueryStream(new EssDatasourceQueryInfo("SELECT 1"));
                using var delimited  = datasource.QueryDelimitedStream(new EssDatasourceQueryInfo("SELECT 1"));

                Assert.Equal("\"1\"\n", new StreamReader(streamed).ReadToEnd());
                Assert.Equal("\"1\"\n", new StreamReader(delimited).ReadToEnd());
            }, TestContext.Current.CancellationToken);
        }

        #endregion

        #region Answers And Options

        [Fact(DisplayName = "DatasourceTests - CreateDatasourceAsync_SendsTheApplicationAndTheCubeUnderTheirOwnNames_AndLeavesOutWhatItHasNone")]
        public async Task CreateDatasourceAsync_SendsTheApplicationAndTheCubeUnderTheirOwnNames_AndLeavesOutWhatItHasNone()
        {
            using var stub = Stub();

            var server = GetServer(stub);

            await server.CreateDatasourceAsync(new EssDatasourceOptions("c", "Conn", EssDatasourceType.ESSBASE)
            {
                ApplicationName = "Sample", CubeName = "Basic", QueryText = "SELECT 1", Columns = new List<EssDatasourceColumn> { new EssDatasourceColumn("A") }
            }, TestContext.Current.CancellationToken);

            var cube = JObject.Parse(Body(stub.Requests.First(request => request.StartsWith("POST "))));

            Assert.Equal(("Sample", "Basic"), ((string)cube["application"], (string)cube["cube"]));

            stub.Requests.Clear();

            // A datasource that has no rows, columns or parameters sends none of them, and the server keeps none of what is not sent.
            await server.CreateDatasourceAsync(new EssDatasourceOptions("d", "Conn", EssDatasourceType.DB) { QueryText = "SELECT 1" }, TestContext.Current.CancellationToken);

            var none = JObject.Parse(Body(stub.Requests.First(request => request.StartsWith("POST "))));

            Assert.All(new[] { "startRow", "endRow", "columns", "queryParameters", "application", "cube" }, key => Assert.False(none.ContainsKey(key), key));
        }

        [Fact(DisplayName = "DatasourceTests - CreateDatasourceAsync_SendsUseSubVariableAsItIs_NotAsWhetherTheParameterNamesOne")]
        public async Task CreateDatasourceAsync_SendsUseSubVariableAsItIs_NotAsWhetherTheParameterNamesOne()
        {
            using var stub = Stub();

            var options = new EssDatasourceOptions("d", "Conn", EssDatasourceType.DB)
            {
                QueryText       = "SELECT 1",
                Columns         = new List<EssDatasourceColumn> { new EssDatasourceColumn("A") },
                QueryParameters = new List<EssDatasourceQueryParameter>
                {
                    new EssDatasourceQueryParameter { Name = "p", UseSubVariable = true },
                    new EssDatasourceQueryParameter { Name = "q", SubVariableName = "x", UseSubVariable = false }
                }
            };

            await GetServer(stub).CreateDatasourceAsync(options, TestContext.Current.CancellationToken);

            Assert.Equal(new[] { true, false }, JObject.Parse(Body(stub.Requests.First(request => request.StartsWith("POST "))))["queryParameters"].Select(parameter => (bool)parameter["useSubVariable"]));
        }

        [Fact(DisplayName = "DatasourceTests - TheColumnsAndParameters_SkipWhatTheServerGivesAsNull_AndKeepUseSubVariableAsGiven")]
        public async Task TheColumnsAndParameters_SkipWhatTheServerGivesAsNull_AndKeepUseSubVariableAsGiven()
        {
            const string body = @"{""name"":""Other"",""connection"":""Conn"",""type"":""DB"",""columns"":{""Column"":[null,{""name"":""A"",""type"":""STRING"",""index"":1}]},"
                              + @"""queryParameters"":[null,{""index"":1,""name"":""p"",""type"":""STRING"",""useSubVariable"":false,""subVariableName"":""CurMonth""}]}";

            using var stub = Stub(refuse: line => line.StartsWith("GET " + _datasources + "/Other ") ? (HttpStatusCode.OK, body) : null);

            var datasource = await GetServer(stub).GetDatasourceAsync("Other", TestContext.Current.CancellationToken);
            var parameter  = Assert.Single(datasource.QueryParameters);

            Assert.Equal(new[] { "A" }, datasource.Columns.Select(column => column.Name));
            Assert.Equal(("p", "CurMonth", false), (parameter.Name, parameter.SubVariableName, parameter.UseSubVariable));
        }

        [Fact(DisplayName = "DatasourceTests - GetDatasourcesAsync_OfAnApplication_StopsAtTheTotalTheServerGives_ThoughItSaysThereIsMore")]
        public async Task GetDatasourcesAsync_OfAnApplication_StopsAtTheTotalTheServerGives_ThoughItSaysThereIsMore()
        {
            using var stub = Stub(refuse: line => line.StartsWith("GET " + _appRoot + "?")
                ? (HttpStatusCode.OK, @"{""items"":[{""name"":""One"",""connection"":""Conn"",""type"":""DB""},{""name"":""Two"",""connection"":""Conn"",""type"":""DB""}],""offset"":0,""limit"":2,""count"":2,""totalResults"":2,""hasMore"":true}")
                : null);

            var datasources = await (await GetApplicationAsync(stub)).GetDatasourcesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(new[] { "One", "Two" }, datasources.Select(datasource => datasource.Name));
            Assert.Single(stub.Requests, request => RequestLine(request).StartsWith("GET " + _appRoot));
        }

        [Fact(DisplayName = "DatasourceTests - GetDatasourceAsync_OfAnApplication_WhenTheServerAnswersNothing_Throws")]
        public async Task GetDatasourceAsync_OfAnApplication_WhenTheServerAnswersNothing_Throws()
        {
            using var stub = Stub(refuse: line => line.StartsWith("GET " + _appRoot + "/") ? (HttpStatusCode.OK, string.Empty) : null);

            var application = await GetApplicationAsync(stub);
            var exception   = await Assert.ThrowsAsync<Exception>(() => application.GetDatasourceAsync("Existing", TestContext.Current.CancellationToken));

            Assert.Contains("Received an empty or invalid response.", exception.Message);
        }

        [Fact(DisplayName = "DatasourceTests - UpdateAsync_WhenTheServerAnswersNothing_Throws_AndKeepsTheDatasourceAsItWas")]
        public async Task UpdateAsync_WhenTheServerAnswersNothing_Throws_AndKeepsTheDatasourceAsItWas()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.OK, string.Empty) : null);

            var datasource = await GetServer(stub).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);
            var options    = new EssDatasourceOptions { ConnectionName = "Other", Type = EssDatasourceType.DB, Columns = new List<EssDatasourceColumn> { new EssDatasourceColumn("A") } };
            var exception  = await Assert.ThrowsAsync<Exception>(() => datasource.UpdateAsync(options, TestContext.Current.CancellationToken));

            Assert.Contains("Received an empty or invalid response.", exception.Message);
            Assert.Equal("Conn", datasource.ConnectionName);
        }

        [Fact(DisplayName = "DatasourceTests - DeleteAsync_OfADatasourceOfAnApplication_WhenTheServerRefuses_NamesTheApplication")]
        public async Task DeleteAsync_OfADatasourceOfAnApplication_WhenTheServerRefuses_NamesTheApplication()
        {
            using var stub = Stub(refuse: line => line.StartsWith("DELETE ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Refused."",""errorCode"":1}") : null);

            var datasource = await (await GetApplicationAsync(stub)).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);
            var exception  = await Assert.ThrowsAsync<Exception>(() => datasource.DeleteAsync(TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to delete datasource ""Existing"" of application ""Sample""", exception.Message);
        }

        [Fact(DisplayName = "DatasourceTests - EveryAsyncMember_WhenCancelled_ThrowsTheCancellationAsItIs")]
        public async Task EveryAsyncMember_WhenCancelled_ThrowsTheCancellationAsItIs()
        {
            using var stub      = Stub();
            using var cancelled = new CancellationTokenSource();

            var datasource = await GetServer(stub).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);
            var options    = new EssDatasourceOptions { ConnectionName = "Conn", Type = EssDatasourceType.DB, Columns = new List<EssDatasourceColumn> { new EssDatasourceColumn("A") } };

            cancelled.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => datasource.UpdateAsync(options, cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => datasource.DeleteAsync(cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => datasource.QueryStreamAsync(new EssDatasourceQueryInfo("SELECT 1"), cancellationToken: cancelled.Token));
        }

        [Fact(DisplayName = "DatasourceTests - QueryStreamAsync_GivesARowThatSaysFailedToStream_AsData_AndTheFailureTextTrimmed")]
        public async Task QueryStreamAsync_GivesARowThatSaysFailedToStream_AsData_AndTheFailureTextTrimmed()
        {
            var answer = "\"NOTE\"\n\"Failed to stream the ball\"\n";

            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.OK, answer) : null);

            stub.ContentType = "text/plain";

            var datasource = await GetServer(stub).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);

            // Only text that begins with it is a failure: a value that says so is what the query gave.
            using ( var stream = await datasource.QueryStreamAsync(new EssDatasourceQueryInfo("SELECT NOTE FROM Existing"), cancellationToken: TestContext.Current.CancellationToken) )
                Assert.Equal(answer, new StreamReader(stream).ReadToEnd());

            answer = "Failed to stream...\nFailed to execute query.\n\n";

            var exception = await Assert.ThrowsAsync<Exception>(() => datasource.QueryStreamAsync(new EssDatasourceQueryInfo("SELECT 1"), cancellationToken: TestContext.Current.CancellationToken));

            Assert.Equal("Failed to stream...\nFailed to execute query.", exception.InnerException.Message);
        }

        [Theory(DisplayName = "DatasourceTests - EveryStream_SendsEachFlagUnderItsOwnName_WhicheverWayItIsCalled"), InlineData(false), InlineData(true)]
        public async Task EveryStream_SendsEachFlagUnderItsOwnName_WhicheverWayItIsCalled( bool application )
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.OK, "\"A\"\n") : null);

            stub.ContentType = "text/plain";

            var datasource = application
                ? (IEssDatasource) await (await GetApplicationAsync(stub)).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken)
                : await GetServer(stub).GetDatasourceAsync("Existing", TestContext.Current.CancellationToken);

            var query = new EssDatasourceQueryInfo("SELECT A FROM Existing", ";");

            // The flags differ, so a call that has them the other way round, or that gives either the other's name, is seen.
            using ( await datasource.QueryStreamAsync(query, true, false, TestContext.Current.CancellationToken) ) { }
            using ( await Task.Run(() => datasource.QueryStream(query, true, false), TestContext.Current.CancellationToken) ) { }

            var lines = stub.Requests.Where(request => request.StartsWith("POST ")).Select(RequestLine).ToList();

            Assert.Equal(2, lines.Count);
            Assert.All(lines, line => Assert.Contains("includeHeaders=true&metaDataOnly=false", line));

            if ( application )
                return;

            stub.Requests.Clear();

            using ( await datasource.QueryDelimitedStreamAsync(query, true, false, TestContext.Current.CancellationToken) ) { }
            using ( await Task.Run(() => datasource.QueryDelimitedStream(query, true, false), TestContext.Current.CancellationToken) ) { }

            lines = stub.Requests.Where(request => request.StartsWith("POST ")).Select(RequestLine).ToList();

            Assert.Equal(2, lines.Count);
            Assert.All(lines, line => Assert.Contains("includeHeaders=true&metaDataOnly=false", line));
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Gives options of a datasource of a database.
        /// </summary>
        /// <param name="name">The name of the datasource.</param>
        private static EssDatasourceOptions DbOptions( string name ) =>
            new EssDatasourceOptions(name, "Conn", EssDatasourceType.DB) { QueryText = "SELECT STATE FROM MARKET", Columns = new List<EssDatasourceColumn> { new EssDatasourceColumn("STATE") } };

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
        /// Starts a stub that answers as the server does for the application Sample and for its datasources and those of the server, which
        /// all are the datasource Existing, or by the name they are asked for when they are made, and answers what the function gives it a
        /// different answer for.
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

                        // The list has what the server lists of a datasource.
                        if ( path == _datasources || path == _appRoot )
                            return (HttpStatusCode.OK, @"{""items"":[{""name"":""Listed"",""connection"":""Conn"",""type"":""DB"",""queryParameters"":[]}],""offset"":0,""limit"":50,""count"":1,""totalResults"":1,""hasMore"":false}");

                        // A datasource that is read by the name Existing is the full one. Any other is a datasource of a database that was made by that name.
                        if ( path.StartsWith(_datasources + "/") || path.StartsWith(_appRoot + "/") )
                        {
                            var name = Uri.UnescapeDataString(path.Substring(path.LastIndexOf('/') + 1));

                            return (HttpStatusCode.OK, name == "Existing" ? _full : $@"{{""name"":{JToken.FromObject(name).ToString(Newtonsoft.Json.Formatting.None)},""connection"":""Conn"",""type"":""DB""}}");
                        }

                        break;
                }

                return (HttpStatusCode.OK, "{}");
            }
        };

        #endregion
    }
}
