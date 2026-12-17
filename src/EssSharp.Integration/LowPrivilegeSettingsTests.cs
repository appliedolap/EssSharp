using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Integration.Setup;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// What users who are not administrators can and cannot do with the settings and statistics of a cube and of an application. The
    /// server decides what a user may do, so a member that the server refuses must throw with the server's message and leave what it
    /// holds as it was, and one that the server allows must do what it does for an administrator. The test works on a copy of
    /// Sample.Basic in an application it creates itself, with a user for each of the roles db_access, db_manager and app_manager, and
    /// deletes the application and the users at the end (and at the start, should a failed run have left them), so nothing the server
    /// holds is changed.
    /// </summary>
    [Collection(nameof(UpdateSettingsTests)), Trait("type", "execute")]
    public class LowPrivilegeSettingsTests : IntegrationTestBase
    {
        private readonly ITestOutputHelper _output;

        /// <summary />
        /// <param name="output" />
        public LowPrivilegeSettingsTests( ITestOutputHelper output ) : base(output) => _output = output;

        private const string ApplicationName = @"esssharp_lps_a";
        private const string CopyName        = @"BasicCopy";
        private const string Password        = @"Passw0rd!2026";

        private const string Reader      = @"esssharp_lps_access";
        private const string CubeManager = @"esssharp_lps_dbmgr";
        private const string AppManager  = @"esssharp_lps_appmgr";

        private static readonly string[] Users = { Reader, CubeManager, AppManager };

        private static readonly string[] RefusalWords = { "not permitted", "not authorized", "not allowed", "insufficient privilege", "sufficient access", "correct access", "not the database creator" };

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact(DisplayName = @"LowPrivilegeSettingsTests - 01 - Essbase_UsersWhoAreNotAdministrators_AreRefusedChangingTheSettingsTheirRoleDoesNotAllow_AndAreAllowedWhatItDoes"), Priority(01)]
        public async Task Essbase_UsersWhoAreNotAdministrators_AreRefusedChangingTheSettingsTheirRoleDoesNotAllow_AndAreAllowedWhatItDoes()
        {
            var admin = GetEssServer();

            Assert.SkipUnless(await admin.SupportsAsync(EssFeature.UserGroupManagement, Token), "The server does not manage users and groups, so there are no users to give a role.");

            Exception failure = null;

            try
            {
                await CleanUpAsync(admin);

                var cube = await CreateCopyOfSampleBasicAsync(admin);

                foreach ( var id in Users )
                    await admin.CreateUserAsync(new EssUserCreationOptions(id, Password, EssServerRole.User), Token);

                await cube.Application.CreatePermissionsAsync(Reader,      EssApplicationRole.db_access, cancellationToken: Token);
                await cube.Application.CreatePermissionsAsync(CubeManager, EssApplicationRole.db_manager, cancellationToken: Token);
                await cube.Application.CreatePermissionsAsync(AppManager,  EssApplicationRole.app_manager, cancellationToken: Token);

                await AssertReaderAsync(await SignedInAsync(Reader));
                await AssertCubeManagerAsync(await SignedInAsync(CubeManager));
                await AssertApplicationManagerAsync(await SignedInAsync(AppManager));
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
        /// A user who may read: the settings and statistics they read, and the changes they are refused, with what the server holds left
        /// as it was.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertReaderAsync( IEssServer server )
        {
            var (application, cube) = await OpenAsync(server);

            // The settings and statistics of the cube and the application are read by a user who may only read the cube, the application's
            // security settings included.
            Assert.NotNull((await cube.GetSettingsAsync(Token)).Caches);
            Assert.NotNull((await cube.GetStatisticsAsync(Token)).General);
            Assert.NotNull(await application.GetSecuritySettingsAsync(Token));
            Assert.NotNull(await application.GetStatisticsAsync(Token));

            await RefusedAsync(Reader, "update the settings of the cube", () => cube.UpdateSettingsAsync(Describe("Reader"), Token));
            await RefusedAsync(Reader, "update the settings of the application", () => application.UpdateSettingsAsync(Describe("Reader"), Token));

            // What the user holds is what the server holds, which the refusals did not change.
            Assert.NotEqual("Reader", (await cube.GetSettingsAsync(Token)).General.Description);
            Assert.NotEqual("Reader", (await application.GetSettingsAsync(Token)).General.Description);

            // An update of the outline is not refused: the server answers it as if it had been made, and does not make it, so nothing but a read tells.
            Assert.False((await cube.GetOutlineSettingsAsync(Token)).CaseSensitiveMembers);

            await cube.UpdateOutlineSettingsAsync(new[] { new KeyValuePair<string, object>("/general/caseSensitiveMembers", true) }, Token);

            Assert.False((await cube.GetOutlineSettingsAsync(Token)).CaseSensitiveMembers);
        }

        /// <summary>
        /// A database manager: the settings of the cube are theirs, and the settings of the application are not.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertCubeManagerAsync( IEssServer server )
        {
            var (application, cube) = await OpenAsync(server);

            // The settings of the cube are theirs.
            await cube.UpdateSettingsAsync(Describe("Cube manager"), Token);
            Assert.Equal("Cube manager", (await cube.GetSettingsAsync(Token)).General.Description);

            // The settings of the application are not.
            await RefusedAsync(CubeManager, "update the settings of the application", () => application.UpdateSettingsAsync(Describe("Cube manager"), Token));

            Assert.NotEqual("Cube manager", (await application.GetSettingsAsync(Token)).General.Description);
        }

        /// <summary>
        /// An application manager: the settings of the application are theirs.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertApplicationManagerAsync( IEssServer server )
        {
            var (application, cube) = await OpenAsync(server);

            // The settings of the application are theirs.
            await application.UpdateSettingsAsync(Describe("Application manager"), Token);
            Assert.Equal("Application manager", (await application.GetSettingsAsync(Token)).General.Description);
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Gives the change of the description of a cube or an application that the user makes.
        /// </summary>
        /// <param name="description">The description.</param>
        private static IEnumerable<KeyValuePair<string, object>> Describe( string description ) =>
            new[] { new KeyValuePair<string, object>("/general/description", description) };

        /// <summary>
        /// Asserts that the given action is refused by the server: the member throws, and its message has the server's refusal after it,
        /// which is HTTP 400 for every refusal of a right, and says that the user is not permitted, authorized or allowed.
        /// </summary>
        /// <param name="user">The user, for the output.</param>
        /// <param name="what">What the user did, for the output.</param>
        /// <param name="action">The action.</param>
        /// <param name="words">The words the refusal has one of, or null for those of a role's refusals.</param>
        private async Task<Exception> RefusedAsync( string user, string what, Func<Task> action, string[] words = null )
        {
            // The library wraps what the server answers as an Exception of its own, so an argument or null reference is not a refusal.
            var exception = await Assert.ThrowsAsync<Exception>(action);

            _output.WriteLine($"{user} cannot {what}: {exception.Message}");

            Assert.StartsWith("Unable to ", exception.Message);
            Assert.Contains("(BadRequest)", exception.Message);
            Assert.Contains(words ?? RefusalWords, word => exception.Message.Contains(word, StringComparison.OrdinalIgnoreCase));
            Assert.NotNull(exception.InnerException);

            return exception;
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
