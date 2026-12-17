using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Integration.Setup;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// What users who are not administrators can and cannot do with the MDX reports that are saved in a cube. The server decides what a user may do, so a member that the
    /// server refuses must throw with the server's message and leave what it holds as it was, and one that the server allows must do what it does for an administrator. The
    /// test works on a copy of Sample.Basic in an application it creates itself, with a user for each of the roles db_access, db_manager and app_manager, and deletes the
    /// application and the users at the end (and at the start, should a failed run have left them), so nothing the server holds is changed.
    /// </summary>
    [Collection(nameof(MdxReportTests)), Trait("type", "execute")]
    public class LowPrivilegeMdxReportsTests : IntegrationTestBase
    {
        private readonly ITestOutputHelper _output;

        /// <summary />
        /// <param name="output" />
        public LowPrivilegeMdxReportsTests( ITestOutputHelper output ) : base(output) => _output = output;

        private const string ApplicationName = @"esssharp_lpm_a";
        private const string CopyName        = @"BasicCopy";
        private const string Password        = @"Passw0rd!2026";

        private const string ReportName = @"esssharp_lpm_report";
        private const string OwnName    = @"esssharp_lpm_own";
        private const string OtherName  = @"esssharp_lpm_other";

        private const string Reader      = @"esssharp_lpm_access";
        private const string CubeManager = @"esssharp_lpm_dbmgr";
        private const string AppManager  = @"esssharp_lpm_appmgr";

        private static readonly string[] Users = { Reader, CubeManager, AppManager };

        private static readonly string[] RefusalWords = { "does not have permission", "not permitted", "not authorized", "not allowed", "insufficient privilege", "sufficient access" };

        private static readonly string Mdx = $"SELECT {{[Sales],[COGS]}} ON COLUMNS, {{[Qtr1],[Qtr2]}} ON ROWS FROM {ApplicationName}.{CopyName} WHERE ([Actual],[East])";

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact(DisplayName = @"LowPrivilegeMdxReportsTests - 01 - Essbase_UsersWhoAreNotAdministrators_AreRefusedWhatTheirRoleDoesNotAllowOfTheMdxReports_AndAreAllowedWhatItDoes"), Priority(01)]
        public async Task Essbase_UsersWhoAreNotAdministrators_AreRefusedWhatTheirRoleDoesNotAllowOfTheMdxReports_AndAreAllowedWhatItDoes()
        {
            var admin = GetEssServer();

            Assert.SkipUnless(await admin.SupportsAsync(EssFeature.UserGroupManagement, Token), "The server does not manage users and groups, so there are no users to give a role.");

            Exception failure = null;

            try
            {
                await CleanUpAsync(admin);

                var cube = await CreateCopyOfSampleBasicAsync(admin);

                // What the users are refused or allowed is of this, which an administrator made.
                await cube.CreateMdxReportAsync(ReportName, Mdx, new EssMdxReportOptions { Description = "Made by the administrator" }, Token);

                foreach ( var id in Users )
                    await admin.CreateUserAsync(new EssUserCreationOptions(id, Password, EssServerRole.User), Token);

                await cube.Application.CreatePermissionsAsync(Reader,      EssApplicationRole.db_access,   cancellationToken: Token);
                await cube.Application.CreatePermissionsAsync(CubeManager, EssApplicationRole.db_manager,  cancellationToken: Token);
                await cube.Application.CreatePermissionsAsync(AppManager,  EssApplicationRole.app_manager, cancellationToken: Token);

                // After each user, the reports that the administrator holds are the one that the administrator made and nothing else, as it was made.
                await AssertReaderAsync(await SignedInAsync(Reader));
                await AssertHoldsAsync(cube);
                await AssertManagesReportsAsync(await SignedInAsync(CubeManager), CubeManager, cube);
                await AssertHoldsAsync(cube);
                await AssertManagesReportsAsync(await SignedInAsync(AppManager), AppManager, cube);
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
        /// A user who may read: the reports of the cube are theirs to list, get and run, and not to save, change, rename or delete.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertReaderAsync( IEssServer server )
        {
            var (_, cube) = await OpenAsync(server);

            var listed = await cube.GetMdxReportsAsync(cancellationToken: Token);

            Assert.Equal(new[] { ReportName }, listed.Select(report => report.Name));

            var report = await cube.GetMdxReportAsync(ReportName, Token);

            Assert.Equal(Mdx, report.Mdx);
            Assert.Equal("Made by the administrator", report.Description);
            Assert.NotEmpty((await report.GetReportAsync(cancellationToken: Token)).Data);

            await RefusedAsync(Reader, "save a report", () => cube.CreateMdxReportAsync(OwnName, Mdx, cancellationToken: Token));
            await RefusedAsync(Reader, "change a report", () => report.UpdateAsync("SELECT {[Sales]} ON COLUMNS FROM " + ApplicationName + "." + CopyName, cancellationToken: Token));
            await RefusedAsync(Reader, "rename a report", () => report.RenameAsync(OtherName, Token));
            await RefusedAsync(Reader, "delete a report", () => report.DeleteAsync(Token));

            // The report that the user holds is as it was.
            Assert.Equal(ReportName, report.Name);
            Assert.Equal(Mdx, report.Mdx);
        }

        /// <summary>
        /// A database manager or an application manager: the reports of the cube are theirs, those of other users as their own. They list, get and run the one of the
        /// administrator, save, change, rename and delete one of their own, and change, rename and delete one that the administrator made for the purpose.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        /// <param name="user">The user's ID, for the descriptions.</param>
        /// <param name="adminCube">The cube, as the administrator gets it.</param>
        private async Task AssertManagesReportsAsync( IEssServer server, string user, IEssCube adminCube )
        {
            var (_, cube) = await OpenAsync(server);

            Assert.Equal(new[] { ReportName }, (await cube.GetMdxReportsAsync(cancellationToken: Token)).Select(report => report.Name));
            Assert.NotEmpty((await (await cube.GetMdxReportAsync(ReportName, Token)).GetReportAsync(cancellationToken: Token)).Data);

            // A report of their own is saved, changed, renamed and deleted.
            var own = await cube.CreateMdxReportAsync(OwnName, Mdx, new EssMdxReportOptions { Description = $"Made by {user}" }, Token);

            Assert.Equal(2, (await adminCube.GetMdxReportsAsync(cancellationToken: Token)).Count);

            await own.UpdateAsync(Mdx, new EssMdxReportOptions { Description = $"Changed by {user}" }, Token);
            await own.RenameAsync(OtherName, Token);

            Assert.Equal($"Changed by {user}", (await adminCube.GetMdxReportAsync(OtherName, Token)).Description);

            await own.DeleteAsync(Token);

            // The reports are the cube's, whoever saved them, so a report that the administrator saved is theirs to change, rename and delete.
            await adminCube.CreateMdxReportAsync(OwnName, Mdx, new EssMdxReportOptions { Description = "Made by the administrator for the user to change" }, Token);

            var theirs = await cube.GetMdxReportAsync(OwnName, Token);

            await theirs.UpdateAsync(Mdx, new EssMdxReportOptions { Description = $"Changed by {user}" }, Token);

            Assert.Equal($"Changed by {user}", (await adminCube.GetMdxReportAsync(OwnName, Token)).Description);

            await theirs.RenameAsync(OtherName, Token);
            await theirs.DeleteAsync(Token);
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Asserts that the cube has the report that the administrator made, as the administrator reads it, and no other.
        /// </summary>
        /// <param name="cube">The cube, as the administrator gets it.</param>
        private static async Task AssertHoldsAsync( IEssCube cube )
        {
            var reports = await cube.GetMdxReportsAsync(getDetails: true, Token);

            Assert.Equal(new[] { ReportName }, reports.Select(item => item.Name));
            Assert.Equal(Mdx, reports[0].Mdx);
            Assert.Equal("Made by the administrator", reports[0].Description);
        }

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
