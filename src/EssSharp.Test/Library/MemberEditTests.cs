using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

using Newtonsoft.Json.Linq;

using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of adding members to a cube's outline, updating them, and deleting them: what the batch outline edit sends the server for
    /// the members it is given, and what it makes of the server's answers, against a loopback stub that records the requests.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class MemberEditTests
    {
        private const string Applied = "Info[1370001]: at line 2 char 111 element[otlEditMain], outline version reset to [0].\nTotal member added : 3\nTotal member updated : 0\nTotal member deleted : 3\n";

        [Fact(DisplayName = "MemberEditTests - AddMembersAsync_WithMembers_PostsEachAsAnMbrAddInOrder")]
        public async Task AddMembersAsync_WithMembers_PostsEachAsAnMbrAddInOrder()
        {
            using var stub = Stub();

            var result = await (await CubeAsync(stub)).AddMembersAsync(new[]
            {
                new EssMemberCreationOptions("Atlantis", "Market"),
                new EssMemberCreationOptions("Lemuria", "Market", previousSibling: "East"),
                new EssMemberCreationOptions("Mu", "Lemuria")
            }, cancellationToken: TestContext.Current.CancellationToken);

            var request = Assert.Single(stub.Requests, r => r.StartsWith("POST "));

            Assert.StartsWith("POST /essbase/rest/v1/applications/Sample/databases/Basic/boe ", request);
            Assert.Contains("Content-Type: application/json", request);

            var body = Body(request);

            Assert.Equal(new[] { "mbrAdd", "mbrAdd", "mbrAdd" }, body["editActions"].Select(action => ((JObject)action).Properties().Single().Name));
            Assert.Null(body["restructOption"]);

            // A member with no properties of its own sends no member information, and one with no previous sibling sends no sibling.
            var atlantis = body["editActions"][0]["mbrAdd"];

            Assert.Equal(("Atlantis", "Market"), ((string)atlantis["mbrName"], (string)atlantis["parent"]));
            Assert.Null(atlantis["preSibling"]);
            Assert.Null(atlantis["mbrInfo"]);

            Assert.Equal(("Lemuria", "Market", "East"), ((string)body["editActions"][1]["mbrAdd"]["mbrName"], (string)body["editActions"][1]["mbrAdd"]["parent"], (string)body["editActions"][1]["mbrAdd"]["preSibling"]));
            Assert.Equal(("Mu", "Lemuria"), ((string)body["editActions"][2]["mbrAdd"]["mbrName"], (string)body["editActions"][2]["mbrAdd"]["parent"]));

            // The result is what happened, in the contract's terms, and keeps the server's log as it wrote it.
            Assert.Equal(Applied, Assert.IsType<EssBatchOutlineEditResult>(result).Log);
            Assert.Equal((EssOutlineEditSeverity.Information, 1370001), (Assert.Single(result.Entries).Severity, Assert.Single(result.Entries).Number));
            Assert.Equal((3, 3), (result.MembersAdded, result.MembersDeleted));
            Assert.Empty(result.Warnings);
        }

        [Fact(DisplayName = "MemberEditTests - AddMembersAsync_WithAMembersProperties_SendsThemAsItsMemberInformation")]
        public async Task AddMembersAsync_WithAMembersProperties_SendsThemAsItsMemberInformation()
        {
            using var stub = Stub();

            await (await CubeAsync(stub)).AddMembersAsync(new[]
            {
                new EssMemberCreationOptions("Atlantis", "Market")
                {
                    Aliases       = new Dictionary<string, string> { ["Default"] = "Lost City", ["Long Names"] = "The Lost City of Atlantis" },
                    Comment       = "Added by a test",
                    Consolidation = "~",
                    DataStorage   = EssMemberDataStorage.DynamicCalc,
                    Formula       = "1+1;",
                    Udas          = { "Sunken", "Legendary" }
                }
            }, cancellationToken: TestContext.Current.CancellationToken);

            var info = Posted(stub)["editActions"][0]["mbrAdd"]["mbrInfo"];

            Assert.Equal("~", (string)info["consolidation"]);
            Assert.Equal("dynamic", (string)info["dataStorage"]);
            Assert.Equal("Added by a test", (string)info["comment"]);
            Assert.Equal("1+1;", (string)info["formula"]);
            Assert.Equal(new[] { ("Default", "Lost City"), ("Long Names", "The Lost City of Atlantis") }, info["alias"].Select(alias => ((string)alias["aliasTable"], (string)alias["alias"])));
            Assert.Equal(new[] { "Sunken", "Legendary" }, info["udas"].Select(uda => (string)uda["name"]));
        }

        [Theory(DisplayName = "MemberEditTests - AddMembersAsync_WithADataStorage_SendsTheNameTheServerReads")]
        [InlineData(EssMemberDataStorage.StoreData,           "storeData")]
        [InlineData(EssMemberDataStorage.DynamicCalcAndStore, "dynamicStore")]
        [InlineData(EssMemberDataStorage.DynamicCalc,         "dynamic")]
        [InlineData(EssMemberDataStorage.NeverShare,          "neverShare")]
        [InlineData(EssMemberDataStorage.LabelOnly,           "labelOnly")]
        public async Task AddMembersAsync_WithADataStorage_SendsTheNameTheServerReads( EssMemberDataStorage storage, string expected )
        {
            using var stub = Stub();

            await (await CubeAsync(stub)).AddMembersAsync(new[] { new EssMemberCreationOptions("Atlantis", "Market") { DataStorage = storage } }, cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(expected, (string)Posted(stub)["editActions"][0]["mbrAdd"]["mbrInfo"]["dataStorage"]);
        }

        [Theory(DisplayName = "MemberEditTests - AddMembersAsync_WithARestructureOption_SendsTheNameTheServerReads")]
        [InlineData(EssRestructureOption.PRESERVE_ALL_DATA,       "allData")]
        [InlineData(EssRestructureOption.PRESERVE_NO_DATA,        "noData")]
        [InlineData(EssRestructureOption.PRESERVE_LEAFLEVEL_DATA, "lowData")]
        [InlineData(EssRestructureOption.PRESERVE_INPUT_DATA,     "inData")]
        public async Task AddMembersAsync_WithARestructureOption_SendsTheNameTheServerReads( EssRestructureOption option, string expected )
        {
            using var stub = Stub();

            await (await CubeAsync(stub)).AddMembersAsync(new[] { new EssMemberCreationOptions("Atlantis", "Market") }, option, TestContext.Current.CancellationToken);

            Assert.Equal(expected, (string)Posted(stub)["restructOption"]);
        }

        [Fact(DisplayName = "MemberEditTests - AddMembersAsync_WithAWarning_ReturnsItInTheResult")]
        public async Task AddMembersAsync_WithAWarning_ReturnsItInTheResult()
        {
            // The server skips a member the outline already has with a warning, and the rest of the batch is made.
            using var stub = Stub(Answer("Warn[1370101]: at line 3 char 56 element[mbrAdd], member [East] already exist. mbrInfo will be ignored.\nTotal member added : 1\n"));

            var result = await (await CubeAsync(stub)).AddMembersAsync(new[] { new EssMemberCreationOptions("East", "Market"), new EssMemberCreationOptions("Atlantis", "Market") }, cancellationToken: TestContext.Current.CancellationToken);

            var warning = Assert.Single(result.Warnings);

            Assert.Equal((EssOutlineEditSeverity.Warning, 1370101), (warning.Severity, warning.Number));
            Assert.Equal("at line 3 char 56 element[mbrAdd], member [East] already exist. mbrInfo will be ignored.", warning.Text);
            Assert.Equal(1, result.MembersAdded);
        }

        [Fact(DisplayName = "MemberEditTests - AddMembersAsync_WhenTheServerRefusesAnEdit_ThrowsWhatTheServerSaidAndTheResult")]
        public async Task AddMembersAsync_WhenTheServerRefusesAnEdit_ThrowsWhatTheServerSaidAndTheResult()
        {
            // The server answers a refused edit with success, and says what it refused: the cause, and the edit it stopped.
            using var stub = Stub(Answer(
                "Info[1370001]: at line 2 char 111 element[otlEditMain], outline version reset to [0].\n" +
                "Error[1370271]: at line 4 char 62 element[mbrAdd], member [NoSuchParent] not exist.\n" +
                "Error[1370262]: at line 4 char 62 element[mbrAdd], error add member[Lemuria] to parent [NoSuchParent] with status[1370271].\n" +
                "Total member added : 1\n"));

            var exception = await Assert.ThrowsAsync<EssOutlineEditException>(async () => await (await CubeAsync(stub)).AddMembersAsync(new[] { new EssMemberCreationOptions("Lemuria", "NoSuchParent") }, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Equal(@"Unable to add members to cube ""Basic"". Error 1370271: at line 4 char 62 element[mbrAdd], member [NoSuchParent] not exist. Error 1370262: at line 4 char 62 element[mbrAdd], error add member[Lemuria] to parent [NoSuchParent] with status[1370271].", exception.Message);

            // The edits before the refused one were made, so the exception says what the outline is left with.
            Assert.Equal(new int?[] { 1370271, 1370262 }, exception.Result.Errors.Select(error => error.Number));
            Assert.Equal(1, exception.Result.MembersAdded);
            Assert.NotNull(exception.InnerException);
        }

        [Fact(DisplayName = "MemberEditTests - AddMembersAsync_WithALabelItDoesNotKnow_ReadsItAsAFailure")]
        public async Task AddMembersAsync_WithALabelItDoesNotKnow_ReadsItAsAFailure()
        {
            // A failure written under a label this code has not seen must not come back as a success.
            using var stub = Stub(Answer("Fatal[1370999]: at line 3 char 1 element[mbrAdd], something broke.\nTotal member added : 1\n"));

            var exception = await Assert.ThrowsAsync<EssOutlineEditException>(async () => await (await CubeAsync(stub)).AddMembersAsync(new[] { new EssMemberCreationOptions("Lemuria", "Market") }, cancellationToken: TestContext.Current.CancellationToken));

            var error = Assert.Single(exception.Result.Errors);

            // The label the server wrote is kept ahead of the text, and the number is given once.
            Assert.Equal(1370999, error.Number);
            Assert.StartsWith("Fatal: ", error.Text);
            Assert.Contains("Error 1370999: Fatal: at line 3 char 1 element[mbrAdd], something broke.", exception.Message);
        }

        [Fact(DisplayName = "MemberEditTests - AddMembersAsync_WithALogItCannotRead_GivesNoEntriesAndNoTotals")]
        public async Task AddMembersAsync_WithALogItCannotRead_GivesNoEntriesAndNoTotals()
        {
            // If a later server words its log differently, the result is empty rather than an exception, and the log is still there.
            using var stub = Stub(Answer("The outline was changed.\n"));

            var result = await (await CubeAsync(stub)).AddMembersAsync(new[] { new EssMemberCreationOptions("Lemuria", "Market") }, cancellationToken: TestContext.Current.CancellationToken);

            Assert.Empty(result.Entries);
            Assert.Null(result.MembersAdded);
            Assert.Null(result.MembersDeleted);
            Assert.Equal("The outline was changed.\n", Assert.IsType<EssBatchOutlineEditResult>(result).Log);
        }

        [Fact(DisplayName = "MemberEditTests - AddMembersAsync_WhenTheServerAddsFewerThanItWasSentAndExplainsFewer_Throws")]
        public async Task AddMembersAsync_WhenTheServerAddsFewerThanItWasSentAndExplainsFewer_Throws()
        {
            // Three members went up, one was added, and one warning explains one of the other two: the server skipped a member without saying so.
            using var stub = Stub(Answer("Warn[1370101]: at line 3 char 56 element[mbrAdd], member [East] already exist. mbrInfo will be ignored.\nTotal member added : 1\n"));

            var exception = await Assert.ThrowsAsync<EssOutlineEditException>(async () => await (await CubeAsync(stub)).AddMembersAsync(new[]
            {
                new EssMemberCreationOptions("East", "Market"), new EssMemberCreationOptions("Atlantis", "Market"), new EssMemberCreationOptions("Lemuria", "Market")
            }, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Contains("1 of 3 members added", exception.Message);
            Assert.Equal(1, exception.Result.MembersAdded);
            Assert.Single(exception.Result.Warnings);
        }

        [Fact(DisplayName = "MemberEditTests - AddMembersAsync_WhenWarningsExplainEveryMemberNotAdded_ReturnsTheResult")]
        public async Task AddMembersAsync_WhenWarningsExplainEveryMemberNotAdded_ReturnsTheResult()
        {
            using var stub = Stub(Answer(
                "Warn[1370101]: at line 3 char 56 element[mbrAdd], member [East] already exist. mbrInfo will be ignored.\n" +
                "Warn[1370101]: at line 4 char 56 element[mbrAdd], member [West] already exist. mbrInfo will be ignored.\n" +
                "Total member added : 1\n"));

            var result = await (await CubeAsync(stub)).AddMembersAsync(new[]
            {
                new EssMemberCreationOptions("East", "Market"), new EssMemberCreationOptions("West", "Market"), new EssMemberCreationOptions("Lemuria", "Market")
            }, cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(1, result.MembersAdded);
            Assert.Equal(2, result.Warnings.Count);
        }

        [Fact(DisplayName = "MemberEditTests - AddMembersAsync_WhenTheServerRefusesTheBatch_ThrowsWhatTheServerSaid")]
        public async Task AddMembersAsync_WhenTheServerRefusesTheBatch_ThrowsWhatTheServerSaid()
        {
            // The server refuses a batch that would leave the outline invalid with a bad request, and applies none of it.
            using var stub = Stub((HttpStatusCode.BadRequest, @"{""errorMessage"":""Dimension build failed. Error code [1060375]."",""errorCode"":1007083}"));

            var exception = await Assert.ThrowsAsync<EssOutlineEditException>(async () => await (await CubeAsync(stub)).AddMembersAsync(new[] { new EssMemberCreationOptions("Atlantis", "Market") { DataStorage = EssMemberDataStorage.LabelOnly } }, cancellationToken: TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to add members to cube ""Basic"".", exception.Message);
            Assert.Contains("Dimension build failed. Error code [1060375].", exception.Message);

            // A caller catches one type, and its result says that nothing was applied.
            Assert.Equal((0, 0), (exception.Result.MembersAdded, exception.Result.MembersDeleted));
            Assert.Contains("Dimension build failed. Error code [1060375].", Assert.Single(exception.Result.Errors).Text);
            Assert.IsNotType<EssOutlineEditException>(exception.GetBaseException());
        }

        [Fact(DisplayName = "MemberEditTests - AddMembersAsync_WithNoMembers_SendsNothing")]
        public async Task AddMembersAsync_WithNoMembers_SendsNothing()
        {
            using var stub = Stub();

            var result = await (await CubeAsync(stub)).AddMembersAsync(Array.Empty<EssMemberCreationOptions>(), cancellationToken: TestContext.Current.CancellationToken);

            Assert.Empty(result.Entries);
            Assert.DoesNotContain(stub.Requests, request => request.StartsWith("POST "));
        }

        [Fact(DisplayName = "MemberEditTests - AddMembersAsync_WithAMemberTheServerCannotRead_SendsNoneOfTheBatch")]
        public async Task AddMembersAsync_WithAMemberTheServerCannotRead_SendsNoneOfTheBatch()
        {
            using var stub = Stub();

            var cube = await CubeAsync(stub);

            // A mistake in the last member is found before the first is sent, so the first is not left added. The exception names the parameter the members came in.
            var consolidation = await Assert.ThrowsAsync<ArgumentException>(() => cube.AddMembersAsync(new[] { new EssMemberCreationOptions("Atlantis", "Market"), new EssMemberCreationOptions("Lemuria", "Market") { Consolidation = "#" } }, cancellationToken: TestContext.Current.CancellationToken));
            var storage       = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cube.AddMembersAsync(new[] { new EssMemberCreationOptions("Lemuria", "Market") { DataStorage = (EssMemberDataStorage)99 } }, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Equal("members", consolidation.ParamName);
            Assert.Equal("members", storage.ParamName);

            await Assert.ThrowsAsync<ArgumentException>(() => cube.AddMembersAsync(new[] { new EssMemberCreationOptions("Atlantis", "Market"), null }, cancellationToken: TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentNullException>(() => cube.AddMembersAsync(null, cancellationToken: TestContext.Current.CancellationToken));

            Assert.DoesNotContain(stub.Requests, request => request.StartsWith("POST "));
        }

        [Fact(DisplayName = "MemberEditTests - AddMembersAsync_WithARestructureOptionTheServerCannotRead_SendsNothing")]
        public async Task AddMembersAsync_WithARestructureOptionTheServerCannotRead_SendsNothing()
        {
            using var stub = Stub();

            var cube = await CubeAsync(stub);

            // It is an argument error, not a failure of the edit, and it names the parameter the option came in.
            var add    = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cube.AddMembersAsync(new[] { new EssMemberCreationOptions("Atlantis", "Market") }, (EssRestructureOption)99, TestContext.Current.CancellationToken));
            var delete = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cube.DeleteMembersAsync(new[] { "Atlantis" }, (EssRestructureOption)99, TestContext.Current.CancellationToken));

            Assert.Equal("restructureOption", add.ParamName);
            Assert.Equal("restructureOption", delete.ParamName);
            Assert.DoesNotContain(stub.Requests, request => request.StartsWith("POST "));
        }

        [Theory(DisplayName = "MemberEditTests - AddMembersAsync_WhenTheServerRefusesTheDataStorageName_SendsItAgainByTheNameTheServerReads")]
        [InlineData(false)]
        [InlineData(true)]
        public async Task AddMembersAsync_WhenTheServerRefusesTheDataStorageName_SendsItAgainByTheNameTheServerReads( bool declaredInstanceNames )
        {
            // Essbase 26.1 words the refusal one way and 21.3 another, and both list the names the server reads, which are in upper case on 21.5 and 21.3.
            using var stub = RefusingStub(Refused("storeData", "LABEL_ONLY, DYNAMIC_STORE, NEVER_SHARE, SHARED, STORE_DATA, DYNAMIC", declaredInstanceNames), Answer("Total member added : 3\n"));

            var result = await (await CubeAsync(stub)).AddMembersAsync(new[]
            {
                new EssMemberCreationOptions("Atlantis", "Market") { DataStorage = EssMemberDataStorage.StoreData },
                new EssMemberCreationOptions("Lemuria", "Market") { DataStorage = EssMemberDataStorage.NeverShare, Comment = "x" },
                new EssMemberCreationOptions("Mu", "Lemuria")
            }, cancellationToken: TestContext.Current.CancellationToken);

            var posts = stub.Requests.Where(request => request.StartsWith("POST ")).Select(Body).ToList();

            // The second request is the first with each data storage named as the server reads it, and nothing else changed.
            Assert.Equal(2, posts.Count);
            Assert.Equal(new[] { "storeData", "neverShare", null }, posts[0]["editActions"].Select(action => (string)action["mbrAdd"]["mbrInfo"]?["dataStorage"]));
            Assert.Equal(new[] { "STORE_DATA", "NEVER_SHARE", null }, posts[1]["editActions"].Select(action => (string)action["mbrAdd"]["mbrInfo"]?["dataStorage"]));
            Assert.Equal(new[] { "Atlantis", "Lemuria", "Mu" }, posts[1]["editActions"].Select(action => (string)action["mbrAdd"]["mbrName"]));
            Assert.Equal("x", (string)posts[1]["editActions"][1]["mbrAdd"]["mbrInfo"]["comment"]);
            Assert.Empty(result.Errors);
        }

        [Theory(DisplayName = "MemberEditTests - UpdateMembersAsync_WhenTheServerRefusesTheDataStorageName_SendsItAgainByTheNameTheServerReads")]
        [InlineData(false)]
        [InlineData(true)]
        public async Task UpdateMembersAsync_WhenTheServerRefusesTheDataStorageName_SendsItAgainByTheNameTheServerReads( bool declaredInstanceNames )
        {
            using var stub = RefusingStub(Refused("storeData", "LABEL_ONLY, DYNAMIC_STORE, NEVER_SHARE, SHARED, STORE_DATA, DYNAMIC", declaredInstanceNames), Answer("Total member updated : 2\n"));

            var result = await (await CubeAsync(stub)).UpdateMembersAsync(new[]
            {
                new EssMemberUpdateOptions("East") { DataStorage = EssMemberDataStorage.StoreData },
                new EssMemberUpdateOptions("West") { DataStorage = EssMemberDataStorage.NeverShare, Comment = "x" }
            }, cancellationToken: TestContext.Current.CancellationToken);

            var posts = stub.Requests.Where(request => request.StartsWith("POST ")).Select(Body).ToList();

            Assert.Equal(2, posts.Count);
            Assert.Equal(new[] { "storeData", "neverShare" }, posts[0]["editActions"].Select(action => (string)action["mbrUpdate"]["mbrInfo"]["dataStorage"]));
            Assert.Equal(new[] { "STORE_DATA", "NEVER_SHARE" }, posts[1]["editActions"].Select(action => (string)action["mbrUpdate"]["mbrInfo"]["dataStorage"]));
            Assert.Equal(new[] { "East", "West" }, posts[1]["editActions"].Select(action => (string)action["mbrUpdate"]["thisMbr"]));
            Assert.Empty(result.Errors);
        }

        [Fact(DisplayName = "MemberEditTests - AddMembersAsync_WhenTheServerReadsNoNameForTheDataStorage_ThrowsNamingTheMember")]
        public async Task AddMembersAsync_WhenTheServerReadsNoNameForTheDataStorage_ThrowsNamingTheMember()
        {
            using var stub = RefusingStub(Refused("storeData", "LABEL_ONLY, SHARED"));

            // The refusal reaches the caller inside the exception that says which cube the edit failed on, and nothing is sent again.
            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await CubeAsync(stub)).AddMembersAsync(new[]
            {
                new EssMemberCreationOptions("Atlantis", "Market") { DataStorage = EssMemberDataStorage.StoreData }
            }, cancellationToken: TestContext.Current.CancellationToken));

            Assert.IsType<ArgumentException>(exception.InnerException);
            Assert.Contains(@"""Atlantis""", exception.Message);
            Assert.Contains("LABEL_ONLY, SHARED", exception.Message);
            Assert.Single(stub.Requests, request => request.StartsWith("POST "));
        }

        [Fact(DisplayName = "MemberEditTests - AddMembersAsync_WhenTheServerRefusesAValueThatIsNotADataStorageInTheBatch_ThrowsAsItIs")]
        public async Task AddMembersAsync_WhenTheServerRefusesAValueThatIsNotADataStorageInTheBatch_ThrowsAsItIs()
        {
            // The server refuses another enumeration's value in the same words, which no data storage of the batch is, so the batch is not sent again.
            using var stub = RefusingStub(Refused("sometimes", "ALWAYS, NEVER"));

            var exception = await Assert.ThrowsAsync<EssOutlineEditException>(async () => await (await CubeAsync(stub)).AddMembersAsync(new[]
            {
                new EssMemberCreationOptions("Atlantis", "Market") { DataStorage = EssMemberDataStorage.StoreData }
            }, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Contains("ALWAYS, NEVER", exception.Message);
            Assert.Single(stub.Requests, request => request.StartsWith("POST "));
        }

        [Fact(DisplayName = "MemberEditTests - Constructor_WithoutANameOrAParent_Throws")]
        public void Constructor_WithoutANameOrAParent_Throws()
        {
            Assert.Throws<ArgumentException>(() => new EssMemberCreationOptions(" ", "Market"));
            Assert.Throws<ArgumentException>(() => new EssMemberCreationOptions("Atlantis", null));
        }

        [Fact(DisplayName = "MemberEditTests - UpdateMembersAsync_WithMembers_PostsEachAsAnMbrUpdateWithTheOnlyPropertiesGiven")]
        public async Task UpdateMembersAsync_WithMembers_PostsEachAsAnMbrUpdateWithTheOnlyPropertiesGiven()
        {
            using var stub = Stub(Answer("Info[1370001]: at line 2 char 111 element[otlEditMain], outline version reset to [0].\nTotal member added : 0\nTotal member updated : 3\nTotal member deleted : 0\n"));

            var result = await (await CubeAsync(stub)).UpdateMembersAsync(new[]
            {
                new EssMemberUpdateOptions("East")
                {
                    Comment = "The east",
                    Aliases = new Dictionary<string, string> { ["Default"] = "Eastern", ["Long Names"] = "The Eastern Market" }
                },
                new EssMemberUpdateOptions("West")
                {
                    Consolidation = "-",
                    DataStorage   = EssMemberDataStorage.NeverShare,
                    Formula       = "100;",
                    Udas          = new List<string> { "One", "Two" }
                },
                new EssMemberUpdateOptions("South")
            }, cancellationToken: TestContext.Current.CancellationToken);

            var request = Assert.Single(stub.Requests, r => r.StartsWith("POST "));

            Assert.StartsWith("POST /essbase/rest/v1/applications/Sample/databases/Basic/boe ", request);

            var body    = Body(request);
            var actions = body["editActions"].Select(action => Assert.Single(((JObject)action).Properties())).ToList();

            Assert.Equal(new[] { "mbrUpdate", "mbrUpdate", "mbrUpdate" }, actions.Select(action => action.Name));
            Assert.Equal(new[] { "East", "West", "South" }, actions.Select(action => (string)action.Value["thisMbr"]));
            Assert.Null(body["restructOption"]);

            // Only the properties that are given are sent, since the server leaves the others as they are.
            var east = actions[0].Value["mbrInfo"];

            Assert.Equal("The east", (string)east["comment"]);
            Assert.Equal(new[] { ("Default", "Eastern"), ("Long Names", "The Eastern Market") }, east["alias"].Select(alias => ((string)alias["aliasTable"], (string)alias["alias"])));
            Assert.Null(east["consolidation"]);
            Assert.Null(east["dataStorage"]);
            Assert.Null(east["udas"]);

            var west = actions[1].Value["mbrInfo"];

            Assert.Equal(("-", "neverShare", "100;"), ((string)west["consolidation"], (string)west["dataStorage"], (string)west["formula"]));
            Assert.Equal(new[] { "One", "Two" }, west["udas"].Select(uda => (string)uda["name"]));
            Assert.Null(west["alias"]);
            Assert.Null(west["comment"]);

            // A member with nothing to change is sent without member information.
            Assert.Null(actions[2].Value["mbrInfo"]);

            // The result is what the server's log said, in the contract's terms.
            Assert.Equal(1, result.Entries.Count);
            Assert.Empty(result.Errors);
            Assert.Equal((0, 0), (result.MembersAdded, result.MembersDeleted));
        }

        [Theory(DisplayName = "MemberEditTests - UpdateMembersAsync_WithADataStorage_SendsTheNameTheServerReads")]
        [InlineData(EssMemberDataStorage.StoreData,           "storeData")]
        [InlineData(EssMemberDataStorage.DynamicCalcAndStore, "dynamicStore")]
        [InlineData(EssMemberDataStorage.DynamicCalc,         "dynamic")]
        [InlineData(EssMemberDataStorage.NeverShare,          "neverShare")]
        [InlineData(EssMemberDataStorage.LabelOnly,           "labelOnly")]
        public async Task UpdateMembersAsync_WithADataStorage_SendsTheNameTheServerReads( EssMemberDataStorage storage, string expected )
        {
            using var stub = Stub();

            await (await CubeAsync(stub)).UpdateMembersAsync(new[] { new EssMemberUpdateOptions("East") { DataStorage = storage } }, cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(expected, (string)Posted(stub)["editActions"][0]["mbrUpdate"]["mbrInfo"]["dataStorage"]);
        }

        [Theory(DisplayName = "MemberEditTests - UpdateMembersAsync_WithARestructureOption_SendsTheNameTheServerReads")]
        [InlineData(EssRestructureOption.PRESERVE_ALL_DATA,       "allData")]
        [InlineData(EssRestructureOption.PRESERVE_NO_DATA,        "noData")]
        [InlineData(EssRestructureOption.PRESERVE_LEAFLEVEL_DATA, "lowData")]
        [InlineData(EssRestructureOption.PRESERVE_INPUT_DATA,     "inData")]
        public async Task UpdateMembersAsync_WithARestructureOption_SendsTheNameTheServerReads( EssRestructureOption option, string expected )
        {
            using var stub = Stub();

            await (await CubeAsync(stub)).UpdateMembersAsync(new[] { new EssMemberUpdateOptions("East") { Comment = "x" } }, option, TestContext.Current.CancellationToken);

            Assert.Equal(expected, (string)Posted(stub)["restructOption"]);
        }

        [Fact(DisplayName = "MemberEditTests - UpdateMembersAsync_WhenTheServerRefusesAnEdit_ThrowsWhatTheServerSaidAndTheResult")]
        public async Task UpdateMembersAsync_WhenTheServerRefusesAnEdit_ThrowsWhatTheServerSaidAndTheResult()
        {
            // The server answers an update of a member the outline lacks with success, and says what it refused in its log: the cause, and the edit it stopped.
            using var stub = Stub(Answer(
                "Info[1370001]: at line 2 char 111 element[otlEditMain], outline version reset to [0].\n" +
                "Error[1370271]: at line 3 char 35 element[mbrUpdate], member [NoSuch] not exist.\n" +
                "Error[1370272]: at line 7 char 16 element[mbrUpdate], error update member [NoSuch] info with status[1370271].\n" +
                "Total member added : 0\nTotal member updated : 1\nTotal member deleted : 0\n"));

            var exception = await Assert.ThrowsAsync<EssOutlineEditException>(async () => await (await CubeAsync(stub)).UpdateMembersAsync(new[]
            {
                new EssMemberUpdateOptions("East") { Comment = "x" },
                new EssMemberUpdateOptions("NoSuch") { Comment = "y" }
            }, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Equal(@"Unable to update members of cube ""Basic"". Error 1370271: at line 3 char 35 element[mbrUpdate], member [NoSuch] not exist. Error 1370272: at line 7 char 16 element[mbrUpdate], error update member [NoSuch] info with status[1370271].", exception.Message);

            // The updates before the refused one were made, and the numbered entries are the server's refusal of an edit.
            Assert.Equal(new int?[] { 1370271, 1370272 }, exception.Result.Errors.Select(error => error.Number));
            Assert.NotNull(exception.InnerException);
        }

        [Fact(DisplayName = "MemberEditTests - UpdateMembersAsync_WhenTheServerRefusesTheBatch_ThrowsWithAResultThatSaysNothingWasApplied")]
        public async Task UpdateMembersAsync_WhenTheServerRefusesTheBatch_ThrowsWithAResultThatSaysNothingWasApplied()
        {
            // Dynamic calc on a member with no children is refused with a bad request, which applies none of the batch.
            using var stub = Stub((HttpStatusCode.BadRequest, @"{""errorMessage"":""Dimension build failed. Error code [1060375]."",""errorCode"":1007083}"));

            var exception = await Assert.ThrowsAsync<EssOutlineEditException>(async () => await (await CubeAsync(stub)).UpdateMembersAsync(new[]
            {
                new EssMemberUpdateOptions("East") { Comment = "x" },
                new EssMemberUpdateOptions("West") { DataStorage = EssMemberDataStorage.DynamicCalc }
            }, cancellationToken: TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to update members of cube ""Basic"".", exception.Message);
            Assert.Contains("Dimension build failed. Error code [1060375].", exception.Message);

            // The entry has no number: it is the refusal of the whole batch, not of an edit in it.
            Assert.Contains("Dimension build failed. Error code [1060375].", Assert.Single(exception.Result.Errors).Text);
            Assert.Empty(exception.Result.Entries.Where(entry => entry.Number.HasValue));
            Assert.Single(stub.Requests, request => request.StartsWith("POST "));
        }

        [Fact(DisplayName = "MemberEditTests - UpdateMembersAsync_WithNoMembers_SendsNothing")]
        public async Task UpdateMembersAsync_WithNoMembers_SendsNothing()
        {
            using var stub = Stub();

            var result = await (await CubeAsync(stub)).UpdateMembersAsync(Array.Empty<EssMemberUpdateOptions>(), cancellationToken: TestContext.Current.CancellationToken);

            Assert.Empty(result.Entries);
            Assert.DoesNotContain(stub.Requests, request => request.StartsWith("POST "));
        }

        [Fact(DisplayName = "MemberEditTests - UpdateMembersAsync_WithAMemberTheServerCannotRead_SendsNoneOfTheBatch")]
        public async Task UpdateMembersAsync_WithAMemberTheServerCannotRead_SendsNoneOfTheBatch()
        {
            using var stub = Stub();

            var cube = await CubeAsync(stub);

            // A mistake in the last member is found before the first is sent, so the first is not left updated. The exception names the parameter the members came in.
            var consolidation = await Assert.ThrowsAsync<ArgumentException>(() => cube.UpdateMembersAsync(new[] { new EssMemberUpdateOptions("East") { Comment = "x" }, new EssMemberUpdateOptions("West") { Consolidation = "#" } }, cancellationToken: TestContext.Current.CancellationToken));
            var storage       = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cube.UpdateMembersAsync(new[] { new EssMemberUpdateOptions("West") { DataStorage = (EssMemberDataStorage)99 } }, cancellationToken: TestContext.Current.CancellationToken));
            var option        = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cube.UpdateMembersAsync(new[] { new EssMemberUpdateOptions("East") { Comment = "x" } }, (EssRestructureOption)99, TestContext.Current.CancellationToken));

            Assert.Equal("members", consolidation.ParamName);
            Assert.Equal("members", storage.ParamName);
            Assert.Equal("restructureOption", option.ParamName);

            await Assert.ThrowsAsync<ArgumentException>(() => cube.UpdateMembersAsync(new EssMemberUpdateOptions[] { new EssMemberUpdateOptions("East") { Comment = "x" }, null }, cancellationToken: TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentNullException>(() => cube.UpdateMembersAsync(null, cancellationToken: TestContext.Current.CancellationToken));

            Assert.DoesNotContain(stub.Requests, request => request.StartsWith("POST "));
        }

        [Fact(DisplayName = "MemberEditTests - EssMemberUpdateOptions_ReportsWhetherAnyPropertyIsToChange")]
        public void EssMemberUpdateOptions_ReportsWhetherAnyPropertyIsToChange()
        {
            Assert.Throws<ArgumentException>(() => new EssMemberUpdateOptions(" "));

            Assert.False(new EssMemberUpdateOptions("East").HasChanges);
            Assert.False(new EssMemberUpdateOptions("East") { Aliases = null, Udas = null }.HasChanges);
            Assert.True(new EssMemberUpdateOptions("East") { Comment = string.Empty }.HasChanges);
            Assert.True(new EssMemberUpdateOptions("East") { Consolidation = "+" }.HasChanges);
            Assert.True(new EssMemberUpdateOptions("East") { DataStorage = EssMemberDataStorage.StoreData }.HasChanges);
            Assert.True(new EssMemberUpdateOptions("East") { Formula = "1;" }.HasChanges);
            Assert.True(new EssMemberUpdateOptions("East") { Aliases = new Dictionary<string, string> { ["Default"] = "x" } }.HasChanges);
            Assert.True(new EssMemberUpdateOptions("East") { Udas = new List<string> { "x" } }.HasChanges);
        }

        [Fact(DisplayName = "MemberEditTests - DeleteMembersAsync_WithNames_PostsEachAsAnMbrDeleteInOrder")]
        public async Task DeleteMembersAsync_WithNames_PostsEachAsAnMbrDeleteInOrder()
        {
            using var stub = Stub(Answer("Total member deleted : 2\n"));

            var result = await (await CubeAsync(stub)).DeleteMembersAsync(new[] { "Atlantis", "Lemuria" }, EssRestructureOption.PRESERVE_ALL_DATA, TestContext.Current.CancellationToken);

            var body = Posted(stub);

            Assert.Equal(new[] { "mbrDelete", "mbrDelete" }, body["editActions"].Select(action => ((JObject)action).Properties().Single().Name));
            Assert.Equal(new[] { "Atlantis", "Lemuria" }, body["editActions"].Select(action => (string)action["mbrDelete"]["thisMbr"]));
            Assert.Equal("allData", (string)body["restructOption"]);

            Assert.Equal("Total member deleted : 2\n", Assert.IsType<EssBatchOutlineEditResult>(result).Log);
            Assert.Equal(2, result.MembersDeleted);
        }

        [Fact(DisplayName = "MemberEditTests - DeleteMembersAsync_WithAMemberNamedTwice_SendsItOnce")]
        public async Task DeleteMembersAsync_WithAMemberNamedTwice_SendsItOnce()
        {
            using var stub = Stub();

            await (await CubeAsync(stub)).DeleteMembersAsync(new[] { "Atlantis", "Lemuria", "Atlantis" }, cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(new[] { "Atlantis", "Lemuria" }, Posted(stub)["editActions"].Select(action => (string)action["mbrDelete"]["thisMbr"]));
        }

        [Fact(DisplayName = "MemberEditTests - DeleteMembersAsync_WithNamesThatDifferInCase_SendsEach")]
        public async Task DeleteMembersAsync_WithNamesThatDifferInCase_SendsEach()
        {
            // An outline can be case-sensitive, where East and east are two members. Sending both is loud on one that is not, where
            // leaving one out would be silent on one that is.
            using var stub = Stub();

            await (await CubeAsync(stub)).DeleteMembersAsync(new[] { "East", "east" }, cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(new[] { "East", "east" }, Posted(stub)["editActions"].Select(action => (string)action["mbrDelete"]["thisMbr"]));
        }

        [Fact(DisplayName = "MemberEditTests - DeleteMembersAsync_WhenTheServerDeletesFewerThanItWasSentAndExplainsFewer_Throws")]
        public async Task DeleteMembersAsync_WhenTheServerDeletesFewerThanItWasSentAndExplainsFewer_Throws()
        {
            using var stub = Stub(Answer("Total member deleted : 1\n"));

            var exception = await Assert.ThrowsAsync<EssOutlineEditException>(async () => await (await CubeAsync(stub)).DeleteMembersAsync(new[] { "Atlantis", "Lemuria" }, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Contains("1 of 2 members deleted", exception.Message);
            Assert.Equal(1, exception.Result.MembersDeleted);
        }

        [Fact(DisplayName = "MemberEditTests - DeleteMembersAsync_WithAMemberTheOutlineLacks_ThrowsWhatTheServerSaid")]
        public async Task DeleteMembersAsync_WithAMemberTheOutlineLacks_ThrowsWhatTheServerSaid()
        {
            using var stub = Stub(Answer(
                "Error[1370271]: at line 3 char 39 element[mbrDelete], member [NoSuchMember] not exist.\n" +
                "Error[1370263]: at line 3 char 39 element[mbrDelete], error delete member[NoSuchMember] with status[1370271].\n"));

            var exception = await Assert.ThrowsAsync<EssOutlineEditException>(async () => await (await CubeAsync(stub)).DeleteMembersAsync(new[] { "NoSuchMember" }, cancellationToken: TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to delete members from cube ""Basic"". Error 1370271:", exception.Message);
            Assert.Contains("member [NoSuchMember] not exist.", exception.Message);
        }

        [Theory(DisplayName = "MemberEditTests - DeleteMembersAsync_WithTheNameOfADimension_ThrowsBeforeAnythingIsChanged")]
        [InlineData("Market")]
        [InlineData("market")]
        [InlineData("  Year ")]
        [InlineData("[Market]")]
        [InlineData(" [market] ")]
        [InlineData("[Market].[Market]")]
        [InlineData("[YEAR].[Year]")]
        public async Task DeleteMembersAsync_WithTheNameOfADimension_ThrowsBeforeAnythingIsChanged( string name )
        {
            // Deleting a dimension's top member deletes the dimension, so a member-level call refuses the name before it sends anything.
            // The outline's members are not case-sensitive, so a name in another case is the dimension too.
            using var stub = Stub(caseSensitiveMembers: false, dimensions: new[] { "Year", "Market" });

            var exception = await Assert.ThrowsAsync<ArgumentException>(async () => await (await CubeAsync(stub)).DeleteMembersAsync(new[] { "Atlantis", name }, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Equal("memberNames", exception.ParamName);
            Assert.Contains("is a dimension of cube \"Basic\"", exception.Message);
            Assert.DoesNotContain(stub.Requests, request => request.StartsWith("POST "));
        }

        [Theory(DisplayName = "MemberEditTests - DeleteMembersAsync_WithAMemberOfADimensionInAnyForm_SendsIt")]
        [InlineData("East")]
        [InlineData("[East]")]
        [InlineData("[Market].[East]")]
        [InlineData("[Year].[Market]")]
        [InlineData("[Mar]ket]")]
        [InlineData("Market.East")]
        public async Task DeleteMembersAsync_WithAMemberOfADimensionInAnyForm_SendsIt( string name )
        {
            // A member that is qualified by a dimension, or only looks like one, is a member and not the dimension.
            using var stub = Stub(dimensions: new[] { "Year", "Market" });

            await (await CubeAsync(stub)).DeleteMembersAsync(new[] { name }, cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(new[] { name }, Posted(stub)["editActions"].Select(action => (string)action["mbrDelete"]["thisMbr"]));
        }

        [Fact(DisplayName = "MemberEditTests - DeleteMembersAsync_WithADimensionsExactName_DoesNotAskForTheOutlineSettings")]
        public async Task DeleteMembersAsync_WithADimensionsExactName_DoesNotAskForTheOutlineSettings()
        {
            // An exact match is the dimension on any outline, so case-sensitivity does not need to be known.
            using var stub = Stub(caseSensitiveMembers: true, dimensions: new[] { "Year", "Market" });

            await Assert.ThrowsAsync<ArgumentException>(async () => await (await CubeAsync(stub)).DeleteMembersAsync(new[] { "[Market]" }, cancellationToken: TestContext.Current.CancellationToken));

            Assert.DoesNotContain(stub.Requests, request => request.Contains("/settings/outline"));
            Assert.DoesNotContain(stub.Requests, request => request.StartsWith("POST "));
        }

        [Theory(DisplayName = "MemberEditTests - DeleteMembersAsync_WithANameThatDiffersFromADimensionOnlyInCase_FollowsTheOutline")]
        [InlineData(false, true)]
        [InlineData(true, false)]
        public async Task DeleteMembersAsync_WithANameThatDiffersFromADimensionOnlyInCase_FollowsTheOutline( bool caseSensitiveMembers, bool refused )
        {
            // On an outline whose members are case-sensitive, market is a member other than Market, and is sent. On any other, it is Market.
            using var stub = Stub(caseSensitiveMembers: caseSensitiveMembers, dimensions: new[] { "Year", "Market" });

            var cube = await CubeAsync(stub);

            if (refused)
            {
                await Assert.ThrowsAsync<ArgumentException>(async () => await cube.DeleteMembersAsync(new[] { "[market]" }, cancellationToken: TestContext.Current.CancellationToken));

                Assert.DoesNotContain(stub.Requests, request => request.StartsWith("POST "));
            }
            else
            {
                await cube.DeleteMembersAsync(new[] { "[market]" }, cancellationToken: TestContext.Current.CancellationToken);

                Assert.Equal(new[] { "[market]" }, Posted(stub)["editActions"].Select(action => (string)action["mbrDelete"]["thisMbr"]));
            }

            Assert.Single(stub.Requests, request => request.StartsWith("GET ") && request.Contains("/settings/outline"));
        }

        [Fact(DisplayName = "MemberEditTests - DeleteMembersAsync_WhenTheOutlineSettingsCannotBeRead_ThrowsWhyAndSendsNothing")]
        public async Task DeleteMembersAsync_WhenTheOutlineSettingsCannotBeRead_ThrowsWhyAndSendsNothing()
        {
            // Not knowing whether market is Market must not let the dimension be deleted, and the caller is told why it was not.
            using var stub = Stub(dimensions: new[] { "Year", "Market" });

            var exception = await Assert.ThrowsAnyAsync<Exception>(async () => await (await CubeAsync(stub)).DeleteMembersAsync(new[] { "market" }, cancellationToken: TestContext.Current.CancellationToken));

            Assert.IsNotType<ArgumentException>(exception);
            Assert.Contains(@"Unable to get the outline settings of cube ""Basic""", exception.Message);
            Assert.DoesNotContain(stub.Requests, request => request.StartsWith("POST "));
        }

        [Theory(DisplayName = "MemberEditTests - GetOutlineSettingsAsync_ReadsTheOutlinesGeneralSettings")]
        [InlineData(false)]
        [InlineData(true)]
        public async Task GetOutlineSettingsAsync_ReadsTheOutlinesGeneralSettings( bool caseSensitiveMembers )
        {
            using var stub = Stub(caseSensitiveMembers: caseSensitiveMembers);

            var settings = await (await CubeAsync(stub)).GetOutlineSettingsAsync(TestContext.Current.CancellationToken);

            // The stub gives the two settings opposite values, so that reading one for the other fails.
            Assert.Equal(caseSensitiveMembers, settings.CaseSensitiveMembers);
            Assert.Equal(!caseSensitiveMembers, settings.AllowDuplicateMemberNames);
        }

        [Fact(DisplayName = "MemberEditTests - MemberDeleteAsync_PostsAnMbrDeleteForItsUniqueName")]
        public async Task MemberDeleteAsync_PostsAnMbrDeleteForItsUniqueName()
        {
            // A member is named by its unique name, which tells it from a member of the same name in an outline that allows duplicates.
            using var stub = Stub(Answer("Total member deleted : 1\n"), memberUniqueName: "[Market].[Atlantis]", dimensions: new[] { "Year", "Market" });

            var member = await (await CubeAsync(stub)).GetMemberAsync("Atlantis", cancellationToken: TestContext.Current.CancellationToken);
            var result = await member.DeleteAsync(EssRestructureOption.PRESERVE_ALL_DATA, TestContext.Current.CancellationToken);

            var body = Posted(stub);

            Assert.Equal(new[] { "[Market].[Atlantis]" }, body["editActions"].Select(action => (string)action["mbrDelete"]["thisMbr"]));
            Assert.Equal("allData", (string)body["restructOption"]);
            Assert.Equal(1, result.MembersDeleted);
        }

        [Fact(DisplayName = "MemberEditTests - MemberDeleteAsync_OnTheTopMemberOfADimension_ThrowsAndSendsNothing")]
        public async Task MemberDeleteAsync_OnTheTopMemberOfADimension_ThrowsAndSendsNothing()
        {
            using var stub = Stub(dimensions: new[] { "Year", "Market" });

            var member = await (await CubeAsync(stub)).GetMemberAsync("Market", cancellationToken: TestContext.Current.CancellationToken);
            var exception = await Assert.ThrowsAsync<ArgumentException>(() => member.DeleteAsync(cancellationToken: TestContext.Current.CancellationToken));

            Assert.Contains("is a dimension of cube \"Basic\"", exception.Message);
            Assert.DoesNotContain(stub.Requests, request => request.StartsWith("POST "));
        }

        [Fact(DisplayName = "MemberEditTests - DeleteMembersAsync_WithNamesThatAreNotDimensions_AsksForTheDimensionsOnce")]
        public async Task DeleteMembersAsync_WithNamesThatAreNotDimensions_AsksForTheDimensionsOnce()
        {
            using var stub = Stub(dimensions: new[] { "Year", "Market" });

            await (await CubeAsync(stub)).DeleteMembersAsync(new[] { "Atlantis", "Lemuria", "Mu" }, cancellationToken: TestContext.Current.CancellationToken);

            Assert.Single(stub.Requests, request => request.StartsWith("GET ") && request.Contains("/databases/Basic/dimensions"));
            Assert.Equal(new[] { "Atlantis", "Lemuria", "Mu" }, Posted(stub)["editActions"].Select(action => (string)action["mbrDelete"]["thisMbr"]));
        }

        [Fact(DisplayName = "MemberEditTests - DeleteMembersAsync_WithNoNamesOrABlankName_SendsNothing")]
        public async Task DeleteMembersAsync_WithNoNamesOrABlankName_SendsNothing()
        {
            using var stub = Stub();

            var cube = await CubeAsync(stub);

            Assert.Empty((await cube.DeleteMembersAsync(Array.Empty<string>(), cancellationToken: TestContext.Current.CancellationToken)).Entries);

            await Assert.ThrowsAsync<ArgumentException>(() => cube.DeleteMembersAsync(new[] { "Atlantis", " " }, cancellationToken: TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentNullException>(() => cube.DeleteMembersAsync(null, cancellationToken: TestContext.Current.CancellationToken));

            Assert.DoesNotContain(stub.Requests, request => request.StartsWith("POST "));
        }

        [Fact(DisplayName = "MemberEditTests - EssBatchOutlineEditResult_ReadsEntriesAndTotalsFromTheLog")]
        public void EssBatchOutlineEditResult_ReadsEntriesAndTotalsFromTheLog()
        {
            var log = "Info[1370001]: at line 2 char 111 element[otlEditMain], outline version reset to [0].\r\n" +
                      "Warn[1370101]: at line 3 char 56 element[mbrAdd], member [East] already exist. mbrInfo will be ignored.\r\n" +
                      "Warning[1370102]: another way to say it.\r\n" +
                      "Error[1370271]: at line 4 char 62 element[mbrAdd], member [NoSuchParent] not exist.\r\n" +
                      "Total member added : 4\r\nTotal member updated : 0\r\nTotal member deleted : 2\r\nTotal XML edit time:[0.014661]\r\n";

            var result = new EssBatchOutlineEditResult(log);

            Assert.Equal(new[] { EssOutlineEditSeverity.Information, EssOutlineEditSeverity.Warning, EssOutlineEditSeverity.Warning, EssOutlineEditSeverity.Error }, result.Entries.Select(entry => entry.Severity));
            Assert.Equal(new int?[] { 1370001, 1370101, 1370102, 1370271 }, result.Entries.Select(entry => entry.Number));
            Assert.Equal("at line 4 char 62 element[mbrAdd], member [NoSuchParent] not exist.", Assert.Single(result.Errors).Text);
            Assert.Equal((4, 2), (result.MembersAdded, result.MembersDeleted));
            Assert.Equal(log, result.Log);

            // An entry reads as severity, number and text, and does not repeat the log's label.
            Assert.Equal("Warning 1370101: at line 3 char 56 element[mbrAdd], member [East] already exist. mbrInfo will be ignored.", result.Entries[1].ToString());
            Assert.Equal("Error: boom", new EssOutlineEditEntry(EssOutlineEditSeverity.Error, null, "boom").ToString());
        }

        [Theory(DisplayName = "MemberEditTests - EssBatchOutlineEditResult_WithALogItCannotRead_NeverThrows")]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not a log at all")]
        [InlineData("Error[99999999999999999999]: a number too large to read")]
        [InlineData("Total member added : many")]
        public void EssBatchOutlineEditResult_WithALogItCannotRead_NeverThrows( string log )
        {
            var result = new EssBatchOutlineEditResult(log);

            Assert.Equal(log ?? string.Empty, result.Log);
            Assert.Null(result.MembersAdded);
            Assert.Null(result.MembersDeleted);

            // A label with a number that cannot be read is still an error, only without its number.
            Assert.Equal(log?.StartsWith("Error[") is true ? 1 : 0, result.Entries.Count);
            Assert.All(result.Entries, entry => Assert.Null(entry.Number));
        }

        /// <summary>
        /// Returns the server's answer to a batch outline edit that gave the given messages.
        /// </summary>
        /// <param name="messages">The messages of the batch.</param>
        private static (HttpStatusCode, string) Answer( string messages ) => (HttpStatusCode.OK, new JObject { ["messages"] = messages }.ToString());

        /// <summary>
        /// Returns the server's refusal of a value that is not one of the names it reads for an enumeration, as Essbase words it. The body is JSON, with
        /// the quotes around the value escaped. Essbase 26.1 does not escape them, and so gives a body the client cannot read the message from, which is
        /// why it is not used here: the client then throws no text of the refusal to read the names from.
        /// </summary>
        /// <param name="value">The value the server refused.</param>
        /// <param name="names">The names the server reads, separated by commas.</param>
        /// <param name="declaredInstanceNames">Whether to word it as Essbase 21.3 does ("value not one of declared Enum instance names"), and not as 26.1 does.</param>
        private static (HttpStatusCode, string) Refused( string value, string names, bool declaredInstanceNames = false )
        {
            var wording = declaredInstanceNames ? "value not one of declared Enum instance names" : "not one of the values accepted for Enum class";

            return (HttpStatusCode.BadRequest, new JObject { ["errorMessage"] = $"Cannot deserialize value of type `oracle.essbase.outline.DatastorageT` from String \"{value}\": {wording}: [{names}]" }.ToString());
        }

        /// <summary>
        /// Returns a stub that answers the first batch outline edit with the given refusal, and the application and cube requests and the batch outline
        /// edits after it as <see cref="Stub"/> does.
        /// </summary>
        /// <param name="refusal">The server's refusal of the first batch outline edit.</param>
        /// <param name="answer">(optional) The server's answer to the batch outline edit it does not refuse, when it is not the default of <see cref="Stub"/>.</param>
        private static LoopbackEssbaseStub RefusingStub( (HttpStatusCode, string) refusal, (HttpStatusCode, string)? answer = null )
        {
            var stub     = Stub(answer);
            var provider = stub.ResponseProvider;
            var refused  = false;

            stub.ResponseProvider = requestLine =>
            {
                if ( !requestLine.StartsWith("POST ") || refused )
                    return provider(requestLine);

                refused = true;

                return refusal;
            };

            return stub;
        }

        /// <summary>
        /// Returns a stub that answers the application and cube requests, and the batch outline edit with the given answer.
        /// </summary>
        /// <param name="answer">The answer to the batch outline edit, which is the success of two members added when not given.</param>
        private static LoopbackEssbaseStub Stub( (HttpStatusCode, string)? answer = null, bool? caseSensitiveMembers = null, string memberUniqueName = null, params string[] dimensions ) => new LoopbackEssbaseStub()
        {
            ResponseProvider = requestLine => requestLine.Split(' ') switch
            {
                [ "GET",  var path, .. ] when path.EndsWith("/applications/Sample")                 => (HttpStatusCode.OK, @"{""name"":""Sample""}"),
                [ "GET",  var path, .. ] when path.EndsWith("/applications/Sample/databases/Basic") => (HttpStatusCode.OK, @"{""name"":""Basic""}"),
                [ "GET",  var path, .. ] when path.EndsWith("/applications/Sample/databases/Basic/dimensions") =>
                    (HttpStatusCode.OK, new JObject { ["items"] = new JArray((dimensions ?? Array.Empty<string>()).Select(name => new JObject { ["name"] = name })) }.ToString()),
                [ "GET",  var path, .. ] when path.EndsWith("/applications/Sample/databases/Basic/settings/outline") && caseSensitiveMembers is { } caseSensitive =>
                    (HttpStatusCode.OK, new JObject { ["general"] = new JObject { ["caseSensitiveMembers"] = caseSensitive, ["allowDuplicateMemberNames"] = !caseSensitive } }.ToString()),
                [ "GET",  var path, .. ] when path.Contains("/outline/Sample/Basic/") =>
                    (HttpStatusCode.OK, MemberJson(Uri.UnescapeDataString(path.Split('?')[0].Split('/').Last()), memberUniqueName, dimensions)),
                [ "POST", var path, .. ] when path.EndsWith("/applications/Sample/databases/Basic/boe") => answer ?? Answer(Applied),
                _ => null
            }
        };

        /// <summary>
        /// Returns the server's answer for the member of the given name: a dimension's top member when it names one of the given
        /// dimensions, and otherwise a member with the given unique name, or its name when none is given.
        /// </summary>
        /// <param name="name">The name of the member.</param>
        /// <param name="uniqueName">The member's unique name, or null for its name.</param>
        /// <param name="dimensions">The names of the cube's dimensions.</param>
        private static string MemberJson( string name, string uniqueName, string[] dimensions )
        {
            var dimension = dimensions?.Contains(name, StringComparer.Ordinal) is true;

            return new JObject { ["name"] = name, ["uniqueName"] = dimension ? name : uniqueName ?? name, ["dimension"] = dimension }.ToString();
        }

        /// <summary>
        /// Returns Sample.Basic on the given stub.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static async Task<IEssCube> CubeAsync( LoopbackEssbaseStub stub ) =>
            await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken).GetCubeAsync("Basic", TestContext.Current.CancellationToken);

        /// <summary>
        /// Returns the body of the batch outline edit the stub was posted.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static JObject Posted( LoopbackEssbaseStub stub ) => Body(Assert.Single(stub.Requests, request => request.StartsWith("POST ")));

        /// <summary>
        /// Returns the JSON body of the given recorded request.
        /// </summary>
        /// <param name="request">The request, as the stub recorded it.</param>
        private static JObject Body( string request ) => JObject.Parse(request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4));
    }
}
