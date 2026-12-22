using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using Newtonsoft.Json.Linq;
using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of scenarios against a loopback stub that scripts the server's responses. The answers have the shape
    /// of those of an Essbase 26.1 server.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class ScenarioTests
    {
        private const string _root = @"/essbase/rest/v1";

        // The answer to most requests for one scenario: without the use of calculated values and the number of comments.
        private const string _plain = @"{""id"":7,""name"":""plan"",""owner"":""admin"",""priority"":""MEDIUM"",""state"":""NEW"",""dueDate"":1798000000000,""createdTime"":1797000000000,""application"":""Sample"",""database"":""Basic"",""sandbox"":""sb0""}";

        // The answer to a full read.
        private const string _full = @"{""id"":7,""name"":""plan"",""description"":""next year"",""owner"":""admin"",""priority"":""HIGH"",""state"":""APPLIED"",""dueDate"":1798000000000,""createdTime"":1797000000000,""submittedTime"":1797000001000,""appliedTime"":1797000002000,""refreshedTime"":1797000003000,""application"":""Sample"",""database"":""Basic"",""sandbox"":""sb0"",""useCalculatedValues"":true,""overdue"":true,""commentsCount"":2,""approvers"":[{""id"":""ann"",""name"":""Ann"",""approved"":true,""time"":1797000004000}],""participants"":[{""id"":""pat"",""name"":""Pat""}]}";

        private const string _comment = @"{""id"":9,""message"":""first"",""owner"":{""id"":""ann"",""name"":""Ann""},""time"":1797000005000}";

        #region Reading scenarios

        [Fact(DisplayName = "ScenarioTests - GetScenarioAsync_ReadsTheWholeScenario")]
        public async Task GetScenarioAsync_ReadsTheWholeScenario()
        {
            using var stub = Stub(( method, path ) => (HttpStatusCode.OK, _full));

            var server   = Server(stub);
            var scenario = await server.GetScenarioAsync(7, Token);

            Assert.Equal($"GET {_root}/scenarios/7?expand=all", Line(stub.Requests.Last()));
            Assert.Equal(7, scenario.Id);
            Assert.Equal("plan", scenario.Name);
            Assert.Equal(EssType.Scenario, scenario.Type);
            Assert.Same(server, scenario.Server);
            Assert.Equal("next year", scenario.Description);
            Assert.Equal("admin", scenario.Owner);
            Assert.Equal(EssScenarioPriority.High, scenario.Priority);
            Assert.Equal(EssScenarioState.Applied, scenario.State);
            Assert.Equal(Time(1798000000000), scenario.DueDate);
            Assert.Equal(DateTimeKind.Utc, scenario.DueDate.Kind);
            Assert.Equal(Time(1797000000000), scenario.CreatedTime);
            Assert.Equal(Time(1797000001000), scenario.SubmittedTime);
            Assert.Equal(Time(1797000002000), scenario.AppliedTime);
            Assert.Equal(Time(1797000003000), scenario.RefreshedTime);
            Assert.Equal("Sample", scenario.ApplicationName);
            Assert.Equal("Basic", scenario.CubeName);
            Assert.Equal("sb0", scenario.SandboxName);
            Assert.True(scenario.IsOverdue);
            Assert.True(scenario.UseCalculatedValues);
            Assert.Equal(2, scenario.CommentCount);
        }

        [Fact(DisplayName = "ScenarioTests - GetScenariosAsync_SendsEveryFilter_AndReadsTheList")]
        public async Task GetScenariosAsync_SendsEveryFilter_AndReadsTheList()
        {
            using var stub = Stub(( method, path ) => (HttpStatusCode.OK, $@"{{""items"":[{_plain}],""totalResults"":1}}"));

            var scenarios = await Server(stub).GetScenariosAsync(new EssScenarioSearchOptions()
            {
                NameFilter      = "pl*",
                Role            = EssScenarioRole.Approver,
                State           = EssScenarioState.Submitted,
                Overdue         = true,
                ApprovalPending = true,
                ApplicationName = "Sample",
                CubeName        = "Basic",
                Offset          = 2,
                Limit           = 5,
                OrderBy         = EssScenarioOrderBy.Name
            }, Token);

            Assert.Equal(
                new[] { "application=Sample", "approvalPending=true", "database=Basic", "filter=pl*", "limit=5", "offset=2", "orderBy=name:asc", "overdue=true", "role=approver", "state=SUBMITTED" },
                Query(stub.Requests.Last()));

            var scenario = Assert.Single(scenarios);
            Assert.Equal("plan", scenario.Name);
            Assert.Equal(EssScenarioState.New, scenario.State);
            Assert.Null(scenario.Description);
            Assert.Null(scenario.SubmittedTime);
            Assert.Null(scenario.UseCalculatedValues);
            Assert.Equal(0, scenario.CommentCount);
        }

        [Fact(DisplayName = "ScenarioTests - GetScenariosAsync_WithNoOptions_SendsNoQuery")]
        public async Task GetScenariosAsync_WithNoOptions_SendsNoQuery()
        {
            using var stub = Stub(( method, path ) => (HttpStatusCode.OK, @"{""items"":[]}"));

            Assert.Empty(await Server(stub).GetScenariosAsync(cancellationToken: Token));
            Assert.Equal($"GET {_root}/scenarios", Line(stub.Requests.Last()));
        }

        [Theory(DisplayName = "ScenarioTests - GetScenariosAsync_OrdersByTheServersNameOfTheField")]
        [InlineData(EssScenarioOrderBy.Owner,           "owner")]
        [InlineData(EssScenarioOrderBy.Priority,        "priority")]
        [InlineData(EssScenarioOrderBy.DueDate,         "dueDate")]
        [InlineData(EssScenarioOrderBy.CreatedTime,     "createdTime")]
        [InlineData(EssScenarioOrderBy.State,           "state")]
        [InlineData(EssScenarioOrderBy.ApplicationName, "application")]
        [InlineData(EssScenarioOrderBy.CubeName,        "database")]
        public async Task GetScenariosAsync_OrdersByTheServersNameOfTheField( EssScenarioOrderBy orderBy, string field )
        {
            using var stub = Stub(( method, path ) => (HttpStatusCode.OK, @"{""items"":[]}"));

            await Server(stub).GetScenariosAsync(new EssScenarioSearchOptions() { OrderBy = orderBy, Descending = true }, Token);

            Assert.Equal(new[] { $"orderBy={field}:desc" }, Query(stub.Requests.Last()));
        }

        [Fact(DisplayName = "ScenarioTests - SearchOptionsTheServerHasNoWordFor_Throw_AndAskTheServerNothing")]
        public async Task SearchOptionsTheServerHasNoWordFor_Throw_AndAskTheServerNothing()
        {
            using var stub = Stub();

            var server = Server(stub);

            foreach ( var options in new[]
                {
                    new EssScenarioSearchOptions() { State   = EssScenarioState.Unknown },
                    new EssScenarioSearchOptions() { State   = (EssScenarioState)99 },
                    new EssScenarioSearchOptions() { Role    = (EssScenarioRole)99 },
                    new EssScenarioSearchOptions() { OrderBy = (EssScenarioOrderBy)99 },
                    new EssScenarioSearchOptions() { Offset  = -1 },
                    new EssScenarioSearchOptions() { Limit   = -1 }
                } )
            {
                await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => server.GetScenariosAsync(options, Token));
                await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => server.GetScenarioCountAsync(options, Token));
            }

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => server.GetScenarioAsync(0, Token));

            Assert.Empty(stub.Requests);
        }

        [Fact(DisplayName = "ScenarioTests - GetScenarioCountAsync_AsksForTheCountOfTheFilteredScenarios")]
        public async Task GetScenarioCountAsync_AsksForTheCountOfTheFilteredScenarios()
        {
            using var stub = Stub(( method, path ) => (HttpStatusCode.OK, @"{""count"":12}"));

            var count = await Server(stub).GetScenarioCountAsync(new EssScenarioSearchOptions() { NameFilter = "pl*", Limit = 5, Offset = 1, OrderBy = EssScenarioOrderBy.Name }, Token);

            Assert.Equal(12, count);
            Assert.Equal(new[] { "count=true", "filter=pl*" }, Query(stub.Requests.Last()));
        }

        [Fact(DisplayName = "ScenarioTests - CubeGetScenariosAsync_ListsTheScenariosOfTheCube")]
        public async Task CubeGetScenariosAsync_ListsTheScenariosOfTheCube()
        {
            using var stub = Stub(( method, path ) => (HttpStatusCode.OK, $@"{{""items"":[{_plain}]}}"));

            var cube = await Cube(Server(stub));

            Assert.Single(await cube.GetScenariosAsync(new EssScenarioSearchOptions() { ApplicationName = "Other", CubeName = "Other", Limit = 3 }, Token));
            Assert.Equal(new[] { "application=Sample", "database=Basic", "limit=3" }, Query(stub.Requests.Last()));
        }

        #endregion

        #region Creating, changing and deleting

        [Fact(DisplayName = "ScenarioTests - CreateScenarioAsync_PostsTheScenario_AndReportsWhatWasCreated")]
        public async Task CreateScenarioAsync_PostsTheScenario_AndReportsWhatWasCreated()
        {
            using var stub = Stub(( method, path ) => (HttpStatusCode.OK, _plain));

            var cube = await Cube(Server(stub));

            var scenario = await cube.CreateScenarioAsync("plan", Time(1798000000000), new EssScenarioCreationOptions()
            {
                Description         = "next year",
                Priority            = EssScenarioPriority.Low,
                UseCalculatedValues = true,
                ApproverIds         = new List<string>() { "ann", "ann" },
                ParticipantIds      = new List<string>() { "pat" }
            }, Token);

            var request = stub.Requests.Last();
            var body    = Body(request);

            Assert.Equal($"POST {_root}/scenarios", Line(request));
            Assert.Equal("plan", (string)body["name"]);
            Assert.Equal("Sample", (string)body["application"]);
            Assert.Equal("Basic", (string)body["database"]);
            Assert.Equal(1798000000000, (long)body["dueDate"]);
            Assert.Equal("next year", (string)body["description"]);
            Assert.Equal("LOW", (string)body["priority"]);
            Assert.True((bool)body["useCalculatedValues"]);
            Assert.Equal(new[] { "ann" }, body["approvers"].Select(approver => (string)approver["id"]));
            Assert.Equal(new[] { "pat" }, body["participants"].Select(participant => (string)participant["id"]));

            Assert.Equal(7, scenario.Id);
            Assert.True(scenario.UseCalculatedValues);
            Assert.Equal(0, scenario.CommentCount);
        }

        [Fact(DisplayName = "ScenarioTests - CreateScenarioAsync_WithNoOptions_LeavesTheChoicesToTheServer")]
        public async Task CreateScenarioAsync_WithNoOptions_LeavesTheChoicesToTheServer()
        {
            using var stub = Stub(( method, path ) => (HttpStatusCode.OK, _plain));

            var cube = await Cube(Server(stub));

            var scenario = await cube.CreateScenarioAsync("plan", Time(1798000000000), cancellationToken: Token);
            var body     = Body(stub.Requests.Last());

            Assert.False((bool)body["useCalculatedValues"]);
            Assert.All(new[] { "priority", "description", "approvers", "participants", "state", "id", "scripts" }, name => Assert.Null(body[name]));
            Assert.False(scenario.UseCalculatedValues);
        }

        [Fact(DisplayName = "ScenarioTests - CreateScenarioAsync_WithBadArguments_Throws_AndAsksTheServerForNoScenario")]
        public async Task CreateScenarioAsync_WithBadArguments_Throws_AndAsksTheServerForNoScenario()
        {
            using var stub = Stub();

            var cube = await Cube(Server(stub));
            var due  = Time(1798000000000);

            await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateScenarioAsync(" ", due, cancellationToken: Token));
            await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateScenarioAsync("plan", default, cancellationToken: Token));
            await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateScenarioAsync("plan", due, new() { ApproverIds = new() { " " } }, Token));
            await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateScenarioAsync("plan", due, new() { ParticipantIds = new() { null } }, Token));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cube.CreateScenarioAsync("plan", due, new() { Priority = EssScenarioPriority.Unknown }, Token));

            Assert.DoesNotContain(stub.Requests, request => request.Contains("/scenarios"));
        }

        [Fact(DisplayName = "ScenarioTests - UpdateAsync_PatchesOnlyWhatIsGiven_AndKeepsWhatTheAnswerLeavesOut")]
        public async Task UpdateAsync_PatchesOnlyWhatIsGiven_AndKeepsWhatTheAnswerLeavesOut()
        {
            using var stub = Stub(( method, path ) => (HttpStatusCode.OK, method == "PATCH" ? _plain.Replace(@"""id"":7", @"""id"":7,""description"":""""") : _full));

            var scenario = await Server(stub).GetScenarioAsync(7, Token);

            Assert.Same(scenario, await scenario.UpdateAsync(new EssScenarioUpdateOptions() { Description = string.Empty }, Token));
            Assert.Equal($"PATCH {_root}/scenarios/7", Line(stub.Requests.Last()));
            Assert.Equal(@"{""description"":""""}", Body(stub.Requests.Last()).ToString(Newtonsoft.Json.Formatting.None));

            // A cleared description is answered as empty, and reads as no description.
            Assert.Null(scenario.Description);
            Assert.Equal(EssScenarioPriority.Medium, scenario.Priority);
            Assert.True(scenario.UseCalculatedValues);
            Assert.Equal(2, scenario.CommentCount);

            await scenario.UpdateAsync(new EssScenarioUpdateOptions() { DueDate = Time(1798000000000), Priority = EssScenarioPriority.High, Owner = "ann" }, Token);

            var body = Body(stub.Requests.Last());
            Assert.Equal(new[] { "dueDate", "priority", "owner" }.OrderBy(name => name), body.Properties().Select(property => property.Name).OrderBy(name => name));
            Assert.Equal(1798000000000, (long)body["dueDate"]);
            Assert.Equal("HIGH", (string)body["priority"]);
            Assert.Equal("ann", (string)body["owner"]);

            var requests = stub.Requests.Count;
            await Assert.ThrowsAsync<ArgumentNullException>(() => scenario.UpdateAsync(null, Token));
            await Assert.ThrowsAsync<ArgumentException>(() => scenario.UpdateAsync(new() { DueDate = default(DateTime) }, Token));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => scenario.UpdateAsync(new() { Priority = EssScenarioPriority.Unknown }, Token));
            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "ScenarioTests - ReplaceApproversAndParticipantsAsync_SendsBackWhatStays_WithTheNewLists")]
        public async Task ReplaceApproversAndParticipantsAsync_SendsBackWhatStays_WithTheNewLists()
        {
            var scripted = _full.Replace(@"""sandbox"":""sb0""", @"""sandbox"":""sb0"",""scripts"":[{""type"":""APPLY"",""content"":""CALC ALL;""}]");

            using var stub = Stub(( method, path ) => (HttpStatusCode.OK, method == "PUT" ? _plain : scripted));

            var scenario = await Server(stub).GetScenarioAsync(7, Token);

            await scenario.ReplaceApproversAndParticipantsAsync(approverIds: new[] { "bob", "bob" }, cancellationToken: Token);

            Assert.Equal($"GET {_root}/scenarios/7?expand=all", Line(stub.Requests[stub.Requests.Count - 2]));
            Assert.Equal($"PUT {_root}/scenarios/7", Line(stub.Requests.Last()));

            var body = Body(stub.Requests.Last());
            Assert.Equal(new[] { "bob" }, body["approvers"].Select(approver => (string)approver["id"]));
            Assert.Equal(new[] { "pat" }, body["participants"].Select(participant => (string)participant["id"]));
            Assert.Equal("plan", (string)body["name"]);
            Assert.Equal("Sample", (string)body["application"]);
            Assert.Equal("Basic", (string)body["database"]);
            Assert.Equal(1798000000000, (long)body["dueDate"]);
            Assert.Equal("admin", (string)body["owner"]);
            Assert.Equal("HIGH", (string)body["priority"]);
            Assert.Equal("next year", (string)body["description"]);
            Assert.True((bool)body["useCalculatedValues"]);
            Assert.Null(body["state"]);
            var script = Assert.Single(body["scripts"]);
            Assert.Equal(("APPLY", "CALC ALL;"), ((string)script["type"], (string)script["content"]));
            Assert.True(scenario.UseCalculatedValues);

            // An empty list removes them all.
            await scenario.ReplaceApproversAndParticipantsAsync(participantIds: Array.Empty<string>(), cancellationToken: Token);

            body = Body(stub.Requests.Last());
            Assert.Empty((JArray)body["participants"]);
            Assert.Equal(new[] { "ann" }, body["approvers"].Select(approver => (string)approver["id"]));

            var requests = stub.Requests.Count;
            await Assert.ThrowsAsync<ArgumentException>(() => scenario.ReplaceApproversAndParticipantsAsync(cancellationToken: Token));
            await Assert.ThrowsAsync<ArgumentException>(() => scenario.ReplaceApproversAndParticipantsAsync(new[] { " " }, cancellationToken: Token));
            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "ScenarioTests - DeleteAsync_DeletesTheScenario")]
        public async Task DeleteAsync_DeletesTheScenario()
        {
            using var stub = Stub();

            await (await Scenario(Server(stub))).DeleteAsync(Token);

            Assert.Equal($"DELETE {_root}/scenarios/7", Line(stub.Requests.Last()));
        }

        #endregion

        #region Workflow

        [Theory(DisplayName = "ScenarioTests - AWorkflowAction_PostsTheActionWithItsComment_AndTakesOnTheNewState")]
        [InlineData("submit",  "SUBMITTED", EssScenarioState.Submitted)]
        [InlineData("approve", "APPROVED",  EssScenarioState.Approved)]
        [InlineData("reject",  "REJECTED",  EssScenarioState.Rejected)]
        [InlineData("apply",   "APPLIED",   EssScenarioState.Applied)]
        public async Task AWorkflowAction_PostsTheActionWithItsComment_AndTakesOnTheNewState( string action, string answered, EssScenarioState state )
        {
            using var stub = Stub(( method, path ) => (HttpStatusCode.OK, method == "POST" ? _plain.Replace(@"""NEW""", $@"""{answered}""") : _plain));

            var scenario = await Scenario(Server(stub));

            Func<string, CancellationToken, Task<IEssScenario>> member = action switch
            {
                "submit"  => scenario.SubmitAsync,
                "approve" => scenario.ApproveAsync,
                "reject"  => scenario.RejectAsync,
                _         => scenario.ApplyAsync
            };

            Assert.Same(scenario, await member("please", Token));
            Assert.Equal($"POST {_root}/scenarios/7?action={action}", Line(stub.Requests.Last()));
            Assert.Equal("please", (string)Body(stub.Requests.Last())["comment"]);
            Assert.Equal(state, scenario.State);

            await member(null, Token);
            Assert.Empty(Body(stub.Requests.Last()).Properties());
        }

        [Theory(DisplayName = "ScenarioTests - RefreshAndClear_WhoseAnswerIsEmpty_ReadTheScenarioAgain")]
        [InlineData(false, false, "action=refresh")]
        [InlineData(false, true,  "action=refresh&overwrite=true")]
        [InlineData(true,  false, "action=clear")]
        public async Task RefreshAndClear_WhoseAnswerIsEmpty_ReadTheScenarioAgain( bool clear, bool overwrite, string query )
        {
            var made = false;

            using var stub = Stub(( method, path ) =>
            {
                made |= method == "POST";
                return (HttpStatusCode.OK, method == "POST" ? string.Empty : made ? _full : _plain);
            });

            var scenario = await Scenario(Server(stub));

            await (clear ? scenario.ClearDataAsync(Token) : scenario.RefreshDataAsync(overwrite, Token));

            Assert.Equal($"POST {_root}/scenarios/7?{query}", Line(stub.Requests[stub.Requests.Count - 2]));
            Assert.Equal($"GET {_root}/scenarios/7?expand=all", Line(stub.Requests.Last()));
            Assert.Equal(Time(1797000003000), scenario.RefreshedTime);
        }

        [Fact(DisplayName = "ScenarioTests - ARefreshWhoseReadBackFails_SaysThatTheRefreshWasDone")]
        public async Task ARefreshWhoseReadBackFails_SaysThatTheRefreshWasDone()
        {
            var made = false;

            using var stub = Stub(( method, path ) =>
            {
                made |= method == "POST";
                return method == "POST" ? (HttpStatusCode.OK, string.Empty) : made ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""gone""}") : (HttpStatusCode.OK, _plain);
            });

            var scenario = await Scenario(Server(stub));
            var thrown   = await Assert.ThrowsAsync<Exception>(() => scenario.RefreshDataAsync(cancellationToken: Token));

            Assert.StartsWith(@"Unable to read the scenario ""plan"" after the server did the refresh.", thrown.Message);
        }

        [Fact(DisplayName = "ScenarioTests - CopyAsync_PostsTheNameAndWhatToTake_AndReturnsTheCopy")]
        public async Task CopyAsync_PostsTheNameAndWhatToTake_AndReturnsTheCopy()
        {
            using var stub = Stub(( method, path ) => (HttpStatusCode.OK, method == "POST" ? _plain.Replace(@"""id"":7", @"""id"":8").Replace(@"""plan""", @"""copy""") : _full));

            var scenario = await Server(stub).GetScenarioAsync(7, Token);
            var copy     = await scenario.CopyAsync("copy", new EssScenarioCopyOptions() { Data = true, Approvers = true }, Token);

            Assert.Equal($"POST {_root}/scenarios/7?action=copy", Line(stub.Requests.Last()));

            var body = Body(stub.Requests.Last());
            Assert.Equal("copy", (string)body["to"]);
            Assert.True((bool)body["copyOptions"]["data"]);
            Assert.True((bool)body["copyOptions"]["approvers"]);
            Assert.False((bool)body["copyOptions"]["comments"]);
            Assert.False((bool)body["copyOptions"]["participants"]);

            Assert.Equal(8, copy.Id);
            Assert.Equal("copy", copy.Name);
            Assert.True(copy.UseCalculatedValues);
            Assert.Equal(0, copy.CommentCount);
            Assert.Equal(7, scenario.Id);

            Assert.Null((await scenario.CopyAsync("copy", new EssScenarioCopyOptions() { Comments = true }, Token)).CommentCount);
            await Assert.ThrowsAsync<ArgumentException>(() => scenario.CopyAsync(" ", cancellationToken: Token));
        }

        #endregion

        #region Changes, people, comments and scripts

        [Fact(DisplayName = "ScenarioTests - GetChangesAsync_TellsTheMembersFromTheBaseAndScenarioValues")]
        public async Task GetChangesAsync_TellsTheMembersFromTheBaseAndScenarioValues()
        {
            using var stub = Stub(( method, path ) => (HttpStatusCode.OK, path.EndsWith("/changes")
                ? @"{""items"":[{""Product"":""100-10"",""Year"":""Jan"",""Base"":""#Missing"",""plan"":""42.0""}],""totalResults"":1}"
                : _plain));

            var change = Assert.Single(await (await Scenario(Server(stub))).GetChangesAsync(Token));

            Assert.Equal($"GET {_root}/scenarios/7/changes", Line(stub.Requests.Last()));
            Assert.Equal(new Dictionary<string, string>() { ["Product"] = "100-10", ["Year"] = "Jan" }, change.Members);
            Assert.Equal("#Missing", change.BaseValue);
            Assert.Equal("42.0", change.ScenarioValue);
        }

        [Fact(DisplayName = "ScenarioTests - GetChangesAsync_OfAScenarioCalledBase_Throws_BecauseTheValuesShareAName")]
        public async Task GetChangesAsync_OfAScenarioCalledBase_Throws_BecauseTheValuesShareAName()
        {
            using var stub = Stub(( method, path ) => (HttpStatusCode.OK, _plain.Replace(@"""plan""", @"""Base""")));

            var scenario = await Scenario(Server(stub));
            var requests = stub.Requests.Count;

            await Assert.ThrowsAsync<InvalidOperationException>(() => scenario.GetChangesAsync(Token));
            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "ScenarioTests - AListThatTheServerGivesOnlyPartOf_Throws")]
        public async Task AListThatTheServerGivesOnlyPartOf_Throws()
        {
            using var stub = Stub(( method, path ) => (HttpStatusCode.OK, path.EndsWith("/scenarios/7") ? _plain : @"{""items"":[],""hasMore"":true}"));

            var scenario = await Scenario(Server(stub));
            var reads    = new Func<Task>[]
            {
                () => scenario.GetChangesAsync(Token),
                () => scenario.GetApproversAsync(Token),
                () => scenario.GetParticipantsAsync(Token),
                () => scenario.GetCommentsAsync(Token),
                () => scenario.GetScriptsAsync(Token)
            };

            foreach ( var read in reads )
                Assert.Contains("only part of the list", (await Assert.ThrowsAsync<Exception>(read)).Message);
        }

        [Fact(DisplayName = "ScenarioTests - TheApproversAndParticipants_AreListedAddedAndRemovedByUserId")]
        public async Task TheApproversAndParticipants_AreListedAddedAndRemovedByUserId()
        {
            using var stub = Stub(( method, path ) => (HttpStatusCode.OK, method != "GET" ? string.Empty
                : path.EndsWith("/approvers")    ? @"{""items"":[{""id"":""ann"",""name"":""Ann"",""email"":""ann@example.com"",""approved"":true,""time"":1797000004000},{""id"":""bob""}]}"
                : path.EndsWith("/participants") ? @"{""items"":[{""id"":""pat"",""name"":""Pat"",""email"":""pat@example.com""}]}"
                : _plain));

            var scenario  = await Scenario(Server(stub));
            var approvers = await scenario.GetApproversAsync(Token);

            Assert.Equal(new[] { "ann", "bob" }, approvers.Select(approver => approver.Id));
            Assert.Equal(("Ann", "ann@example.com", true, Time(1797000004000)), (approvers[0].Name, approvers[0].Email, approvers[0].Approved, approvers[0].ApprovedTime));
            Assert.False(approvers[1].Approved);
            Assert.Null(approvers[1].ApprovedTime);

            var participant = Assert.Single(await scenario.GetParticipantsAsync(Token));
            Assert.Equal(("pat", "Pat", "pat@example.com"), (participant.Id, participant.Name, participant.Email));

            await scenario.AddApproverAsync("bob", Token);
            Assert.Equal($"POST {_root}/scenarios/7/approvers", Line(stub.Requests.Last()));
            Assert.Equal("bob", (string)Body(stub.Requests.Last())["id"]);

            await scenario.RemoveApproverAsync("bob smith", Token);
            Assert.Equal($"DELETE {_root}/scenarios/7/approvers/bob%20smith", Line(stub.Requests.Last()));

            await scenario.AddParticipantAsync("pat", Token);
            Assert.Equal($"POST {_root}/scenarios/7/participants", Line(stub.Requests.Last()));
            Assert.Equal("pat", (string)Body(stub.Requests.Last())["id"]);

            await scenario.RemoveParticipantAsync("pat", Token);
            Assert.Equal($"DELETE {_root}/scenarios/7/participants/pat", Line(stub.Requests.Last()));

            var requests = stub.Requests.Count;
            await Assert.ThrowsAsync<ArgumentException>(() => scenario.AddApproverAsync(" ", Token));
            await Assert.ThrowsAsync<ArgumentException>(() => scenario.RemoveApproverAsync(null, Token));
            await Assert.ThrowsAsync<ArgumentException>(() => scenario.AddParticipantAsync(string.Empty, Token));
            await Assert.ThrowsAsync<ArgumentException>(() => scenario.RemoveParticipantAsync(" ", Token));
            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "ScenarioTests - TheComments_AreListedReadAddedChangedAndDeleted")]
        public async Task TheComments_AreListedReadAddedChangedAndDeleted()
        {
            using var stub = Stub(( method, path ) => (HttpStatusCode.OK, method is "PUT" or "DELETE" ? string.Empty
                : path.EndsWith("/comments") && method == "GET" ? $@"{{""items"":[{_comment}]}}"
                : path.Contains("/comments")                    ? _comment
                : _plain));

            var scenario = await Scenario(Server(stub));
            var comment  = Assert.Single(await scenario.GetCommentsAsync(Token));

            Assert.Equal($"GET {_root}/scenarios/7/comments", Line(stub.Requests.Last()));
            Assert.Equal((9L, "9", "first", "ann", "Ann", Time(1797000005000)), (comment.Id, comment.Name, comment.Message, comment.OwnerId, comment.OwnerName, comment.Time));
            Assert.Equal(EssType.ScenarioComment, comment.Type);
            Assert.Same(scenario, comment.Scenario);

            Assert.Equal(9, (await scenario.GetCommentAsync(9, Token)).Id);
            Assert.Equal($"GET {_root}/scenarios/7/comments/9", Line(stub.Requests.Last()));

            Assert.Equal(9, (await scenario.AddCommentAsync("first", Token)).Id);
            Assert.Equal($"POST {_root}/scenarios/7/comments", Line(stub.Requests.Last()));
            Assert.Equal(@"{""message"":""first""}", Body(stub.Requests.Last()).ToString(Newtonsoft.Json.Formatting.None));

            Assert.Same(comment, await comment.UpdateAsync("second", Token));
            Assert.Equal($"PUT {_root}/scenarios/7/comments/9", Line(stub.Requests.Last()));
            Assert.Equal("second", (string)Body(stub.Requests.Last())["message"]);
            Assert.Equal(("second", "ann", Time(1797000005000)), (comment.Message, comment.OwnerId, comment.Time));

            await comment.DeleteAsync(Token);
            Assert.Equal($"DELETE {_root}/scenarios/7/comments/9", Line(stub.Requests.Last()));

            var requests = stub.Requests.Count;
            await Assert.ThrowsAsync<ArgumentException>(() => scenario.AddCommentAsync(" ", Token));
            await Assert.ThrowsAsync<ArgumentException>(() => comment.UpdateAsync(null, Token));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => scenario.GetCommentAsync(0, Token));
            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "ScenarioTests - TheScripts_AreReadAndReplacedByType")]
        public async Task TheScripts_AreReadAndReplacedByType()
        {
            using var stub = Stub(( method, path ) => (HttpStatusCode.OK, method == "PUT" ? string.Empty
                : path.EndsWith("/scripts") ? @"{""items"":[{""type"":""REFRESH"",""content"":""a""},{""type"":""CLEAR"",""content"":""b""},{""type"":""APPLY"",""content"":""c""}]}"
                : _plain));

            var scenario = await Scenario(Server(stub));
            var scripts  = await scenario.GetScriptsAsync(Token);

            Assert.Equal(
                new[] { (EssScenarioScriptType.Refresh, "a"), (EssScenarioScriptType.Clear, "b"), (EssScenarioScriptType.Apply, "c") },
                scripts.Select(script => (script.Type, script.Content)));

            foreach ( var (type, name) in new[] { (EssScenarioScriptType.Refresh, "refresh"), (EssScenarioScriptType.Clear, "clear"), (EssScenarioScriptType.Apply, "apply") } )
            {
                await scenario.UpdateScriptAsync(type, "CALC ALL;", Token);

                Assert.Equal($"PUT {_root}/scenarios/7/scripts/{name}", Line(stub.Requests.Last()));
                Assert.Equal("CALC ALL;", (string)Body(stub.Requests.Last())["content"]);
                Assert.Equal(name.ToUpperInvariant(), (string)Body(stub.Requests.Last())["type"]);
            }

            var requests = stub.Requests.Count;
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => scenario.UpdateScriptAsync(EssScenarioScriptType.Unknown, "x", Token));
            await Assert.ThrowsAsync<ArgumentException>(() => scenario.UpdateScriptAsync(EssScenarioScriptType.Apply, " ", Token));
            Assert.Equal(requests, stub.Requests.Count);
        }

        #endregion

        #region Every member

        public static TheoryData<string> Members => new(
            "GetScenario", "GetScenarios", "GetScenarioCount", "CubeGetScenarios", "CreateScenario", "Update", "Replace", "Delete",
            "Submit", "Approve", "Reject", "Apply", "RefreshData", "ClearData", "Copy", "GetChanges",
            "GetApprovers", "AddApprover", "RemoveApprover", "GetParticipants", "AddParticipant", "RemoveParticipant",
            "GetComments", "GetComment", "AddComment", "UpdateComment", "DeleteComment", "GetScripts", "UpdateScript");

        [Theory(DisplayName = "ScenarioTests - ARefusedRequest_ThrowsWithTheServersMessage"), MemberData(nameof(Members))]
        public async Task ARefusedRequest_ThrowsWithTheServersMessage( string member )
        {
            var refuse = false;

            using var stub = Stub(( method, path ) => refuse ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Scenario state cannot be moved.""}") : (HttpStatusCode.OK, path.Contains("/comments") ? _comment : _plain));

            var call = await Arrange(member, Server(stub));
            refuse = true;

            var thrown = await Assert.ThrowsAsync<Exception>(() => call(Token));

            Assert.StartsWith("Unable to ", thrown.Message);
            Assert.Contains("Scenario state cannot be moved.", thrown.Message);
            Assert.NotNull(thrown.InnerException);
        }

        [Theory(DisplayName = "ScenarioTests - ACancelledCall_ThrowsTheCancellationUnwrapped"), MemberData(nameof(Members))]
        public async Task ACancelledCall_ThrowsTheCancellationUnwrapped( string member )
        {
            using var stub      = Stub(( method, path ) => (HttpStatusCode.OK, path.Contains("/comments") ? _comment : _plain));
            using var cancelled = new CancellationTokenSource();

            var call = await Arrange(member, Server(stub));
            cancelled.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => call(cancelled.Token));
        }

        [Fact(DisplayName = "ScenarioTests - TheSynchronousMembers_FinishForACallerWhoseSynchronizationContextNeverRuns")]
        public async Task TheSynchronousMembers_FinishForACallerWhoseSynchronizationContextNeverRuns()
        {
            using var stub = Stub(( method, path ) => (HttpStatusCode.OK,
                path.EndsWith("/scenarios") && method == "GET"                                                  ? @"{""items"":[],""count"":0}"
                : path.EndsWith("/approvers") || path.EndsWith("/participants") || path.EndsWith("/scripts")    ? @"{""items"":[]}"
                : path.EndsWith("/changes") || (path.EndsWith("/comments") && method == "GET")                  ? @"{""items"":[]}"
                : path.Contains("/comments")                                                                    ? _comment
                : _full));

            var server   = Server(stub);
            var cube     = await Cube(server);
            var scenario = await Scenario(server);
            var comment  = await scenario.GetCommentAsync(9, Token);

            await BlockedContext.RunAsync(() =>
            {
                server.GetScenario(7);
                server.GetScenarios();
                server.GetScenarioCount();
                cube.GetScenarios();
                cube.CreateScenario("plan", Time(1798000000000));
                scenario.Update(new EssScenarioUpdateOptions() { Owner = "ann" });
                scenario.ReplaceApproversAndParticipants(new[] { "ann" });
                scenario.Submit();
                scenario.Approve();
                scenario.Reject();
                scenario.Apply();
                scenario.RefreshData();
                scenario.ClearData();
                scenario.Copy("copy");
                scenario.GetChanges();
                scenario.GetApprovers();
                scenario.AddApprover("ann");
                scenario.RemoveApprover("ann");
                scenario.GetParticipants();
                scenario.AddParticipant("pat");
                scenario.RemoveParticipant("pat");
                scenario.GetComments();
                scenario.GetComment(9);
                scenario.AddComment("first");
                comment.Update("second");
                comment.Delete();
                scenario.GetScripts();
                scenario.UpdateScript(EssScenarioScriptType.Apply, "CALC ALL;");
                scenario.Delete();
            });
        }

        #endregion

        #region Helpers

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        private static DateTime Time( long milliseconds ) => DateTimeOffset.FromUnixTimeMilliseconds(milliseconds).UtcDateTime;

        private static EssServer Server( LoopbackEssbaseStub stub ) => new EssServer(stub.BasePath, "admin", "password");

        private static Task<IEssScenario> Scenario( IEssServer server ) => server.GetScenarioAsync(7, Token);

        private static async Task<IEssCube> Cube( IEssServer server ) =>
            await (await server.GetApplicationAsync("Sample", Token)).GetCubeAsync("Basic", Token);

        /// <summary>
        /// Gets what the named member belongs to, and returns a call of the member.
        /// </summary>
        /// <param name="member">The name of the member.</param>
        /// <param name="server">The server.</param>
        private static async Task<Func<CancellationToken, Task>> Arrange( string member, IEssServer server )
        {
            var cube     = await Cube(server);
            var scenario = await Scenario(server);
            var comment  = await scenario.GetCommentAsync(9, Token);

            return member switch
            {
                "GetScenario"       => token => server.GetScenarioAsync(7, token),
                "GetScenarios"      => token => server.GetScenariosAsync(cancellationToken: token),
                "GetScenarioCount"  => token => server.GetScenarioCountAsync(cancellationToken: token),
                "CubeGetScenarios"  => token => cube.GetScenariosAsync(cancellationToken: token),
                "CreateScenario"    => token => cube.CreateScenarioAsync("plan", Time(1798000000000), cancellationToken: token),
                "Update"            => token => scenario.UpdateAsync(new EssScenarioUpdateOptions() { Owner = "ann" }, token),
                "Replace"           => token => scenario.ReplaceApproversAndParticipantsAsync(new[] { "ann" }, cancellationToken: token),
                "Delete"            => token => scenario.DeleteAsync(token),
                "Submit"            => token => scenario.SubmitAsync(cancellationToken: token),
                "Approve"           => token => scenario.ApproveAsync(cancellationToken: token),
                "Reject"            => token => scenario.RejectAsync(cancellationToken: token),
                "Apply"             => token => scenario.ApplyAsync(cancellationToken: token),
                "RefreshData"       => token => scenario.RefreshDataAsync(cancellationToken: token),
                "ClearData"         => token => scenario.ClearDataAsync(token),
                "Copy"              => token => scenario.CopyAsync("copy", cancellationToken: token),
                "GetChanges"        => token => scenario.GetChangesAsync(token),
                "GetApprovers"      => token => scenario.GetApproversAsync(token),
                "AddApprover"       => token => scenario.AddApproverAsync("ann", token),
                "RemoveApprover"    => token => scenario.RemoveApproverAsync("ann", token),
                "GetParticipants"   => token => scenario.GetParticipantsAsync(token),
                "AddParticipant"    => token => scenario.AddParticipantAsync("pat", token),
                "RemoveParticipant" => token => scenario.RemoveParticipantAsync("pat", token),
                "GetComments"       => token => scenario.GetCommentsAsync(token),
                "GetComment"        => token => scenario.GetCommentAsync(9, token),
                "AddComment"        => token => scenario.AddCommentAsync("first", token),
                "UpdateComment"     => token => comment.UpdateAsync("second", token),
                "DeleteComment"     => token => comment.DeleteAsync(token),
                "GetScripts"        => token => scenario.GetScriptsAsync(token),
                "UpdateScript"      => token => scenario.UpdateScriptAsync(EssScenarioScriptType.Apply, "CALC ALL;", token),
                _                   => throw new ArgumentOutOfRangeException(nameof(member), member, null)
            };
        }

        /// <summary>
        /// Returns a stub that answers the requests for the application Sample and its cube Basic, and every request under
        /// /scenarios with the given answer (by default, the scenario with no comments). The path an answer is given for has no query.
        /// </summary>
        /// <param name="scenarios">The status code and body to answer with, given the HTTP method and the path of the request.</param>
        private static LoopbackEssbaseStub Stub( Func<string, string, (HttpStatusCode StatusCode, string Body)> scenarios = null )
        {
            scenarios ??= ( method, path ) => (HttpStatusCode.OK, _plain);

            return new LoopbackEssbaseStub()
            {
                ResponseProvider = requestLine => requestLine.Split(' ') switch
                {
                    [ "GET", var path, .. ] when path.EndsWith("/applications/Sample")                 => (HttpStatusCode.OK, @"{""name"":""Sample""}"),
                    [ "GET", var path, .. ] when path.EndsWith("/applications/Sample/databases/Basic") => (HttpStatusCode.OK, @"{""name"":""Basic""}"),
                    [ var method, var path, .. ] when path.Contains("/scenarios")                      => scenarios(method, path.Split('?')[0]),
                    _                                                                                  => (HttpStatusCode.NotFound, @"{""message"":""Not Found""}")
                }
            };
        }

        /// <summary>
        /// Returns the method and the unescaped target of a request.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static string Line( string request )
        {
            var line = request.Substring(0, request.IndexOf("\r\n", StringComparison.Ordinal));
            var text = line.Substring(0, line.LastIndexOf(' '));

            // Only the query is unescaped, so that an escaped path segment is still seen.
            var query = text.IndexOf('?');

            return query < 0 ? text : text.Substring(0, query) + Uri.UnescapeDataString(text.Substring(query));
        }

        /// <summary>
        /// Returns the unescaped query parameters of a request, in alphabetical order.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static string[] Query( string request ) =>
            Line(request).Split('?').Skip(1).SelectMany(query => query.Split('&')).OrderBy(parameter => parameter, StringComparer.Ordinal).ToArray();

        /// <summary>
        /// Returns the JSON body of a request.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static JObject Body( string request ) => JObject.Parse(request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4));

        #endregion
    }
}
