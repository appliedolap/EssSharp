using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Integration.Setup;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// What users who are not administrators can and cannot do with the uploads of files in parts and the extraction of zip files. The
    /// server decides what a user may do, so a member that the server refuses must throw with the server's message and leave what it
    /// holds as it was, and one that the server allows must do what it does for an administrator. The test works on a copy of
    /// Sample.Basic in an application it creates itself, with a user for each of the roles db_access and app_manager, and deletes the
    /// application, the folder and the users at the end (and at the start, should a failed run have left them), so nothing the server
    /// holds is changed.
    /// </summary>
    [Collection(nameof(FileUploadTests)), Trait("type", "execute")]
    public class LowPrivilegeFilesTests : IntegrationTestBase
    {
        private readonly ITestOutputHelper _output;

        /// <summary />
        /// <param name="output" />
        public LowPrivilegeFilesTests( ITestOutputHelper output ) : base(output) => _output = output;

        private const string ApplicationName = @"esssharp_lpu_a";
        private const string CopyName        = @"BasicCopy";
        private const string Password        = @"Passw0rd!2026";

        private const string SharedFolder = @"esssharp_lpu_files";
        private const string ZipName      = @"esssharp_lpu.zip";

        private const string Reader     = @"esssharp_lpu_access";
        private const string AppManager = @"esssharp_lpu_appmgr";

        private static readonly string[] Users = { Reader, AppManager };

        // What the server says to a user who may not add files to a folder, such as the folder of an application that they only read.
        private static readonly string[] FileRefusalWords = { "'write' permission" };

        private static readonly string[] RefusalWords = { "not permitted", "not authorized", "not allowed", "insufficient privilege", "sufficient access", "correct access", "not the database creator" };

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact(DisplayName = @"LowPrivilegeFilesTests - 01 - Essbase_UsersWhoAreNotAdministrators_AreRefusedWhatTheirRoleDoesNotAllowOfTheUploads_AndAreAllowedWhatItDoes"), Priority(01)]
        public async Task Essbase_UsersWhoAreNotAdministrators_AreRefusedWhatTheirRoleDoesNotAllowOfTheUploads_AndAreAllowedWhatItDoes()
        {
            var admin = GetEssServer();

            Assert.SkipUnless(await admin.SupportsAsync(EssFeature.UserGroupManagement, Token), "The server does not manage users and groups, so there are no users to give a role.");

            Exception failure = null;

            try
            {
                await CleanUpAsync(admin);

                var cube = await CreateCopyOfSampleBasicAsync(admin);

                // The files that users upload: a folder of /shared, which users add files to, and a zip file in the folder of the application, which only a manager of it does.
                await (await admin.GetFolderAsync("/shared", Token)).CreateSubfolderAsync(SharedFolder, Token);

                var applicationFolder = await admin.GetFolderAsync($"/applications/{ApplicationName}", Token);
                var zipUpload         = await applicationFolder.CreateUploadAsync(ZipName, cancellationToken: Token);

                await zipUpload.UploadPartAsync(1, new MemoryStream(Zip()), Token);
                await zipUpload.CommitAsync(Token);

                foreach ( var id in Users )
                    await admin.CreateUserAsync(new EssUserCreationOptions(id, Password, EssServerRole.User), Token);

                await cube.Application.CreatePermissionsAsync(Reader,     EssApplicationRole.db_access, cancellationToken: Token);
                await cube.Application.CreatePermissionsAsync(AppManager, EssApplicationRole.app_manager, cancellationToken: Token);

                await AssertReaderAsync(await SignedInAsync(Reader));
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
        /// A user who may read: the folders of /shared are theirs to upload files to in parts, and the folder of the application is not.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertReaderAsync( IEssServer server )
        {
            var (application, cube) = await OpenAsync(server);

            // The folders of /shared are the user's to upload files to in parts. The folder of the application is not, and the job that extracts a zip file in it fails.
            var uploadTo = await (await server.GetFolderAsync($"/shared/{SharedFolder}", Token)).CreateUploadAsync("lp.txt", cancellationToken: Token);

            await uploadTo.UploadPartAsync(1, new MemoryStream(new byte[] { 65 }), Token);
            await (await uploadTo.CommitAsync(Token)).DeleteAsync(Token);

            var applicationFolder = await server.GetFolderAsync($"/applications/{ApplicationName}", Token);

            await RefusedAsync(Reader, "create the upload of a file to the folder of the application", () => applicationFolder.CreateUploadAsync("lp.txt", false, Token), FileRefusalWords);

            var refusedJob = await (await applicationFolder.GetFileAsync(ZipName, Token)).ExtractJobAsync(false, Token);

            Assert.Equal(EssJobStatus.Failed, refusedJob.JobStatus);
            Assert.Contains("'write' permission", refusedJob.ErrorMessage);
        }

        /// <summary>
        /// An application manager: the folder of the application is theirs to upload files to, and to extract the zip file in.
        /// </summary>
        /// <param name="server">The server, signed in as the user.</param>
        private async Task AssertApplicationManagerAsync( IEssServer server )
        {
            var (application, cube) = await OpenAsync(server);

            // The folder of the application is theirs to upload files to, and to extract the zip file in.
            var folder = await server.GetFolderAsync($"/applications/{ApplicationName}", Token);
            var upload = await folder.CreateUploadAsync("lp.txt", cancellationToken: Token);

            await upload.UploadPartAsync(1, new MemoryStream(new byte[] { 65 }), Token);

            Assert.Equal("lp.txt", (await upload.CommitAsync(Token)).Name);
            Assert.Equal(EssJobStatus.Completed, (await (await folder.GetFileAsync(ZipName, Token)).ExtractJobAsync(false, Token)).JobStatus);
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Gives a zip file with a file in it.
        /// </summary>
        private static byte[] Zip()
        {
            using var stream = new MemoryStream();

            using ( var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true) )
            using ( var writer = new StreamWriter(archive.CreateEntry("lp1.txt").Open()) )
                writer.Write("one");

            return stream.ToArray();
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

                    foreach ( var folder in await (await server.GetFolderAsync("/shared", CancellationToken.None)).GetFoldersAsync(SharedFolder, CancellationToken.None) )
                        if ( folder.Name == SharedFolder )
                            await folder.DeleteAsync(CancellationToken.None);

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
