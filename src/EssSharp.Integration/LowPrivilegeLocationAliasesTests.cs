using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Integration.Setup;
using EssSharp.Model;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// What users who are not administrators can and cannot do with the location aliases of a cube. The server decides what a user may
    /// do, so a member that the server refuses must throw with the server's message and leave what it holds as it was, and one that the
    /// server allows must do what it does for an administrator. The test works on a copy of Sample.Basic in an application it creates
    /// itself, with a user for each of the roles db_access, db_manager and app_manager, and deletes the application and the users at the end
    /// (and at the start, should a failed run have left them), so nothing the server holds is changed.
    /// </summary>
    [Collection(nameof(LocationAliasTests)), Trait("type", "execute")]
    public class LowPrivilegeLocationAliasesTests : IntegrationTestBase
    {
        private readonly ITestOutputHelper _output;

        /// <summary />
        /// <param name="output" />
        public LowPrivilegeLocationAliasesTests( ITestOutputHelper output ) : base(output) => _output = output;

        private const string ApplicationName = @"esssharp_lpl_a";
        private const string CopyName        = @"BasicCopy";
        private const string Password        = @"Passw0rd!2026";

        private const string AliasName    = @"esssharp_lpl_la";
        private const string OwnAliasName = @"esssharp_lpl_own_la";

        private const string Reader      = @"esssharp_lpl_access";
        private const string CubeManager = @"esssharp_lpl_dbmgr";
        private const string AppManager  = @"esssharp_lpl_appmgr";

        private static readonly string[] Users = { Reader, CubeManager, AppManager };

        private static readonly string[] RefusalWords = { "not permitted", "not authorized", "not allowed", "insufficient privilege", "sufficient access", "correct access", "not the database creator" };

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact(DisplayName = @"LowPrivilegeLocationAliasesTests - 01 - Essbase_UsersWhoAreNotAdministrators_AreRefusedWhatTheirRoleDoesNotAllowOfTheLocationAliases_AndAreAllowedWhatItDoes"), Priority(01)]
        public async Task Essbase_UsersWhoAreNotAdministrators_AreRefusedWhatTheirRoleDoesNotAllowOfTheLocationAliases_AndAreAllowedWhatItDoes()
        {
            var admin = GetEssServer();

            Assert.SkipUnless(await admin.SupportsAsync(EssFeature.UserGroupManagement, Token), "The server does not manage users and groups, so there are no users to give a role.");

            Exception failure = null;

            try
            {
                await CleanUpAsync(admin);

                var cube = await CreateCopyOfSampleBasicAsync(admin);

                // What the users are refused or allowed is of this, which an administrator made.
                await cube.CreateLocationAliasAsync(AliasName, ApplicationName, CopyName, cancellationToken: Token);

                foreach ( var id in Users )
                    await admin.CreateUserAsync(new EssUserCreationOptions(id, Password, EssServerRole.User), Token);

                await cube.Application.CreatePermissionsAsync(Reader,      EssApplicationRole.db_access, cancellationToken: Token);
                await cube.Application.CreatePermissionsAsync(CubeManager, EssApplicationRole.db_manager, cancellationToken: Token);
                await cube.Application.CreatePermissionsAsync(AppManager,  EssApplicationRole.app_manager, cancellationToken: Token);

                // After each user, the aliases that the administrator holds are the one that the administrator made and nothing else.
                await AssertReaderAsync(await SignedInAsync(Reader));
                await AssertHoldsAsync(cube);
                await AssertCubeManagerAsync(await SignedInAsync(CubeManager));
                await AssertHoldsAsync(cube);
                await AssertApplicationManagerAsync(await SignedInAsync(AppManager));
                await AssertHoldsAsync(cube);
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
        /// A user who may read: the location aliases of the cube are not theirs to read or make.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertReaderAsync( IEssServer server )
        {
            var (application, cube) = await OpenAsync(server);

            // The location aliases of the cube are not theirs to read or make: the server refuses a user who may only read the cube, for the listing and the one alias alike.
            await RefusedAsync(Reader, "list the location aliases", () => cube.GetLocationAliasesAsync(cancellationToken: Token));
            await RefusedAsync(Reader, "get a location alias", () => cube.GetLocationAliasAsync(AliasName, Token));
            await RefusedAsync(Reader, "create a location alias", () => cube.CreateLocationAliasAsync(OwnAliasName, ApplicationName, CopyName, cancellationToken: Token));

            // A user who is refused to get an alias is given none to delete or to point elsewhere, so the requests are made as the generated API makes them: the server refuses these
            // as well, and the alias is as it was.
            var delete = await Assert.ThrowsAnyAsync<Exception>(() => ApiAs(Reader).LocationAliasesDeleteAsync(ApplicationName, CopyName, AliasName, 0, Token));
            var point  = await Assert.ThrowsAnyAsync<Exception>(() => ApiAs(Reader).LocationAliasesUpdateAsync(ApplicationName, CopyName, AliasName, new LocationAliasBean(applicationName: ApplicationName, databaseName: "Elsewhere"), 0, Token));

            foreach ( var exception in new[] { delete, point } )
            {
                _output.WriteLine($"{Reader} cannot delete or point a location alias: {exception.Message}");

                Assert.Contains("(BadRequest)", exception.Message);
                Assert.Contains(RefusalWords, word => exception.Message.Contains(word, StringComparison.OrdinalIgnoreCase));
            }
        }

        /// <summary>
        /// A database manager: the location aliases of the cube are theirs.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private Task AssertCubeManagerAsync( IEssServer server ) => AssertManagesAliasesAsync(server);

        /// <summary>
        /// An application manager: the location aliases of the cube are theirs, as they are a database manager's.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private Task AssertApplicationManagerAsync( IEssServer server ) => AssertManagesAliasesAsync(server);

        /// <summary>
        /// Asserts what the roles that may use the location aliases of the cube do with them: they read the administrator's, and make, point at another cube and
        /// delete one of their own.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertManagesAliasesAsync( IEssServer server )
        {
            var (application, cube) = await OpenAsync(server);

            // The location aliases of the cube are theirs: they read the administrator's, and make, point at another cube and delete one of their own.
            Assert.Equal(new[] { AliasName }, (await cube.GetLocationAliasesAsync(cancellationToken: Token)).Select(item => item.Name));

            var alias = await cube.CreateLocationAliasAsync(OwnAliasName, ApplicationName, CopyName, cancellationToken: Token);

            await alias.UpdateAsync(ApplicationName, "Elsewhere", Token);

            Assert.Equal("Elsewhere", (await cube.GetLocationAliasAsync(OwnAliasName, Token)).TargetCubeName);

            await alias.DeleteAsync(Token);

            Assert.Equal(new[] { AliasName }, (await cube.GetLocationAliasesAsync(cancellationToken: Token)).Select(item => item.Name));
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Asserts that the cube has the alias that the administrator made, as the administrator reads it, and no other.
        /// </summary>
        /// <param name="cube">The cube, as the administrator gets it.</param>
        private static async Task AssertHoldsAsync( IEssCube cube )
        {
            var aliases = await cube.GetLocationAliasesAsync(cancellationToken: Token);

            Assert.Equal(new[] { AliasName }, aliases.Select(item => item.Name));
            Assert.Equal((ApplicationName, CopyName), (aliases[0].TargetApplicationName, aliases[0].TargetCubeName));
        }

        /// <summary>
        /// Returns the generated API of the location aliases, which is signed in as the given user.
        /// </summary>
        /// <param name="id">The user's ID.</param>
        private LocationAliasesApi ApiAs( string id )
        {
            var settings      = GetEssConnection();
            var configuration = new Configuration() { BasePath = $"{settings.Server?.TrimEnd('/')}/rest/v1", Username = id, Password = Password };
            var client        = new ApiClient(configuration.BasePath);

            return new LocationAliasesApi(client, client, configuration);
        }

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
