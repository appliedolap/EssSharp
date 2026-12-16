using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Integration.Setup;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// What users who are not administrators can and cannot do with the connections and datasources of the server and of an application.
    /// The server decides what a user may do, so a member that the server refuses must throw with the server's message and leave what it
    /// holds as it was, and one that the server allows must do what it does for an administrator. The test works on a copy of
    /// Sample.Basic in an application it creates itself, with a user for each of the roles db_access, db_manager and app_manager, and
    /// deletes the application, the connection and the users at the end (and at the start, should a failed run have left them), so
    /// nothing the server holds is changed.
    /// </summary>
    [Collection(nameof(ConnectionTests)), Trait("type", "execute")]
    public class LowPrivilegeConnectionsTests : IntegrationTestBase
    {
        private readonly ITestOutputHelper _output;

        /// <summary />
        /// <param name="output" />
        public LowPrivilegeConnectionsTests( ITestOutputHelper output ) : base(output) => _output = output;

        private const string ApplicationName = @"esssharp_lpc_a";
        private const string CopyName        = @"BasicCopy";
        private const string Password        = @"Passw0rd!2026";

        private const string ConnectionName = @"esssharp_lpc_c";
        private const string OwnConnection  = @"esssharp_lpc_own_c";
        private const string OwnDatasource  = @"esssharp_lpc_own_d";

        private const string Reader      = @"esssharp_lpc_access";
        private const string CubeManager = @"esssharp_lpc_dbmgr";
        private const string AppManager  = @"esssharp_lpc_appmgr";

        private static readonly string[] Users = { Reader, CubeManager, AppManager };

        // What the server says to a user who may not change a connection or a datasource: that they have not the privileges, or, to a user who may only read
        // the application, that the operation is not supported.
        private static readonly string[] ConnectionRefusalWords = { "sufficient privileges", "not supported" };

        private static readonly string[] RefusalWords = { "not permitted", "not authorized", "not allowed", "insufficient privilege", "sufficient access", "correct access", "not the database creator" };

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact(DisplayName = @"LowPrivilegeConnectionsTests - 01 - Essbase_UsersWhoAreNotAdministrators_AreRefusedWhatTheirRoleDoesNotAllowOfTheConnectionsAndDatasources_AndAreAllowedWhatItDoes"), Priority(01)]
        public async Task Essbase_UsersWhoAreNotAdministrators_AreRefusedWhatTheirRoleDoesNotAllowOfTheConnectionsAndDatasources_AndAreAllowedWhatItDoes()
        {
            var admin = GetEssServer();

            Assert.SkipUnless(await admin.SupportsAsync(EssFeature.UserGroupManagement, Token), "The server does not manage users and groups, so there are no users to give a role.");

            Exception failure = null;

            try
            {
                await CleanUpAsync(admin);

                var cube = await CreateCopyOfSampleBasicAsync(admin);

                // What the users are refused or allowed is of this, which an administrator made.
                await admin.CreateConnectionAsync(new EssDatasourceConnectionOptions(ConnectionName, EssDatasourceConnectionType.FILE) { Path = "/shared", Description = "Of the administrator" }, Token);

                foreach ( var id in Users )
                    await admin.CreateUserAsync(new EssUserCreationOptions(id, Password, EssServerRole.User), Token);

                await cube.Application.CreatePermissionsAsync(Reader,      EssApplicationRole.db_access, cancellationToken: Token);
                await cube.Application.CreatePermissionsAsync(CubeManager, EssApplicationRole.db_manager, cancellationToken: Token);
                await cube.Application.CreatePermissionsAsync(AppManager,  EssApplicationRole.app_manager, cancellationToken: Token);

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
        /// A user who may read: the connections and datasources of the server and of the application are theirs to read, and not to
        /// change.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertReaderAsync( IEssServer server )
        {
            var (application, cube) = await OpenAsync(server);

            // The connections and datasources of the server and of the application are read by whoever reads the application, and are not theirs to change.
            Assert.Equal("Of the administrator", (await server.GetConnectionAsync(ConnectionName, Token)).Description);
            Assert.Empty(await application.GetConnectionsAsync(Token));
            Assert.Empty(await application.GetDatasourcesAsync(Token));

            await RefusedAsync(Reader, "create a connection of the server", () => server.CreateConnectionAsync(OwnConnectionOptions(), Token), ConnectionRefusalWords);
            await RefusedAsync(Reader, "create a connection of the application", () => application.CreateConnectionAsync(OwnConnectionOptions(), Token), ConnectionRefusalWords);
        }

        /// <summary>
        /// A database manager: the connections and datasources of the application are not theirs.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertCubeManagerAsync( IEssServer server )
        {
            var (application, cube) = await OpenAsync(server);

            await RefusedAsync(CubeManager, "create a connection of the application", () => application.CreateConnectionAsync(OwnConnectionOptions(), Token), ConnectionRefusalWords);
        }

        /// <summary>
        /// An application manager: the connections and datasources of the application are theirs, and those of the server are not.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertApplicationManagerAsync( IEssServer server )
        {
            var (application, cube) = await OpenAsync(server);

            // The connections and datasources of the application are theirs: they make, change, give a wallet to, stream and delete them. The datasource is over
            // a connection of the server, which is not theirs to make or to change.
            var connection = await application.CreateConnectionAsync(OwnConnectionOptions(), Token);

            await connection.UpdateAsync(new EssDatasourceConnectionOptions { Type = EssDatasourceConnectionType.FILE, Path = "/gallery" }, Token);
            Assert.Equal("/gallery", (await application.GetConnectionAsync(OwnConnection, Token)).Path);
            Assert.Equal($"/system/wallets/{ApplicationName}/{OwnConnection}", await connection.UploadWalletAsync(new MemoryStream(new byte[] { 1 }), Token));

            var datasource = await application.CreateDatasourceAsync(new EssDatasourceOptions(OwnDatasource, ConnectionName, EssDatasourceType.DELIMITEDFILE) { HeaderRow = 1, Columns = new List<EssDatasourceColumn> { new EssDatasourceColumn("A") } }, Token);

            await datasource.UpdateAsync(new EssDatasourceOptions { ConnectionName = ConnectionName, Type = EssDatasourceType.DELIMITEDFILE, Description = "Changed", HeaderRow = 1, Columns = new List<EssDatasourceColumn> { new EssDatasourceColumn("A") } }, Token);
            Assert.Equal("Changed", (await application.GetDatasourceAsync(OwnDatasource, Token)).Description);

            using ( var stream = await datasource.QueryStreamAsync(new EssDatasourceQueryInfo("SELECT 1"), cancellationToken: Token) )
                Assert.Contains("1", await new StreamReader(stream).ReadToEndAsync());

            await datasource.DeleteAsync(Token);
            await connection.DeleteConnectionAsync(Token);

            var global = await server.GetConnectionAsync(ConnectionName, Token);

            await RefusedAsync(AppManager, "create a connection of the server", () => server.CreateConnectionAsync(OwnConnectionOptions(), Token), ConnectionRefusalWords);
            await RefusedAsync(AppManager, "change a connection of the server", () => global.UpdateAsync(new EssDatasourceConnectionOptions { Type = EssDatasourceConnectionType.FILE, Path = "/gallery" }, Token), ConnectionRefusalWords);
            await RefusedAsync(AppManager, "upload the wallet of a connection of the server", () => global.UploadWalletAsync(new MemoryStream(new byte[] { 1 }), Token), new[] { "administrator" });
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Gives the options of the connection that a user makes, which the server refuses to most of them.
        /// </summary>
        private static EssDatasourceConnectionOptions OwnConnectionOptions() =>
            new EssDatasourceConnectionOptions(OwnConnection, EssDatasourceConnectionType.FILE) { Path = "/shared" };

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
        /// Asserts that the connection of the server is as the administrator made it, and the application has no connection or datasource
        /// that a user made, as read by the administrator.
        /// </summary>
        /// <param name="admin">The server, signed in as an administrator.</param>
        private static async Task AssertServerHoldsAsync( IEssServer admin )
        {
            var (application, cube) = await OpenAsync(admin);

            var connection = await admin.GetConnectionAsync(ConnectionName, Token);

            Assert.Equal(("/shared", "Of the administrator"), (connection.Path, connection.Description));
            Assert.Empty(await application.GetConnectionsAsync(Token));
            Assert.Empty(await application.GetDatasourcesAsync(Token));
            Assert.DoesNotContain(OwnConnection, (await admin.GetConnectionsAsync(Token)).Select(item => item.Name));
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

                    foreach ( var connection in (await server.GetConnectionsAsync(CancellationToken.None)).Where(candidate => candidate.Name == ConnectionName || candidate.Name == OwnConnection) )
                        await connection.DeleteConnectionAsync(CancellationToken.None);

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
