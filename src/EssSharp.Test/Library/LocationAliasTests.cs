using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

using Newtonsoft.Json.Linq;
using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of the location aliases of a cube, against a loopback stub that answers as the server does: nothing for a
    /// creation, a change and a deletion, the alias by the name it is asked for or the aliases in a list, and a refusal with the server's
    /// message.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class LocationAliasTests
    {
        private const string _base    = "/essbase/rest/v1";
        private const string _root    = _base + "/applications/Sample";
        private const string _aliases = _root + "/databases/Basic/locationaliases";

        private const string _refusal = @"{""errorMessage"":""nope"",""errorCode"":1}";

        #region Make

        [Fact(DisplayName = "LocationAliasTests - CreateLocationAliasAsync_PostsTheNameAndTheTarget_ThenReadsTheAliasBackByTheTrimmedName")]
        public async Task CreateLocationAliasAsync_PostsTheNameAndTheTarget_ThenReadsTheAliasBackByTheTrimmedName()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_aliases}/Made ") ? (HttpStatusCode.OK, Alias("Made", "Target", "Cube1")) : null);

            var cube  = await GetCubeAsync(stub);
            var alias = await cube.CreateLocationAliasAsync(" Made ", "Target", "Cube1", cancellationToken: TestContext.Current.CancellationToken);

            var post = stub.Requests.Single(request => request.StartsWith("POST "));

            Assert.Equal($"POST {_aliases} HTTP/1.1", RequestLine(post));
            Assert.Contains("Content-Type: application/json", post);

            // The name is sent as it was given, and the target as the library was told it. Nothing else is sent: the server takes no other details.
            var body = JObject.Parse(Body(post));

            Assert.Equal(new[] { "aliasName", "applicationName", "applicationLevelConnection", "databaseName" }.Order(StringComparer.Ordinal),
                         body.Properties().Select(property => property.Name).Order(StringComparer.Ordinal));
            Assert.Equal(" Made ", (string)body["aliasName"]);
            Assert.Equal("Target", (string)body["applicationName"]);
            Assert.Equal("Cube1", (string)body["databaseName"]);
            Assert.False((bool)body["applicationLevelConnection"]);

            // The alias is read back by the trimmed name, after the request that made it, and is as the server answers it.
            Assert.Equal($"GET {_aliases}/Made HTTP/1.1", RequestLine(stub.Requests.Last()));
            Assert.Equal(stub.Requests.IndexOf(post) + 1, stub.Requests.Count - 1);

            Assert.Equal("Made", alias.Name);
            Assert.Equal(EssType.LocationAlias, alias.Type);
            Assert.Same(cube, alias.Cube);
            Assert.Equal("Target", alias.TargetApplicationName);
            Assert.Equal("Cube1", alias.TargetCubeName);
            Assert.Equal("http://host:9000/essbase/agent", alias.ServerName);
            Assert.Equal(string.Empty, alias.UserName);
        }

        [Fact(DisplayName = "LocationAliasTests - CreateLocationAliasAsync_ReadsTheAliasBackByTheNameTrimmedAsTheServerTrimsIt_WhichIsNotAsANoBreakSpaceIsTrimmed")]
        public async Task CreateLocationAliasAsync_ReadsTheAliasBackByTheNameTrimmedAsTheServerTrimsIt_WhichIsNotAsANoBreakSpaceIsTrimmed()
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub);

            // The server trims the characters up to the space, which are tabs and line breaks as well as spaces, and keeps a no-break space.
            var alias = await cube.CreateLocationAliasAsync(" \t\u00a0Made\u00a0\r\n ", "Target", "Basic", cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_aliases}/%C2%A0Made%C2%A0 HTTP/1.1", RawRequestLine(stub.Requests.Last()));
            Assert.Equal("\u00a0Made\u00a0", alias.Name);
        }

        [Fact(DisplayName = "LocationAliasTests - CreateLocationAliasAsync_WithAConnectionOfTheServer_SendsItsName_AsNotAnApplicationsConnection")]
        public async Task CreateLocationAliasAsync_WithAConnectionOfTheServer_SendsItsName_AsNotAnApplicationsConnection()
        {
            using var stub = Stub();

            var connection = await GetServer(stub).GetConnectionAsync("Shared", TestContext.Current.CancellationToken);

            await (await GetCubeAsync(stub)).CreateLocationAliasAsync("Made", "Target", "Cube1", connection, TestContext.Current.CancellationToken);

            var body = JObject.Parse(Body(stub.Requests.Single(request => request.StartsWith("POST "))));

            Assert.Equal("Shared", (string)body["connectionName"]);
            Assert.False((bool)body["applicationLevelConnection"]);
        }

        [Fact(DisplayName = "LocationAliasTests - CreateLocationAliasAsync_WithAConnectionOfTheApplication_SendsItsName_AsAnApplicationsConnection")]
        public async Task CreateLocationAliasAsync_WithAConnectionOfTheApplication_SendsItsName_AsAnApplicationsConnection()
        {
            using var stub = Stub();

            var connection = await (await GetApplicationAsync(stub)).GetConnectionAsync("Private", TestContext.Current.CancellationToken);

            await (await GetCubeAsync(stub)).CreateLocationAliasAsync("Made", "Target", "Cube1", connection, TestContext.Current.CancellationToken);

            var body = JObject.Parse(Body(stub.Requests.Single(request => request.StartsWith("POST "))));

            Assert.Equal("Private", (string)body["connectionName"]);
            Assert.True((bool)body["applicationLevelConnection"]);
        }

        [Fact(DisplayName = "LocationAliasTests - CreateLocationAliasAsync_WithAConnectionOfAnotherApplication_Throws_AndAsksTheServerNothing")]
        public async Task CreateLocationAliasAsync_WithAConnectionOfAnotherApplication_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            // The server would look the name up in the application of the cube, and take the connection of that name there.
            var connection = await (await GetServer(stub).GetApplicationAsync("Other", TestContext.Current.CancellationToken)).GetConnectionAsync("Private", TestContext.Current.CancellationToken);
            var cube       = await GetCubeAsync(stub);
            var requests   = stub.Requests.Count;

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateLocationAliasAsync("Made", "Target", "Basic", connection, TestContext.Current.CancellationToken));

            Assert.Equal("connection", exception.ParamName);
            Assert.Contains(@"""Private""", exception.Message);
            Assert.Contains(@"""Other""", exception.Message);
            Assert.Contains(@"""Sample""", exception.Message);
            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "LocationAliasTests - CreateLocationAliasAsync_WithAConnectionOfTheApplicationInAnotherCase_AsksTheServer")]
        public async Task CreateLocationAliasAsync_WithAConnectionOfTheApplicationInAnotherCase_AsksTheServer()
        {
            using var stub = Stub();

            // The server matches the name of an application without regard to case, and gives the application by the name it was asked by.
            var connection = await (await GetServer(stub).GetApplicationAsync("SAMPLE", TestContext.Current.CancellationToken)).GetConnectionAsync("Private", TestContext.Current.CancellationToken);

            await (await GetCubeAsync(stub)).CreateLocationAliasAsync("Made", "Target", "Basic", connection, TestContext.Current.CancellationToken);

            Assert.True((bool)JObject.Parse(Body(stub.Requests.Single(request => request.StartsWith("POST "))))["applicationLevelConnection"]);
        }

        [Fact(DisplayName = "LocationAliasTests - AnAliasMadeWithAConnection_HasTheServerAndTheUserTheServerAnswers")]
        public async Task AnAliasMadeWithAConnection_HasTheServerAndTheUserTheServerAnswers()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_aliases}/Made ") ? (HttpStatusCode.OK, Alias("Made", server: "localhost:1423", user: "admin")) : null);

            var connection = await GetServer(stub).GetConnectionAsync("Shared", TestContext.Current.CancellationToken);
            var alias      = await (await GetCubeAsync(stub)).CreateLocationAliasAsync("Made", "Target", "Basic", connection, TestContext.Current.CancellationToken);

            Assert.Equal("localhost:1423", alias.ServerName);
            Assert.Equal("admin", alias.UserName);
        }

        [Fact(DisplayName = "LocationAliasTests - CreateLocationAliasAsync_WhenTheAnswerHasNoName_GivesTheTrimmedNameItWasGiven")]
        public async Task CreateLocationAliasAsync_WhenTheAnswerHasNoName_GivesTheTrimmedNameItWasGiven()
        {
            using var stub = Stub(refuse: line => line.StartsWith("GET ") && line.Contains("/locationaliases/") ? (HttpStatusCode.OK, "{}") : null);

            var alias = await (await GetCubeAsync(stub)).CreateLocationAliasAsync(" Made ", "Target", "Basic", cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal("Made", alias.Name);
            Assert.Null(alias.TargetApplicationName);
        }

        [Fact(DisplayName = "LocationAliasTests - CreateLocationAliasAsync_WhenTheServerRefuses_ThrowsItsMessage_AndReadsNothingBack")]
        public async Task CreateLocationAliasAsync_WhenTheServerRefuses_ThrowsItsMessage_AndReadsNothingBack()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Location alias Made already exists"",""errorCode"":1023069}") : null);

            var cube     = await GetCubeAsync(stub);
            var requests = stub.Requests.Count;

            var exception = await Assert.ThrowsAsync<Exception>(() => cube.CreateLocationAliasAsync("Made", "Target", "Basic", cancellationToken: TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to create location alias ""Made"" in cube ""Basic"".", exception.Message);
            Assert.Contains("Location alias Made already exists", exception.Message);
            Assert.NotNull(exception.InnerException);
            Assert.Single(stub.Requests.Skip(requests));
        }

        [Fact(DisplayName = "LocationAliasTests - CreateLocationAliasAsync_WhenTheReadBackFails_ThrowsThatItWasUnableToGetTheAlias_NotThatItWasUnableToMakeIt")]
        public async Task CreateLocationAliasAsync_WhenTheReadBackFails_ThrowsThatItWasUnableToGetTheAlias_NotThatItWasUnableToMakeIt()
        {
            using var stub = Stub(refuse: line => line.StartsWith("GET ") && line.Contains("/locationaliases/") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Location alias name does not exist""}") : null);

            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await GetCubeAsync(stub)).CreateLocationAliasAsync("Made", "Target", "Basic", cancellationToken: TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to get location alias ""Made"" of cube ""Basic"".", exception.Message);
            Assert.Contains("Location alias name does not exist", exception.Message);
            Assert.Contains(stub.Requests, request => request.StartsWith("POST "));
        }

        #endregion

        #region Validation

        public static IEnumerable<object[]> BadCreations()
        {
            yield return new object[] { null,  "Target", "Basic", "name" };
            yield return new object[] { "",    "Target", "Basic", "name" };
            yield return new object[] { "  ",  "Target", "Basic", "name" };
            yield return new object[] { "Made", null,    "Basic", "targetApplicationName" };
            yield return new object[] { "Made", "",      "Basic", "targetApplicationName" };
            yield return new object[] { "Made", "\t",    "Basic", "targetApplicationName" };
            yield return new object[] { "Made", "Target", null,   "targetCubeName" };
            yield return new object[] { "Made", "Target", "",     "targetCubeName" };
            yield return new object[] { "Made", "Target", " ",    "targetCubeName" };
        }

        [Theory(DisplayName = "LocationAliasTests - CreateLocationAliasAsync_GivenABlankName_OrTarget_Throws_AndAsksTheServerNothing")]
        [MemberData(nameof(BadCreations))]
        public async Task CreateLocationAliasAsync_GivenABlankName_OrTarget_Throws_AndAsksTheServerNothing( string name, string application, string cube, string parameter )
        {
            using var stub = Stub();

            var holder   = await GetCubeAsync(stub);
            var requests = stub.Requests.Count;

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => holder.CreateLocationAliasAsync(name, application, cube, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Equal(parameter, exception.ParamName);
            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "LocationAliasTests - CreateLocationAliasAsync_GivenAConnectionWithoutAName_Throws_AndAsksTheServerNothing")]
        public async Task CreateLocationAliasAsync_GivenAConnectionWithoutAName_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            // A connection that is not one of the library's, which has no name or a blank one: the server would be told of no connection, and would make an alias of its own server.
            var cube     = await GetCubeAsync(stub);
            var requests = stub.Requests.Count;

            foreach ( var name in new[] { null, "", "  ", "\t" } )
            {
                var connection = DispatchProxy.Create<IEssDatasourceConnection, NamelessConnection>();

                ((NamelessConnection)(object)connection).Name = name;

                var exception = await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateLocationAliasAsync("Made", "Target", "Basic", connection, TestContext.Current.CancellationToken));

                Assert.Equal("connection", exception.ParamName);
            }

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "LocationAliasTests - CreateLocationAliasAsync_GivenANameOrATargetOfAnyLength_AsksTheServer_WhichRefusesWhatItDoesNotTake")]
        public async Task CreateLocationAliasAsync_GivenANameOrATargetOfAnyLength_AsksTheServer_WhichRefusesWhatItDoesNotTake()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Name too long (x) in ESSAPI function EssCreateLocationAlias""}") : null);

            var cube = await GetCubeAsync(stub);

            foreach ( var (name, application, target) in new[] { (new string('n', 31), "Target", "Basic"), ("Made", new string('a', 31), "Basic"), ("Made", "Target", new string('c', 31)) } )
            {
                var exception = await Assert.ThrowsAsync<Exception>(() => cube.CreateLocationAliasAsync(name, application, target, cancellationToken: TestContext.Current.CancellationToken));

                Assert.Contains("Name too long", exception.Message);
            }

            Assert.Equal(3, stub.Requests.Count(request => request.StartsWith("POST ")));
        }

        #endregion

        #region Read

        [Fact(DisplayName = "LocationAliasTests - GetLocationAliasAsync_AsksForTheAliasByItsName_AndGivesItByTheNameTheServerAnswers")]
        public async Task GetLocationAliasAsync_AsksForTheAliasByItsName_AndGivesItByTheNameTheServerAnswers()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_aliases}/existing ") ? (HttpStatusCode.OK, Alias("Existing")) : null);

            var cube  = await GetCubeAsync(stub);
            var alias = await cube.GetLocationAliasAsync("existing", TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_aliases}/existing HTTP/1.1", RequestLine(stub.Requests.Last()));
            Assert.Equal("Existing", alias.Name);
            Assert.Equal(EssType.LocationAlias, alias.Type);
            Assert.Same(cube, alias.Cube);
            Assert.Equal("Target", alias.TargetApplicationName);
            Assert.Equal("Basic", alias.TargetCubeName);
        }

        [Fact(DisplayName = "LocationAliasTests - GetLocationAliasAsync_AsksForAnAliasWithAnAwkwardName_ByTheNameEscapedWhole")]
        public async Task GetLocationAliasAsync_AsksForAnAliasWithAnAwkwardName_ByTheNameEscapedWhole()
        {
            using var stub = Stub();

            var alias = await (await GetCubeAsync(stub)).GetLocationAliasAsync("a/b c?d#e%41", TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_aliases}/a%2Fb%20c%3Fd%23e%2541 HTTP/1.1", RawRequestLine(stub.Requests.Last()));
            Assert.Equal("a/b c?d#e%41", alias.Name);
        }

        [Fact(DisplayName = "LocationAliasTests - GetLocationAliasAsync_DoesNotTrimTheNameItIsGiven_ForTheServerDoesNot")]
        public async Task GetLocationAliasAsync_DoesNotTrimTheNameItIsGiven_ForTheServerDoesNot()
        {
            using var stub = Stub();

            await (await GetCubeAsync(stub)).GetLocationAliasAsync(" padded ", TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_aliases}/%20padded%20 HTTP/1.1", RawRequestLine(stub.Requests.Last()));
        }

        [Fact(DisplayName = "LocationAliasTests - GetLocationAliasAsync_WhenTheAnswerHasNoName_GivesTheNameItWasAskedBy")]
        public async Task GetLocationAliasAsync_WhenTheAnswerHasNoName_GivesTheNameItWasAskedBy()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_aliases}/") ? (HttpStatusCode.OK, @"{""applicationName"":""Target""}") : null);

            Assert.Equal("Asked", (await (await GetCubeAsync(stub)).GetLocationAliasAsync("Asked", TestContext.Current.CancellationToken)).Name);
        }

        [Fact(DisplayName = "LocationAliasTests - GetLocationAliasAsync_WhenTheAnswerHasAnEmptyName_GivesTheNameItWasAskedBy")]
        public async Task GetLocationAliasAsync_WhenTheAnswerHasAnEmptyName_GivesTheNameItWasAskedBy()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_aliases}/") ? (HttpStatusCode.OK, @"{""aliasName"":"""",""applicationName"":""Target""}") : null);

            Assert.Equal("Asked", (await (await GetCubeAsync(stub)).GetLocationAliasAsync("Asked", TestContext.Current.CancellationToken)).Name);
        }

        [Fact(DisplayName = "LocationAliasTests - GetLocationAliasAsync_WhenTheAnswerIsEmpty_Throws")]
        public async Task GetLocationAliasAsync_WhenTheAnswerIsEmpty_Throws()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_aliases}/") ? (HttpStatusCode.OK, "null") : null);

            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await GetCubeAsync(stub)).GetLocationAliasAsync("Asked", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to get location alias ""Asked"" of cube ""Basic"".", exception.Message);
            Assert.Contains("empty or invalid response", exception.Message);
        }

        [Fact(DisplayName = "LocationAliasTests - GetLocationAliasAsync_GivenABlankName_Throws_AndAsksTheServerNothing")]
        public async Task GetLocationAliasAsync_GivenABlankName_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var requests = stub.Requests.Count;

            foreach ( var name in new[] { null, "", "   " } )
                Assert.Equal("name", (await Assert.ThrowsAsync<ArgumentException>(() => cube.GetLocationAliasAsync(name, TestContext.Current.CancellationToken))).ParamName);

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "LocationAliasTests - GetLocationAliasAsync_WhenTheServerRefuses_ThrowsItsMessage")]
        public async Task GetLocationAliasAsync_WhenTheServerRefuses_ThrowsItsMessage()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_aliases}/") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Location alias name does not exist""}") : null);

            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await GetCubeAsync(stub)).GetLocationAliasAsync("Missing", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to get location alias ""Missing"" of cube ""Basic"".", exception.Message);
            Assert.Contains("Location alias name does not exist", exception.Message);
        }

        [Fact(DisplayName = "LocationAliasTests - GetLocationAliasesAsync_GivesTheAliasesInTheOrderTheServerListsThem_AskingWithNoFilter")]
        public async Task GetLocationAliasesAsync_GivesTheAliasesInTheOrderTheServerListsThem_AskingWithNoFilter()
        {
            using var stub = Stub();

            var cube    = await GetCubeAsync(stub);
            var aliases = await cube.GetLocationAliasesAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_aliases} HTTP/1.1", RawRequestLine(stub.Requests.Last()));
            Assert.Equal(new[] { "Second", "Existing" }, aliases.Select(alias => alias.Name));
            Assert.All(aliases, alias => Assert.Same(cube, alias.Cube));
            Assert.All(aliases, alias => Assert.Equal(EssType.LocationAlias, alias.Type));
            Assert.Equal(new[] { "TargetTwo", "TargetOne" }, aliases.Select(alias => alias.TargetApplicationName));
            Assert.Equal(new[] { "Cube2", "Cube1" }, aliases.Select(alias => alias.TargetCubeName));
            Assert.Equal(new[] { "user2", "" }, aliases.Select(alias => alias.UserName));
            Assert.Equal(new[] { "localhost:1423", "http://host:9000/essbase/agent" }, aliases.Select(alias => alias.ServerName));
        }

        [Fact(DisplayName = "LocationAliasTests - GetLocationAliasesAsync_GivenFilters_AsksForThemByTheNamesTheServerKnowsThemBy")]
        public async Task GetLocationAliasesAsync_GivenFilters_AsksForThemByTheNamesTheServerKnowsThemBy()
        {
            using var stub = Stub();

            await (await GetCubeAsync(stub)).GetLocationAliasesAsync("Target App", "Cube1", "localhost:1423", TestContext.Current.CancellationToken);

            var line  = RawRequestLine(stub.Requests.Last());
            var query = line.Substring(line.IndexOf('?') + 1, line.LastIndexOf(' ') - line.IndexOf('?') - 1)
                            .Split('&').Select(pair => pair.Split('=')).ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1]));

            Assert.StartsWith($"GET {_aliases}?", line);
            Assert.Equal(new Dictionary<string, string> { ["applicationName"] = "Target App", ["databaseName"] = "Cube1", ["serverName"] = "localhost:1423" }.OrderBy(pair => pair.Key),
                         query.OrderBy(pair => pair.Key));
        }

        [Fact(DisplayName = "LocationAliasTests - GetLocationAliasesAsync_GivenOneFilter_AsksForThatOneAlone")]
        public async Task GetLocationAliasesAsync_GivenOneFilter_AsksForThatOneAlone()
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub);

            await cube.GetLocationAliasesAsync(targetCubeName: "Cube1", cancellationToken: TestContext.Current.CancellationToken);
            Assert.Equal($"GET {_aliases}?databaseName=Cube1 HTTP/1.1", RawRequestLine(stub.Requests.Last()));

            await cube.GetLocationAliasesAsync(targetApplicationName: "Target", cancellationToken: TestContext.Current.CancellationToken);
            Assert.Equal($"GET {_aliases}?applicationName=Target HTTP/1.1", RawRequestLine(stub.Requests.Last()));

            await cube.GetLocationAliasesAsync(serverName: "localhost:1423", cancellationToken: TestContext.Current.CancellationToken);
            Assert.StartsWith($"GET {_aliases}?serverName=localhost", RawRequestLine(stub.Requests.Last()));
        }

        [Theory(DisplayName = "LocationAliasTests - GetLocationAliasesAsync_WhenTheAnswerHasNoAliases_GivesAnEmptyList")]
        [InlineData(@"{""items"":[],""limit"":0}")]
        [InlineData(@"{""items"":null}")]
        [InlineData("{}")]
        public async Task GetLocationAliasesAsync_WhenTheAnswerHasNoAliases_GivesAnEmptyList( string answer )
        {
            using var stub = Stub(refuse: line => line == $"GET {_aliases} HTTP/1.1" ? (HttpStatusCode.OK, answer) : null);

            var aliases = await (await GetCubeAsync(stub)).GetLocationAliasesAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.NotNull(aliases);
            Assert.Empty(aliases);
        }

        [Fact(DisplayName = "LocationAliasTests - GetLocationAliasesAsync_LeavesOutAnEntryTheServerGivesAsNull")]
        public async Task GetLocationAliasesAsync_LeavesOutAnEntryTheServerGivesAsNull()
        {
            using var stub = Stub(refuse: line => line == $"GET {_aliases} HTTP/1.1" ? (HttpStatusCode.OK, @"{""items"":[null,{""aliasName"":""Only""}]}") : null);

            Assert.Equal(new[] { "Only" }, (await (await GetCubeAsync(stub)).GetLocationAliasesAsync(cancellationToken: TestContext.Current.CancellationToken)).Select(alias => alias.Name));
        }

        [Fact(DisplayName = "LocationAliasTests - GetLocationAliasesAsync_WhenTheServerRefuses_ThrowsItsMessage")]
        public async Task GetLocationAliasesAsync_WhenTheServerRefuses_ThrowsItsMessage()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_aliases}") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""User [x] Does Not Have Correct Access for Command [List location aliases]""}") : null);

            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await GetCubeAsync(stub)).GetLocationAliasesAsync(cancellationToken: TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to get the location aliases of cube ""Basic"".", exception.Message);
            Assert.Contains("Does Not Have Correct Access", exception.Message);
        }

        #endregion

        #region Change And Delete

        [Fact(DisplayName = "LocationAliasTests - UpdateAsync_PatchesTheTarget_ThenReadsTheAliasBack_AndTheAliasHasTheTargetTheServerAnswers")]
        public async Task UpdateAsync_PatchesTheTarget_ThenReadsTheAliasBack_AndTheAliasHasTheTargetTheServerAnswers()
        {
            var changed = false;

            using var stub = Stub(refuse: line =>
            {
                if ( line.StartsWith("PATCH ") )
                    changed = true;

                return changed && line.StartsWith($"GET {_aliases}/Existing ") ? (HttpStatusCode.OK, Alias("Existing", application: "Moved", database: "Cube9")) : null;
            });

            var alias = await GetExistingAsync(stub);

            Assert.Equal("TargetOne", alias.TargetApplicationName);

            var requests = stub.Requests.Count;

            await alias.UpdateAsync("Moved", "Cube9", TestContext.Current.CancellationToken);

            var sent = stub.Requests.Skip(requests).ToList();

            Assert.Equal(2, sent.Count);
            Assert.Equal($"PATCH {_aliases}/Existing HTTP/1.1", RequestLine(sent[0]));
            Assert.Contains("Content-Type: application/json", sent[0]);
            Assert.Equal($"GET {_aliases}/Existing HTTP/1.1", RequestLine(sent[1]));

            // The target is sent, with the flag of the model that says no connection of an application is used (false, as the model has it by default), and no name or
            // server: the server takes only the target, and a name in the body is not the alias's own.
            var body = JObject.Parse(Body(sent[0]));

            Assert.Equal(new[] { "applicationName", "applicationLevelConnection", "databaseName" }.Order(StringComparer.Ordinal), body.Properties().Select(property => property.Name).Order(StringComparer.Ordinal));
            Assert.False((bool)body["applicationLevelConnection"]);
            Assert.Equal("Moved", (string)body["applicationName"]);
            Assert.Equal("Cube9", (string)body["databaseName"]);

            Assert.Equal("Existing", alias.Name);
            Assert.Equal("Moved", alias.TargetApplicationName);
            Assert.Equal("Cube9", alias.TargetCubeName);
        }

        [Fact(DisplayName = "LocationAliasTests - UpdateAsync_AsksByTheNameTheAliasHas_NotTheNameItWasAskedBy")]
        public async Task UpdateAsync_AsksByTheNameTheAliasHas_NotTheNameItWasAskedBy()
        {
            // The server changes an alias by deleting it and making it again by the name that it is asked by, so the name that it answered is the one to use.
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_aliases}/existing ") ? (HttpStatusCode.OK, Alias("Existing")) : null);

            var alias = await (await GetCubeAsync(stub)).GetLocationAliasAsync("existing", TestContext.Current.CancellationToken);

            await alias.UpdateAsync("Moved", "Cube9", TestContext.Current.CancellationToken);

            Assert.Equal($"PATCH {_aliases}/Existing HTTP/1.1", RequestLine(stub.Requests.Single(request => request.StartsWith("PATCH "))));
            Assert.Equal($"GET {_aliases}/Existing HTTP/1.1", RequestLine(stub.Requests.Last()));
        }

        public static IEnumerable<object[]> BadTargets()
        {
            yield return new object[] { null,                  "Basic",               "targetApplicationName" };
            yield return new object[] { "",                    "Basic",               "targetApplicationName" };
            yield return new object[] { "  ",                  "Basic",               "targetApplicationName" };
            yield return new object[] { "Target",              null,                  "targetCubeName" };
            yield return new object[] { "Target",              "",                    "targetCubeName" };
            yield return new object[] { "Target",              "\t",                  "targetCubeName" };
            yield return new object[] { new string('a', 31),   "Basic",               "targetApplicationName" };
            yield return new object[] { "Target",              new string('c', 31),   "targetCubeName" };
            yield return new object[] { new string('a', 200),  new string('c', 200),  "targetApplicationName" };
        }

        [Theory(DisplayName = "LocationAliasTests - UpdateAsync_GivenABlankTarget_OrOneTheServerWouldFailToMakeAgain_Throws_AndAsksTheServerNothing")]
        [MemberData(nameof(BadTargets))]
        public async Task UpdateAsync_GivenABlankTarget_OrOneTheServerWouldFailToMakeAgain_Throws_AndAsksTheServerNothing( string application, string cube, string parameter )
        {
            using var stub = Stub();

            var alias    = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => alias.UpdateAsync(application, cube, TestContext.Current.CancellationToken));

            Assert.Equal(parameter, exception.ParamName);
            Assert.Equal(requests, stub.Requests.Count);
            Assert.Equal("TargetOne", alias.TargetApplicationName);
        }

        [Fact(DisplayName = "LocationAliasTests - UpdateAsync_GivenNamesOfTheLongestTheServerTakes_AsksTheServer")]
        public async Task UpdateAsync_GivenNamesOfTheLongestTheServerTakes_AsksTheServer()
        {
            using var stub = Stub();

            var alias = await GetExistingAsync(stub);

            await alias.UpdateAsync(new string('a', 30), new string('c', 30), TestContext.Current.CancellationToken);

            var body = JObject.Parse(Body(stub.Requests.Single(request => request.StartsWith("PATCH "))));

            Assert.Equal(new string('a', 30), (string)body["applicationName"]);
            Assert.Equal(new string('c', 30), (string)body["databaseName"]);
        }

        [Fact(DisplayName = "LocationAliasTests - UpdateAsync_WhenTheServerRefuses_ThrowsItsMessage_ReadsNothingBack_AndKeepsTheTarget")]
        public async Task UpdateAsync_WhenTheServerRefuses_ThrowsItsMessage_ReadsNothingBack_AndKeepsTheTarget()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PATCH ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Alias name defined across Essbase instances cannot be updated""}") : null);

            var alias    = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;

            var exception = await Assert.ThrowsAsync<Exception>(() => alias.UpdateAsync("Moved", "Cube9", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to point location alias ""Existing"" of cube ""Basic"" at cube ""Cube9"" of application ""Moved"".", exception.Message);
            Assert.Contains("cannot be updated", exception.Message);
            Assert.Single(stub.Requests.Skip(requests));
            Assert.Equal("TargetOne", alias.TargetApplicationName);
            Assert.Equal("Cube1", alias.TargetCubeName);
        }

        [Fact(DisplayName = "LocationAliasTests - UpdateAsync_WhenTheReadBackFails_ThrowsThatItWasUnableToGetTheAlias")]
        public async Task UpdateAsync_WhenTheReadBackFails_ThrowsThatItWasUnableToGetTheAlias()
        {
            var changed = false;

            using var stub = Stub(refuse: line =>
            {
                if ( line.StartsWith("PATCH ") )
                    changed = true;

                return changed && line.StartsWith($"GET {_aliases}/Existing ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Location alias name does not exist""}") : null;
            });

            var alias = await GetExistingAsync(stub);

            var exception = await Assert.ThrowsAsync<Exception>(() => alias.UpdateAsync("Moved", "Cube9", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to get location alias ""Existing"" of cube ""Basic"".", exception.Message);
            Assert.Contains("does not exist", exception.Message);

            // The change was made, so the alias is pointed where it was asked to be, and keeps the rest of what it had.
            Assert.Equal("Existing", alias.Name);
            Assert.Equal("Moved", alias.TargetApplicationName);
            Assert.Equal("Cube9", alias.TargetCubeName);
            Assert.Equal("http://host:9000/essbase/agent", alias.ServerName);
        }

        [Fact(DisplayName = "LocationAliasTests - DeleteAsync_DeletesTheAliasByItsName_AndAsksNothingElse")]
        public async Task DeleteAsync_DeletesTheAliasByItsName_AndAsksNothingElse()
        {
            using var stub = Stub();

            var alias    = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;

            await alias.DeleteAsync(TestContext.Current.CancellationToken);

            var sent = stub.Requests.Skip(requests).ToList();

            Assert.Single(sent);
            Assert.Equal($"DELETE {_aliases}/Existing HTTP/1.1", RequestLine(sent[0]));
        }

        [Fact(DisplayName = "LocationAliasTests - DeleteAsync_WhenTheServerRefuses_ThrowsItsMessage")]
        public async Task DeleteAsync_WhenTheServerRefuses_ThrowsItsMessage()
        {
            using var stub = Stub(refuse: line => line.StartsWith("DELETE ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Location alias Existing not found -- delete failed"",""errorCode"":1023067}") : null);

            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await GetExistingAsync(stub)).DeleteAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to delete location alias ""Existing"" of cube ""Basic"".", exception.Message);
            Assert.Contains("not found -- delete failed", exception.Message);
        }

        #endregion

        #region Cancellation And Synchronous Members

        [Fact(DisplayName = "LocationAliasTests - EveryAsynchronousMember_GivenACancelledToken_ThrowsTheCancellation_NotAWrappedException_AndAsksTheServerNothing")]
        public async Task EveryAsynchronousMember_GivenACancelledToken_ThrowsTheCancellation_NotAWrappedException_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var alias    = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;
            var ct       = new CancellationToken(canceled: true);

            foreach ( var call in new Func<Task>[]
            {
                () => cube.CreateLocationAliasAsync("Made", "Target", "Basic", cancellationToken: ct),
                () => cube.GetLocationAliasAsync("Existing", ct),
                () => cube.GetLocationAliasesAsync(cancellationToken: ct),
                () => alias.UpdateAsync("Moved", "Cube9", ct),
                () => alias.DeleteAsync(ct)
            } )
            {
                await Assert.ThrowsAnyAsync<OperationCanceledException>(call);
            }

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "LocationAliasTests - TheCreation_WhenCancelledWhileItsRequestIsBeingSent_ThrowsTheCancellation_AndDoesNotReadBack")]
        public async Task TheCreation_WhenCancelledWhileItsRequestIsBeingSent_ThrowsTheCancellation_AndDoesNotReadBack()
        {
            using var cancelled = new CancellationTokenSource();

            using var stub = Stub(refuse: line =>
            {
                if ( line.StartsWith("POST ") )
                    cancelled.Cancel();

                return null;
            });

            var cube     = await GetCubeAsync(stub);
            var requests = stub.Requests.Count;

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.CreateLocationAliasAsync("Made", "Target", "Basic", cancellationToken: cancelled.Token));

            Assert.DoesNotContain(stub.Requests.Skip(requests), request => request.StartsWith("GET "));
        }

        [Fact(DisplayName = "LocationAliasTests - TheCreation_WhenCancelledWhileTheAliasIsBeingReadBack_ThrowsTheCancellation")]
        public async Task TheCreation_WhenCancelledWhileTheAliasIsBeingReadBack_ThrowsTheCancellation()
        {
            using var cancelled = new CancellationTokenSource();

            using var stub = Stub(refuse: line =>
            {
                if ( line.StartsWith($"GET {_aliases}/Made ") )
                    cancelled.Cancel();

                return null;
            });

            var cube = await GetCubeAsync(stub);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.CreateLocationAliasAsync("Made", "Target", "Basic", cancellationToken: cancelled.Token));
        }

        [Fact(DisplayName = "LocationAliasTests - TheChange_WhenCancelledWhileItsRequestIsBeingSent_ThrowsTheCancellation_AndDoesNotReadBack")]
        public async Task TheChange_WhenCancelledWhileItsRequestIsBeingSent_ThrowsTheCancellation_AndDoesNotReadBack()
        {
            using var cancelled = new CancellationTokenSource();

            using var stub = Stub(refuse: line =>
            {
                if ( line.StartsWith("PATCH ") )
                    cancelled.Cancel();

                return null;
            });

            var alias    = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => alias.UpdateAsync("Moved", "Cube9", cancelled.Token));

            Assert.DoesNotContain(stub.Requests.Skip(requests), request => request.StartsWith("GET "));
            Assert.Equal("TargetOne", alias.TargetApplicationName);
        }

        [Fact(DisplayName = "LocationAliasTests - TheChange_WhenCancelledWhileTheAliasIsBeingReadBack_ThrowsTheCancellation")]
        public async Task TheChange_WhenCancelledWhileTheAliasIsBeingReadBack_ThrowsTheCancellation()
        {
            using var cancelled = new CancellationTokenSource();
            var       changed   = false;

            using var stub = Stub(refuse: line =>
            {
                if ( line.StartsWith("PATCH ") )
                    changed = true;

                if ( changed && line.StartsWith($"GET {_aliases}/Existing ") )
                    cancelled.Cancel();

                return null;
            });

            var alias = await GetExistingAsync(stub);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => alias.UpdateAsync("Moved", "Cube9", cancelled.Token));
        }

        [Fact(DisplayName = "LocationAliasTests - TheSynchronousMembers_DoWhatTheAsynchronousOnesDo_WithoutBlockingACallerOnAWindowsThread")]
        public async Task TheSynchronousMembers_DoWhatTheAsynchronousOnesDo_WithoutBlockingACallerOnAWindowsThread()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var alias    = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;

            // A caller on a window's thread would never be given the thread back for anything awaited without ConfigureAwait(false).
            await BlockedContext.RunAsync(() =>
            {
                Assert.Equal("Made", cube.CreateLocationAlias("Made", "Target", "Basic").Name);
                Assert.Equal("Existing", cube.GetLocationAlias("Existing").Name);
                Assert.Equal(2, cube.GetLocationAliases().Count);
                Assert.Equal(2, cube.GetLocationAliases("Target", "Basic", "localhost:1423").Count);
                alias.Update("Moved", "Cube9");
                alias.Delete();
            });

            // The creation and the change each read the alias back.
            Assert.Equal(requests + 8, stub.Requests.Count);
        }

        [Fact(DisplayName = "LocationAliasTests - TheSynchronousMembers_SendTheArgumentsTheAsynchronousOnesSend")]
        public async Task TheSynchronousMembers_SendTheArgumentsTheAsynchronousOnesSend()
        {
            var changed = false;

            using var stub = Stub(refuse: line =>
            {
                if ( line.StartsWith("PATCH ") )
                    changed = true;

                return changed && line.StartsWith($"GET {_aliases}/Existing ") ? (HttpStatusCode.OK, Alias("Existing", application: "Moved", database: "Cube9")) : null;
            });

            var cube       = await GetCubeAsync(stub);
            var alias      = await GetExistingAsync(stub);
            var connection = await (await GetApplicationAsync(stub)).GetConnectionAsync("Private", TestContext.Current.CancellationToken);

            await BlockedContext.RunAsync(() =>
            {
                cube.CreateLocationAlias("Made", "Target", "Cube1", connection);
                alias.Update("Moved", "Cube9");
                cube.GetLocationAliases("A", "B", "C");
                cube.GetLocationAliases(targetCubeName: "OnlyCube");
            });

            var post = JObject.Parse(Body(stub.Requests.Single(request => request.StartsWith("POST "))));

            Assert.Equal("Made", (string)post["aliasName"]);
            Assert.Equal("Target", (string)post["applicationName"]);
            Assert.Equal("Cube1", (string)post["databaseName"]);
            Assert.Equal("Private", (string)post["connectionName"]);
            Assert.True((bool)post["applicationLevelConnection"]);

            var patch = JObject.Parse(Body(stub.Requests.Single(request => request.StartsWith("PATCH "))));

            Assert.Equal("Moved", (string)patch["applicationName"]);
            Assert.Equal("Cube9", (string)patch["databaseName"]);
            Assert.Equal("Moved", alias.TargetApplicationName);

            var lists = stub.Requests.Where(request => request.StartsWith($"GET {_aliases}?")).Select(RawRequestLine).ToList();

            Assert.Equal(new[] { $"GET {_aliases}?serverName=C&applicationName=A&databaseName=B HTTP/1.1", $"GET {_aliases}?databaseName=OnlyCube HTTP/1.1" }, lists);
        }

        [Fact(DisplayName = "LocationAliasTests - ASynchronousMemberTheServerRefuses_ThrowsTheException_NotAnAggregateOfIt")]
        public async Task ASynchronousMemberTheServerRefuses_ThrowsTheException_NotAnAggregateOfIt()
        {
            var refusing = false;

            using var stub = Stub(refuse: line => refusing && line.Contains("/locationaliases") ? (HttpStatusCode.BadRequest, _refusal) : null);

            var cube  = await GetCubeAsync(stub);
            var alias = await GetExistingAsync(stub);

            refusing = true;

            await BlockedContext.RunAsync(() =>
            {
                foreach ( var call in new Action[] { () => cube.CreateLocationAlias("Made", "Target", "Basic"), () => cube.GetLocationAlias("Existing"), () => cube.GetLocationAliases(),
                                                     () => alias.Update("Moved", "Cube9"), () => alias.Delete() } )
                    Assert.Equal(typeof(Exception), Assert.ThrowsAny<Exception>(call).GetType());
            });
        }

        [Fact(DisplayName = "LocationAliasTests - ASynchronousMemberGivenBadArguments_ThrowsTheArgumentException_NotAnAggregateOfIt")]
        public async Task ASynchronousMemberGivenBadArguments_ThrowsTheArgumentException_NotAnAggregateOfIt()
        {
            using var stub = Stub();

            var cube  = await GetCubeAsync(stub);
            var alias = await GetExistingAsync(stub);

            await BlockedContext.RunAsync(() =>
            {
                Assert.Equal(typeof(ArgumentException), Assert.ThrowsAny<Exception>(() => cube.CreateLocationAlias(" ", "Target", "Basic")).GetType());
                Assert.Equal(typeof(ArgumentException), Assert.ThrowsAny<Exception>(() => cube.CreateLocationAlias("Made", "", "Basic")).GetType());
                Assert.Equal(typeof(ArgumentException), Assert.ThrowsAny<Exception>(() => cube.GetLocationAlias("")).GetType());
                Assert.Equal(typeof(ArgumentException), Assert.ThrowsAny<Exception>(() => alias.Update("Moved", null)).GetType());
            });
        }

        #endregion

        #region Helpers

        /// <summary>
        /// A connection whose members all give nothing, but for its name, which is the one that it is given.
        /// </summary>
        public class NamelessConnection : DispatchProxy
        {
            /// <summary>
            /// The name that the connection gives.
            /// </summary>
            public string Name { get; set; }

            /// <inheritdoc />
            protected override object Invoke( MethodInfo targetMethod, object[] args ) => targetMethod.Name == "get_Name" ? Name : null;
        }

        /// <summary>
        /// Gives an alias as the server answers it, which has the server that holds the cube unless it was made with a connection.
        /// </summary>
        /// <param name="name">The name of the alias.</param>
        /// <param name="application">The name of the application of the target.</param>
        /// <param name="database">The name of the target cube.</param>
        /// <param name="server">The name of the server.</param>
        /// <param name="user">The user.</param>
        private static string Alias( string name, string application = "Target", string database = "Basic", string server = "http://host:9000/essbase/agent", string user = "" ) =>
            new JObject { ["aliasName"] = name, ["serverName"] = server, ["userName"] = user, ["applicationName"] = application, ["databaseName"] = database, ["applicationLevelConnection"] = false }.ToString();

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
        /// Gets the cube Basic of the application Sample from the stub.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static async Task<IEssCube> GetCubeAsync( LoopbackEssbaseStub stub ) =>
            await (await GetApplicationAsync(stub)).GetCubeAsync("Basic", TestContext.Current.CancellationToken);

        /// <summary>
        /// Gets the alias Existing of the cube from the stub, which is the first of the two that it lists, and points at TargetOne.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static async Task<IEssLocationAlias> GetExistingAsync( LoopbackEssbaseStub stub ) =>
            (await (await GetCubeAsync(stub)).GetLocationAliasesAsync(cancellationToken: TestContext.Current.CancellationToken)).Single(alias => alias.Name == "Existing");

        /// <summary>
        /// Returns the request line of a request with the path as the server reads it, which is not as it was written to the wire.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static string RequestLine( string request ) => Uri.UnescapeDataString(RawRequestLine(request));

        /// <summary>
        /// Returns the request line of a request as it arrived.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static string RawRequestLine( string request ) => request.Substring(0, request.IndexOf("\r\n", StringComparison.Ordinal));

        /// <summary>
        /// Returns the body of a request as it arrived.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static string Body( string request ) => request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);

        /// <summary>
        /// Starts a stub that answers as the server does for the application Sample and its cube Basic, for the aliases of the cube, which are
        /// Second and Existing in the order that the server lists them, and for the connections of the server and of the application, and answers
        /// what the function gives it a different answer for.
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
                        if ( path == _root || path == _base + "/applications/SAMPLE" )
                            return (HttpStatusCode.OK, new JObject { ["name"] = path.Substring(path.LastIndexOf('/') + 1), ["status"] = "started" }.ToString());

                        if ( path == _base + "/applications/Other" )
                            return (HttpStatusCode.OK, @"{""name"":""Other"",""status"":""started""}");

                        if ( path == _root + "/databases/Basic" )
                            return (HttpStatusCode.OK, @"{""name"":""Basic"",""type"":""BSO"",""status"":""started""}");

                        // The aliases as the server lists them, newest first, and the second of them made with a connection.
                        if ( path == _aliases )
                            return (HttpStatusCode.OK, new JObject
                            {
                                ["items"] = new JArray(JObject.Parse(Alias("Second", "TargetTwo", "Cube2", "localhost:1423", "user2")), JObject.Parse(Alias("Existing", "TargetOne", "Cube1"))),
                                ["limit"] = 2, ["totalResults"] = 2, ["count"] = 2
                            }.ToString());

                        // An alias by the name it is asked for, as the server answers it, which is not trimmed by the server and is matched without regard to case.
                        if ( path.StartsWith(_aliases + "/") )
                            return (HttpStatusCode.OK, Alias(Uri.UnescapeDataString(path.Substring(_aliases.Length + 1))));

                        // A connection by the name it is asked for.
                        if ( path.StartsWith(_base + "/connections/") || path.StartsWith(_root + "/connections/") || path.StartsWith(_base + "/applications/Other/connections/") || path.StartsWith(_base + "/applications/SAMPLE/connections/") )
                            return (HttpStatusCode.OK, new JObject { ["name"] = Uri.UnescapeDataString(path.Substring(path.LastIndexOf('/') + 1)), ["type"] = "FILE", ["path"] = "/shared" }.ToString());

                        break;

                    // The server answers a creation, a change and a deletion with nothing.
                    case "POST":
                    case "PATCH":
                    case "DELETE":
                        return (HttpStatusCode.NoContent, string.Empty);
                }

                return (HttpStatusCode.NotFound, @"{""message"":""Not Found""}");
            }
        };

        #endregion
    }
}
