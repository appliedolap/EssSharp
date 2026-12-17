using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Newtonsoft.Json.Linq;
using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of the upload of a file in parts, of the upload configuration, of the extraction of a zip file as a job, and of the
    /// names of the databases of an LCM zip file and the object store URI of a file, against a loopback stub that answers as the server does:
    /// the ID of an upload for one that was started, the entity tag of a part, the entity tag of a file that was committed, the ID of a job,
    /// and a refusal with the server's message.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class FileUploadTests
    {
        private const string _root   = "/essbase/rest/v1";
        private const string _files  = _root + "/files";
        private const string _folder = "/shared/Folder";

        #region Start

        [Theory(DisplayName = "FileUploadTests - CreateUploadAsync_PostsAnEmptyJson_AndGivesTheUpload"), InlineData(false), InlineData(true)]
        public async Task CreateUploadAsync_PostsAnEmptyJson_AndGivesTheUpload( bool overwrite )
        {
            using var stub = Stub();

            var folder = await GetFolderAsync(stub);
            var upload = await folder.CreateUploadAsync("big.txt", overwrite, TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();

            // The server refuses a request that is not JSON, though the request has nothing to say, and wants whether the upload adds to a file.
            Assert.Equal($"POST {_files}/upload-create/shared/Folder/big.txt?overwrite={(overwrite ? "true" : "false")} HTTP/1.1", RequestLine(request));
            Assert.Contains("Content-Type: application/json", request);
            Assert.Matches(@"(?im)^append: false\r?$", request);
            Assert.Equal("{}", Body(request));

            Assert.Equal("big.txt",                upload.Name);
            Assert.Equal(EssType.FileUpload,       upload.Type);
            Assert.Equal("upload-1",               upload.UploadId);
            Assert.Equal("/shared/Folder/big.txt", upload.FullPath);
            Assert.Same(folder,                    upload.Folder);
            Assert.Empty(upload.Parts);
        }

        [Fact(DisplayName = "FileUploadTests - CreateUpload_IsTheSyncCounterOfCreateUploadAsync")]
        public async Task CreateUpload_IsTheSyncCounterOfCreateUploadAsync()
        {
            using var stub = Stub();

            var folder = await GetFolderAsync(stub);
            var upload = await Task.Run(() => folder.CreateUpload("big.txt", true), TestContext.Current.CancellationToken);

            Assert.Equal("upload-1", upload.UploadId);
            Assert.Equal($"POST {_files}/upload-create/shared/Folder/big.txt?overwrite=true HTTP/1.1", RequestLine(stub.Requests.Last()));
        }

        [Theory(DisplayName = "FileUploadTests - CreateUploadAsync_GivenABlankNameOrAPath_Throws_AndAsksTheServerNothing")]
        [InlineData(null), InlineData(""), InlineData("   "), InlineData("sub/big.txt"), InlineData("/big.txt")]
        public async Task CreateUploadAsync_GivenABlankNameOrAPath_Throws_AndAsksTheServerNothing( string filename )
        {
            using var stub = Stub();

            var folder   = await GetFolderAsync(stub);
            var requests = stub.Requests.Count;

            await Assert.ThrowsAsync<ArgumentException>(() => folder.CreateUploadAsync(filename, false, TestContext.Current.CancellationToken));
            Assert.Throws<ArgumentException>(() => folder.CreateUpload(filename));

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "FileUploadTests - CreateUploadAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage")]
        public async Task CreateUploadAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""File with name 'big.txt' already exists"",""errorCode"":17}") : null);

            var folder    = await GetFolderAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => folder.CreateUploadAsync("big.txt", false, TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to create the upload of file ""big.txt"" to folder ""Folder""", exception.Message);
            Assert.Contains("already exists", exception.Message);
        }

        [Theory(DisplayName = "FileUploadTests - CreateUploadAsync_WhenTheServerAnswersNoUploadId_Throws"), InlineData("{}"), InlineData(@"{""uploadId"":""""}"), InlineData("")]
        public async Task CreateUploadAsync_WhenTheServerAnswersNoUploadId_Throws( string answer )
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.OK, answer) : null);

            var folder    = await GetFolderAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => folder.CreateUploadAsync("big.txt", false, TestContext.Current.CancellationToken));

            Assert.Contains("Received an empty or invalid response.", exception.Message);
        }

        [Fact(DisplayName = "FileUploadTests - CreateUploadAsync_GivenAnAwkwardName_EscapesItInThePath")]
        public async Task CreateUploadAsync_GivenAnAwkwardName_EscapesItInThePath()
        {
            using var stub = Stub();

            var folder = await GetFolderAsync(stub);

            await folder.CreateUploadAsync("é#%x.txt", false, TestContext.Current.CancellationToken);

            // The path of the file is one parameter of the request, whose slashes are escaped, and so are the characters that the name has to have escaped.
            Assert.Equal($"POST {_root}/files/upload-create/shared%2FFolder%2F%C3%A9%23%25x.txt?overwrite=false HTTP/1.1", RawRequestLine(stub.Requests.Last()));
        }

        #endregion

        #region Parts

        [Fact(DisplayName = "FileUploadTests - UploadPartAsync_PutsTheBytesAsAnOctetStream_AndGivesThePartWithItsEntityTag")]
        public async Task UploadPartAsync_PutsTheBytesAsAnOctetStream_AndGivesThePartWithItsEntityTag()
        {
            using var stub = Stub();

            var upload = await StartAsync(stub);
            var part   = await upload.UploadPartAsync(2, new MemoryStream(Encoding.ASCII.GetBytes("hello part two\n")), TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();

            Assert.Equal($"PUT {_files}/upload-part/shared/Folder/big.txt?partNum=2&uploadId=upload-1 HTTP/1.1", RequestLine(request));
            Assert.Contains("Content-Type: application/octet-stream", request);
            Assert.Equal("hello part two\n", Body(request));

            Assert.Equal((2, "etag-2"), (part.Number, part.ETag));
            Assert.Equal(new[] { (2, "etag-2") }, upload.Parts.Select(item => (item.Number, item.ETag)));
        }

        [Fact(DisplayName = "FileUploadTests - UploadPartAsync_ReadsTheStreamFromItsPosition")]
        public async Task UploadPartAsync_ReadsTheStreamFromItsPosition()
        {
            using var stub = Stub();

            var upload = await StartAsync(stub);
            var stream = new MemoryStream(Encoding.ASCII.GetBytes("skipped|kept"));

            stream.Position = 8;

            await upload.UploadPartAsync(1, stream, TestContext.Current.CancellationToken);

            Assert.Equal("kept", Body(stub.Requests.Last()));
        }

        [Fact(DisplayName = "FileUploadTests - UploadPartAsync_GivenAStreamWithNothingToRead_PutsAPartOfNoSize")]
        public async Task UploadPartAsync_GivenAStreamWithNothingToRead_PutsAPartOfNoSize()
        {
            using var stub = Stub();

            var upload = await StartAsync(stub);

            // An empty stream, and a stream that a failed upload of the part read to its end, are a part of no size, which the server takes, so the part
            // is sent as it is: the caller rewinds the stream, or gives the part a new one, before it uploads the part again.
            var read = new MemoryStream(new byte[] { 1, 2, 3 });

            read.Position = read.Length;

            await upload.UploadPartAsync(1, new MemoryStream(), TestContext.Current.CancellationToken);
            await upload.UploadPartAsync(2, read, TestContext.Current.CancellationToken);

            foreach ( var request in stub.Requests.Where(line => line.StartsWith("PUT ")) )
            {
                Assert.Contains("Content-Type: application/octet-stream", request);
                Assert.Equal(string.Empty, Body(request));
            }

            Assert.Equal(new[] { 1, 2 }, upload.Parts.Select(item => item.Number));
        }

        [Fact(DisplayName = "FileUploadTests - UploadPart_IsTheSyncCounterOfUploadPartAsync")]
        public async Task UploadPart_IsTheSyncCounterOfUploadPartAsync()
        {
            using var stub = Stub();

            var upload = await StartAsync(stub);
            var part   = await Task.Run(() => upload.UploadPart(3, new MemoryStream(new byte[] { 65 })), TestContext.Current.CancellationToken);

            Assert.Equal((3, "etag-3"), (part.Number, part.ETag));
            Assert.Contains("partNum=3&uploadId=upload-1", RequestLine(stub.Requests.Last()));
        }

        [Fact(DisplayName = "FileUploadTests - Parts_AreInTheOrderOfTheirNumbers_WhateverTheOrderTheyWereUploadedIn")]
        public async Task Parts_AreInTheOrderOfTheirNumbers_WhateverTheOrderTheyWereUploadedIn()
        {
            using var stub = Stub();

            var upload = await StartAsync(stub);

            foreach ( var number in new[] { 3, 1, 7, 2 } )
                await upload.UploadPartAsync(number, new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken);

            Assert.Equal(new[] { (1, "etag-1"), (2, "etag-2"), (3, "etag-3"), (7, "etag-7") }, upload.Parts.Select(item => (item.Number, item.ETag)));
        }

        [Fact(DisplayName = "FileUploadTests - UploadPartAsync_ForANumberThatWasUploaded_Throws_AndAsksTheServerNothing")]
        public async Task UploadPartAsync_ForANumberThatWasUploaded_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            var upload = await StartAsync(stub);

            await upload.UploadPartAsync(1, new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken);

            var requests = stub.Requests.Count;

            // The server keeps a part that is uploaded again beside the first, and then refuses the commit that is told of the number.
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => upload.UploadPartAsync(1, new MemoryStream(new byte[] { 2 }), TestContext.Current.CancellationToken));

            Assert.Contains("is uploaded already", exception.Message);
            Assert.Throws<InvalidOperationException>(() => upload.UploadPart(1, new MemoryStream(new byte[] { 2 })));

            Assert.Equal(requests, stub.Requests.Count);
            Assert.Equal(new[] { (1, "etag-1") }, upload.Parts.Select(item => (item.Number, item.ETag)));
        }

        [Fact(DisplayName = "FileUploadTests - UploadPartAsync_ForANumberThatIsBeingUploaded_Throws_AndTheUploadStillMakesThePart")]
        public async Task UploadPartAsync_ForANumberThatIsBeingUploaded_Throws_AndTheUploadStillMakesThePart()
        {
            using var release = new ManualResetEventSlim();

            // The server holds the first request of the part until it is let go.
            using var stub = Stub(refuse: line =>
            {
                if ( line.StartsWith("PUT ") )
                    release.Wait(TimeSpan.FromSeconds(30));

                return null;
            });

            var upload = await StartAsync(stub);
            var first  = upload.UploadPartAsync(1, new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken);

            while ( !stub.Requests.Any(request => request.StartsWith("PUT ")) )
                await Task.Delay(10, TestContext.Current.CancellationToken);

            await Assert.ThrowsAsync<InvalidOperationException>(() => upload.UploadPartAsync(1, new MemoryStream(new byte[] { 2 }), TestContext.Current.CancellationToken));

            release.Set();

            Assert.Equal((1, "etag-1"), ((await first).Number, (await first).ETag));
            Assert.Equal(1, stub.Requests.Count(request => request.StartsWith("PUT ")));
            Assert.Equal(new[] { 1 }, upload.Parts.Select(item => item.Number));
        }

        [Fact(DisplayName = "FileUploadTests - UploadPartAsync_ForANumberWhoseUploadFailed_UploadsItAgain")]
        public async Task UploadPartAsync_ForANumberWhoseUploadFailed_UploadsItAgain()
        {
            var puts = 0;

            using var stub = Stub(refuse: line => line.StartsWith("PUT ") && Interlocked.Increment(ref puts) is 1 ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Failed.""}") : null);

            var upload = await StartAsync(stub);

            await Assert.ThrowsAsync<Exception>(() => upload.UploadPartAsync(1, new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken));
            Assert.Empty(upload.Parts);

            await upload.UploadPartAsync(1, new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken);

            Assert.Equal(new[] { (1, "etag-1") }, upload.Parts.Select(item => (item.Number, item.ETag)));
        }

        [Theory(DisplayName = "FileUploadTests - UploadPartAsync_GivenANumberBelowOneOrNoStream_Throws_AndAsksTheServerNothing")]
        [InlineData(0), InlineData(-1), InlineData(int.MinValue)]
        public async Task UploadPartAsync_GivenANumberBelowOneOrNoStream_Throws_AndAsksTheServerNothing( int number )
        {
            using var stub = Stub();

            var upload   = await StartAsync(stub);
            var requests = stub.Requests.Count;

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => upload.UploadPartAsync(number, new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentNullException>(() => upload.UploadPartAsync(1, null, TestContext.Current.CancellationToken));
            Assert.Throws<ArgumentNullException>(() => upload.UploadPart(1, null));

            Assert.Equal(requests, stub.Requests.Count);
            Assert.Empty(upload.Parts);
        }

        [Fact(DisplayName = "FileUploadTests - UploadPartAsync_WhenTheServerRefuses_Throws_AndKeepsTheParts")]
        public async Task UploadPartAsync_WhenTheServerRefuses_Throws_AndKeepsTheParts()
        {
            using var stub = Stub(refuse: line => line.Contains("partNum=2") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Invalid Upload ID""}") : null);

            var upload = await StartAsync(stub);

            await upload.UploadPartAsync(1, new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken);

            var exception = await Assert.ThrowsAsync<Exception>(() => upload.UploadPartAsync(2, new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to upload part 2 of file ""big.txt""", exception.Message);
            Assert.Contains("Invalid Upload ID", exception.Message);
            Assert.Equal(new[] { 1 }, upload.Parts.Select(item => item.Number));
        }

        [Fact(DisplayName = "FileUploadTests - UploadPartAsync_WhenTheServerAnswersNoEntityTag_Throws")]
        public async Task UploadPartAsync_WhenTheServerAnswersNoEntityTag_Throws()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.OK, @"{""partNum"":1}") : null);

            var upload    = await StartAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => upload.UploadPartAsync(1, new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken));

            Assert.Contains("Received an empty or invalid response.", exception.Message);
            Assert.Empty(upload.Parts);
        }

        [Fact(DisplayName = "FileUploadTests - UploadPartAsync_AtTheSameTime_KeepsEveryPart")]
        public async Task UploadPartAsync_AtTheSameTime_KeepsEveryPart()
        {
            using var stub = Stub();

            var upload = await StartAsync(stub);

            await Task.WhenAll(Enumerable.Range(1, 8).Select(number => upload.UploadPartAsync(number, new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken)));

            Assert.Equal(Enumerable.Range(1, 8), upload.Parts.Select(item => item.Number));
        }

        #endregion

        #region Commit And Abort

        [Fact(DisplayName = "FileUploadTests - CommitAsync_TellsTheServerEveryPartByNumberAndEntityTag_AndGivesTheFile")]
        public async Task CommitAsync_TellsTheServerEveryPartByNumberAndEntityTag_AndGivesTheFile()
        {
            using var stub = Stub();

            var upload = await StartAsync(stub);

            await upload.UploadPartAsync(2, new MemoryStream(new byte[] { 2 }), TestContext.Current.CancellationToken);
            await upload.UploadPartAsync(1, new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken);

            var file    = await upload.CommitAsync(TestContext.Current.CancellationToken);
            var request = stub.Requests.Single(line => line.StartsWith("POST " + _files + "/upload-commit"));

            Assert.Equal($"POST {_files}/upload-commit/shared/Folder/big.txt?uploadId=upload-1 HTTP/1.1", RequestLine(request));
            Assert.Contains("Content-Type: application/json", request);
            Assert.Equal(new[] { ("1", "etag-1"), ("2", "etag-2") }, JObject.Parse(Body(request)).Properties().Select(property => (property.Name, (string)property.Value)));

            Assert.Equal("big.txt", file.Name);
            Assert.Equal("/shared/Folder/big.txt", file.FullPath);
            Assert.IsNotType<EssFolder>(file);
        }

        [Fact(DisplayName = "FileUploadTests - Commit_IsTheSyncCounterOfCommitAsync")]
        public async Task Commit_IsTheSyncCounterOfCommitAsync()
        {
            using var stub = Stub();

            var upload = await StartAsync(stub);

            await upload.UploadPartAsync(1, new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken);

            Assert.Equal("big.txt", (await Task.Run(() => upload.Commit(), TestContext.Current.CancellationToken)).Name);
        }

        [Fact(DisplayName = "FileUploadTests - CommitAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage")]
        public async Task CommitAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST " + _files + "/upload-commit") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""There are no parts to commit""}") : null);

            var upload    = await StartAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => upload.CommitAsync(TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to commit the upload of file ""big.txt""", exception.Message);
            Assert.Contains("There are no parts to commit", exception.Message);
        }

        [Fact(DisplayName = "FileUploadTests - CommitAsync_WhenTheServerAnswersNothing_Throws")]
        public async Task CommitAsync_WhenTheServerAnswersNothing_Throws()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST " + _files + "/upload-commit") ? (HttpStatusCode.OK, string.Empty) : null);

            var upload    = await StartAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => upload.CommitAsync(TestContext.Current.CancellationToken));

            Assert.Contains("Received an empty or invalid response.", exception.Message);
        }

        [Fact(DisplayName = "FileUploadTests - CommitAsync_WhileAPartIsBeingUploaded_Throws_AndAsksTheServerNothing")]
        public async Task CommitAsync_WhileAPartIsBeingUploaded_Throws_AndAsksTheServerNothing()
        {
            using var release = new ManualResetEventSlim();

            // The server holds the request of the part until it is let go.
            using var stub = Stub(refuse: line =>
            {
                if ( line.StartsWith("PUT ") )
                    release.Wait(TimeSpan.FromSeconds(30));

                return null;
            });

            var upload = await StartAsync(stub);
            var part   = upload.UploadPartAsync(2, new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken);

            while ( !stub.Requests.Any(request => request.StartsWith("PUT ")) )
                await Task.Delay(10, TestContext.Current.CancellationToken);

            // The file that the server makes may or may not have the part, so the library does not ask for it.
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => upload.CommitAsync(TestContext.Current.CancellationToken));

            Assert.Contains("Part 2", exception.Message);
            Assert.DoesNotContain(stub.Requests, request => request.Contains("/upload-commit"));

            release.Set();
            await part;

            Assert.Equal("big.txt", (await upload.CommitAsync(TestContext.Current.CancellationToken)).Name);
        }

        [Fact(DisplayName = "FileUploadTests - UploadAndCommit_ForAFolderWhosePathEndsInASlash_AskForTheSamePathAsAFolderWithoutIt")]
        public async Task UploadAndCommit_ForAFolderWhosePathEndsInASlash_AskForTheSamePathAsAFolderWithoutIt()
        {
            using var stub = Stub(refuse: line => line.StartsWith("GET " + _files + "/shared?") && line.Contains("filter=Folder") ?
                (HttpStatusCode.OK, @"{""items"":[{""name"":""Folder"",""fullPath"":""/shared/Folder/"",""type"":""folder""}]}") : null);

            var upload = await StartAsync(stub);

            Assert.Equal("/shared/Folder/big.txt", upload.FullPath);

            await upload.UploadPartAsync(1, new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken);
            await upload.AbortAsync(TestContext.Current.CancellationToken);

            foreach ( var request in stub.Requests.Where(request => request.Contains("/upload-") || request.Contains("/abort/")) )
                Assert.Contains("shared%2FFolder%2Fbig.txt", RawRequestLine(request));
        }

        [Fact(DisplayName = "FileUploadTests - CommitAsync_WhenTheFileIsNotInTheFolderAfterwards_Throws_AndSaysThatTheUploadWasCommitted")]
        public async Task CommitAsync_WhenTheFileIsNotInTheFolderAfterwards_Throws_AndSaysThatTheUploadWasCommitted()
        {
            var committed = false;

            using var stub = Stub(refuse: line =>
            {
                if ( line.StartsWith("POST " + _files + "/upload-commit") )
                    committed = true;

                return committed && line.StartsWith("GET ") && line.Contains("/files/shared%2FFolder?") ? (HttpStatusCode.OK, @"{""items"":[]}") : null;
            });

            var upload    = await StartAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => upload.CommitAsync(TestContext.Current.CancellationToken));

            // The server made the file, so this is not a commit that failed, as a caller who took it for one would commit, abort or make the upload again.
            Assert.DoesNotContain("Unable to commit", exception.Message);
            Assert.StartsWith(@"The upload of file ""big.txt"" was committed", exception.Message);
            Assert.Contains("File not found.", exception.Message);
            Assert.NotNull(exception.InnerException);
            Assert.Equal(1, stub.Requests.Count(line => line.StartsWith("POST " + _files + "/upload-commit")));
        }

        [Fact(DisplayName = "FileUploadTests - AnUploadThatWasCommitted_IsRefusedByTheServer_WithAMessageThatSaysItWasCommitted")]
        public async Task AnUploadThatWasCommitted_IsRefusedByTheServer_WithAMessageThatSaysItWasCommitted()
        {
            var committed = false;

            // The server knows an upload by its ID alone, and has none once it is committed.
            using var stub = Stub(refuse: line =>
            {
                if ( line.StartsWith("POST " + _files + "/upload-commit") && !committed )
                {
                    committed = true;

                    return null;
                }

                return committed && (line.StartsWith("DELETE ") || line.StartsWith("PUT ") || line.StartsWith("POST " + _files + "/upload-commit")) ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Invalid Upload ID""}") : null;
            });

            var upload = await StartAsync(stub);

            await upload.UploadPartAsync(1, new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken);
            await upload.CommitAsync(TestContext.Current.CancellationToken);

            foreach ( var action in new Func<Task>[]
            {
                () => upload.CommitAsync(TestContext.Current.CancellationToken),
                () => upload.AbortAsync(TestContext.Current.CancellationToken),
                () => upload.UploadPartAsync(2, new MemoryStream(new byte[] { 1 }), TestContext.Current.CancellationToken)
            } )
            {
                var exception = await Assert.ThrowsAsync<Exception>(action);

                Assert.Contains("Invalid Upload ID", exception.Message);
                Assert.EndsWith("The upload was committed, which spends its ID.", exception.Message);
            }
        }

        [Fact(DisplayName = "FileUploadTests - AbortAsync_DeletesTheUploadByItsId")]
        public async Task AbortAsync_DeletesTheUploadByItsId()
        {
            using var stub = Stub();

            var upload = await StartAsync(stub);

            await upload.AbortAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"DELETE {_files}/abort/shared/Folder/big.txt?uploadId=upload-1 HTTP/1.1", RequestLine(stub.Requests.Last()));

            await Task.Run(() => upload.Abort(), TestContext.Current.CancellationToken);

            Assert.Equal(2, stub.Requests.Count(request => request.StartsWith("DELETE ")));
        }

        [Fact(DisplayName = "FileUploadTests - AbortAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage")]
        public async Task AbortAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(refuse: line => line.StartsWith("DELETE ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Invalid Upload ID""}") : null);

            var upload    = await StartAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => upload.AbortAsync(TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to abort the upload of file ""big.txt""", exception.Message);
            Assert.Contains("Invalid Upload ID", exception.Message);

            // An upload that was not committed is not said to be.
            Assert.DoesNotContain("committed", exception.Message);
        }

        [Fact(DisplayName = "FileUploadTests - EveryAsyncMember_WhenCancelled_ThrowsTheCancellationAsItIs")]
        public async Task EveryAsyncMember_WhenCancelled_ThrowsTheCancellationAsItIs()
        {
            using var stub      = Stub();
            using var cancelled = new CancellationTokenSource();

            var folder = await GetFolderAsync(stub);
            var upload = await folder.CreateUploadAsync("big.txt", false, TestContext.Current.CancellationToken);
            var zip    = await folder.GetFileAsync("z.zip", TestContext.Current.CancellationToken);

            cancelled.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => folder.CreateUploadAsync("other.txt", false, cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => folder.GetUploadConfigurationAsync(cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => upload.UploadPartAsync(1, new MemoryStream(new byte[] { 1 }), cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => upload.CommitAsync(cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => upload.AbortAsync(cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => zip.ExtractJobAsync(false, cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => zip.GetLcmDatabaseNamesAsync(cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => zip.GetObjectStoreUriAsync(cancelled.Token));
        }

        #endregion

        #region Upload Configuration

        [Fact(DisplayName = "FileUploadTests - GetUploadConfigurationAsync_GivesWhatTheServerHolds_ForThePathOfTheFolder")]
        public async Task GetUploadConfigurationAsync_GivesWhatTheServerHolds_ForThePathOfTheFolder()
        {
            using var stub = Stub();

            var folder        = await GetFolderAsync(stub);
            var configuration = await folder.GetUploadConfigurationAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_files}/uploadconfig?path=/shared/Folder HTTP/1.1", RequestLine(stub.Requests.Last()));
            Assert.Contains("Accept: application/json", stub.Requests.Last());

            Assert.Equal(10,           configuration.UploadPartSizeInMB);
            Assert.Equal(11,           configuration.MaxAllowedUploadPartSizeInGB);
            Assert.Equal(10000,        configuration.MaxNumAllowedParts);
            Assert.Equal(3,            configuration.UploadRetryCount);
            Assert.Equal(7,            configuration.PurgePartsAfterDays);
            Assert.Equal(8,            configuration.CleanUpPartsInterval);
            Assert.Equal(1,            configuration.MinFileSize);
            Assert.Equal(704237676134, configuration.MaxFileSize);

            Assert.Equal(configuration.MaxFileSize, (await Task.Run(() => folder.GetUploadConfiguration(), TestContext.Current.CancellationToken)).MaxFileSize);
        }

        [Fact(DisplayName = "FileUploadTests - GetUploadConfigurationAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage")]
        public async Task GetUploadConfigurationAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(refuse: line => line.Contains("/uploadconfig") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Refused.""}") : null);

            var folder    = await GetFolderAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => folder.GetUploadConfigurationAsync(TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to get the upload configuration of folder ""Folder""", exception.Message);
            Assert.Contains("Refused.", exception.Message);
        }

        #endregion

        #region Zip Files

        [Fact(DisplayName = "FileUploadTests - ExtractJobAsync_StartsTheJob_WaitsForIt_AndGivesTheFinishedJob")]
        public async Task ExtractJobAsync_StartsTheJob_WaitsForIt_AndGivesTheFinishedJob()
        {
            var polls = 0;

            using var stub = Stub(refuse: line =>
            {
                if ( line.StartsWith("POST " + _files + "/actions/extractJob") )
                    return (HttpStatusCode.OK, @"{""message"":""Job 30 is initiated to extract zip file z.zip"",""jobID"":30}");

                // The job is in progress on the first poll.
                if ( line.StartsWith("GET " + _root + "/jobs/30") )
                    return (HttpStatusCode.OK, Interlocked.Increment(ref polls) is 1 ? @"{""job_ID"":30,""statusCode"":100}" : Job(30, 200, "Completed", string.Empty));

                return null;
            });

            var file = await GetZipAsync(stub);
            var job  = await file.ExtractJobAsync(true, TestContext.Current.CancellationToken);

            var request = stub.Requests.Single(line => line.StartsWith("POST " + _files + "/actions/extractJob"));

            Assert.Equal($"POST {_files}/actions/extractJob?overwrite=true HTTP/1.1", RequestLine(request));
            Assert.Equal("/shared/Folder/z.zip", (string)JObject.Parse(Body(request))["path"]);

            Assert.Equal(30,                     job.JobID);
            Assert.Equal(EssJobStatus.Completed, job.JobStatus);
            Assert.Equal(EssJobType.ExtractZip,  job.JobType);
            Assert.Equal(string.Empty,           job.ErrorMessage);
            Assert.Equal(2, polls);

            Assert.Same(job, job.ThrowIfFailed());
        }

        [Fact(DisplayName = "FileUploadTests - ExtractJobAsync_WhenTheJobFails_GivesTheFailedJob_WhoseMessageIsThrownByThrowIfFailed")]
        public async Task ExtractJobAsync_WhenTheJobFails_GivesTheFailedJob_WhoseMessageIsThrownByThrowIfFailed()
        {
            using var stub = Stub(refuse: line =>
                line.StartsWith("POST " + _files + "/actions/extractJob") ? (HttpStatusCode.OK, @"{""message"":""Job 31 is initiated to extract zip file z.zip"",""jobID"":31}") :
                line.StartsWith("GET " + _root + "/jobs/31")              ? (HttpStatusCode.OK, Job(31, 400, "Failed", "zip END header not found")) : null);

            var job = await (await GetZipAsync(stub)).ExtractJobAsync(false, TestContext.Current.CancellationToken);

            Assert.Equal(EssJobStatus.Failed, job.JobStatus);
            Assert.Equal("zip END header not found", job.ErrorMessage);
            Assert.Contains("zip END header not found", Assert.Throws<Exception>(() => job.ThrowIfFailed()).Message);
            Assert.Equal($"POST {_files}/actions/extractJob?overwrite=false HTTP/1.1", RequestLine(stub.Requests.Single(line => line.StartsWith("POST " + _files + "/actions/extractJob"))));
        }

        [Fact(DisplayName = "FileUploadTests - ExtractJob_IsTheSyncCounterOfExtractJobAsync")]
        public async Task ExtractJob_IsTheSyncCounterOfExtractJobAsync()
        {
            using var stub = Stub(refuse: line =>
                line.StartsWith("POST " + _files + "/actions/extractJob") ? (HttpStatusCode.OK, @"{""jobID"":32}") :
                line.StartsWith("GET " + _root + "/jobs/32")              ? (HttpStatusCode.OK, Job(32, 200, "Completed", string.Empty)) : null);

            var file = await GetZipAsync(stub);

            Assert.Equal(32, (await Task.Run(() => file.ExtractJob(), TestContext.Current.CancellationToken)).JobID);
        }

        [Fact(DisplayName = "FileUploadTests - ExtractJobAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage")]
        public async Task ExtractJobAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST " + _files + "/actions/extractJob") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Refused.""}") : null);

            var file      = await GetZipAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => file.ExtractJobAsync(false, TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to extract the zip file ""z.zip"" as a job.", exception.Message);
            Assert.Contains("Refused.", exception.Message);
        }

        [Theory(DisplayName = "FileUploadTests - ExtractJobAsync_WhenTheServerAnswersNoJobId_Throws_AndPollsNoJob"), InlineData(@"{""message"":""Job started""}"), InlineData("{}"), InlineData("")]
        public async Task ExtractJobAsync_WhenTheServerAnswersNoJobId_Throws_AndPollsNoJob( string answer )
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST " + _files + "/actions/extractJob") ? (HttpStatusCode.OK, answer) : null);

            var file      = await GetZipAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => file.ExtractJobAsync(false, TestContext.Current.CancellationToken));

            Assert.Contains("Received an empty or invalid response.", exception.Message);
            Assert.DoesNotContain(stub.Requests, request => request.Contains("/jobs/"));
        }

        [Fact(DisplayName = "FileUploadTests - ExtractJobAsync_WhenCancelledWhileWaiting_StopsTheWaitAsItIs")]
        public async Task ExtractJobAsync_WhenCancelledWhileWaiting_StopsTheWaitAsItIs()
        {
            using var stub = Stub(refuse: line =>
                line.StartsWith("POST " + _files + "/actions/extractJob") ? (HttpStatusCode.OK, @"{""jobID"":33}") :
                line.StartsWith("GET " + _root + "/jobs/33")              ? (HttpStatusCode.OK, @"{""job_ID"":33,""statusCode"":100}") : null);

            using var cancelled = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

            var file = await GetZipAsync(stub);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => file.ExtractJobAsync(false, cancelled.Token));
        }

        [Fact(DisplayName = "FileUploadTests - GetLcmDatabaseNamesAsync_GivesTheNamesTheServerAnswers_ForThePathOfTheFile")]
        public async Task GetLcmDatabaseNamesAsync_GivesTheNamesTheServerAnswers_ForThePathOfTheFile()
        {
            using var stub = Stub(refuse: line => line.Contains("/getDatabasesFromLCMZip") ? (HttpStatusCode.OK, @"[""Basic"",""Interntl""]") : null);

            var file = await GetZipAsync(stub);

            Assert.Equal(new[] { "Basic", "Interntl" }, await file.GetLcmDatabaseNamesAsync(TestContext.Current.CancellationToken));
            Assert.Equal($"GET {_files}/getDatabasesFromLCMZip?zipFileName=/shared/Folder/z.zip HTTP/1.1", RequestLine(stub.Requests.Last()));

            Assert.Equal(new[] { "Basic", "Interntl" }, await Task.Run(() => file.GetLcmDatabaseNames(), TestContext.Current.CancellationToken));
        }

        [Theory(DisplayName = "FileUploadTests - GetLcmDatabaseNamesAsync_ForAZipFileThatIsNotAnLcmExport_GivesNoName"), InlineData("[]"), InlineData("")]
        public async Task GetLcmDatabaseNamesAsync_ForAZipFileThatIsNotAnLcmExport_GivesNoName( string answer )
        {
            using var stub = Stub(refuse: line => line.Contains("/getDatabasesFromLCMZip") ? (HttpStatusCode.OK, answer) : null);

            var file = await GetZipAsync(stub);

            Assert.Empty(await file.GetLcmDatabaseNamesAsync(TestContext.Current.CancellationToken));
        }

        [Fact(DisplayName = "FileUploadTests - GetLcmDatabaseNamesAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage")]
        public async Task GetLcmDatabaseNamesAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(refuse: line => line.Contains("/getDatabasesFromLCMZip") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""zip END header not found""}") : null);

            var file      = await GetZipAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => file.GetLcmDatabaseNamesAsync(TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to get the names of the databases of the LCM zip file ""z.zip""", exception.Message);
            Assert.Contains("zip END header not found", exception.Message);
        }

        #endregion

        #region Object Store

        [Fact(DisplayName = "FileUploadTests - GetObjectStoreUriAsync_AsksForText_ForThePathOfTheFile")]
        public async Task GetObjectStoreUriAsync_AsksForText_ForThePathOfTheFile()
        {
            using var stub = Stub(refuse: line => line.Contains("/getobjectstoreuri") ? (HttpStatusCode.OK, "https://store.example/b/n/o/z.zip") : null);

            stub.ContentType = "text/plain";

            var file = await GetZipAsync(stub);

            Assert.Equal("https://store.example/b/n/o/z.zip", await file.GetObjectStoreUriAsync(TestContext.Current.CancellationToken));
            Assert.Equal($"GET {_files}/getobjectstoreuri?path=/shared/Folder/z.zip HTTP/1.1", RequestLine(stub.Requests.Last()));

            // The server answers a request that does not ask for text with 406.
            Assert.Contains("Accept: text/plain", stub.Requests.Last());

            Assert.Equal("https://store.example/b/n/o/z.zip", await Task.Run(() => file.GetObjectStoreUri(), TestContext.Current.CancellationToken));
        }

        [Fact(DisplayName = "FileUploadTests - GetObjectStoreUriAsync_WhenTheServerAnswersNothing_Throws")]
        public async Task GetObjectStoreUriAsync_WhenTheServerAnswersNothing_Throws()
        {
            using var stub = Stub(refuse: line => line.Contains("/getobjectstoreuri") ? (HttpStatusCode.OK, string.Empty) : null);

            var file      = await GetZipAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => file.GetObjectStoreUriAsync(TestContext.Current.CancellationToken));

            Assert.Contains("Received an empty or invalid response.", exception.Message);
        }

        [Fact(DisplayName = "FileUploadTests - GetObjectStoreUriAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage")]
        public async Task GetObjectStoreUriAsync_WhenTheServerRefuses_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(refuse: line => line.Contains("/getobjectstoreuri") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Specified operation is not supported""}") : null);

            var file      = await GetZipAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => file.GetObjectStoreUriAsync(TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to get the object store URI of ""z.zip""", exception.Message);
            Assert.Contains("Specified operation is not supported", exception.Message);
        }

        #endregion

        #region Names Of Files

        [Fact(DisplayName = "FileUploadTests - GetFiles_GivesTheNameFilterToTheServer_AsGetFilesAsyncDoes")]
        public async Task GetFiles_GivesTheNameFilterToTheServer_AsGetFilesAsyncDoes()
        {
            using var stub = Stub();

            var folder = await GetFolderAsync(stub);

            await Task.Run(() => folder.GetFiles("big"), TestContext.Current.CancellationToken);

            Assert.Contains("filter=big", RequestLine(stub.Requests.Last()));
        }

        #endregion

        #region Helpers

        private static string Job( int jobId, int statusCode, string statusMessage, string errorMessage ) =>
            $@"{{""job_ID"":{jobId},""jobType"":""Extract zip file"",""jobfileName"":""/shared/Folder/z.zip"",""statusCode"":{statusCode},""statusMessage"":""{statusMessage}"",""jobOutputInfo"":{{""errorMessage"":""{errorMessage}""}}}}";

        /// <summary>
        /// Gets the folder that the uploads are made to.
        /// </summary>
        /// <param name="stub">The stub that answers as the server.</param>
        private static async Task<IEssFolder> GetFolderAsync( LoopbackEssbaseStub stub ) =>
            await new EssServer(stub.BasePath, "admin", "password").GetFolderAsync(_folder, TestContext.Current.CancellationToken);

        /// <summary>
        /// Gets the zip file that the folder has.
        /// </summary>
        /// <param name="stub">The stub that answers as the server.</param>
        private static async Task<IEssFile> GetZipAsync( LoopbackEssbaseStub stub ) =>
            await (await GetFolderAsync(stub)).GetFileAsync("z.zip", TestContext.Current.CancellationToken);

        /// <summary>
        /// Starts the upload of big.txt to the folder.
        /// </summary>
        /// <param name="stub">The stub that answers as the server.</param>
        private static async Task<IEssFileUpload> StartAsync( LoopbackEssbaseStub stub ) =>
            await (await GetFolderAsync(stub)).CreateUploadAsync("big.txt", false, TestContext.Current.CancellationToken);

        /// <summary>
        /// Gives the first line of a request, which has its method and path, with the escapes of its path and query undone.
        /// </summary>
        /// <param name="request">The request.</param>
        private static string RequestLine( string request ) => Uri.UnescapeDataString(RawRequestLine(request));

        /// <summary>
        /// Gives the first line of a request as it was sent, with the escapes of its path and query.
        /// </summary>
        /// <param name="request">The request.</param>
        private static string RawRequestLine( string request ) => request.Substring(0, request.IndexOf("\r\n", StringComparison.Ordinal));

        /// <summary>
        /// Gives the body of a request.
        /// </summary>
        /// <param name="request">The request.</param>
        private static string Body( string request ) => request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);

        /// <summary>
        /// Makes a stub that answers as the server does for a folder that is /shared/Folder, with the files big.txt and z.zip, and uploads with IDs from upload-1 on, and parts with
        /// the entity tag etag-n for the part n.
        /// </summary>
        /// <param name="refuse">Answers a request line, or gives null for one that the stub answers.</param>
        private static LoopbackEssbaseStub Stub( Func<string, (HttpStatusCode StatusCode, string Body)?> refuse = null )
        {
            var uploads = 0;

            return new LoopbackEssbaseStub()
            {
                ResponseProvider = requestLine =>
                {
                    if ( refuse?.Invoke(requestLine) is { } answer )
                        return answer;

                    var parts = requestLine.Split(' ');
                    var path  = Uri.UnescapeDataString(parts[1].Split('?')[0]);

                    switch ( parts[0] )
                    {
                        case "GET":
                            // The root folders, then the folders of /shared, then the files of /shared/Folder.
                            if ( path == _files )
                                return (HttpStatusCode.OK, @"{""items"":[{""name"":""shared"",""fullPath"":""/shared"",""type"":""folder""}]}");

                            if ( path == _files + "/shared" )
                                return (HttpStatusCode.OK, @"{""items"":[{""name"":""Folder"",""fullPath"":""/shared/Folder"",""type"":""folder""}]}");

                            if ( path == _files + "/shared/Folder" )
                                return (HttpStatusCode.OK, @"{""items"":[{""name"":""big.txt"",""fullPath"":""/shared/Folder/big.txt"",""type"":""txt""},{""name"":""z.zip"",""fullPath"":""/shared/Folder/z.zip"",""type"":""zip""}]}");

                            if ( path == _files + "/uploadconfig" )
                                return (HttpStatusCode.OK, @"{""uploadPartSizeInMB"":10,""maxAllowedUploadPartSizeInGB"":11,""maxNumAllowedParts"":10000,""uploadeRetryCount"":3,""purgePartsAfterDays"":7,""cleanUpPartsInterval"":8,""minFileSize"":1,""maxFileSize"":704237676134}");

                            break;

                        case "POST":
                            if ( path.StartsWith(_files + "/upload-create/") )
                                return (HttpStatusCode.OK, $@"{{""uploadId"":""upload-{Interlocked.Increment(ref uploads)}""}}");

                            if ( path.StartsWith(_files + "/upload-commit/") )
                                return (HttpStatusCode.OK, @"{""etag"":""committed""}");

                            break;

                        case "PUT":
                            if ( path.StartsWith(_files + "/upload-part/") )
                            {
                                var number = requestLine.Split(new[] { "partNum=" }, StringSplitOptions.None)[1].Split('&')[0];

                                return (HttpStatusCode.OK, $@"{{""partNum"":{number},""response"":{{""etag"":""etag-{number}""}}}}");
                            }

                            break;

                        case "DELETE":
                            if ( path.StartsWith(_files + "/abort/") )
                                return (HttpStatusCode.NoContent, string.Empty);

                            break;
                    }

                    return (HttpStatusCode.OK, "{}");
                }
            };
        }

        #endregion
    }
}
