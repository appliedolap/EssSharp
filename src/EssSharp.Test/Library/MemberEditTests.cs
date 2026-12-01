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
    /// Client-side tests of adding members to a cube's outline and deleting them: what the batch outline edit sends the server for
    /// the members it is given, and what it makes of the server's answers, against a loopback stub that records the requests.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class MemberEditTests
    {
        private const string Applied = "Info[1370001]: at line 2 char 111 element[otlEditMain], outline version reset to [0].\nTotal member added : 2\nTotal member updated : 0\nTotal member deleted : 0\n";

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

            Assert.Equal(Applied, result.Messages);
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

            Assert.Equal(new[] { "Warn[1370101]: at line 3 char 56 element[mbrAdd], member [East] already exist. mbrInfo will be ignored." }, result.Warnings);
        }

        [Fact(DisplayName = "MemberEditTests - AddMembersAsync_WhenTheServerRefusesAnEdit_ThrowsWhatTheServerSaid")]
        public async Task AddMembersAsync_WhenTheServerRefusesAnEdit_ThrowsWhatTheServerSaid()
        {
            // The server answers a refused edit with success, and says what it refused: the cause, and the edit it stopped.
            using var stub = Stub(Answer(
                "Info[1370001]: at line 2 char 111 element[otlEditMain], outline version reset to [0].\n" +
                "Error[1370271]: at line 4 char 62 element[mbrAdd], member [NoSuchParent] not exist.\n" +
                "Error[1370262]: at line 4 char 62 element[mbrAdd], error add member[Lemuria] to parent [NoSuchParent] with status[1370271].\n" +
                "Total member added : 1\n"));

            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await CubeAsync(stub)).AddMembersAsync(new[] { new EssMemberCreationOptions("Lemuria", "NoSuchParent") }, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Equal(@"Unable to add members to cube ""Basic"". Error[1370271]: at line 4 char 62 element[mbrAdd], member [NoSuchParent] not exist. Error[1370262]: at line 4 char 62 element[mbrAdd], error add member[Lemuria] to parent [NoSuchParent] with status[1370271].", exception.Message);
        }

        [Fact(DisplayName = "MemberEditTests - AddMembersAsync_WhenTheServerRefusesTheBatch_ThrowsWhatTheServerSaid")]
        public async Task AddMembersAsync_WhenTheServerRefusesTheBatch_ThrowsWhatTheServerSaid()
        {
            // The server refuses a batch that would leave the outline invalid with a bad request, and applies none of it.
            using var stub = Stub((HttpStatusCode.BadRequest, @"{""errorMessage"":""Dimension build failed. Error code [1060375]."",""errorCode"":1007083}"));

            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await CubeAsync(stub)).AddMembersAsync(new[] { new EssMemberCreationOptions("Atlantis", "Market") { DataStorage = EssMemberDataStorage.LabelOnly } }, cancellationToken: TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to add members to cube ""Basic"".", exception.Message);
            Assert.Contains("Dimension build failed. Error code [1060375].", exception.Message);
        }

        [Fact(DisplayName = "MemberEditTests - AddMembersAsync_WithNoMembers_SendsNothing")]
        public async Task AddMembersAsync_WithNoMembers_SendsNothing()
        {
            using var stub = Stub();

            var result = await (await CubeAsync(stub)).AddMembersAsync(Array.Empty<EssMemberCreationOptions>(), cancellationToken: TestContext.Current.CancellationToken);

            Assert.Empty(result.Messages);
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

        [Fact(DisplayName = "MemberEditTests - Constructor_WithoutANameOrAParent_Throws")]
        public void Constructor_WithoutANameOrAParent_Throws()
        {
            Assert.Throws<ArgumentException>(() => new EssMemberCreationOptions(" ", "Market"));
            Assert.Throws<ArgumentException>(() => new EssMemberCreationOptions("Atlantis", null));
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

            Assert.Equal("Total member deleted : 2\n", result.Messages);
        }

        [Fact(DisplayName = "MemberEditTests - DeleteMembersAsync_WithAMemberNamedTwice_SendsItOnce")]
        public async Task DeleteMembersAsync_WithAMemberNamedTwice_SendsItOnce()
        {
            using var stub = Stub();

            await (await CubeAsync(stub)).DeleteMembersAsync(new[] { "Atlantis", "Lemuria", "atlantis" }, cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(new[] { "Atlantis", "Lemuria" }, Posted(stub)["editActions"].Select(action => (string)action["mbrDelete"]["thisMbr"]));
        }

        [Fact(DisplayName = "MemberEditTests - DeleteMembersAsync_WithAMemberTheOutlineLacks_ThrowsWhatTheServerSaid")]
        public async Task DeleteMembersAsync_WithAMemberTheOutlineLacks_ThrowsWhatTheServerSaid()
        {
            using var stub = Stub(Answer(
                "Error[1370271]: at line 3 char 39 element[mbrDelete], member [NoSuchMember] not exist.\n" +
                "Error[1370263]: at line 3 char 39 element[mbrDelete], error delete member[NoSuchMember] with status[1370271].\n"));

            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await CubeAsync(stub)).DeleteMembersAsync(new[] { "NoSuchMember" }, cancellationToken: TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to delete members from cube ""Basic"". Error[1370271]:", exception.Message);
            Assert.Contains("member [NoSuchMember] not exist.", exception.Message);
        }

        [Fact(DisplayName = "MemberEditTests - DeleteMembersAsync_WithNoNamesOrABlankName_SendsNothing")]
        public async Task DeleteMembersAsync_WithNoNamesOrABlankName_SendsNothing()
        {
            using var stub = Stub();

            var cube = await CubeAsync(stub);

            Assert.Empty((await cube.DeleteMembersAsync(Array.Empty<string>(), cancellationToken: TestContext.Current.CancellationToken)).Messages);

            await Assert.ThrowsAsync<ArgumentException>(() => cube.DeleteMembersAsync(new[] { "Atlantis", " " }, cancellationToken: TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentNullException>(() => cube.DeleteMembersAsync(null, cancellationToken: TestContext.Current.CancellationToken));

            Assert.DoesNotContain(stub.Requests, request => request.StartsWith("POST "));
        }

        /// <summary>
        /// Returns the server's answer to a batch outline edit that gave the given messages.
        /// </summary>
        /// <param name="messages">The messages of the batch.</param>
        private static (HttpStatusCode, string) Answer( string messages ) => (HttpStatusCode.OK, new JObject { ["messages"] = messages }.ToString());

        /// <summary>
        /// Returns a stub that answers the application and cube requests, and the batch outline edit with the given answer.
        /// </summary>
        /// <param name="answer">The answer to the batch outline edit, which is the success of two members added when not given.</param>
        private static LoopbackEssbaseStub Stub( (HttpStatusCode, string)? answer = null ) => new LoopbackEssbaseStub()
        {
            ResponseProvider = requestLine => requestLine.Split(' ') switch
            {
                [ "GET",  var path, .. ] when path.EndsWith("/applications/Sample")                 => (HttpStatusCode.OK, @"{""name"":""Sample""}"),
                [ "GET",  var path, .. ] when path.EndsWith("/applications/Sample/databases/Basic") => (HttpStatusCode.OK, @"{""name"":""Basic""}"),
                [ "POST", var path, .. ] when path.EndsWith("/applications/Sample/databases/Basic/boe") => answer ?? Answer(Applied),
                _ => null
            }
        };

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
