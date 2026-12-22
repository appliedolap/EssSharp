using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Integration.Setup;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// Tests collection definition with <see cref="CollectionPriorityAttribute" /> for <see cref="TestCollectionOrderer" />
    /// </summary>
    [CollectionDefinition(nameof(ScenarioTests), DisableParallelization = true), CollectionPriority(34)]
    public class ScenarioTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// Scenarios against Essbase: they are created, listed, changed, taken through their workflow and deleted, with their
    /// approvers, participants, comments, scripts and changes. Each test works on a copy of Sample.Basic that it gives a
    /// sandbox dimension, in an application it creates itself with users it creates itself, and deletes all of them at the
    /// end (and at the start, should a failed run have left them), so no cube the server holds is edited.
    /// </summary>
    [Collection(nameof(ScenarioTests)), Trait("type", "execute")]
    public class ScenarioTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public ScenarioTests( ITestOutputHelper output ) : base(output) => _output = output;

        private readonly ITestOutputHelper _output;

        private const string ApplicationName = @"esssharp_c14_live";
        private const string CubeName        = @"Plan";
        private const string Approver        = @"esssharp_c14_live_appr";
        private const string Participant     = @"esssharp_c14_live_part";
        private const string Password        = @"Passw0rd!2026";

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact(DisplayName = @"ScenarioTests - 01 - Essbase_Scenario_GoesFromCreationThroughApprovalToApplied"), Priority(01)]
        public Task Essbase_Scenario_GoesFromCreationThroughApprovalToApplied() => WithCubeAsync(async ( server, cube ) =>
        {
            var due      = DateTime.UtcNow.AddDays(30);
            var scenario = await cube.CreateScenarioAsync("c14_plan", due, new EssScenarioCreationOptions()
            {
                Description    = "next year",
                Priority       = EssScenarioPriority.High,
                ApproverIds    = new List<string>() { Approver, Approver },
                ParticipantIds = new List<string>() { Participant }
            }, Token);

            Assert.True(scenario.Id > 0);
            Assert.Equal(EssScenarioState.New, scenario.State);
            Assert.Equal(EssScenarioPriority.High, scenario.Priority);
            Assert.Equal(ApplicationName, scenario.ApplicationName);
            Assert.Equal(CubeName, scenario.CubeName);
            Assert.StartsWith("sb", scenario.SandboxName);
            Assert.InRange(scenario.DueDate, due.AddMinutes(-1), due.AddMinutes(1));

            // It is found by number, in the list of the server and of the cube, and counted.
            var read = await server.GetScenarioAsync(scenario.Id, Token);

            Assert.Equal("next year", read.Description);
            Assert.False(read.UseCalculatedValues);
            Assert.Equal(0, read.CommentCount);

            var options = new EssScenarioSearchOptions() { NameFilter = "c14_*", ApplicationName = ApplicationName, State = EssScenarioState.New, Role = EssScenarioRole.Owner, OrderBy = EssScenarioOrderBy.DueDate, Descending = true };

            Assert.Equal(scenario.Id, Assert.Single(await server.GetScenariosAsync(options, Token)).Id);
            Assert.Equal(1, await server.GetScenarioCountAsync(options, Token));
            Assert.Equal(scenario.Id, Assert.Single(await cube.GetScenariosAsync(cancellationToken: Token)).Id);

            // Only what is given changes, and an empty description clears it.
            await read.UpdateAsync(new EssScenarioUpdateOptions() { Description = string.Empty, Priority = EssScenarioPriority.Low }, Token);

            read = await server.GetScenarioAsync(scenario.Id, Token);

            Assert.Null(read.Description);
            Assert.Equal(EssScenarioPriority.Low, read.Priority);
            Assert.InRange(read.DueDate, due.AddMinutes(-1), due.AddMinutes(1));

            // The scenario's sandbox holds what is entered there, apart from the base.
            var entered = await ReadAsync(cube, "Base") + 100;

            await SubmitAsync(cube, scenario.SandboxName, entered);

            Assert.Equal(entered, await ReadAsync(cube, scenario.SandboxName));
            Assert.Equal(entered - 100, await ReadAsync(cube, "Base"));

            var change = Assert.Single(await scenario.GetChangesAsync(Token));

            Assert.Equal("New York", change.Members["Market"]);
            Assert.Equal("100-10", change.Members["Product"]);
            Assert.Equal(entered - 100, double.Parse(change.BaseValue, System.Globalization.CultureInfo.InvariantCulture));
            Assert.Equal(entered, double.Parse(change.ScenarioValue, System.Globalization.CultureInfo.InvariantCulture));

            // A refresh keeps the scenario's own values unless it is told to overwrite them.
            await scenario.RefreshDataAsync(cancellationToken: Token);

            Assert.Equal(EssScenarioState.New, scenario.State);
            Assert.NotNull(scenario.RefreshedTime);
            Assert.Equal(entered, await ReadAsync(cube, scenario.SandboxName));

            await scenario.RefreshDataAsync(overwrite: true, Token);

            Assert.Equal(entered - 100, await ReadAsync(cube, scenario.SandboxName));

            // A participant enters values until the scenario is submitted, and then the server refuses them.
            var participating = await (await SignedIn(Participant).GetApplicationAsync(ApplicationName, Token)).GetCubeAsync(CubeName, Token);

            await SubmitAsync(participating, scenario.SandboxName, entered);
            await scenario.SubmitAsync("ready", Token);

            Assert.Equal(EssScenarioState.Submitted, scenario.State);
            Assert.NotNull(scenario.SubmittedTime);

            await Assert.ThrowsAsync<Exception>(() => SubmitAsync(participating, scenario.SandboxName, entered + 1));

            Assert.Equal(entered, await ReadAsync(cube, scenario.SandboxName));

            // It cannot be applied before it is approved, and only an approver can approve it.
            Assert.Contains("Unable to apply", (await Assert.ThrowsAsync<Exception>(() => scenario.ApplyAsync(cancellationToken: Token))).Message);
            await Assert.ThrowsAsync<Exception>(() => scenario.ApproveAsync(cancellationToken: Token));

            var approving = await SignedIn(Approver).GetScenarioAsync(scenario.Id, Token);

            await approving.ApproveAsync("agreed", Token);

            Assert.Equal(EssScenarioState.Approved, approving.State);

            var approver = Assert.Single(await scenario.GetApproversAsync(Token));

            Assert.Equal(Approver, approver.Id);
            Assert.True(approver.Approved);
            Assert.NotNull(approver.ApprovedTime);

            await scenario.ApplyAsync("in", Token);

            Assert.Equal(EssScenarioState.Applied, scenario.State);
            Assert.NotNull(scenario.AppliedTime);
            Assert.Equal(entered, await ReadAsync(cube, "Base"));
            Assert.Empty(await scenario.GetChangesAsync(Token));

            // The comments of the actions are the scenario's comments.
            var comments = await scenario.GetCommentsAsync(Token);

            Assert.Equal(new[] { "agreed", "in", "ready" }, comments.Select(comment => comment.Message).OrderBy(message => message, StringComparer.Ordinal));
            Assert.Equal(3, (await server.GetScenarioAsync(scenario.Id, Token)).CommentCount);

            await scenario.DeleteAsync(Token);

            Assert.Empty(await cube.GetScenariosAsync(cancellationToken: Token));
        });

        [Fact(DisplayName = @"ScenarioTests - 02 - Essbase_ScenarioPeopleCommentsAndScripts_CanBeChanged_AndTheScenarioCopiedAndRejected"), Priority(02)]
        public Task Essbase_ScenarioPeopleCommentsAndScripts_CanBeChanged_AndTheScenarioCopiedAndRejected() => WithCubeAsync(async ( server, cube ) =>
        {
            var scenario = await cube.CreateScenarioAsync("c14_people", DateTime.UtcNow.AddDays(30), new EssScenarioCreationOptions() { UseCalculatedValues = true }, Token);

            Assert.True(scenario.UseCalculatedValues);
            Assert.Empty(await scenario.GetApproversAsync(Token));
            Assert.Empty(await scenario.GetParticipantsAsync(Token));

            await scenario.AddApproverAsync(Approver, Token);
            await scenario.AddParticipantAsync(Participant, Token);

            Assert.Equal(Approver, Assert.Single(await scenario.GetApproversAsync(Token)).Id);
            Assert.Equal(Participant, Assert.Single(await scenario.GetParticipantsAsync(Token)).Id);
            Assert.Equal(scenario.Id, Assert.Single(await SignedIn(Participant).GetScenariosAsync(new() { Role = EssScenarioRole.Participant }, Token)).Id);

            var twice = await Assert.ThrowsAsync<Exception>(() => scenario.AddApproverAsync(Approver, Token));

            Assert.StartsWith($@"Unable to add the approver ""{Approver}"" to the scenario ""c14_people"".", twice.Message);

            await scenario.RemoveApproverAsync(Approver, Token);
            await scenario.RemoveParticipantAsync(Participant, Token);

            Assert.Empty(await scenario.GetApproversAsync(Token));
            Assert.Empty(await scenario.GetParticipantsAsync(Token));

            // Each list is replaced only when it is given, and an empty one removes them all. A script that was set stays.
            await scenario.UpdateScriptAsync(EssScenarioScriptType.Apply, @"/* kept */", Token);
            await scenario.ReplaceApproversAndParticipantsAsync(new[] { Approver }, new[] { Participant }, Token);
            await scenario.ReplaceApproversAndParticipantsAsync(participantIds: Array.Empty<string>(), cancellationToken: Token);

            Assert.Equal(Approver, Assert.Single(await scenario.GetApproversAsync(Token)).Id);
            Assert.Empty(await scenario.GetParticipantsAsync(Token));
            Assert.Equal(@"/* kept */", Assert.Single(await scenario.GetScriptsAsync(Token), script => script.Type == EssScenarioScriptType.Apply).Content.Trim());
            Assert.True((await server.GetScenarioAsync(scenario.Id, Token)).UseCalculatedValues);

            // Comments.
            var comment = await scenario.AddCommentAsync("first", Token);

            Assert.Equal("first", comment.Message);
            Assert.False(string.IsNullOrEmpty(comment.OwnerId));

            await comment.UpdateAsync("second", Token);

            Assert.Equal("second", (await scenario.GetCommentAsync(comment.Id, Token)).Message);
            Assert.Equal(comment.Id, Assert.Single(await scenario.GetCommentsAsync(Token)).Id);

            await comment.DeleteAsync(Token);

            Assert.Empty(await scenario.GetCommentsAsync(Token));
            await Assert.ThrowsAsync<Exception>(() => scenario.GetCommentAsync(comment.Id, Token));

            // Scripts: the server makes one of each type, and each can be replaced.
            Assert.Equal(
                new[] { EssScenarioScriptType.Refresh, EssScenarioScriptType.Clear, EssScenarioScriptType.Apply },
                (await scenario.GetScriptsAsync(Token)).Select(script => script.Type).OrderBy(type => type));

            foreach ( var type in new[] { EssScenarioScriptType.Refresh, EssScenarioScriptType.Clear, EssScenarioScriptType.Apply } )
                await scenario.UpdateScriptAsync(type, $@"/* {type} */", Token);

            Assert.All(await scenario.GetScriptsAsync(Token), script => Assert.Equal($@"/* {script.Type} */", script.Content.Trim()));

            // A copy takes what it is asked to.
            await scenario.AddCommentAsync("kept", Token);
            await SubmitAsync(cube, scenario.SandboxName, 4242);

            var copy = await scenario.CopyAsync("c14_copy", new EssScenarioCopyOptions() { Comments = true, Data = true, Approvers = true }, Token);

            Assert.NotEqual(scenario.Id, copy.Id);
            Assert.NotEqual(scenario.SandboxName, copy.SandboxName);
            Assert.Equal(EssScenarioState.New, copy.State);
            Assert.Equal(Approver, Assert.Single(await copy.GetApproversAsync(Token)).Id);
            Assert.Equal("kept", Assert.Single(await copy.GetCommentsAsync(Token)).Message);
            Assert.Equal(4242, await ReadAsync(cube, copy.SandboxName));
            Assert.True((await server.GetScenarioAsync(copy.Id, Token)).UseCalculatedValues);

            var bare = await scenario.CopyAsync("c14_bare", cancellationToken: Token);

            Assert.Empty(await bare.GetApproversAsync(Token));
            Assert.Empty(await bare.GetCommentsAsync(Token));
            Assert.Equal(await ReadAsync(cube, "Base"), await ReadAsync(cube, bare.SandboxName));

            // With the server's own clear script, clearing shows the base again.
            await copy.ClearDataAsync(Token);

            Assert.Equal(EssScenarioState.New, copy.State);
            Assert.Equal(await ReadAsync(cube, "Base"), await ReadAsync(cube, copy.SandboxName));

            // A rejected scenario can be submitted again.
            await scenario.SubmitAsync(cancellationToken: Token);
            await Assert.ThrowsAsync<Exception>(() => scenario.AddParticipantAsync(Participant, Token));

            var rejecting = await SignedIn(Approver).GetScenarioAsync(scenario.Id, Token);

            await rejecting.RejectAsync("again", Token);

            Assert.Equal(EssScenarioState.Rejected, rejecting.State);

            await scenario.SubmitAsync(cancellationToken: Token);

            Assert.Equal(EssScenarioState.Submitted, scenario.State);
            Assert.Equal(3, await server.GetScenarioCountAsync(new() { ApplicationName = ApplicationName }, Token));
        });

        [Fact(DisplayName = @"ScenarioTests - 03 - Essbase_Scenario_ThatTheServerWillNotHave_IsRefused"), Priority(03)]
        public Task Essbase_Scenario_ThatTheServerWillNotHave_IsRefused() => WithCubeAsync(async ( server, cube ) =>
        {
            var due = DateTime.UtcNow.AddDays(30);

            await cube.CreateScenarioAsync("c14_one", due, cancellationToken: Token);

            foreach ( var (name, date, options) in new (string, DateTime, EssScenarioCreationOptions)[]
                {
                    ("C14_ONE",   due,                          null),
                    ("c14 space", due,                          null),
                    ("c14_past",  DateTime.UtcNow.AddDays(-2),  null),
                    ("c14_who",   due,                          new() { ApproverIds = new() { "esssharp_c14_nobody" } })
                } )
            {
                var refused = await Assert.ThrowsAsync<Exception>(() => cube.CreateScenarioAsync(name, date, options, Token));

                Assert.StartsWith($@"Unable to create the scenario ""{name}"" on cube ""{CubeName}"".", refused.Message);
            }

            Assert.Equal(1, await server.GetScenarioCountAsync(new() { ApplicationName = ApplicationName }, Token));

            var missing = await Assert.ThrowsAsync<Exception>(() => server.GetScenarioAsync(long.MaxValue, Token));

            Assert.StartsWith(@"Unable to get the scenario", missing.Message);
        });

        #region Helpers

        /// <summary>
        /// Makes the application, its scenario-enabled copy of Sample.Basic and the users, gives the users access to the
        /// cube, runs the test, and deletes all of them.
        /// </summary>
        /// <param name="test">The test, given the server and the cube.</param>
        private async Task WithCubeAsync( Func<IEssServer, IEssCube, Task> test )
        {
            var server = GetEssServer();

            Assert.SkipUnless(await server.SupportsAsync(EssFeature.UserGroupManagement, Token), "The server does not manage users and groups, so there are no users to approve a scenario.");

            Exception failure = null;

            try
            {
                await CleanUpAsync(server);

                var application = await server.CreateApplicationAsync(ApplicationName, @"Placeholder", cancellationToken: Token);
                var sample      = await (await server.GetApplicationAsync(@"Sample", Token)).GetCubeAsync(@"Basic", Token);

                await sample.CopyAsync(CubeName, ApplicationName, Token);
                await AddSandboxDimensionAsync();

                foreach ( var id in new[] { Approver, Participant } )
                {
                    await server.CreateUserAsync(new EssUserCreationOptions(id, Password, EssServerRole.User), Token);
                    await application.CreatePermissionsAsync(id, EssApplicationRole.db_update, cancellationToken: Token);
                }

                await test(server, await application.GetCubeAsync(CubeName, Token));
            }
            catch ( Exception exception )
            {
                failure = exception;
                throw;
            }
            finally
            {
                // A clean up that fails after a test that failed must not hide why the test failed.
                try
                {
                    await CleanUpAsync(server);
                }
                catch ( Exception cleanUp ) when ( failure is not null )
                {
                    _output.WriteLine($"The clean up failed as well: {cleanUp.Message}");
                }
            }
        }

        /// <summary>
        /// Deletes the scenarios of the application, the application and the users, whichever of them exist, which a failed run
        /// may have left. The users are deleted by their IDs, as a search does not find one that a failed request left half made.
        /// The server's directory service fails for a minute or so now and then after a burst of user requests, so a deletion that
        /// fails is tried again after a pause, and one that still fails fails the test, so that it is noticed.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task CleanUpAsync( IEssServer server )
        {
            for ( var attempt = 1; ; attempt++ )
            {
                try
                {
                    foreach ( var scenario in await server.GetScenariosAsync(new EssScenarioSearchOptions() { ApplicationName = ApplicationName }, CancellationToken.None) )
                        await scenario.DeleteAsync(CancellationToken.None);

                    if ( (await server.GetApplicationsAsync(CancellationToken.None)).FirstOrDefault(candidate => candidate.Name == ApplicationName) is { } application )
                        await application.DeleteAsync(CancellationToken.None);

                    foreach ( var result in await server.DeleteUsersAsync(new[] { Approver, Participant }, CancellationToken.None) )
                    {
                        if ( !result.Succeeded && result.Message?.Contains("does not exist", StringComparison.OrdinalIgnoreCase) is not true )
                            throw new InvalidOperationException($"The user {result.Id} was not deleted: {result.Message}");
                    }

                    // The server's list of applications is empty while its directory service fails, so the application is looked
                    // for again, to be sure that it is gone.
                    if ( (await server.GetApplicationsAsync(CancellationToken.None)).Any(candidate => candidate.Name == ApplicationName) )
                        throw new InvalidOperationException($"The application {ApplicationName} is still listed.");

                    return;
                }
                catch when ( attempt < 6 )
                {
                    await Task.Delay(TimeSpan.FromSeconds(20), CancellationToken.None);
                }
            }
        }

        /// <summary>
        /// Gives the cube a sandbox dimension, which makes it scenario-enabled. EssSharp does not do this itself yet.
        /// </summary>
        private async Task AddSandboxDimensionAsync()
        {
            var connection = GetEssConnection();

            using var client = new HttpClient() { BaseAddress = new Uri($@"{connection.Server.TrimEnd('/')}/rest/v1/applications/{ApplicationName}/databases/{CubeName}/") };

            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue(@"application/json"));
            client.DefaultRequestHeaders.Authorization = connection.AccessToken is { Length: > 0 } token
                ? new AuthenticationHeaderValue(@"Bearer", token)
                : new AuthenticationHeaderValue(@"Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($@"{connection.Username}:{connection.Password}")));

            using var answer = await client.PostAsync(@"sandbox", new StringContent(@"{""size"":10}", Encoding.UTF8, @"application/json"), Token);

            Assert.True(answer.IsSuccessStatusCode, $@"Essbase did not add the sandbox dimension: HTTP {(int)answer.StatusCode} {await answer.Content.ReadAsStringAsync(Token)}");
        }

        private IEssServer SignedIn( string id ) =>
            GetEssServer(new IntegrationTestSettingsConnection() { Server = GetEssConnection().Server, Username = id, Password = Password, Role = EssServerRole.User });

        /// <summary>
        /// Returns a grid of one cell, January's sales of product 100-10 in New York, as the given sandbox member sees it.
        /// </summary>
        /// <param name="cube">The cube.</param>
        /// <param name="sandbox">The sandbox member, or Base.</param>
        /// <param name="value">The value of the cell, to submit it.</param>
        private static IEssGrid Cell( IEssCube cube, string sandbox, string value = "" )
        {
            var grid = cube.GetGrid();

            grid.UseAliases = false;
            grid.Dimensions = new List<EssGridDimension>()
            {
                new EssGridDimension() { Name = "Sandbox",  Row = -1, Column = 0 },
                new EssGridDimension() { Name = "Year",     Row = 1,  Column = -1 },
                new EssGridDimension() { Name = "Measures", Row = -1, Column = 1 },
                new EssGridDimension() { Name = "Product",  Row = -1, Column = 2 },
                new EssGridDimension() { Name = "Market",   Row = -1, Column = 3 },
                new EssGridDimension() { Name = "Scenario", Row = -1, Column = 4 }
            };
            grid.Slice = new EssGridSlice()
            {
                Columns = 5,
                Rows    = 3,
                Data    = new EssGridSliceData()
                {
                    Ranges = new List<EssGridRange>()
                    {
                        new EssGridRange()
                        {
                            Start  = 0,
                            End    = 14,
                            Values = new List<string>() { "", "Sales", "100-10", "New York", "Actual", "", "Jan", "", "", "", sandbox, value, "", "", "" },
                            Types  = new List<string>() { "7", "0", "0", "0", "0", "7", "0", "7", "7", "7", "0", "2", "7", "7", "7" }
                        }
                    }
                }
            };

            return grid;
        }

        private static async Task SubmitAsync( IEssCube cube, string sandbox, double value ) =>
            await Cell(cube, sandbox, value.ToString(System.Globalization.CultureInfo.InvariantCulture)).SubmitAsync(Token);

        private static async Task<double> ReadAsync( IEssCube cube, string sandbox )
        {
            var grid = await Cell(cube, sandbox).RefreshAsync(Token);

            return double.Parse(grid.Slice.Data.Ranges[0].Values[11], System.Globalization.CultureInfo.InvariantCulture);
        }

        #endregion
    }
}
