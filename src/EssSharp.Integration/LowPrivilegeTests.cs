using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Integration.Setup;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// Tests collection definition with <see cref="CollectionPriorityAttribute" /> for <see cref="TestCollectionOrderer" />
    /// </summary>
    [CollectionDefinition(nameof(LowPrivilegeTests), DisableParallelization = true), CollectionPriority(18)]
    public class LowPrivilegeTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// What users who are not administrators can and cannot do. The server decides what a user may do, so a member that the server
    /// refuses must throw with the server's message and leave what it holds as it was, and one that the server allows must do what it
    /// does for an administrator. The test works on a copy of Sample.Basic in an application it creates itself, with a user for each of
    /// the roles <c>db_access</c>, <c>db_manager</c> and <c>app_manager</c>, and deletes the application and the users at the end (and
    /// at the start, should a failed run have left them), so nothing the server holds is changed.
    /// </summary>
    [Collection(nameof(LowPrivilegeTests)), Trait("type", "execute")]
    public class LowPrivilegeTests : IntegrationTestBase
    {
        private readonly ITestOutputHelper _output;

        /// <summary />
        /// <param name="output" />
        public LowPrivilegeTests( ITestOutputHelper output ) : base(output) => _output = output;

        private const string ApplicationName = @"esssharp_lp_a";
        private const string CopyName        = @"BasicCopy";
        private const string Password        = @"Passw0rd!2026";
        private const string AppVariable     = @"esssharp_lp_av";
        private const string CubeVariable    = @"esssharp_lp_cv";

        private const string Reader      = @"esssharp_lp_access";
        private const string CubeManager = @"esssharp_lp_dbmgr";
        private const string AppManager  = @"esssharp_lp_appmgr";

        private static readonly string[] Users = { Reader, CubeManager, AppManager };

        private static readonly string[] RefusalWords = { "not permitted", "not authorized", "not allowed", "insufficient privilege", "sufficient access", "correct access", "not the database creator" };

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact(DisplayName = @"LowPrivilegeTests - 01 - Essbase_UsersWhoAreNotAdministrators_AreRefusedWhatTheirRoleDoesNotAllow_AndAreAllowedWhatItDoes"), Priority(01)]
        public async Task Essbase_UsersWhoAreNotAdministrators_AreRefusedWhatTheirRoleDoesNotAllow_AndAreAllowedWhatItDoes()
        {
            var admin = GetEssServer();

            Assert.SkipUnless(await admin.SupportsAsync(EssFeature.UserGroupManagement, Token), "The server does not manage users and groups, so there are no users to give a role.");

            Exception failure = null;

            try
            {
                await CleanUpAsync(admin);

                var cube = await CreateCopyOfSampleBasicAsync(admin);

                // What the users are refused or allowed is of these, which an administrator made.
                await cube.Application.CreateApplicationVariableAsync(AppVariable, "1", Token);
                await cube.CreateCubeVariableAsync(CubeVariable, "1", Token);

                foreach ( var id in Users )
                    await admin.CreateUserAsync(new EssUserCreationOptions(id, Password, EssServerRole.User), Token);

                await cube.Application.CreatePermissionsAsync(Reader,      EssApplicationRole.db_access,   cancellationToken: Token);
                await cube.Application.CreatePermissionsAsync(CubeManager, EssApplicationRole.db_manager,  cancellationToken: Token);
                await cube.Application.CreatePermissionsAsync(AppManager,  EssApplicationRole.app_manager, cancellationToken: Token);

                // After each user, what the administrator's server holds is what the user was allowed to change and nothing else.
                await AssertReaderAsync(await SignedInAsync(Reader));
                await AssertServerHoldsAsync(admin, appVariable: "1", cubeVariable: "1", generation: "Quarter");

                await AssertCubeManagerAsync(await SignedInAsync(CubeManager));
                await AssertServerHoldsAsync(admin, appVariable: "1", cubeVariable: "2", generation: "Qtr");

                await AssertApplicationManagerAsync(await SignedInAsync(AppManager));
                await AssertServerHoldsAsync(admin, appVariable: "2", cubeVariable: "2", generation: "Qtr");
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
                    await CleanUpAsync(admin);
                }
                catch ( Exception cleanUp ) when ( failure is not null )
                {
                    _output.WriteLine($"The clean up failed as well: {cleanUp.Message}");
                }
            }
        }

        #region What each role is refused and allowed

        /// <summary>
        /// A user who may read: what they read, and what they are refused with what they hold left as it was.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertReaderAsync( IEssServer server )
        {
            var (application, cube) = await OpenAsync(server);

            var variable   = await application.GetVariableAsync(AppVariable, Token);
            var year       = (await cube.GetDimensionsAsync(Token)).Single(dimension => dimension.Name == "Year");
            var generation = await year.GetGenerationAsync(2, Token);

            Assert.Equal("1", variable.Value);
            Assert.Equal("Quarter", generation.Name);

            await RefusedAsync(Reader, "get the configurations", () => application.GetConfigurationsAsync(Token));
            await RefusedAsync(Reader, "edit the application variable", () => variable.EditAsync("2", Token));
            await RefusedAsync(Reader, "edit a generation", () => generation.EditAsync("Qtr", Token));
            await RefusedAsync(Reader, "copy the cube", () => cube.CopyAsync("CopyOut", cancellationToken: Token));

            // What the user holds is what the server holds, which the refusals did not change.
            Assert.Equal("1", (await application.GetVariableAsync(AppVariable, Token)).Value);
            Assert.Equal("Quarter", (await year.GetGenerationAsync(2, Token)).Name);
        }

        /// <summary>
        /// A database manager: the variables, generations and scripts of the cube are theirs, and the configurations and variables of
        /// the application are not.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertCubeManagerAsync( IEssServer server )
        {
            var (application, cube) = await OpenAsync(server);

            var cubeVariable = await cube.GetVariableAsync(CubeVariable, Token);

            await cubeVariable.EditAsync("2", Token);
            Assert.Equal("2", (await cube.GetVariableAsync(CubeVariable, Token)).Value);

            var year       = (await cube.GetDimensionsAsync(Token)).Single(dimension => dimension.Name == "Year");
            var generation = await year.GetGenerationAsync(2, Token);

            await generation.EditAsync("Qtr", Token);
            Assert.Equal("Qtr", (await year.GetGenerationAsync(2, Token)).Name);

            // A script of their own, which they rename and delete. The copy has the scripts of Sample.Basic.
            var scripts = await ScriptNamesAsync(cube);
            var script  = await cube.CreateScriptAsync<IEssCalcScript>("lp_own", "CALC ALL;", cancellationToken: Token);

            await script.RenameAsync("lp_own_two", Token);

            Assert.Equal(scripts.Append("lp_own_two").Order(StringComparer.Ordinal), await ScriptNamesAsync(cube));

            await script.DeleteAsync(Token);

            Assert.Equal(scripts, await ScriptNamesAsync(cube));

            // The application's configurations and variables are not theirs.
            var variable = await application.GetVariableAsync(AppVariable, Token);

            await RefusedAsync(CubeManager, "create a configuration", () => application.CreateConfigurationAsync("IGNORECONSTANTS", "TRUE", Token));
            await RefusedAsync(CubeManager, "edit the application variable", () => variable.EditAsync("2", Token));

            Assert.Equal("1", (await application.GetVariableAsync(AppVariable, Token)).Value);
        }

        /// <summary>
        /// An application manager: the configurations and variables of the application and the cubes they copy are theirs, and a cube
        /// they did not make is not theirs to delete.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertApplicationManagerAsync( IEssServer server )
        {
            var (application, cube) = await OpenAsync(server);

            var configuration = await application.CreateConfigurationAsync("IGNORECONSTANTS", "TRUE", Token);

            await configuration.EditAsync("FALSE", Token);
            Assert.Equal("FALSE", (await application.GetConfigurationAsync("IGNORECONSTANTS", Token)).Value);

            await configuration.DeleteAsync(Token);
            Assert.Empty(await application.GetConfigurationsAsync(Token));

            var variable = await application.GetVariableAsync(AppVariable, Token);

            await variable.EditAsync("2", Token);
            Assert.Equal("2", (await application.GetVariableAsync(AppVariable, Token)).Value);

            // A cube they copy is theirs, so they delete it. The cube an administrator made is not, though they manage its application.
            await cube.CopyAsync("CopyOut", cancellationToken: Token);
            Assert.Contains("CopyOut", (await application.GetCubesAsync(Token)).Select(item => item.Name));

            await (await application.GetCubeAsync("CopyOut", Token)).DeleteAsync(Token);
            Assert.DoesNotContain("CopyOut", (await application.GetCubesAsync(Token)).Select(item => item.Name));

            var refusal = await RefusedAsync(AppManager, "delete a cube they did not make", () => cube.DeleteAsync(Token));

            Assert.Contains("not the database creator", refusal.Message);
            Assert.Contains(CopyName, (await application.GetCubesAsync(Token)).Select(item => item.Name));
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Asserts that the given action is refused by the server: the member throws, and its message has the server's refusal after it,
        /// which is HTTP 400 for every refusal of a right, and says that the user is not permitted, authorized or allowed.
        /// </summary>
        /// <param name="user">The user, for the output.</param>
        /// <param name="what">What the user did, for the output.</param>
        /// <param name="action">The action.</param>
        private async Task<Exception> RefusedAsync( string user, string what, Func<Task> action )
        {
            // The library wraps what the server answers as an Exception of its own, so an argument or null reference is not a refusal.
            var exception = await Assert.ThrowsAsync<Exception>(action);

            _output.WriteLine($"{user} cannot {what}: {exception.Message}");

            Assert.StartsWith("Unable to ", exception.Message);
            Assert.Contains("(BadRequest)", exception.Message);
            Assert.Contains(RefusalWords, word => exception.Message.Contains(word, StringComparison.OrdinalIgnoreCase));
            Assert.NotNull(exception.InnerException);

            return exception;
        }

        /// <summary>
        /// Asserts that the server holds what the users who were allowed to change something changed, and what the others were refused
        /// changing it is as the administrator made it, as read by the administrator.
        /// </summary>
        /// <param name="admin">The server, signed in as an administrator.</param>
        /// <param name="appVariable">The value the application variable has.</param>
        /// <param name="cubeVariable">The value the cube variable has.</param>
        /// <param name="generation">The name the second generation of Year has.</param>
        private static async Task AssertServerHoldsAsync( IEssServer admin, string appVariable, string cubeVariable, string generation )
        {
            var (application, cube) = await OpenAsync(admin);

            var year = (await cube.GetDimensionsAsync(Token)).Single(dimension => dimension.Name == "Year");

            Assert.Equal(appVariable,  (await application.GetVariableAsync(AppVariable, Token)).Value);
            Assert.Equal(cubeVariable, (await cube.GetVariableAsync(CubeVariable, Token)).Value);
            Assert.Equal(generation,   (await year.GetGenerationAsync(2, Token)).Name);

            // Nothing a user made is left behind: no configuration, no script of theirs and no copy of the cube.
            Assert.Empty(await application.GetConfigurationsAsync(Token));
            Assert.DoesNotContain(await ScriptNamesAsync(cube), name => name.StartsWith("lp_own", StringComparison.Ordinal));
            Assert.Equal(new[] { CopyName, "Placeholder" }, (await application.GetCubesAsync(Token)).Select(item => item.Name).Order(StringComparer.Ordinal));
        }

        /// <summary>
        /// Returns the names of the calc scripts of the cube, in order.
        /// </summary>
        /// <param name="cube">The cube.</param>
        private static async Task<string[]> ScriptNamesAsync( IEssCube cube ) =>
            (await cube.GetScriptsAsync<IEssCalcScript>(cancellationToken: Token)).Select(item => item.Name).Order(StringComparer.Ordinal).ToArray();

        /// <summary>
        /// Returns the application of the test and its cube, as the given server, signed in as a user, gets them.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task<(IEssApplication Application, IEssCube Cube)> OpenAsync( IEssServer server )
        {
            var application = await server.GetApplicationAsync(ApplicationName, Token);

            return (application, await application.GetCubeAsync(CopyName, Token));
        }

        /// <summary>
        /// Returns a server that is signed in as the given user, once the server lets the user in. The server's directory service fails for
        /// a minute or so now and then after a burst of user requests, and answers a user it does not know yet with HTTP 403, so the user is
        /// let read the application, which every role of the test may, until the server answers. A refusal of a right is HTTP 400, and is
        /// not waited out.
        /// </summary>
        /// <param name="id">The user's ID.</param>
        private async Task<IEssServer> SignedInAsync( string id )
        {
            for ( var attempt = 1; ; attempt++ )
            {
                try
                {
                    var server = SignedInAs(id);

                    await server.GetApplicationAsync(ApplicationName, Token);

                    return server;
                }
                catch when ( attempt < 12 )
                {
                    await Task.Delay(TimeSpan.FromSeconds(10), Token);
                }
            }
        }

        /// <summary>
        /// Returns a server that is signed in as the given user, who is a user of the server and has no other role than the application gives.
        /// </summary>
        /// <param name="id">The user's ID.</param>
        private IEssServer SignedInAs( string id ) =>
            GetEssServer(new IntegrationTestSettingsConnection() { Server = GetEssConnection().Server, Username = id, Password = Password, Role = EssServerRole.User });

        /// <summary>
        /// Copies Sample.Basic into a new application and returns the copy. The application's own cube, Placeholder, has an empty
        /// outline. Sample.Basic is only read.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task<IEssCube> CreateCopyOfSampleBasicAsync( IEssServer server )
        {
            var application = await server.CreateApplicationAsync(ApplicationName, @"Placeholder", cancellationToken: Token);
            var sample      = await server.GetApplicationAsync(@"Sample", Token).GetCubeAsync(@"Basic", Token);

            await sample.CopyAsync(CopyName, ApplicationName, Token);

            return await application.GetCubeAsync(CopyName, Token);
        }

        /// <summary>
        /// Deletes the application and the users of this test, if the server has them, which it does when a failed run left them. The
        /// users are deleted by their IDs, as a search does not find one that a failed request left half made. The server's directory
        /// service fails for a minute or so now and then after a burst of user requests, so a deletion that fails is tried again after
        /// a pause, and one that still fails fails the test, so that it is noticed.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task CleanUpAsync( IEssServer server )
        {
            for ( var attempt = 1; ; attempt++ )
            {
                try
                {
                    if ( (await server.GetApplicationsAsync(CancellationToken.None)).FirstOrDefault(candidate => candidate.Name == ApplicationName) is { } application )
                        await application.DeleteAsync(CancellationToken.None);

                    // A user the server does not have is not one to delete, and a user it could not delete is a failure, which is tried again.
                    foreach ( var result in await server.DeleteUsersAsync(Users, CancellationToken.None) )
                    {
                        if ( !result.Succeeded && result.Message?.Contains("does not exist", StringComparison.OrdinalIgnoreCase) is not true )
                            throw new InvalidOperationException($"The user {result.Id} was not deleted: {result.Message}");
                    }

                    // The server's list of applications is empty while its directory service fails, so the application is looked for again, to
                    // be sure that it is gone.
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

        #endregion
    }
}
