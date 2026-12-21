using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Integration.Setup;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// What users who are not administrators can and cannot do with the grid layouts that are saved in a cube. The server decides what a user may do, so a member that the
    /// server refuses must throw with the server's message and leave what it holds as it was, and one that the server allows must do what it does for an administrator. The
    /// test works on a copy of Sample.Basic in an application it creates itself, with a user for each of the roles db_access, db_manager and app_manager, and deletes the
    /// application and the users at the end (and at the start, should a failed run have left them), so nothing the server holds is changed.
    /// </summary>
    [Collection(nameof(SavedLayoutTests)), Trait("type", "execute")]
    public class LowPrivilegeSavedLayoutsTests : IntegrationTestBase
    {
        private readonly ITestOutputHelper _output;

        /// <summary />
        /// <param name="output" />
        public LowPrivilegeSavedLayoutsTests( ITestOutputHelper output ) : base(output) => _output = output;

        private const string ApplicationName = @"esssharp_lpsl_a";
        private const string CopyName        = @"BasicCopy";
        private const string Password        = @"Passw0rd!2026";

        private const string AdminLayout      = @"esssharp_lpsl_admin";
        private const string DisposableLayout = @"esssharp_lpsl_disposable";
        private const string OwnLayout        = @"esssharp_lpsl_own";

        private const string Reader      = @"esssharp_lpsl_access";
        private const string CubeManager = @"esssharp_lpsl_dbmgr";
        private const string AppManager  = @"esssharp_lpsl_appmgr";

        private static readonly string[] Users = { Reader, CubeManager, AppManager };

        private static readonly string[] RefusalWords = { "does not have permission", "not permitted", "not authorized", "not allowed", "insufficient privilege", "sufficient access" };

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        /// <summary>
        /// The user who runs the tests, as the layouts of the administrator have it for their user.
        /// </summary>
        private string AdminName => GetEssConnection().Username;

        [Fact(DisplayName = @"LowPrivilegeSavedLayoutsTests - 01 - Essbase_UsersWhoAreNotAdministrators_AreRefusedWhatTheirRoleDoesNotAllowOfTheSavedLayouts_AndAreAllowedWhatItDoes"), Priority(01)]
        public async Task Essbase_UsersWhoAreNotAdministrators_AreRefusedWhatTheirRoleDoesNotAllowOfTheSavedLayouts_AndAreAllowedWhatItDoes()
        {
            var admin = GetEssServer();

            Assert.SkipUnless(await admin.SupportsAsync(EssFeature.UserGroupManagement, Token), "The server does not manage users and groups, so there are no users to give a role.");

            Exception failure = null;

            try
            {
                await CleanUpAsync(admin);

                var cube = await CreateCopyOfSampleBasicAsync(admin);

                // What the users are refused or allowed is of this, which an administrator made, and marked as the default of the administrator and of the cube.
                var layout = await cube.CreateSavedLayoutAsync(AdminLayout, await cube.GetDefaultGridAsync(cancellationToken: Token), new EssSavedLayoutOptions { Description = "Made by the administrator" }, Token);

                await layout.MarkAsUserDefaultAsync(Token);
                await layout.MarkAsDatabaseDefaultAsync(Token);

                foreach ( var id in Users )
                    await admin.CreateUserAsync(new EssUserCreationOptions(id, Password, EssServerRole.User), Token);

                await cube.Application.CreatePermissionsAsync(Reader,      EssApplicationRole.db_access,   cancellationToken: Token);
                await cube.Application.CreatePermissionsAsync(CubeManager, EssApplicationRole.db_manager,  cancellationToken: Token);
                await cube.Application.CreatePermissionsAsync(AppManager,  EssApplicationRole.app_manager, cancellationToken: Token);

                // After each user, the layouts that the administrator holds are the one that the administrator made, as it was made, with its marks.
                await AssertReaderAsync(await SignedInAsync(Reader));
                await AssertHoldsAsync(cube);

                foreach ( var manager in new[] { CubeManager, AppManager } )
                {
                    await cube.CreateSavedLayoutAsync(DisposableLayout, await cube.GetDefaultGridAsync(cancellationToken: Token), new EssSavedLayoutOptions { Description = "Made by the administrator for the user to change" }, Token);

                    await AssertManagesLayoutsAsync(await SignedInAsync(manager), manager, cube);

                    // The cube has one default layout, whoever's it is, so the manager's mark of it took the mark from the administrator's layout, and the administrator takes it back.
                    Assert.False((await cube.GetSavedLayoutAsync(AdminLayout, cancellationToken: Token)).IsDatabaseDefault);

                    await layout.MarkAsDatabaseDefaultAsync(Token);
                    await AssertHoldsAsync(cube);
                }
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
        /// A user who may read: the layouts of the cube that are theirs are theirs to save, list, get, run, change and delete, and those of other users are neither theirs to
        /// see nor to get, and no layout is theirs to mark as a default, though the documentation of the REST API says that this role may.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertReaderAsync( IEssServer server )
        {
            var (_, cube) = await OpenAsync(server);

            // The layout of the administrator is not listed for the user, who lists their own layouts only, and is not got for the administrator.
            Assert.Empty(await cube.GetSavedLayoutsAsync(cancellationToken: Token));

            await RefusedAsync(Reader, "get a layout of the administrator", () => cube.GetSavedLayoutAsync(AdminLayout, AdminName, Token));

            var own = await cube.CreateSavedLayoutAsync(OwnLayout, await cube.GetDefaultGridAsync(cancellationToken: Token), new EssSavedLayoutOptions { Description = $"Made by {Reader}" }, Token);

            Assert.Equal(Reader, own.User, ignoreCase: true);
            Assert.Equal(new[] { OwnLayout }, (await cube.GetSavedLayoutsAsync(cancellationToken: Token)).Select(layout => layout.Name));
            Assert.Equal($"Made by {Reader}", (await cube.GetSavedLayoutAsync(OwnLayout, cancellationToken: Token)).Description);
            Assert.NotEmpty((await own.GetGridAsync(Token)).Slice.Data.Ranges);

            await own.UpdateAsync(await cube.GetDefaultGridAsync(cancellationToken: Token), new EssSavedLayoutOptions { Description = $"Changed by {Reader}" }, Token);

            Assert.Equal($"Changed by {Reader}", (await cube.GetSavedLayoutAsync(OwnLayout, cancellationToken: Token)).Description);

            await RefusedAsync(Reader, "mark a layout as the default of its user", () => own.MarkAsUserDefaultAsync(Token));
            await RefusedAsync(Reader, "mark a layout as the default of the cube", () => own.MarkAsDatabaseDefaultAsync(Token));

            // The layout that the user holds is as it was.
            Assert.False(own.IsUserDefault);
            Assert.False(own.IsDatabaseDefault);

            await own.DeleteAsync(Token);

            Assert.Empty(await cube.GetSavedLayoutsAsync(cancellationToken: Token));
        }

        /// <summary>
        /// A database manager or an application manager: the layouts of the cube are theirs, those of other users as their own. They list, get and run the one of the
        /// administrator, save, change, mark, run and delete one of their own, and change and delete one that the administrator made for the purpose, which the library does
        /// not let them mark, as the server marks the layout of the user who asks.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        /// <param name="user">The user's ID, for the descriptions.</param>
        /// <param name="adminCube">The cube, as the administrator gets it.</param>
        private async Task AssertManagesLayoutsAsync( IEssServer server, string user, IEssCube adminCube )
        {
            var (_, cube) = await OpenAsync(server);

            Assert.Equal(new[] { AdminLayout, DisposableLayout }, (await cube.GetSavedLayoutsAsync(cancellationToken: Token)).Select(layout => layout.Name).Order(StringComparer.Ordinal));

            var theirs = await cube.GetSavedLayoutAsync(AdminLayout, AdminName, Token);

            Assert.Equal("Made by the administrator", theirs.Description);
            Assert.NotEmpty((await theirs.GetGridAsync(Token)).Slice.Data.Ranges);

            Assert.Equal($"{AdminLayout}:UD, {DisposableLayout}:", await MarksAsync(adminCube));

            // A layout of their own is saved, marked, run, changed and deleted. The default of a user is the user's, so the administrator's layout stays the default of the administrator,
            // and the default of the cube is one for the whole cube, so the administrator's layout is not the default of the cube once theirs is, which a change of theirs does not give back.
            var own = await cube.CreateSavedLayoutAsync(OwnLayout, await cube.GetDefaultGridAsync(cancellationToken: Token), new EssSavedLayoutOptions { Description = $"Made by {user}" }, Token);

            await own.MarkAsUserDefaultAsync(Token);
            await own.MarkAsDatabaseDefaultAsync(Token);

            Assert.Equal($"{AdminLayout}:U, {DisposableLayout}:, {OwnLayout}:UD", await MarksAsync(adminCube));
            Assert.NotEmpty((await own.GetGridAsync(Token)).Slice.Data.Ranges);

            await own.UpdateAsync(await cube.GetDefaultGridAsync(cancellationToken: Token), new EssSavedLayoutOptions { Description = $"Changed by {user}" }, Token);

            Assert.Equal($"{AdminLayout}:U, {DisposableLayout}:, {OwnLayout}:", await MarksAsync(adminCube));

            await own.DeleteAsync(Token);

            // A layout of another user is theirs to change and to delete, with the user's name, and not to mark.
            var disposable = await cube.GetSavedLayoutAsync(DisposableLayout, AdminName, Token);

            await disposable.UpdateAsync(await cube.GetDefaultGridAsync(cancellationToken: Token), new EssSavedLayoutOptions { Description = $"Changed by {user}" }, Token);

            Assert.Equal($"Changed by {user}", (await adminCube.GetSavedLayoutAsync(DisposableLayout, cancellationToken: Token)).Description);

            await Assert.ThrowsAsync<InvalidOperationException>(() => disposable.MarkAsUserDefaultAsync(Token));
            await Assert.ThrowsAsync<InvalidOperationException>(() => disposable.MarkAsDatabaseDefaultAsync(Token));
            await disposable.DeleteAsync(Token);

            Assert.Equal(new[] { AdminLayout }, (await adminCube.GetSavedLayoutsAsync(cancellationToken: Token)).Select(layout => layout.Name));
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Asserts that the cube has the layout that the administrator made, as the administrator reads it, marked as it was, and no other.
        /// </summary>
        /// <param name="cube">The cube, as the administrator gets it.</param>
        private static async Task AssertHoldsAsync( IEssCube cube )
        {
            var layouts = await cube.GetSavedLayoutsAsync(getDetails: true, Token);

            Assert.Equal(new[] { AdminLayout }, layouts.Select(item => item.Name));
            Assert.Equal("Made by the administrator", layouts[0].Description);
            Assert.True(layouts[0].IsUserDefault);
            Assert.True(layouts[0].IsDatabaseDefault);
            Assert.Equal(5, layouts[0].Dimensions.Count);
        }

        /// <summary>
        /// Returns the marks of the layouts of the cube as a line, by the names of the layouts, with a U for the default of its user and a D for the default of the cube after
        /// each name, as the server lists them.
        /// </summary>
        /// <param name="cube">The cube.</param>
        private static async Task<string> MarksAsync( IEssCube cube ) =>
            string.Join(", ", (await cube.GetSavedLayoutsAsync(cancellationToken: Token)).OrderBy(layout => layout.Name, StringComparer.Ordinal)
                .Select(layout => $"{layout.Name}:{(layout.IsUserDefault ? "U" : string.Empty)}{(layout.IsDatabaseDefault ? "D" : string.Empty)}"));

        /// <summary>
        /// Asserts that the given action is refused by the server: the member throws, and its message has the server's refusal after it, which is HTTP 400 for every refusal of
        /// a right, and says that the user does not have permission.
        /// </summary>
        /// <param name="user">The user, for the output.</param>
        /// <param name="what">What the user did, for the output.</param>
        /// <param name="action">The action.</param>
        private async Task RefusedAsync( string user, string what, Func<Task> action )
        {
            // The library wraps what the server answers as an Exception of its own, so an argument or null reference is not a refusal.
            var exception = await Assert.ThrowsAsync<Exception>(action);

            _output.WriteLine($"{user} cannot {what}: {exception.Message}");

            Assert.StartsWith("Unable to ", exception.Message);
            Assert.Contains("(BadRequest)", exception.Message);
            Assert.Contains(RefusalWords, word => exception.Message.Contains(word, StringComparison.OrdinalIgnoreCase));
            Assert.NotNull(exception.InnerException);
        }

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
        /// Returns a server that is signed in as the given user, once the server lets the user in. The server's directory service fails for a minute or so now and then after a
        /// burst of user requests, and answers a user it does not know yet with HTTP 403, so the user is let read the application, which every role of the test may, until the
        /// server answers. A refusal of a right is HTTP 400, and is not waited out.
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
        /// Copies Sample.Basic into a new application and returns the copy. The application's own cube, Placeholder, has an empty outline. Sample.Basic is only read.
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
        /// Deletes the application and the users of this test, if the server has them, which it does when a failed run left them. The users are deleted by their IDs, as a
        /// search does not find one that a failed request left half made. The server's directory service fails for a minute or so now and then after a burst of user
        /// requests, so a deletion that fails is tried again after a pause, and one that still fails fails the test, so that it is noticed.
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

                    // The server's list of applications is empty while its directory service fails, so the application is looked for again, to be sure that it is gone.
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
