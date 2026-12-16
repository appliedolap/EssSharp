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
    /// Sample.Basic in an application it creates itself, with a connection and a datasource of the server and of the application that an
    /// administrator makes, and a user for each of the roles db_access, db_manager and app_manager. It deletes the application, the
    /// connections, the datasource and the users at the end (and at the start, should a failed run have left them), so nothing the server
    /// holds is changed.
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

        private const string ConnectionName   = @"esssharp_lpc_c";
        private const string GlobalDatasource = @"esssharp_lpc_d";
        private const string AppConnection    = @"esssharp_lpc_app_c";
        private const string AppDatasource    = @"esssharp_lpc_app_d";
        private const string OwnConnection    = @"esssharp_lpc_own_c";
        private const string OwnDatasource    = @"esssharp_lpc_own_d";

        private const string Reader      = @"esssharp_lpc_access";
        private const string CubeManager = @"esssharp_lpc_dbmgr";
        private const string AppManager  = @"esssharp_lpc_appmgr";

        private static readonly string[] Users = { Reader, CubeManager, AppManager };

        // What the server says to a user who may not change a connection or a datasource of the server, which no user who is not an administrator may: that they have not
        // the privileges, and of a wallet that only an administrator gives one. Of an application, it says it to a database manager and, to a user who may only read the
        // application, that the operation is not supported, except for a wallet, which it refuses both for the privileges.
        private static readonly string[] ServerRefusalWords      = { "sufficient privileges" };
        private static readonly string[] WalletRefusalWords      = { "administrator" };
        private static readonly string[] ReaderRefusalWords      = { "not supported" };
        private static readonly string[] CubeManagerRefusalWords = { "sufficient privileges" };
        private static readonly string[] ApplicationWalletWords  = { "sufficient privileges" };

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

                // What the users are refused or allowed is of these, which an administrator made.
                await admin.CreateConnectionAsync(new EssDatasourceConnectionOptions(ConnectionName, EssDatasourceConnectionType.FILE) { Path = "/shared", Description = "Of the administrator" }, Token);
                await admin.CreateDatasourceAsync(DatasourceOptions(GlobalDatasource, "Of the administrator"), Token);
                await cube.Application.CreateConnectionAsync(new EssDatasourceConnectionOptions(AppConnection, EssDatasourceConnectionType.FILE) { Path = "/shared", Description = "Of the application" }, Token);
                await cube.Application.CreateDatasourceAsync(DatasourceOptions(AppDatasource, "Of the application"), Token);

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
        /// A user who may read: the connections and datasources of the server and of the application are theirs to read, to test and to stream, and
        /// not to change.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertReaderAsync( IEssServer server )
        {
            var (application, cube) = await OpenAsync(server);

            await AssertReadsAsync(server, application);
            await AssertRefusedChangesOfServerAsync(Reader, server);
            await AssertRefusedChangesOfApplicationAsync(Reader, application, ReaderRefusalWords);
        }

        /// <summary>
        /// A database manager: the connections and datasources of the application are not theirs to change, any more than those of the server.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertCubeManagerAsync( IEssServer server )
        {
            var (application, cube) = await OpenAsync(server);

            await AssertReadsAsync(server, application);
            await AssertRefusedChangesOfServerAsync(CubeManager, server);
            await AssertRefusedChangesOfApplicationAsync(CubeManager, application, CubeManagerRefusalWords);
        }

        /// <summary>
        /// An application manager: the connections and datasources of the application are theirs, and those of the server are not.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertApplicationManagerAsync( IEssServer server )
        {
            var (application, cube) = await OpenAsync(server);

            await AssertReadsAsync(server, application);

            // The connections and datasources of the application are theirs: they make, change, give a wallet to, stream and delete them. The datasource is over
            // a connection of the server, which is not theirs to make or to change.
            var connection = await application.CreateConnectionAsync(OwnConnectionOptions(), Token);

            await connection.UpdateAsync(new EssDatasourceConnectionOptions { Type = EssDatasourceConnectionType.FILE, Path = "/gallery" }, Token);
            Assert.Equal("/gallery", (await application.GetConnectionAsync(OwnConnection, Token)).Path);
            Assert.Equal($"/system/wallets/{ApplicationName}/{OwnConnection}", await connection.UploadWalletAsync(new MemoryStream(new byte[] { 1 }), Token));

            var datasource = await application.CreateDatasourceAsync(DatasourceOptions(OwnDatasource, null), Token);

            await datasource.UpdateAsync(new EssDatasourceOptions { ConnectionName = ConnectionName, Type = EssDatasourceType.DELIMITEDFILE, Description = "Changed", HeaderRow = 1, Columns = new List<EssDatasourceColumn> { new EssDatasourceColumn("A") } }, Token);
            Assert.Equal("Changed", (await application.GetDatasourceAsync(OwnDatasource, Token)).Description);

            using ( var stream = await datasource.QueryStreamAsync(new EssDatasourceQueryInfo("SELECT 1"), cancellationToken: Token) )
                Assert.Contains("1", await new StreamReader(stream).ReadToEndAsync());

            await datasource.DeleteAsync(Token);
            await connection.DeleteConnectionAsync(Token);

            // What the administrator made for the application is theirs to read, and that of the server is not theirs to change, to delete or to give a wallet to.
            await AssertRefusedChangesOfServerAsync(AppManager, server);
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Asserts what every role of the test reads, tests and streams: the connection and the datasource of the server, and those of the application, as
        /// the administrator made them.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        /// <param name="application">The application, as the user gets it.</param>
        private static async Task AssertReadsAsync( IEssServer server, IEssApplication application )
        {
            var connection = await server.GetConnectionAsync(ConnectionName, Token);
            var datasource = await server.GetDatasourceAsync(GlobalDatasource, Token);

            Assert.Equal("Of the administrator", connection.Description);
            Assert.Equal("Of the administrator", datasource.Description);
            Assert.Contains(ConnectionName, (await server.GetConnectionsAsync(Token)).Select(item => item.Name));
            Assert.Contains(GlobalDatasource, (await server.GetDatasourcesAsync(Token)).Select(item => item.Name));
            Assert.Equal(new[] { AppConnection }, (await application.GetConnectionsAsync(Token)).Select(item => item.Name));
            Assert.Equal(new[] { AppDatasource }, (await application.GetDatasourcesAsync(Token)).Select(item => item.Name));
            Assert.Equal("Of the application", (await application.GetConnectionAsync(AppConnection, Token)).Description);
            Assert.Equal("Of the application", (await application.GetDatasourceAsync(AppDatasource, Token)).Description);

            // A connection is tested and a datasource is streamed by whoever reads them, as that changes nothing.
            await connection.TestConnectionAsync(Token);

            using ( var stream = await datasource.QueryStreamAsync(new EssDatasourceQueryInfo("SELECT 1"), cancellationToken: Token) )
                Assert.Contains("1", await new StreamReader(stream).ReadToEndAsync());
        }

        /// <summary>
        /// Asserts that a user who is not an administrator is refused every change of the connection and of the datasource of the server: to make one, to change one,
        /// to give a connection a wallet, and to delete one.
        /// </summary>
        /// <param name="user">The user, for the output.</param>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertRefusedChangesOfServerAsync( string user, IEssServer server )
        {
            var connection = await server.GetConnectionAsync(ConnectionName, Token);
            var datasource = await server.GetDatasourceAsync(GlobalDatasource, Token);

            await RefusedAsync(user, "create a connection of the server", () => server.CreateConnectionAsync(OwnConnectionOptions(), Token), ServerRefusalWords);
            await RefusedAsync(user, "change a connection of the server", () => connection.UpdateAsync(new EssDatasourceConnectionOptions { Type = EssDatasourceConnectionType.FILE, Path = "/gallery" }, Token), ServerRefusalWords);
            await RefusedAsync(user, "upload the wallet of a connection of the server", () => connection.UploadWalletAsync(new MemoryStream(new byte[] { 1 }), Token), WalletRefusalWords);
            await RefusedRawAsync(user, "delete a connection of the server", () => connection.DeleteConnectionAsync(Token), ServerRefusalWords);
            await RefusedAsync(user, "create a datasource of the server", () => server.CreateDatasourceAsync(DatasourceOptions(OwnDatasource, null), Token), ServerRefusalWords);
            await RefusedAsync(user, "change a datasource of the server", () => datasource.UpdateAsync(DatasourceOptions(null, "Changed"), Token), ServerRefusalWords);
            await RefusedAsync(user, "delete a datasource of the server", () => datasource.DeleteAsync(Token), ServerRefusalWords);
        }

        /// <summary>
        /// Asserts that a user who may not change the connections and datasources of the application is refused every change of them: to make one, to change one, to
        /// give a connection a wallet, and to delete one.
        /// </summary>
        /// <param name="user">The user, for the output.</param>
        /// <param name="application">The application, as the user gets it.</param>
        /// <param name="words">The words that the server refuses these users with.</param>
        private async Task AssertRefusedChangesOfApplicationAsync( string user, IEssApplication application, string[] words )
        {
            var connection = await application.GetConnectionAsync(AppConnection, Token);
            var datasource = await application.GetDatasourceAsync(AppDatasource, Token);

            await RefusedAsync(user, "create a connection of the application", () => application.CreateConnectionAsync(OwnConnectionOptions(), Token), words);
            await RefusedAsync(user, "change a connection of the application", () => connection.UpdateAsync(new EssDatasourceConnectionOptions { Type = EssDatasourceConnectionType.FILE, Path = "/gallery" }, Token), words);
            await RefusedAsync(user, "upload the wallet of a connection of the application", () => connection.UploadWalletAsync(new MemoryStream(new byte[] { 1 }), Token), ApplicationWalletWords);
            await RefusedRawAsync(user, "delete a connection of the application", () => connection.DeleteConnectionAsync(Token), words);
            await RefusedAsync(user, "create a datasource of the application", () => application.CreateDatasourceAsync(DatasourceOptions(OwnDatasource, null), Token), words);
            await RefusedAsync(user, "change a datasource of the application", () => datasource.UpdateAsync(DatasourceOptions(null, "Changed"), Token), words);
            await RefusedAsync(user, "delete a datasource of the application", () => datasource.DeleteAsync(Token), words);
        }

        /// <summary>
        /// Gives the options of a datasource of files over the connection of the test, which a datasource that is changed is given too.
        /// </summary>
        /// <param name="name">The name of the datasource, or null for the options of a change, which the server takes the name of the datasource for.</param>
        /// <param name="description">The description.</param>
        private static EssDatasourceOptions DatasourceOptions( string name, string description ) =>
            new EssDatasourceOptions { Name = name, ConnectionName = ConnectionName, Type = EssDatasourceType.DELIMITEDFILE, Description = description, HeaderRow = 1, Columns = new List<EssDatasourceColumn> { new EssDatasourceColumn("A") } };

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
        /// Asserts that the given action is refused by the server, for a member of the library that gives the web exception of the refusal as it is, as deleting a
        /// connection does.
        /// </summary>
        /// <param name="user">The user, for the output.</param>
        /// <param name="what">What the user did, for the output.</param>
        /// <param name="action">The action.</param>
        /// <param name="words">The words the refusal has one of.</param>
        private async Task RefusedRawAsync( string user, string what, Func<Task> action, string[] words )
        {
            var exception = await Assert.ThrowsAsync<System.Net.WebException>(action);

            _output.WriteLine($"{user} cannot {what}: {exception.Message}");

            Assert.Contains("(BadRequest)", exception.Message);
            Assert.Contains(words, word => exception.Message.Contains(word, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Asserts that the connection and the datasource of the server and of the application are as the administrator made them, and that no
        /// user made a connection or a datasource, as read by the administrator.
        /// </summary>
        /// <param name="admin">The server, signed in as an administrator.</param>
        private static async Task AssertServerHoldsAsync( IEssServer admin )
        {
            var (application, cube) = await OpenAsync(admin);

            var connection = await admin.GetConnectionAsync(ConnectionName, Token);
            var datasource = await admin.GetDatasourceAsync(GlobalDatasource, Token);

            Assert.Equal(("/shared", "Of the administrator"), (connection.Path, connection.Description));
            Assert.Equal(("Of the administrator", ConnectionName, 1), (datasource.Description, datasource.ConnectionName, datasource.HeaderRow ?? 0));
            Assert.DoesNotContain(OwnConnection, (await admin.GetConnectionsAsync(Token)).Select(item => item.Name));
            Assert.DoesNotContain(OwnDatasource, (await admin.GetDatasourcesAsync(Token)).Select(item => item.Name));

            var connectionOfApplication = await application.GetConnectionAsync(AppConnection, Token);
            var datasourceOfApplication = await application.GetDatasourceAsync(AppDatasource, Token);

            Assert.Equal(new[] { AppConnection }, (await application.GetConnectionsAsync(Token)).Select(item => item.Name));
            Assert.Equal(new[] { AppDatasource }, (await application.GetDatasourcesAsync(Token)).Select(item => item.Name));
            Assert.Equal(("/shared", "Of the application"), (connectionOfApplication.Path, connectionOfApplication.Description));
            Assert.Equal(("Of the application", ConnectionName), (datasourceOfApplication.Description, datasourceOfApplication.ConnectionName));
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

                    // A connection that a datasource is over is not deleted, so the datasource goes first.
                    foreach ( var datasource in (await server.GetDatasourcesAsync(CancellationToken.None)).Where(candidate => candidate.Name == GlobalDatasource || candidate.Name == OwnDatasource) )
                        await datasource.DeleteAsync(CancellationToken.None);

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
