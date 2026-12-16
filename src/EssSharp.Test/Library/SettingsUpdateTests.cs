using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using Newtonsoft.Json.Linq;
using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of what a cube and an application do to change their settings, and of the cube's query tracking and active
    /// alias table, against a loopback stub that answers as the server does: a change of settings with nothing, a read of the
    /// outline's settings with the general group, and a refusal with the server's message. The stub holds the application Sample with
    /// the block storage cube Basic, whose outline is case sensitive and does not configure itself, and the aggregate storage cube
    /// Aso, whose outline is not case sensitive and configures itself.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class SettingsUpdateTests
    {
        private const string _root = "/essbase/rest/v1/applications/Sample";

        #region Update Settings

        [Fact(DisplayName = "SettingsUpdateTests - UpdateSettingsAsync_OfACube_SendsEachChangeAsAReplace_InOrder_WithTheTypeOfItsValue")]
        public async Task UpdateSettingsAsync_OfACube_SendsEachChangeAsAReplace_InOrder_WithTheTypeOfItsValue()
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub, "Basic");

            await cube.UpdateSettingsAsync(new[]
            {
                Change("/general/description", "A description"),
                Change("/caches/indexCacheSetting", 2097152),
                Change("/calculation/twoPassCalculation", true),
                Change("/buffers/dataRetrievalBufferSize", 30720L)
            }, TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();

            Assert.Equal($"PATCH {_root}/databases/Basic/settings HTTP/1.1", RequestLine(request));
            Assert.Contains("Content-Type: application/json", request);
            AssertPatch(request,
                (@"/general/description",          JToken.FromObject("A description")),
                (@"/caches/indexCacheSetting",     JToken.FromObject(2097152)),
                (@"/calculation/twoPassCalculation", JToken.FromObject(true)),
                (@"/buffers/dataRetrievalBufferSize", JToken.FromObject(30720)));
        }

        [Fact(DisplayName = "SettingsUpdateTests - UpdateSettingsAsync_OfAnApplication_SendsEachChangeAsAReplace_ToTheApplicationsSettings")]
        public async Task UpdateSettingsAsync_OfAnApplication_SendsEachChangeAsAReplace_ToTheApplicationsSettings()
        {
            using var stub = Stub();

            var application = await GetApplicationAsync(stub);

            // A dictionary is the usual way to give changes, and it keeps what it was given.
            await application.UpdateSettingsAsync(new Dictionary<string, object>
            {
                ["/general/logLevelAsString"]  = "INFO",
                ["/security/allowUpdates"]     = false,
                ["/general/timeoutOnDataBlockLocks"] = 90
            }, TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();

            Assert.Equal($"PATCH {_root}/settings HTTP/1.1", RequestLine(request));
            AssertPatch(request,
                (@"/general/logLevelAsString",       JToken.FromObject("INFO")),
                (@"/security/allowUpdates",          JToken.FromObject(false)),
                (@"/general/timeoutOnDataBlockLocks", JToken.FromObject(90)));
        }

        [Fact(DisplayName = "SettingsUpdateTests - AChangeToTheSameSettingTwice_IsSentTwice_AsTheServerTakesTheLaterOne")]
        public async Task AChangeToTheSameSettingTwice_IsSentTwice_AsTheServerTakesTheLaterOne()
        {
            using var stub = Stub();

            await (await GetCubeAsync(stub, "Basic")).UpdateSettingsAsync(new[] { Change("/general/description", "a"), Change("/general/description", "b") }, TestContext.Current.CancellationToken);

            AssertPatch(stub.Requests.Last(), (@"/general/description", JToken.FromObject("a")), (@"/general/description", JToken.FromObject("b")));
        }

        [Fact(DisplayName = "SettingsUpdateTests - AValueOfAnyJsonType_IsSentAsItIs")]
        public async Task AValueOfAnyJsonType_IsSentAsItIs()
        {
            using var stub = Stub();

            await (await GetCubeAsync(stub, "Basic")).UpdateSettingsAsync(new[] { Change("/a/string", ""), Change("/a/zero", 0), Change("/a/false", false), Change("/a/long", 5_000_000_000L), Change("/a/double", 2.5) }, TestContext.Current.CancellationToken);

            AssertPatch(stub.Requests.Last(),
                (@"/a/string", JToken.FromObject("")),
                (@"/a/zero",   JToken.FromObject(0)),
                (@"/a/false",  JToken.FromObject(false)),
                (@"/a/long",   JToken.FromObject(5_000_000_000L)),
                (@"/a/double", JToken.FromObject(2.5)));
        }

        [Fact(DisplayName = "SettingsUpdateTests - ASettingTheServerRefuses_ThrowsWithTheServersMessage_ForEveryUpdate")]
        public async Task ASettingTheServerRefuses_ThrowsWithTheServersMessage_ForEveryUpdate()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PATCH ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Following settings cannot be edited : /general/queryTracking""}") : null);

            var cube        = await GetCubeAsync(stub, "Basic");
            var application = await GetApplicationAsync(stub);
            var ct          = TestContext.Current.CancellationToken;
            var changes     = new[] { Change("/general/queryTracking", true) };

            var settings = await Assert.ThrowsAsync<Exception>(() => cube.UpdateSettingsAsync(changes, ct));
            var outline  = await Assert.ThrowsAsync<Exception>(() => cube.UpdateOutlineSettingsAsync(changes, ct));
            var app      = await Assert.ThrowsAsync<Exception>(() => application.UpdateSettingsAsync(changes, ct));

            Assert.StartsWith(@"Unable to update the settings of cube ""Basic"". The request failed with status code 400 (BadRequest). ", settings.Message);
            Assert.StartsWith(@"Unable to update the outline settings of cube ""Basic"". The request failed with status code 400 (BadRequest). ", outline.Message);
            Assert.StartsWith(@"Unable to update the settings of application ""Sample"". The request failed with status code 400 (BadRequest). ", app.Message);

            Assert.Contains("Following settings cannot be edited : /general/queryTracking", settings.Message);
            Assert.Contains("Following settings cannot be edited : /general/queryTracking", outline.Message);
            Assert.Contains("Following settings cannot be edited : /general/queryTracking", app.Message);

            Assert.NotNull(settings.InnerException);
            Assert.NotNull(outline.InnerException);
            Assert.NotNull(app.InnerException);
        }

        [Fact(DisplayName = "SettingsUpdateTests - ARefusalWithoutAMessage_ThrowsTheStatus")]
        public async Task ARefusalWithoutAMessage_ThrowsTheStatus()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PATCH ") ? (HttpStatusCode.InternalServerError, "Request failed.") : null);

            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await GetCubeAsync(stub, "Basic")).UpdateSettingsAsync(new[] { Change("/general/description", "x") }, TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to update the settings of cube ""Basic"".", exception.Message);
            Assert.Contains("500", exception.Message);
        }

        [Fact(DisplayName = "SettingsUpdateTests - APath_IsSentAsItIs_WithoutTrimmingIt_AsTheServerKnowsPathsByTheirExactSpelling")]
        public async Task APath_IsSentAsItIs_WithoutTrimmingIt_AsTheServerKnowsPathsByTheirExactSpelling()
        {
            using var stub = Stub();

            await (await GetCubeAsync(stub, "Basic")).UpdateSettingsAsync(new[] { Change(" /general/description ", "x") }, TestContext.Current.CancellationToken);

            AssertPatch(stub.Requests.Last(), (@" /general/description ", JToken.FromObject("x")));
        }

        #endregion

        #region Validation

        [Fact(DisplayName = "SettingsUpdateTests - EveryUpdate_GivenNoChanges_Throws_AndAsksTheServerNothing")]
        public async Task EveryUpdate_GivenNoChanges_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            foreach ( var update in AllUpdates(await GetCubeAsync(stub, "Basic"), await GetApplicationAsync(stub)) )
            {
                var requests = stub.Requests.Count;

                var empty = await Assert.ThrowsAsync<ArgumentException>(() => update.Call(Array.Empty<KeyValuePair<string, object>>(), TestContext.Current.CancellationToken));
                var none  = await Assert.ThrowsAsync<ArgumentNullException>(() => update.Call(null, TestContext.Current.CancellationToken));

                Assert.Equal("changes", empty.ParamName);
                Assert.Contains("At least one change is required", empty.Message);
                Assert.Equal("changes", none.ParamName);
                Assert.Contains("Changes are required", none.Message);
                Assert.Equal(requests, stub.Requests.Count);
            }
        }

        [Theory(DisplayName = "SettingsUpdateTests - EveryUpdate_GivenAnEmptyPath_Throws_AndAsksTheServerNothing")]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        [InlineData("\t")]
        public async Task EveryUpdate_GivenAnEmptyPath_Throws_AndAsksTheServerNothing( string path )
        {
            using var stub = Stub();

            foreach ( var update in AllUpdates(await GetCubeAsync(stub, "Basic"), await GetApplicationAsync(stub)) )
            {
                var requests = stub.Requests.Count;

                // A path that is wrong is the server's to refuse, but the server answers a change that has no path with a status of 500 and nothing else.
                var exception = await Assert.ThrowsAsync<ArgumentException>(() => update.Call(new[] { Change("/general/description", "x"), Change(path, "y") }, TestContext.Current.CancellationToken));

                Assert.Equal("changes", exception.ParamName);
                Assert.Contains("A path is required", exception.Message);
                Assert.Equal(requests, stub.Requests.Count);
            }
        }

        [Fact(DisplayName = "SettingsUpdateTests - EveryUpdate_GivenANullValue_Throws_WithThePath_AndAsksTheServerNothing")]
        public async Task EveryUpdate_GivenANullValue_Throws_WithThePath_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            foreach ( var update in AllUpdates(await GetCubeAsync(stub, "Basic"), await GetApplicationAsync(stub)) )
            {
                var requests = stub.Requests.Count;

                // The server answers a change that has no value as one it has made, and makes none.
                var exception = await Assert.ThrowsAsync<ArgumentException>(() => update.Call(new[] { Change("/general/description", "x"), Change("/general/queryTracking", null) }, TestContext.Current.CancellationToken));

                Assert.Equal("changes", exception.ParamName);
                Assert.Contains(@"A value is required to change the setting ""/general/queryTracking""", exception.Message);
                Assert.Equal(requests, stub.Requests.Count);
            }
        }

        [Fact(DisplayName = "SettingsUpdateTests - AnEmptyStringValue_IsAValue_AndIsSent")]
        public async Task AnEmptyStringValue_IsAValue_AndIsSent()
        {
            using var stub = Stub();

            // A description is cleared by an empty string.
            await (await GetApplicationAsync(stub)).UpdateSettingsAsync(new[] { Change("/general/description", "") }, TestContext.Current.CancellationToken);

            AssertPatch(stub.Requests.Last(), (@"/general/description", JToken.FromObject("")));
        }

        #endregion

        #region Update Outline Settings

        [Fact(DisplayName = "SettingsUpdateTests - UpdateOutlineSettingsAsync_OfABlockStorageCube_GivesTheOutlinesCurrentCaseSensitivityAndConfiguration_ToWhatTheChangeDoesNotName")]
        public async Task UpdateOutlineSettingsAsync_OfABlockStorageCube_GivesTheOutlinesCurrentCaseSensitivityAndConfiguration_ToWhatTheChangeDoesNotName()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub, "Basic");
            var requests = stub.Requests.Count;

            await cube.UpdateOutlineSettingsAsync(new[] { Change("/attributes/calcSumMember", "Total") }, TestContext.Current.CancellationToken);

            // The outline is read, and then updated with its own values for the two settings the server would turn off.
            var lines = stub.Requests.Skip(requests).Select(RequestLine).ToList();

            Assert.Equal(new[] { $"GET {_root}/databases/Basic/settings/outline HTTP/1.1", $"PATCH {_root}/databases/Basic/settings/outline HTTP/1.1" }, lines);
            AssertPatch(stub.Requests.Last(),
                (@"/attributes/calcSumMember",        JToken.FromObject("Total")),
                (@"/general/caseSensitiveMembers",    JToken.FromObject(true)),
                (@"/general/autoConfigure",           JToken.FromObject(false)));
        }

        [Fact(DisplayName = "SettingsUpdateTests - UpdateOutlineSettingsAsync_GivenTheCaseSensitivity_KeepsTheCallersValue_AndGivesTheConfiguration")]
        public async Task UpdateOutlineSettingsAsync_GivenTheCaseSensitivity_KeepsTheCallersValue_AndGivesTheConfiguration()
        {
            using var stub = Stub();

            await (await GetCubeAsync(stub, "Basic")).UpdateOutlineSettingsAsync(new[] { Change("/general/caseSensitiveMembers", false) }, TestContext.Current.CancellationToken);

            // The outline is case sensitive, and the caller turns that off, which is what is sent, once.
            AssertPatch(stub.Requests.Last(),
                (@"/general/caseSensitiveMembers", JToken.FromObject(false)),
                (@"/general/autoConfigure",        JToken.FromObject(false)));
        }

        [Fact(DisplayName = "SettingsUpdateTests - UpdateOutlineSettingsAsync_GivenTheConfiguration_KeepsTheCallersValue_AndGivesTheCaseSensitivity")]
        public async Task UpdateOutlineSettingsAsync_GivenTheConfiguration_KeepsTheCallersValue_AndGivesTheCaseSensitivity()
        {
            using var stub = Stub();

            await (await GetCubeAsync(stub, "Basic")).UpdateOutlineSettingsAsync(new[] { Change("/general/autoConfigure", true) }, TestContext.Current.CancellationToken);

            AssertPatch(stub.Requests.Last(),
                (@"/general/autoConfigure",        JToken.FromObject(true)),
                (@"/general/caseSensitiveMembers", JToken.FromObject(true)));
        }

        [Fact(DisplayName = "SettingsUpdateTests - UpdateOutlineSettingsAsync_GivenBoth_ReadsNothing_AndSendsOnlyWhatItIsGiven")]
        public async Task UpdateOutlineSettingsAsync_GivenBoth_ReadsNothing_AndSendsOnlyWhatItIsGiven()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub, "Basic");
            var requests = stub.Requests.Count;

            await cube.UpdateOutlineSettingsAsync(new[] { Change("/general/autoConfigure", true), Change("/general/dateFormat", "mon dd yyyy"), Change("/general/caseSensitiveMembers", false) }, TestContext.Current.CancellationToken);

            Assert.Equal(requests + 1, stub.Requests.Count);
            Assert.StartsWith("PATCH ", RequestLine(stub.Requests.Last()));
            AssertPatch(stub.Requests.Last(),
                (@"/general/autoConfigure",        JToken.FromObject(true)),
                (@"/general/dateFormat",           JToken.FromObject("mon dd yyyy")),
                (@"/general/caseSensitiveMembers", JToken.FromObject(false)));
        }

        [Fact(DisplayName = "SettingsUpdateTests - UpdateOutlineSettingsAsync_OfAnAggregateStorageCube_DoesNotGiveTheConfiguration_TheServerRefusesToChange")]
        public async Task UpdateOutlineSettingsAsync_OfAnAggregateStorageCube_DoesNotGiveTheConfiguration_TheServerRefusesToChange()
        {
            using var stub = Stub();

            await (await GetCubeAsync(stub, "Aso")).UpdateOutlineSettingsAsync(new[] { Change("/attributes/calcSumMember", "Total") }, TestContext.Current.CancellationToken);

            AssertPatch(stub.Requests.Last(),
                (@"/attributes/calcSumMember",     JToken.FromObject("Total")),
                (@"/general/caseSensitiveMembers", JToken.FromObject(false)));
        }

        [Theory(DisplayName = "SettingsUpdateTests - UpdateOutlineSettingsAsync_GivesTheConfiguration_ForAnyTypeButAggregateStorage")]
        [InlineData("NORMAL", true)]
        [InlineData("normal", true)]
        [InlineData("", true)]
        [InlineData(null, true)]
        [InlineData("ASO", false)]
        [InlineData("aso", false)]
        public async Task UpdateOutlineSettingsAsync_GivesTheConfiguration_ForAnyTypeButAggregateStorage( string outlineType, bool gives )
        {
            using var stub = Stub(refuse: line => line.StartsWith("GET ") && line.Contains("/databases/Basic/settings/outline ")
                ? (HttpStatusCode.OK, new JObject { ["general"] = new JObject { ["caseSensitiveMembers"] = false, ["outlineType"] = outlineType, ["autoConfigure"] = true } }.ToString()) : null);

            await (await GetCubeAsync(stub, "Basic")).UpdateOutlineSettingsAsync(new[] { Change("/attributes/calcSumMember", "Total") }, TestContext.Current.CancellationToken);

            var expected = new List<(string, JToken)> { (@"/attributes/calcSumMember", JToken.FromObject("Total")), (@"/general/caseSensitiveMembers", JToken.FromObject(false)) };

            if ( gives )
                expected.Add((@"/general/autoConfigure", JToken.FromObject(true)));

            AssertPatch(stub.Requests.Last(), expected.ToArray());
        }

        [Fact(DisplayName = "SettingsUpdateTests - UpdateOutlineSettingsAsync_WhenTheOutlineCannotBeRead_Throws_AndChangesNothing")]
        public async Task UpdateOutlineSettingsAsync_WhenTheOutlineCannotBeRead_Throws_AndChangesNothing()
        {
            using var stub = Stub(refuse: line => line.StartsWith("GET ") && line.Contains("/settings/outline ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Database \""Basic\"" does not exist.""}") : null);

            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await GetCubeAsync(stub, "Basic")).UpdateOutlineSettingsAsync(new[] { Change("/attributes/calcSumMember", "Total") }, TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to update the outline settings of cube ""Basic"". ", exception.Message);
            Assert.Contains(@"Database ""Basic"" does not exist.", exception.Message);
            Assert.DoesNotContain(stub.Requests, request => request.StartsWith("PATCH "));
        }

        [Fact(DisplayName = "SettingsUpdateTests - UpdateOutlineSettingsAsync_WhenTheAnswerHasNoGeneralGroup_Throws_AndChangesNothing")]
        public async Task UpdateOutlineSettingsAsync_WhenTheAnswerHasNoGeneralGroup_Throws_AndChangesNothing()
        {
            using var stub = Stub(refuse: line => line.StartsWith("GET ") && line.Contains("/settings/outline ") ? (HttpStatusCode.OK, "{}") : null);

            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await GetCubeAsync(stub, "Basic")).UpdateOutlineSettingsAsync(new[] { Change("/attributes/calcSumMember", "Total") }, TestContext.Current.CancellationToken));

            Assert.Equal(@"Unable to update the outline settings of cube ""Basic"". The server returned no general outline settings.", exception.Message);
            Assert.DoesNotContain(stub.Requests, request => request.StartsWith("PATCH "));
        }

        [Fact(DisplayName = "SettingsUpdateTests - TheCallersChanges_AreNotChanged_ByUpdateOutlineSettingsAsync")]
        public async Task TheCallersChanges_AreNotChanged_ByUpdateOutlineSettingsAsync()
        {
            using var stub = Stub();

            var changes = new List<KeyValuePair<string, object>> { Change("/attributes/calcSumMember", "Total") };

            await (await GetCubeAsync(stub, "Basic")).UpdateOutlineSettingsAsync(changes, TestContext.Current.CancellationToken);

            Assert.Single(changes);
        }

        [Fact(DisplayName = "SettingsUpdateTests - UpdateOutlineSettingsAsync_GivenAPathInAnotherCase_DoesNotTakeItForTheCaseSensitivity_AsTheServerKnowsPathsByTheirExactSpelling")]
        public async Task UpdateOutlineSettingsAsync_GivenAPathInAnotherCase_DoesNotTakeItForTheCaseSensitivity_AsTheServerKnowsPathsByTheirExactSpelling()
        {
            using var stub = Stub();

            await (await GetCubeAsync(stub, "Basic")).UpdateOutlineSettingsAsync(new[] { Change("/general/CaseSensitiveMembers", false) }, TestContext.Current.CancellationToken);

            // The server refuses the path it does not know, and the case sensitivity that the outline has is given as it is for any other change.
            AssertPatch(stub.Requests.Last(),
                (@"/general/CaseSensitiveMembers", JToken.FromObject(false)),
                (@"/general/caseSensitiveMembers", JToken.FromObject(true)),
                (@"/general/autoConfigure",        JToken.FromObject(false)));
        }

        #endregion

        #region Query Tracking

        [Fact(DisplayName = "SettingsUpdateTests - ExportQueryTrackingAsync_AndImportQueryTrackingAsync_PostTheFileName_ToTheirOwnEndpoints")]
        public async Task ExportQueryTrackingAsync_AndImportQueryTrackingAsync_PostTheFileName_ToTheirOwnEndpoints()
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub, "Aso");
            var ct   = TestContext.Current.CancellationToken;

            await cube.ExportQueryTrackingAsync("tracking.txt", ct);

            Assert.Equal($"POST {_root}/databases/Aso/settings/querytracking/export HTTP/1.1", RequestLine(stub.Requests.Last()));
            Assert.Equal(new JObject { ["fileName"] = "tracking.txt" }, JObject.Parse(Body(stub.Requests.Last())));

            await cube.ImportQueryTrackingAsync("tracking.txt", ct);

            Assert.Equal($"POST {_root}/databases/Aso/settings/querytracking/import HTTP/1.1", RequestLine(stub.Requests.Last()));
            Assert.Equal(new JObject { ["fileName"] = "tracking.txt" }, JObject.Parse(Body(stub.Requests.Last())));
        }

        [Theory(DisplayName = "SettingsUpdateTests - AFileNameThatIsAName_IsSentAsItIs")]
        [InlineData("tracking")]
        [InlineData("a..txt")]
        [InlineData("..txt")]
        [InlineData(" tracking.txt ")]
        [InlineData("tracking file.txt")]
        public async Task AFileNameThatIsAName_IsSentAsItIs( string fileName )
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub, "Aso");

            await cube.ExportQueryTrackingAsync(fileName, TestContext.Current.CancellationToken);
            Assert.Equal(fileName, (string)JObject.Parse(Body(stub.Requests.Last()))["fileName"]);

            await cube.ImportQueryTrackingAsync(fileName, TestContext.Current.CancellationToken);
            Assert.Equal(fileName, (string)JObject.Parse(Body(stub.Requests.Last()))["fileName"]);
        }

        [Theory(DisplayName = "SettingsUpdateTests - AFileNameThatIsNotAName_Throws_AndAsksTheServerNothing")]
        [InlineData(null,            "A file name is required")]
        [InlineData("",              "A file name is required")]
        [InlineData("   ",           "A file name is required")]
        [InlineData("../tracking.txt",  "has a path separator in it")]
        [InlineData("..\\tracking.txt", "has a path separator in it")]
        [InlineData("sub/tracking.txt", "has a path separator in it")]
        [InlineData("sub\\tracking.txt", "has a path separator in it")]
        [InlineData("/tracking.txt",    "has a path separator in it")]
        [InlineData("tracking.txt\\",   "has a path separator in it")]
        public async Task AFileNameThatIsNotAName_Throws_AndAsksTheServerNothing( string fileName, string message )
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub, "Aso");
            var requests = stub.Requests.Count;
            var ct       = TestContext.Current.CancellationToken;

            var export = await Assert.ThrowsAsync<ArgumentException>(() => cube.ExportQueryTrackingAsync(fileName, ct));
            var import = await Assert.ThrowsAsync<ArgumentException>(() => cube.ImportQueryTrackingAsync(fileName, ct));

            Assert.Equal("fileName", export.ParamName);
            Assert.Equal("fileName", import.ParamName);
            Assert.Contains(message, export.Message);
            Assert.Contains(message, import.Message);
            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "SettingsUpdateTests - QueryTrackingTheServerRefuses_ThrowsWithTheServersMessage_AndTheFileName")]
        public async Task QueryTrackingTheServerRefuses_ThrowsWithTheServersMessage_AndTheFileName()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""MaxL requires an aggregate storage application for this operation"",""errorCode"":1056500}") : null);

            var cube = await GetCubeAsync(stub, "Basic");
            var ct   = TestContext.Current.CancellationToken;

            var export = await Assert.ThrowsAsync<Exception>(() => cube.ExportQueryTrackingAsync("tracking.txt", ct));
            var import = await Assert.ThrowsAsync<Exception>(() => cube.ImportQueryTrackingAsync("tracking.txt", ct));

            Assert.StartsWith(@"Unable to export the query tracking of cube ""Basic"" to ""tracking.txt"". ", export.Message);
            Assert.StartsWith(@"Unable to import the query tracking of cube ""Basic"" from ""tracking.txt"". ", import.Message);
            Assert.Contains("MaxL requires an aggregate storage application for this operation", export.Message);
            Assert.Contains("MaxL requires an aggregate storage application for this operation", import.Message);
            Assert.NotNull(export.InnerException);
            Assert.NotNull(import.InnerException);
        }

        #endregion

        #region Active Alias

        [Fact(DisplayName = "SettingsUpdateTests - SetActiveAliasAsync_PutsTheName_InTheQuery_AndGivesNothing")]
        public async Task SetActiveAliasAsync_PutsTheName_InTheQuery_AndGivesNothing()
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub, "Basic");

            await cube.SetActiveAliasAsync("Long Names", TestContext.Current.CancellationToken);

            var line = RequestLine(stub.Requests.Last());

            Assert.StartsWith($"PUT {_root}/databases/Basic/aliases/setActiveAlias?aliasTableName=Long", line);
            Assert.Matches(@"aliasTableName=Long(%20|\+)Names HTTP/1\.1$", line);
        }

        [Theory(DisplayName = "SettingsUpdateTests - SetActiveAliasAsync_GivenNoName_Throws_AndAsksTheServerNothing")]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task SetActiveAliasAsync_GivenNoName_Throws_AndAsksTheServerNothing( string name )
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub, "Basic");
            var requests = stub.Requests.Count;

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => cube.SetActiveAliasAsync(name, TestContext.Current.CancellationToken));

            Assert.Equal("aliasTableName", exception.ParamName);
            Assert.Contains("A name is required", exception.Message);
            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "SettingsUpdateTests - AnAliasTableTheServerRefuses_ThrowsWithTheServersMessage")]
        public async Task AnAliasTableTheServerRefuses_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Alias [Nope] does not exist for database [Basic]"",""errorCode"":1015008}") : null);

            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await GetCubeAsync(stub, "Basic")).SetActiveAliasAsync("Nope", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to set the active alias table of cube ""Basic"" to ""Nope"". ", exception.Message);
            Assert.Contains("Alias [Nope] does not exist for database [Basic]", exception.Message);
            Assert.NotNull(exception.InnerException);
        }

        [Fact(DisplayName = "SettingsUpdateTests - SetActiveAliasAsync_GivenANameWithSpaces_SendsItAsItIs_AsTheServerRefusesAnAliasTableItDoesNotHave")]
        public async Task SetActiveAliasAsync_GivenANameWithSpaces_SendsItAsItIs_AsTheServerRefusesAnAliasTableItDoesNotHave()
        {
            using var stub = Stub();

            await (await GetCubeAsync(stub, "Basic")).SetActiveAliasAsync(" Long Names ", TestContext.Current.CancellationToken);

            Assert.Matches(@"aliasTableName=(%20|\+)Long(%20|\+)Names(%20|\+) HTTP/1\.1$", RequestLine(stub.Requests.Last()));
        }

        #endregion

        #region Cancellation And Synchronous Members

        [Fact(DisplayName = "SettingsUpdateTests - EveryMember_WhenCancelled_ThrowsTheCancellation_NotAWrappedException_AndSendsNothing")]
        public async Task EveryMember_WhenCancelled_ThrowsTheCancellation_NotAWrappedException_AndSendsNothing()
        {
            using var stub = Stub();

            var cube        = await GetCubeAsync(stub, "Aso");
            var application = await GetApplicationAsync(stub);
            var requests    = stub.Requests.Count;
            var changes     = new[] { Change("/general/description", "x") };

            using var cancelled = new CancellationTokenSource();

            cancelled.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.UpdateSettingsAsync(changes, cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.UpdateOutlineSettingsAsync(changes, cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => application.UpdateSettingsAsync(changes, cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.ExportQueryTrackingAsync("tracking.txt", cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.ImportQueryTrackingAsync("tracking.txt", cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.SetActiveAliasAsync("Default", cancelled.Token));

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "SettingsUpdateTests - TheOutlineUpdate_WhenCancelledAfterItReadTheOutline_ThrowsTheCancellation_AndChangesNothing")]
        public async Task TheOutlineUpdate_WhenCancelledAfterItReadTheOutline_ThrowsTheCancellation_AndChangesNothing()
        {
            using var cancelled = new CancellationTokenSource();

            // The outline is read, which cancels the update before it sends its change.
            using var stub = Stub(refuse: line =>
            {
                if ( line.StartsWith("GET ") && line.Contains("/databases/Basic/settings/outline ") )
                    cancelled.Cancel();

                return null;
            });

            var cube = await GetCubeAsync(stub, "Basic");

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.UpdateOutlineSettingsAsync(new[] { Change("/attributes/calcSumMember", "Total") }, cancelled.Token));

            Assert.DoesNotContain(stub.Requests, request => request.StartsWith("PATCH "));
        }

        [Theory(DisplayName = "SettingsUpdateTests - TheOutlineUpdate_WhenCancelledWhileItsChangeIsBeingSent_ThrowsTheCancellation")]
        [InlineData(false)]
        [InlineData(true)]
        public async Task TheOutlineUpdate_WhenCancelledWhileItsChangeIsBeingSent_ThrowsTheCancellation( bool namesBoth )
        {
            using var cancelled = new CancellationTokenSource();

            // The change is the first request when the update names both settings, and the second after it read the outline's.
            using var stub = Stub(refuse: line =>
            {
                if ( line.StartsWith("PATCH ") )
                    cancelled.Cancel();

                return null;
            });

            var cube    = await GetCubeAsync(stub, "Basic");
            var changes = namesBoth ? new[] { Change("/general/caseSensitiveMembers", true), Change("/general/autoConfigure", false) } : new[] { Change("/attributes/calcSumMember", "Total") };

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.UpdateOutlineSettingsAsync(changes, cancelled.Token));
        }

        [Fact(DisplayName = "SettingsUpdateTests - TheSynchronousOutlineUpdate_GivenBothSettings_DoesNotNeedTheContextOfItsCaller_AsItsChangeIsItsFirstRequest")]
        public async Task TheSynchronousOutlineUpdate_GivenBothSettings_DoesNotNeedTheContextOfItsCaller_AsItsChangeIsItsFirstRequest()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub, "Basic");
            var requests = stub.Requests.Count;

            await BlockedContext.RunAsync(() => cube.UpdateOutlineSettings(new[] { Change("/general/caseSensitiveMembers", true), Change("/general/autoConfigure", false) }));

            Assert.Equal(requests + 1, stub.Requests.Count);
        }

        [Fact(DisplayName = "SettingsUpdateTests - TheSynchronousMembers_DoWhatTheAsynchronousOnesDo_WithoutBlockingACallerOnAWindowsThread")]
        public async Task TheSynchronousMembers_DoWhatTheAsynchronousOnesDo_WithoutBlockingACallerOnAWindowsThread()
        {
            using var stub = Stub();

            var block       = await GetCubeAsync(stub, "Basic");
            var aggregate   = await GetCubeAsync(stub, "Aso");
            var application = await GetApplicationAsync(stub);
            var requests    = stub.Requests.Count;

            // A caller on a window's thread would never be given the thread back for anything awaited without ConfigureAwait(false).
            await BlockedContext.RunAsync(() =>
            {
                block.UpdateSettings(new[] { Change("/general/description", "x") });
                block.UpdateOutlineSettings(new[] { Change("/attributes/calcSumMember", "Total") });
                aggregate.ExportQueryTracking("tracking.txt");
                aggregate.ImportQueryTracking("tracking.txt");
                block.SetActiveAlias("Default");
                application.UpdateSettings(new[] { Change("/general/description", "x") });
            });

            // The outline update reads the outline first, and each of the others is one request.
            Assert.Equal(requests + 7, stub.Requests.Count);
        }

        [Fact(DisplayName = "SettingsUpdateTests - ASynchronousMemberTheServerRefuses_ThrowsTheException_NotAnAggregateOfIt")]
        public async Task ASynchronousMemberTheServerRefuses_ThrowsTheException_NotAnAggregateOfIt()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PATCH ") || line.StartsWith("POST ") || line.StartsWith("PUT ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""nope"",""errorCode"":1}") : null);

            var cube        = await GetCubeAsync(stub, "Aso");
            var application = await GetApplicationAsync(stub);

            await BlockedContext.RunAsync(() =>
            {
                var changes = new[] { Change("/general/description", "x") };

                Assert.Equal(typeof(Exception), Assert.ThrowsAny<Exception>(() => cube.UpdateSettings(changes)).GetType());
                Assert.Equal(typeof(Exception), Assert.ThrowsAny<Exception>(() => cube.UpdateOutlineSettings(changes)).GetType());
                Assert.Equal(typeof(Exception), Assert.ThrowsAny<Exception>(() => application.UpdateSettings(changes)).GetType());
                Assert.Equal(typeof(Exception), Assert.ThrowsAny<Exception>(() => cube.ExportQueryTracking("tracking.txt")).GetType());
                Assert.Equal(typeof(Exception), Assert.ThrowsAny<Exception>(() => cube.ImportQueryTracking("tracking.txt")).GetType());
                Assert.Equal(typeof(Exception), Assert.ThrowsAny<Exception>(() => cube.SetActiveAlias("Default")).GetType());
            });
        }

        [Fact(DisplayName = "SettingsUpdateTests - ASynchronousMemberGivenBadArguments_ThrowsTheArgumentException_NotAnAggregateOfIt")]
        public async Task ASynchronousMemberGivenBadArguments_ThrowsTheArgumentException_NotAnAggregateOfIt()
        {
            using var stub = Stub();

            var cube        = await GetCubeAsync(stub, "Aso");
            var application = await GetApplicationAsync(stub);

            await BlockedContext.RunAsync(() =>
            {
                Assert.Throws<ArgumentNullException>(() => cube.UpdateSettings(null));
                Assert.Throws<ArgumentException>(() => cube.UpdateOutlineSettings(Array.Empty<KeyValuePair<string, object>>()));
                Assert.Throws<ArgumentException>(() => application.UpdateSettings(new[] { Change(" ", "x") }));
                Assert.Throws<ArgumentException>(() => cube.ExportQueryTracking("a/b"));
                Assert.Throws<ArgumentException>(() => cube.ImportQueryTracking(""));
                Assert.Throws<ArgumentException>(() => cube.SetActiveAlias(" "));
            });
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Gives a change of a setting.
        /// </summary>
        /// <param name="path">The path of the setting.</param>
        /// <param name="value">The new value.</param>
        private static KeyValuePair<string, object> Change( string path, object value ) => new KeyValuePair<string, object>(path, value);

        /// <summary>
        /// Gets the application Sample from the stub.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static async Task<IEssApplication> GetApplicationAsync( LoopbackEssbaseStub stub ) =>
            await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken);

        /// <summary>
        /// Gets a cube of the application Sample from the stub.
        /// </summary>
        /// <param name="stub">The stub.</param>
        /// <param name="name">The name of the cube: Basic, which is block storage, or Aso, which is aggregate storage.</param>
        private static async Task<IEssCube> GetCubeAsync( LoopbackEssbaseStub stub, string name ) =>
            await (await GetApplicationAsync(stub)).GetCubeAsync(name, TestContext.Current.CancellationToken);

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
        /// Asserts that the body of a request is a patch with these replacements, and no others, in this order.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        /// <param name="expected">The path and the new value of each replacement.</param>
        private static void AssertPatch( string request, params (string Path, JToken Value)[] expected )
        {
            var patch = JArray.Parse(Body(request));

            Assert.Equal(expected.Length, patch.Count);

            for ( var i = 0; i < expected.Length; i++ )
            {
                var element = (JObject)patch[i];

                Assert.Equal(new[] { "op", "path", "value" }, element.Properties().Select(property => property.Name).OrderBy(name => name, StringComparer.Ordinal));
                Assert.Equal("replace", (string)element["op"]);
                Assert.Equal(expected[i].Path, (string)element["path"]);
                Assert.True(JToken.DeepEquals(expected[i].Value, element["value"]), $"{expected[i].Path}: expected {expected[i].Value.ToString(Newtonsoft.Json.Formatting.None)} (of {expected[i].Value.Type}), got {element["value"]?.ToString(Newtonsoft.Json.Formatting.None)} (of {element["value"]?.Type})");
            }
        }

        /// <summary>
        /// Returns a call of each update of settings, which is a cube's, a cube's outline's and an application's.
        /// </summary>
        /// <param name="cube">The cube.</param>
        /// <param name="application">The application.</param>
        private static IEnumerable<(string Name, Func<IEnumerable<KeyValuePair<string, object>>, CancellationToken, Task> Call)> AllUpdates( IEssCube cube, IEssApplication application )
        {
            yield return ("cube",    (changes, ct) => cube.UpdateSettingsAsync(changes, ct));
            yield return ("outline", (changes, ct) => cube.UpdateOutlineSettingsAsync(changes, ct));
            yield return ("application", (changes, ct) => application.UpdateSettingsAsync(changes, ct));
        }

        /// <summary>
        /// Starts a stub that answers as the server does, and refuses what the function gives it a refusal for.
        /// </summary>
        /// <param name="refuse">Gives the status and the body to answer a request line with, or null to answer as the stub does.</param>
        private static LoopbackEssbaseStub Stub( Func<string, (HttpStatusCode StatusCode, string Body)?> refuse = null ) => new LoopbackEssbaseStub()
        {
            ResponseProvider = requestLine =>
            {
                if ( refuse?.Invoke(requestLine) is { } refusal )
                    return refusal;

                var parts  = requestLine.Split(' ');
                var path   = parts[1].Split('?')[0];

                switch ( parts[0] )
                {
                    case "GET":
                        if ( path == "/essbase/rest/v1/applications/Sample" )
                            return (HttpStatusCode.OK, @"{""name"":""Sample"",""status"":""started""}");

                        if ( Regex.Match(path, @"^/essbase/rest/v1/applications/Sample/databases/(?<cube>Basic|Aso)(?<outline>/settings/outline)?$") is { Success: true } match )
                        {
                            var isAso = match.Groups["cube"].Value == "Aso";

                            if ( !match.Groups["outline"].Success )
                                return (HttpStatusCode.OK, $@"{{""name"":""{match.Groups["cube"].Value}"",""type"":""{(isAso ? "ASO" : "BSO")}"",""status"":""started""}}");

                            // The outline of the block storage cube is case sensitive and does not configure itself, and the other's is the reverse.
                            return (HttpStatusCode.OK, new JObject { ["general"] = new JObject { ["caseSensitiveMembers"] = !isAso, ["outlineType"] = isAso ? "ASO" : "NORMAL", ["autoConfigure"] = isAso, ["dateFormat"] = "yyyy-mm-dd" } }.ToString());
                        }

                        break;

                    // The server answers a change of settings with nothing.
                    case "PATCH":
                        return (HttpStatusCode.NoContent, string.Empty);

                    case "POST":
                    case "PUT":
                        return (HttpStatusCode.OK, string.Empty);
                }

                return (HttpStatusCode.NotFound, @"{""message"":""Not Found""}");
            }
        };

        #endregion
    }
}
