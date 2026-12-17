using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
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
    [CollectionDefinition(nameof(FileUploadTests), DisableParallelization = true), CollectionPriority(25)]
    public class FileUploadTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// What the upload of a file in parts, the upload configuration, the extraction of a zip file as a job, the names of the databases of an LCM zip file
    /// and the object store URI do against Essbase: which names and parts the server refuses, what it makes of the parts that it holds, and how the
    /// job of an extraction ends. The tests make a folder of their own in /shared, and an application of their own, and delete both at the end (and at
    /// the start, should a failed run have left them), with the LCM zip file of the application in the home folder of the user. No other file or folder
    /// of the server is changed.
    /// </summary>
    [Collection(nameof(FileUploadTests)), Trait("type", "execute")]
    public class FileUploadTests : IntegrationTestBase
    {
        private readonly ITestOutputHelper _output;

        /// <summary />
        /// <param name="output" />
        public FileUploadTests( ITestOutputHelper output ) : base(output) => _output = output;

        private const string Prefix      = @"esssharp_fi_";
        private const string FolderName  = Prefix + @"dir";
        private const string Application = Prefix + @"app";
        private const string Cube        = @"Placeholder";
        private const string LcmZip      = Prefix + @"lcm.zip";

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact(DisplayName = @"FileUploadTests - 01 - Essbase_FilesUploadedInParts_AreMadeOfThePartsInTheOrderOfTheirNumbers_OnlyWhenCommitted"), Priority(01)]
        public async Task Essbase_FilesUploadedInParts_AreMadeOfThePartsInTheOrderOfTheirNumbers_OnlyWhenCommitted()
        {
            var server = GetEssServer();

            await RunAsync(server, async folder =>
            {
                // The upload is registered at the server, but the file is not in the folder until the upload is committed.
                var upload = await folder.CreateUploadAsync("big.txt", cancellationToken: Token);

                Assert.Equal("big.txt", upload.Name);
                Assert.Equal(EssType.FileUpload, upload.Type);
                Assert.Equal($"{folder.FullPath}/big.txt", upload.FullPath);
                Assert.False(string.IsNullOrWhiteSpace(upload.UploadId));
                Assert.Same(folder, upload.Folder);
                Assert.Empty(upload.Parts);
                Assert.Empty(await folder.GetFilesAsync(cancellationToken: Token));

                // The parts are uploaded out of order, and the file is made of them in the order of their numbers.
                var second = await upload.UploadPartAsync(2, Text("second part\n"), Token);
                var first  = await upload.UploadPartAsync(1, Text("first part\n"), Token);

                Assert.Equal(2, second.Number);
                Assert.Equal(1, first.Number);
                Assert.False(string.IsNullOrWhiteSpace(first.ETag));
                Assert.NotEqual(first.ETag, second.ETag);
                Assert.Equal(new[] { 1, 2 }, upload.Parts.Select(part => part.Number));
                Assert.Empty(await folder.GetFilesAsync(cancellationToken: Token));

                // Parts are uploaded at the same time as well.
                await Task.WhenAll(Enumerable.Range(3, 6).Select(number => upload.UploadPartAsync(number, Text($"part {number}\n"), Token)));

                Assert.Equal(Enumerable.Range(1, 8), upload.Parts.Select(part => part.Number));

                var file = await upload.CommitAsync(Token);

                Assert.Equal("big.txt", file.Name);
                Assert.Equal($"{folder.FullPath}/big.txt", file.FullPath);
                Assert.Equal("first part\nsecond part\npart 3\npart 4\npart 5\npart 6\npart 7\npart 8\n", await ReadAsync(await file.DownloadAsync(Token)));
                Assert.Equal(new[] { "big.txt" }, (await folder.GetFilesAsync(cancellationToken: Token)).Select(item => item.Name));

                // The server knows an upload by its ID alone: it is over once it is committed.
                await RefusedAsync("Invalid Upload ID", () => upload.CommitAsync(Token));
                await RefusedAsync("Invalid Upload ID", () => upload.AbortAsync(Token));
                await RefusedAsync("Invalid Upload ID", () => upload.UploadPartAsync(9, Text("late"), Token));
            });
        }

        [Fact(DisplayName = @"FileUploadTests - 02 - Essbase_UploadsOfAFileThatIsThere_AreRefused_UnlessTheyOverwrite_WhichDeletesTheFileWhenTheUploadIsCreated"), Priority(02)]
        public async Task Essbase_UploadsOfAFileThatIsThere_AreRefused_UnlessTheyOverwrite_WhichDeletesTheFileWhenTheUploadIsCreated()
        {
            var server = GetEssServer();

            await RunAsync(server, async folder =>
            {
                var first = await folder.CreateUploadAsync("big.txt", cancellationToken: Token);

                await first.UploadPartAsync(1, Text("version one"), Token);
                await first.CommitAsync(Token);

                // A file that is there is refused when the upload is created, not when it is committed.
                await RefusedAsync("already exists", () => folder.CreateUploadAsync("big.txt", false, Token));

                // The upload that overwrites deletes the file that is there when it is created, not when it is committed.
                var again = await folder.CreateUploadAsync("big.txt", true, Token);

                Assert.Empty(await folder.GetFilesAsync(cancellationToken: Token));

                await again.UploadPartAsync(1, Text("version two"), Token);

                // The server keeps a part that is uploaded again beside the first, and refuses to commit the upload, so the library takes a number once.
                await Assert.ThrowsAsync<InvalidOperationException>(() => again.UploadPartAsync(1, Text("stale"), Token));

                Assert.Single(again.Parts);
                Assert.Empty(await folder.GetFilesAsync(cancellationToken: Token));

                var file = await again.CommitAsync(Token);

                Assert.Equal("version two", await ReadAsync(await file.DownloadAsync(Token)));
                Assert.Single(await folder.GetFilesAsync(cancellationToken: Token));

                // So the file that an overwriting upload replaces is lost when the upload is aborted.
                var aborted = await folder.CreateUploadAsync("big.txt", true, Token);

                await aborted.UploadPartAsync(1, Text("never made"), Token);
                await aborted.AbortAsync(Token);

                Assert.Empty(await folder.GetFilesAsync(cancellationToken: Token));
            });
        }

        [Fact(DisplayName = @"FileUploadTests - 03 - Essbase_UploadsThatAreAborted_LeaveNoFile_AndAreOverForTheServer"), Priority(03)]
        public async Task Essbase_UploadsThatAreAborted_LeaveNoFile_AndAreOverForTheServer()
        {
            var server = GetEssServer();

            await RunAsync(server, async folder =>
            {
                var upload = await folder.CreateUploadAsync("never.txt", cancellationToken: Token);

                await upload.UploadPartAsync(1, Text("never made"), Token);
                await upload.AbortAsync(Token);

                Assert.Empty(await folder.GetFilesAsync(cancellationToken: Token));

                await RefusedAsync("Invalid Upload ID", () => upload.UploadPartAsync(2, Text("late"), Token));
                await RefusedAsync("Invalid Upload ID", () => upload.CommitAsync(Token));
                await RefusedAsync("Invalid Upload ID", () => upload.AbortAsync(Token));

                // The name is free again, and an upload that has no part is refused when it is committed, and is still there to be given one.
                var next = await folder.CreateUploadAsync("never.txt", cancellationToken: Token);

                await RefusedAsync("no parts to commit", () => next.CommitAsync(Token));
                await next.UploadPartAsync(1, Text("made"), Token);

                Assert.Equal("made", await ReadAsync(await (await next.CommitAsync(Token)).DownloadAsync(Token)));
            });
        }

        [Fact(DisplayName = @"FileUploadTests - 04 - Essbase_UploadsInParts_RefuseTheNamesTheServerRefuses_AndKeepTheOnesItKeeps"), Priority(04)]
        public async Task Essbase_UploadsInParts_RefuseTheNamesTheServerRefuses_AndKeepTheOnesItKeeps()
        {
            var server = GetEssServer();

            await RunAsync(server, async folder =>
            {
                // The server refuses a space in a name, and a name whose file type it does not know, when the upload is created.
                await RefusedAsync("space character", () => folder.CreateUploadAsync("sp ace.txt", false, Token));
                await RefusedAsync("not supported", () => folder.CreateUploadAsync("no_extension", false, Token));
                await RefusedAsync("not supported", () => folder.CreateUploadAsync("upper.TXT", false, Token));

                // The library refuses a name that is a path, as the server would take it for a folder inside this one, and a name that is blank.
                await Assert.ThrowsAsync<ArgumentException>(() => folder.CreateUploadAsync("inner/x.txt", false, Token));
                await Assert.ThrowsAsync<ArgumentException>(() => folder.CreateUploadAsync(" ", false, Token));

                Assert.Empty(await folder.GetFilesAsync(cancellationToken: Token));

                // The characters of a path that a request has to escape are kept in the name of the file.
                var awkward = await folder.CreateUploadAsync("é#%x.txt", cancellationToken: Token);

                await awkward.UploadPartAsync(1, Text("awkward"), Token);

                var file = await awkward.CommitAsync(Token);

                Assert.Equal("é#%x.txt", file.Name);
                Assert.Equal("awkward", await ReadAsync(await file.DownloadAsync(Token)));
                Assert.Equal(new[] { "é#%x.txt" }, (await folder.GetFilesAsync(cancellationToken: Token)).Select(item => item.Name));

                // A name filter finds the file that it names.
                var other = await folder.CreateUploadAsync("other.txt", cancellationToken: Token);

                await other.UploadPartAsync(1, Text("other"), Token);
                await other.CommitAsync(Token);

                Assert.Equal(new[] { "other.txt" }, folder.GetFiles("other").Select(item => item.Name));
                Assert.Equal(new[] { "other.txt" }, (await folder.GetFilesAsync("other", Token)).Select(item => item.Name));

                // A folder that is not there is refused when the upload is created.
                await folder.DeleteAsync(Token);
                await RefusedAsync("does not exist", () => folder.CreateUploadAsync("late.txt", false, Token));
            });
        }

        [Fact(DisplayName = @"FileUploadTests - 05 - Essbase_UploadsInParts_TakeAPartLargerThanTheSizeThatTheServerAsksFor"), Priority(05)]
        public async Task Essbase_UploadsInParts_TakeAPartLargerThanTheSizeThatTheServerAsksFor()
        {
            var server = GetEssServer();

            await RunAsync(server, async folder =>
            {
                var configuration = await folder.GetUploadConfigurationAsync(Token);

                _output.WriteLine(configuration.ToString());

                // The server says what size of part it asks for, and takes a part that is larger, a part that has nothing in it, and numbers that do not follow each
                // other, and keeps their order.
                var size  = (configuration.UploadPartSizeInMB + 1) * 1024 * 1024;
                var bytes = new byte[size];

                new Random(7).NextBytes(bytes);

                var upload = await folder.CreateUploadAsync("large.txt", cancellationToken: Token);

                await upload.UploadPartAsync(1, new MemoryStream(bytes), Token);
                await upload.UploadPartAsync(5, new MemoryStream(), Token);
                await upload.UploadPartAsync(40, new MemoryStream(new byte[] { 33 }), Token);

                Assert.Equal(new[] { 1, 5, 40 }, upload.Parts.Select(part => part.Number));

                var file = await upload.CommitAsync(Token);

                using var download = new MemoryStream();

                await (await file.DownloadAsync(Token)).CopyToAsync(download, Token);

                Assert.Equal(size + 1, download.Length);
                Assert.Equal(SHA256.HashData(bytes.Concat(new byte[] { 33 }).ToArray()), SHA256.HashData(download.ToArray()));
            });
        }

        [Fact(DisplayName = @"FileUploadTests - 06 - Essbase_UploadConfiguration_IsWhatTheServerHolds_AndTheLargestFileOfAFolderThatIsThere"), Priority(06)]
        public async Task Essbase_UploadConfiguration_IsWhatTheServerHolds_AndTheLargestFileOfAFolderThatIsThere()
        {
            var server = GetEssServer();

            await RunAsync(server, async folder =>
            {
                var configuration = await folder.GetUploadConfigurationAsync(Token);

                _output.WriteLine(configuration.ToString());

                Assert.True(configuration.UploadPartSizeInMB > 0);
                Assert.True(configuration.MaxAllowedUploadPartSizeInGB > 0);
                Assert.True(configuration.MaxNumAllowedParts > 0);
                Assert.True(configuration.UploadRetryCount > 0);
                Assert.True(configuration.PurgePartsAfterDays > 0);
                Assert.True(configuration.CleanUpPartsInterval > 0);
                Assert.True(configuration.MinFileSize >= 0);

                // The server gives the largest file of a folder that is there, and 0 for one that is not.
                Assert.True(configuration.MaxFileSize > configuration.MinFileSize);

                var root = await server.GetFolderAsync("/shared", Token);

                Assert.True((await root.GetUploadConfigurationAsync(Token)).MaxFileSize > 0);

                // The same as the sync member.
                Assert.Equal(configuration.UploadPartSizeInMB, folder.GetUploadConfiguration().UploadPartSizeInMB);

                await folder.DeleteAsync(Token);

                var gone = await folder.GetUploadConfigurationAsync(Token);

                Assert.Equal(0, gone.MaxFileSize);
                Assert.Equal(configuration.UploadPartSizeInMB, gone.UploadPartSizeInMB);
            });
        }

        [Fact(DisplayName = @"FileUploadTests - 07 - Essbase_ZipFiles_AreExtractedAsAJob_WhichFailsForAFileThatIsNotAZipFile_AndForOneThatIsGone"), Priority(07)]
        public async Task Essbase_ZipFiles_AreExtractedAsAJob_WhichFailsForAFileThatIsNotAZipFile_AndForOneThatIsGone()
        {
            var server = GetEssServer();

            await RunAsync(server, async folder =>
            {
                var zip = await UploadAsync(folder, "z.zip", Zip(("x1.txt", "one"), ("x2.txt", "two")));

                // The job is waited for, and is finished when it is given.
                var job = await zip.ExtractJobAsync(false, Token);

                _output.WriteLine($"{job.JobID} {job.JobStatus} {job.ErrorMessage}");

                Assert.True(job.JobID > 0);
                Assert.Equal(EssJobType.ExtractZip, job.JobType);
                Assert.Equal(EssJobStatus.Completed, job.JobStatus);
                Assert.Same(job, job.ThrowIfFailed());
                Assert.Equal(new[] { "x1.txt", "x2.txt", "z.zip" }, (await folder.GetFilesAsync(cancellationToken: Token)).Select(item => item.Name).Order(StringComparer.Ordinal));
                Assert.Equal("one", await ReadAsync(await (await folder.GetFileAsync("x1.txt", Token)).DownloadAsync(Token)));

                // The files that are in the folder are in the way of the job, whether it is asked to overwrite them or not, as the server does not follow the request to
                // overwrite for a job. The extraction that is not a job does overwrite them.
                foreach ( var overwrite in new[] { false, true } )
                {
                    var blocked = await zip.ExtractJobAsync(overwrite, Token);

                    _output.WriteLine($"{blocked.JobID} {blocked.JobStatus} {blocked.ErrorMessage}");

                    Assert.Equal(EssJobStatus.Failed, blocked.JobStatus);
                    Assert.Contains("already exists", blocked.ErrorMessage);
                    Assert.Contains("already exists", Assert.Throws<Exception>(() => blocked.ThrowIfFailed()).Message);
                }

                // The files are changed, so that what the extraction does to them is seen: the one that is not a job puts what the zip file holds in their place.
                var changed = await folder.CreateUploadAsync("x1.txt", true, Token);

                await changed.UploadPartAsync(1, Text("changed"), Token);
                await changed.CommitAsync(Token);

                Assert.Equal("changed", await ReadAsync(await (await folder.GetFileAsync("x1.txt", Token)).DownloadAsync(Token)));

                await zip.ExtractAsync(true, Token);

                Assert.Equal("one", await ReadAsync(await (await folder.GetFileAsync("x1.txt", Token)).DownloadAsync(Token)));
                Assert.Equal("two", await ReadAsync(await (await folder.GetFileAsync("x2.txt", Token)).DownloadAsync(Token)));

                // The server starts the job without looking at the file: a file that is not a zip file is the job's failure.
                var text = await UploadAsync(folder, "notzip.zip", Encoding.ASCII.GetBytes("not a zip file"));
                var bad  = await text.ExtractJobAsync(false, Token);

                _output.WriteLine($"{bad.JobID} {bad.JobStatus} {bad.ErrorMessage}");

                Assert.Equal(EssJobStatus.Failed, bad.JobStatus);
                Assert.Contains("zip END header not found", bad.ErrorMessage);
                Assert.Contains("zip END header not found", Assert.Throws<Exception>(() => bad.ThrowIfFailed()).Message);

                // So is a file that was deleted after the library found it.
                var gone = await UploadAsync(folder, "gone.zip", Zip(("y.txt", "y")));

                await gone.DeleteAsync(Token);

                var missing = await gone.ExtractJobAsync(false, Token);

                _output.WriteLine($"{missing.JobID} {missing.JobStatus} {missing.ErrorMessage}");

                Assert.Equal(EssJobStatus.Failed, missing.JobStatus);
                Assert.Contains("does not exist", missing.ErrorMessage);

                // With the extracted files gone, the sync member extracts them again.
                foreach ( var name in new[] { "x1.txt", "x2.txt" } )
                    await (await folder.GetFileAsync(name, Token)).DeleteAsync(Token);

                Assert.Equal(EssJobStatus.Completed, zip.ExtractJob().JobStatus);
                Assert.Equal("one", await ReadAsync(await (await folder.GetFileAsync("x1.txt", Token)).DownloadAsync(Token)));
            });
        }

        [Fact(DisplayName = @"FileUploadTests - 08 - Essbase_LcmZipFiles_GiveTheNamesOfTheirDatabases_AndAFileThatIsNotAZipFileIsRefused"), Priority(08)]
        public async Task Essbase_LcmZipFiles_GiveTheNamesOfTheirDatabases_AndAFileThatIsNotAZipFileIsRefused()
        {
            var server = GetEssServer();

            await RunAsync(server, async folder =>
            {
                // A zip file that is not an LCM export has no database, and a file that is not a zip file is refused by the server.
                var plain = await UploadAsync(folder, "plain.zip", Zip(("x1.txt", "one")));
                var text  = await UploadAsync(folder, "text.zip", Encoding.ASCII.GetBytes("not a zip file"));

                Assert.Empty(await plain.GetLcmDatabaseNamesAsync(Token));
                Assert.Empty(plain.GetLcmDatabaseNames());
                await RefusedAsync("zip END header not found", () => text.GetLcmDatabaseNamesAsync(Token));
                await RefusedAsync("is a directory", () => folder.GetLcmDatabaseNamesAsync(Token));

                // The LCM export of an application of these tests names its cube.
                var application = await server.CreateApplicationAsync(Application, Cube, cancellationToken: Token);

                // The server completes the export of a cube whose outline is empty with a warning that it cannot export the linked reporting objects of the cube,
                // which the library takes for a failure, so the job is run here, and the zip file that it makes is in the home folder of the user.
                var export = await server.CreateJob(new EssJobExportLcmOptions(Application, Cube, false, false, false, LcmZip, true)).ExecuteAsync(Token);

                Assert.True(export.JobStatus is EssJobStatus.Completed or EssJobStatus.CompletedWithWarnings, export.ErrorMessage);

                var home = await server.GetUserHomeFolderAsync(Token);
                var lcm  = await home.GetFileAsync(LcmZip, Token);

                Assert.Equal(new[] { Cube }, await lcm.GetLcmDatabaseNamesAsync(Token));
                Assert.Equal(new[] { Cube }, lcm.GetLcmDatabaseNames());
            });
        }

        [Fact(DisplayName = @"FileUploadTests - 09 - Essbase_ObjectStoreUri_IsRefusedByAServerThatDoesNotKeepItsFilesInAnObjectStore"), Priority(09)]
        public async Task Essbase_ObjectStoreUri_IsRefusedByAServerThatDoesNotKeepItsFilesInAnObjectStore()
        {
            var server = GetEssServer();

            await RunAsync(server, async folder =>
            {
                var file = await UploadAsync(folder, "x.zip", Zip(("x1.txt", "one")));

                await RefusedAsync("operation is not supported", () => file.GetObjectStoreUriAsync(Token));
                await RefusedAsync("operation is not supported", () => Task.Run(() => file.GetObjectStoreUri(), Token));
            });
        }

        [Fact(DisplayName = @"FileUploadTests - 10 - Essbase_ZipFilesOfSeveralLargeFiles_AreExtractedByAJobThatIsWaitedFor"), Priority(10)]
        public async Task Essbase_ZipFilesOfSeveralLargeFiles_AreExtractedByAJobThatIsWaitedFor()
        {
            var server = GetEssServer();

            await RunAsync(server, async folder =>
            {
                // Five files of 12 MB that do not compress, so that the job has something to do when it is first asked about.
                var random = new Random(11);

                using var stream = new MemoryStream();

                using ( var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true) )
                    for ( var number = 1; number <= 5; number++ )
                    {
                        var bytes = new byte[12 * 1024 * 1024];

                        random.NextBytes(bytes);

                        using var entry = archive.CreateEntry($"large{number}.txt", CompressionLevel.NoCompression).Open();

                        entry.Write(bytes, 0, bytes.Length);
                    }

                var zip   = await UploadAsync(folder, "large.zip", stream.ToArray());
                var watch = Stopwatch.StartNew();
                var job   = await zip.ExtractJobAsync(false, Token);

                _output.WriteLine($"Job {job.JobID} is {job.JobStatus} after {watch.Elapsed}.");

                Assert.Equal(EssJobStatus.Completed, job.ThrowIfFailed().JobStatus);
                Assert.Equal(new[] { "large.zip", "large1.txt", "large2.txt", "large3.txt", "large4.txt", "large5.txt" }, (await folder.GetFilesAsync(cancellationToken: Token)).Select(item => item.Name).Order(StringComparer.Ordinal));
            });
        }

        #region Helpers

        /// <summary>
        /// Runs the test with a new folder of these tests, and deletes the folder, the application and the zip file of the LCM export at the end, and at the
        /// start, should a failed run have left them.
        /// </summary>
        /// <param name="server">The server.</param>
        /// <param name="test">The test, which is given the folder.</param>
        private async Task RunAsync( IEssServer server, Func<IEssFolder, Task> test )
        {
            Exception failure = null;

            try
            {
                await CleanUpAsync(server);
                await test(await (await server.GetFolderAsync("/shared", Token)).CreateSubfolderAsync(FolderName, Token));
            }
            catch ( Exception exception )
            {
                failure = exception;
                throw;
            }
            finally
            {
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
        /// Deletes the folder, the application and the zip file of the LCM export of these tests, if the server has them, which it does when a failed run left them.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task CleanUpAsync( IEssServer server )
        {
            if ( (await server.GetApplicationsAsync(CancellationToken.None)).FirstOrDefault(candidate => candidate.Name == Application) is { } application )
                await application.DeleteAsync(CancellationToken.None);

            foreach ( var folder in await (await server.GetFolderAsync("/shared", CancellationToken.None)).GetFoldersAsync(FolderName, CancellationToken.None) )
                if ( folder.Name == FolderName )
                    await folder.DeleteAsync(CancellationToken.None);

            foreach ( var file in await (await server.GetUserHomeFolderAsync(CancellationToken.None)).GetFilesAsync(LcmZip, CancellationToken.None) )
                if ( file.Name == LcmZip )
                    await file.DeleteAsync(CancellationToken.None);
        }

        /// <summary>
        /// Asserts that the action is refused by the server: it throws an exception of the library, whose message has the server's refusal
        /// after it, which is HTTP 400, and the part of it that the given text names.
        /// </summary>
        /// <param name="reason">A part of the server's message.</param>
        /// <param name="action">The action.</param>
        private async Task RefusedAsync( string reason, Func<Task> action )
        {
            var exception = await Assert.ThrowsAsync<Exception>(action);

            _output.WriteLine(exception.Message);

            Assert.StartsWith("Unable to ", exception.Message);
            Assert.Contains("(BadRequest)", exception.Message);
            Assert.Contains(reason, exception.Message, StringComparison.OrdinalIgnoreCase);
            Assert.NotNull(exception.InnerException);
        }

        /// <summary>
        /// Uploads the bytes as a file of the folder in one part, and gives the file.
        /// </summary>
        /// <param name="folder">The folder.</param>
        /// <param name="name">The name of the file.</param>
        /// <param name="bytes">The bytes of the file.</param>
        private static async Task<IEssFile> UploadAsync( IEssFolder folder, string name, byte[] bytes )
        {
            var upload = await folder.CreateUploadAsync(name, cancellationToken: Token);

            await upload.UploadPartAsync(1, new MemoryStream(bytes), Token);

            return await upload.CommitAsync(Token);
        }

        /// <summary>
        /// Makes a zip file of the files, which are given by name and text.
        /// </summary>
        /// <param name="entries">The names and the texts.</param>
        private static byte[] Zip( params (string Name, string Text)[] entries )
        {
            using var stream = new MemoryStream();

            using ( var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true) )
                foreach ( var (name, text) in entries )
                    using ( var writer = new StreamWriter(archive.CreateEntry(name).Open()) )
                        writer.Write(text);

            return stream.ToArray();
        }

        /// <summary>
        /// Gives a stream of the text.
        /// </summary>
        /// <param name="text">The text.</param>
        private static MemoryStream Text( string text ) => new MemoryStream(Encoding.ASCII.GetBytes(text));

        /// <summary>
        /// Reads what the stream has to its end, and closes it.
        /// </summary>
        /// <param name="stream">The stream.</param>
        private static async Task<string> ReadAsync( Stream stream )
        {
            using ( stream )
            using ( var reader = new StreamReader(stream) )
                return await reader.ReadToEndAsync();
        }

        #endregion
    }
}
