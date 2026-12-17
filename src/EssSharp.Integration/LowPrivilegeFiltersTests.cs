using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Integration.Setup;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// What users who are not administrators can and cannot do with the filters of a cube. The server decides what a user may do, so a
    /// member that the server refuses must throw with the server's message and leave what it holds as it was, and one that the server
    /// allows must do what it does for an administrator. The test works on a copy of Sample.Basic in an application it creates itself,
    /// with a user for each of the roles db_access, db_manager and app_manager, and deletes the application and the users at the end (and
    /// at the start, should a failed run have left them), so nothing the server holds is changed.
    /// </summary>
    [Collection(nameof(FilterTests)), Trait("type", "execute")]
    public class LowPrivilegeFiltersTests : IntegrationTestBase
    {
        private readonly ITestOutputHelper _output;

        /// <summary />
        /// <param name="output" />
        public LowPrivilegeFiltersTests( ITestOutputHelper output ) : base(output) => _output = output;

        private const string ApplicationName = @"esssharp_lpf_a";
        private const string CopyName        = @"BasicCopy";
        private const string Password        = @"Passw0rd!2026";

        private const string FilterName       = @"esssharp_lpf_f";
        private const string HiddenFilterName = @"esssharp_lpf_hidden_f";
        private const string OwnFilterName    = @"esssharp_lpf_own_f";

        private const string Reader      = @"esssharp_lpf_access";
        private const string CubeManager = @"esssharp_lpf_dbmgr";
        private const string AppManager  = @"esssharp_lpf_appmgr";

        private static readonly string[] Users = { Reader, CubeManager, AppManager };

        // The rows of the administrator's filter, and rows that a user makes a filter of or changes it to.
        private static readonly EssFilterRow[] FilterRows = { new EssFilterRow(EssFilterAccess.Read, "East") };
        private static readonly EssFilterRow[] OtherRows  = { new EssFilterRow(EssFilterAccess.Write, "West") };

        private static readonly string[] RefusalWords = { "not permitted", "not authorized", "not allowed", "insufficient privilege", "sufficient access", "correct access", "not the database creator" };

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact(DisplayName = @"LowPrivilegeFiltersTests - 01 - Essbase_UsersWhoAreNotAdministrators_AreRefusedWhatTheirRoleDoesNotAllowOfTheFilters_AndAreAllowedWhatItDoes"), Priority(01)]
        public async Task Essbase_UsersWhoAreNotAdministrators_AreRefusedWhatTheirRoleDoesNotAllowOfTheFilters_AndAreAllowedWhatItDoes()
        {
            var admin = GetEssServer();

            Assert.SkipUnless(await admin.SupportsAsync(EssFeature.UserGroupManagement, Token), "The server does not manage users and groups, so there are no users to give a role.");

            Exception failure = null;

            try
            {
                await CleanUpAsync(admin);

                var cube = await CreateCopyOfSampleBasicAsync(admin);

                // What the users are refused or allowed is of these, which an administrator made.
                await cube.CreateFilterAsync(FilterName, FilterRows, Token);
                await cube.CreateFilterAsync(HiddenFilterName, FilterRows, Token);

                foreach ( var id in Users )
                    await admin.CreateUserAsync(new EssUserCreationOptions(id, Password, EssServerRole.User), Token);

                await cube.Application.CreatePermissionsAsync(Reader,      EssApplicationRole.db_access, cancellationToken: Token);
                await cube.Application.CreatePermissionsAsync(CubeManager, EssApplicationRole.db_manager, cancellationToken: Token);
                await cube.Application.CreatePermissionsAsync(AppManager,  EssApplicationRole.app_manager, cancellationToken: Token);

                // The reader is given one of the two filters, which is the one a reader reads.
                await (await cube.GetFilterAsync(FilterName, Token)).CreatePermissionAsync(Reader, cancellationToken: Token);

                // After each user, what the administrator's server holds is what the user was allowed to change and nothing else.
                await AssertReaderAsync(await SignedInAsync(Reader));
                await AssertServerHoldsAsync(admin);
                await AssertCubeManagerAsync(await SignedInAsync(CubeManager));
                await AssertServerHoldsAsync(admin);
                await AssertApplicationManagerAsync(await SignedInAsync(AppManager));
                await AssertServerHoldsAsync(admin);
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
        /// A user who may read: the filter that they are given is theirs to read, rows included, but not who else it is given to, and no
        /// change to it is theirs: not its rows, its name, a copy of it, who it is given to, or a check of rows for a filter. A permission on
        /// a filter is removed with the object that <see cref="IEssFilter.GetPermissions"/> or a creation of one gives, which a reader is
        /// refused, so there is no removal for the reader to be refused.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertReaderAsync( IEssServer server )
        {
            var (application, cube) = await OpenAsync(server);

            // The filters that are given to a user who may only read the cube are theirs to read, rows included, but not who else they are
            // given to, and no change to them is theirs. The server does not have the other filters for them, and does not list them.
            var filter = await cube.GetFilterAsync(FilterName, Token);

            Assert.Equal(new[] { FilterName }, (await cube.GetFiltersAsync(Token)).Select(item => item.Name));
            Assert.Contains("does not exist", (await Assert.ThrowsAsync<Exception>(() => cube.GetFilterAsync(HiddenFilterName, Token))).Message);
            Assert.Equal(new[] { "Read|East" }, (await filter.GetRowsAsync(Token)).Select(row => $"{row.Access}|{row.MemberSpecification}"));

            await RefusedAsync(Reader, "get the permissions on a filter", () => filter.GetPermissionsAsync(Token));
            await RefusedAsync(Reader, "create a filter", () => cube.CreateFilterAsync(OwnFilterName, FilterRows, Token));
            await RefusedAsync(Reader, "edit a filter", () => filter.EditAsync(OtherRows, Token));
            await RefusedAsync(Reader, "give a filter to themselves", () => filter.CreatePermissionAsync(Reader, cancellationToken: Token));
            await RefusedAsync(Reader, "delete a filter", () => filter.DeleteAsync(Token));
            await RefusedAsync(Reader, "copy a filter", () => filter.CopyAsync(OwnFilterName, Token));
            await RefusedAsync(Reader, "rename a filter", () => filter.RenameAsync(OwnFilterName, Token));
            await RefusedAsync(Reader, "replace the permissions on a filter", () => filter.ReplacePermissionsAsync(new[] { Reader }, cancellationToken: Token));
            await RefusedAsync(Reader, "check a filter", () => cube.ValidateFilterAsync(OwnFilterName, FilterRows, Token));
        }

        /// <summary>
        /// A database manager: the filters of the cube are theirs.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertCubeManagerAsync( IEssServer server )
        {
            var (application, cube) = await OpenAsync(server);

            // A filter of their own, which they give to the reader, rename and delete.
            var own = await cube.CreateFilterAsync(OwnFilterName, FilterRows, Token);

            await own.CreatePermissionAsync(Reader, cancellationToken: Token);

            Assert.Equal(new[] { Reader }, (await own.GetPermissionsAsync(Token)).Select(item => item.Name));

            await own.RenameAsync(OwnFilterName + "_two", Token);
            await own.DeleteAsync(Token);
        }

        /// <summary>
        /// An application manager: the filters of the cube are theirs, though the role of an application manager is not one that a filter
        /// is given to.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertApplicationManagerAsync( IEssServer server )
        {
            var (application, cube) = await OpenAsync(server);

            // The filters of the cube are theirs as well, though the role of an application manager is not one that a filter is given to.
            var own = await cube.CreateFilterAsync(OwnFilterName, FilterRows, Token);

            await RefusedAsync(AppManager, "give a filter to themselves", () => own.CreatePermissionAsync(AppManager, cancellationToken: Token));
            await own.DeleteAsync(Token);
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
        /// Asserts that the filters the administrator made are as they were made, the one that was given to the reader is theirs alone,
        /// and no filter of a user is left behind, as read by the administrator.
        /// </summary>
        /// <param name="admin">The server, signed in as an administrator.</param>
        private static async Task AssertServerHoldsAsync( IEssServer admin )
        {
            var (application, cube) = await OpenAsync(admin);

            var filter = await cube.GetFilterAsync(FilterName, Token);

            Assert.Equal(new[] { FilterName, HiddenFilterName }.Order(StringComparer.Ordinal), (await cube.GetFiltersAsync(Token)).Select(item => item.Name).Order(StringComparer.Ordinal));
            Assert.Equal(new[] { "Read|East" }, (await filter.GetRowsAsync(Token)).Select(row => $"{row.Access}|{row.MemberSpecification}"));
            Assert.Equal(new[] { Reader }, (await filter.GetPermissionsAsync(Token)).Select(item => item.Name));
            Assert.Empty(await (await cube.GetFilterAsync(HiddenFilterName, Token)).GetPermissionsAsync(Token));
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
