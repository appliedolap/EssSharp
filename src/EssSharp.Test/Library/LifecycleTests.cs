using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

using Newtonsoft.Json.Linq;
using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of the lifecycle of a cube and of an application (<see cref="IEssCube.Start"/>, <see cref="IEssCube.Stop"/>,
    /// <see cref="IEssCube.Copy(string, string)"/>, <see cref="IEssCube.Rename(string)"/>, <see cref="IEssCube.Delete"/> and
    /// <see cref="IEssApplication.Rename(string)"/>) against a loopback stub that scripts the server's responses and keeps the
    /// requests it receives.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class LifecycleTests
    {
        private const string _basePath = "/essbase/rest/v1";

        #region Cube Status

        [Theory(DisplayName = "LifecycleTests - Status_ReadsTheStatusTheServerReports")]
        [InlineData("started", EssApplicationStatus.Started)]
        [InlineData("stopped", EssApplicationStatus.Stopped)]
        [InlineData("STOPPED", EssApplicationStatus.Stopped)]
        [InlineData("loading", EssApplicationStatus.Unknown)]
        [InlineData(null,      EssApplicationStatus.Unknown)]
        public async Task Status_ReadsTheStatusTheServerReports( string reported, EssApplicationStatus expected )
        {
            using var stub = Stub(cubeStatus: reported);

            var cube = await GetCubeAsync(stub);

            Assert.Equal(expected, cube.Status);
        }

        #endregion

        #region Start and Stop

        [Fact(DisplayName = "LifecycleTests - StartAsync_PutsTheStartActionToTheCube_AndReportsItStarted")]
        public async Task StartAsync_PutsTheStartActionToTheCube_AndReportsItStarted()
        {
            using var stub = Stub(cubeStatus: "stopped");

            var cube = await GetCubeAsync(stub);

            Assert.Equal(EssApplicationStatus.Stopped, cube.Status);

            await cube.StartAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"PUT {_basePath}/applications/Sample/databases/Basic?action=Start ", stub.Requests.Last());
            Assert.Equal(EssApplicationStatus.Started, cube.Status);
        }

        [Fact(DisplayName = "LifecycleTests - StopAsync_PutsTheStopActionToTheCube_AndReportsItStopped")]
        public async Task StopAsync_PutsTheStopActionToTheCube_AndReportsItStopped()
        {
            using var stub = Stub(cubeStatus: "started");

            var cube = await GetCubeAsync(stub);

            await cube.StopAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"PUT {_basePath}/applications/Sample/databases/Basic?action=Stop ", stub.Requests.Last());
            Assert.Equal(EssApplicationStatus.Stopped, cube.Status);
        }

        [Fact(DisplayName = "LifecycleTests - StartAsync_Refused_ThrowsWithTheServersMessage_AndKeepsTheStatus")]
        public async Task StartAsync_Refused_ThrowsWithTheServersMessage_AndKeepsTheStatus()
        {
            using var stub = Stub(cubeStatus: "stopped", refuse: requestLine => requestLine.StartsWith("PUT ")
                ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Invalid Action. Action is not supported.""}")
                : null);

            var cube      = await GetCubeAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => cube.StartAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to start cube ""Basic"".", exception.Message);
            Assert.Contains("Invalid Action. Action is not supported.", exception.Message);

            Assert.Equal(EssApplicationStatus.Stopped, cube.Status);
        }

        #endregion

        #region Copy

        [Fact(DisplayName = "LifecycleTests - CopyAsync_CopiesTheCubeWithinItsApplication_ByDefault")]
        public async Task CopyAsync_CopiesTheCubeWithinItsApplication_ByDefault()
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub);

            await cube.CopyAsync("Basic2", cancellationToken: TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();

            Assert.StartsWith($"POST {_basePath}/applications/Sample/databases/actions/copy ", request);

            // The cube is named as the application in the path knows it, and the copy is in that application.
            var body = JObject.Parse(Body(request));

            Assert.Equal("Basic",  (string)body["from"]);
            Assert.Equal("Basic2", (string)body["to"]["database"]);
            Assert.Equal("Sample", (string)body["to"]["application"]);
        }

        [Fact(DisplayName = "LifecycleTests - CopyAsync_WithAnApplication_CopiesTheCubeToIt")]
        public async Task CopyAsync_WithAnApplication_CopiesTheCubeToIt()
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub);

            await cube.CopyAsync("Basic2", "Other", TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();

            // The request is still to the application of the cube being copied.
            Assert.StartsWith($"POST {_basePath}/applications/Sample/databases/actions/copy ", request);

            var body = JObject.Parse(Body(request));

            Assert.Equal("Basic",  (string)body["from"]);
            Assert.Equal("Basic2", (string)body["to"]["database"]);
            Assert.Equal("Other",  (string)body["to"]["application"]);
        }

        [Theory(DisplayName = "LifecycleTests - CopyAsync_WithABlankName_Throws_AndAsksTheServerNothing")]
        [InlineData("")]
        [InlineData("  ")]
        [InlineData(null)]
        public async Task CopyAsync_WithABlankName_Throws_AndAsksTheServerNothing( string copyName )
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var requests = stub.Requests.Count;

            await Assert.ThrowsAsync<ArgumentException>(() => cube.CopyAsync(copyName, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "LifecycleTests - CopyAsync_Refused_ThrowsWithTheServersMessage")]
        public async Task CopyAsync_Refused_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(refuse: requestLine => requestLine.StartsWith("POST ")
                ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Database Basic2 already exists"",""errorCode"":1051033}")
                : null);

            var cube      = await GetCubeAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => cube.CopyAsync("Basic2", cancellationToken: TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to copy cube ""Basic"" to ""Basic2"".", exception.Message);
            Assert.Contains("Database Basic2 already exists", exception.Message);
        }

        #endregion

        #region Rename

        [Fact(DisplayName = "LifecycleTests - Cube_RenameAsync_PostsTheRename_AndTheCubeHasTheNewName")]
        public async Task Cube_RenameAsync_PostsTheRename_AndTheCubeHasTheNewName()
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub);

            await cube.RenameAsync("Renamed", TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();

            Assert.StartsWith($"POST {_basePath}/applications/Sample/databases/actions/rename ", request);

            var body = JObject.Parse(Body(request));

            Assert.Equal("Basic",   (string)body["from"]);
            Assert.Equal("Renamed", (string)body["to"]);

            Assert.Equal("Renamed", cube.Name);

            // What the cube does from then on, it does under its new name.
            await cube.StopAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"PUT {_basePath}/applications/Sample/databases/Renamed?action=Stop ", stub.Requests.Last());
        }

        [Fact(DisplayName = "LifecycleTests - Cube_RenameAsync_Refused_ThrowsWithTheServersMessage_AndKeepsTheName")]
        public async Task Cube_RenameAsync_Refused_ThrowsWithTheServersMessage_AndKeepsTheName()
        {
            using var stub = Stub(refuse: requestLine => requestLine.StartsWith("POST ")
                ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Database Renamed already exists"",""errorCode"":1051033}")
                : null);

            var cube      = await GetCubeAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => cube.RenameAsync("Renamed", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to rename cube ""Basic"" to ""Renamed"".", exception.Message);
            Assert.Contains("Database Renamed already exists", exception.Message);

            Assert.Equal("Basic", cube.Name);
        }

        [Theory(DisplayName = "LifecycleTests - Cube_RenameAsync_WithABlankName_Throws_AndAsksTheServerNothing")]
        [InlineData("")]
        [InlineData("  ")]
        [InlineData(null)]
        public async Task Cube_RenameAsync_WithABlankName_Throws_AndAsksTheServerNothing( string newName )
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var requests = stub.Requests.Count;

            await Assert.ThrowsAsync<ArgumentException>(() => cube.RenameAsync(newName, TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
            Assert.Equal("Basic", cube.Name);
        }

        [Fact(DisplayName = "LifecycleTests - Application_RenameAsync_PostsTheRename_AndTheApplicationAndItsCubesUseTheNewName")]
        public async Task Application_RenameAsync_PostsTheRename_AndTheApplicationAndItsCubesUseTheNewName()
        {
            using var stub = Stub();

            var application = await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken);
            var cube        = await application.GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            await application.RenameAsync("Renamed", TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();

            Assert.StartsWith($"POST {_basePath}/applications/actions/rename ", request);

            var body = JObject.Parse(Body(request));

            Assert.Equal("Sample",  (string)body["from"]);
            Assert.Equal("Renamed", (string)body["to"]);

            Assert.Equal("Renamed", application.Name);
            Assert.Equal("Renamed", cube.Application.Name);

            // The application's cubes are in the renamed application from then on.
            await cube.StopAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"PUT {_basePath}/applications/Renamed/databases/Basic?action=Stop ", stub.Requests.Last());
        }

        [Fact(DisplayName = "LifecycleTests - Application_RenameAsync_Refused_ThrowsWithTheServersMessage_AndKeepsTheName")]
        public async Task Application_RenameAsync_Refused_ThrowsWithTheServersMessage_AndKeepsTheName()
        {
            using var stub = Stub(refuse: requestLine => requestLine.StartsWith("POST ")
                ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Application Renamed already exists"",""errorCode"":1051031}")
                : null);

            var application = await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken);
            var exception   = await Assert.ThrowsAsync<Exception>(() => application.RenameAsync("Renamed", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to rename application ""Sample"" to ""Renamed"".", exception.Message);
            Assert.Contains("Application Renamed already exists", exception.Message);

            Assert.Equal("Sample", application.Name);
        }

        [Theory(DisplayName = "LifecycleTests - Application_RenameAsync_WithABlankName_Throws_AndAsksTheServerNothing")]
        [InlineData("")]
        [InlineData("  ")]
        [InlineData(null)]
        public async Task Application_RenameAsync_WithABlankName_Throws_AndAsksTheServerNothing( string newName )
        {
            using var stub = Stub();

            var application = await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken);
            var requests    = stub.Requests.Count;

            await Assert.ThrowsAsync<ArgumentException>(() => application.RenameAsync(newName, TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
        }

        #endregion

        #region Delete

        [Fact(DisplayName = "LifecycleTests - DeleteAsync_DeletesTheCubeFromItsApplication")]
        public async Task DeleteAsync_DeletesTheCubeFromItsApplication()
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub);

            await cube.DeleteAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"DELETE {_basePath}/applications/Sample/databases/Basic ", stub.Requests.Last());
        }

        #endregion

        #region Synchronous Forms

        [Fact(DisplayName = "LifecycleTests - TheSynchronousMembers_AreTheSynchronousFormsOfTheAsynchronousOnes")]
        public async Task TheSynchronousMembers_AreTheSynchronousFormsOfTheAsynchronousOnes()
        {
            using var stub = Stub(cubeStatus: "stopped");

            var application = await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken);
            var cube        = await application.GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            cube.Start();
            Assert.StartsWith($"PUT {_basePath}/applications/Sample/databases/Basic?action=Start ", stub.Requests.Last());
            Assert.Equal(EssApplicationStatus.Started, cube.Status);

            cube.Stop();
            Assert.StartsWith($"PUT {_basePath}/applications/Sample/databases/Basic?action=Stop ", stub.Requests.Last());
            Assert.Equal(EssApplicationStatus.Stopped, cube.Status);

            cube.Copy("Basic2");
            Assert.StartsWith($"POST {_basePath}/applications/Sample/databases/actions/copy ", stub.Requests.Last());

            cube.Rename("Renamed");
            Assert.StartsWith($"POST {_basePath}/applications/Sample/databases/actions/rename ", stub.Requests.Last());
            Assert.Equal("Renamed", cube.Name);

            cube.Delete();
            Assert.StartsWith($"DELETE {_basePath}/applications/Sample/databases/Renamed ", stub.Requests.Last());

            application.Rename("Renamed");
            Assert.StartsWith($"POST {_basePath}/applications/actions/rename ", stub.Requests.Last());
            Assert.Equal("Renamed", application.Name);
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Gets the cube Basic of the application Sample from the stub.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static async Task<IEssCube> GetCubeAsync( LoopbackEssbaseStub stub ) =>
            await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken).GetCubeAsync("Basic", TestContext.Current.CancellationToken);

        /// <summary>
        /// Returns the body of a request, as it arrived.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static string Body( string request ) => request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);

        /// <summary>
        /// Returns a stub that answers a get of the application Sample and of its cube Basic, as the server describes them, and
        /// every other request with 200 and no body, as the server answers a start, stop, copy, rename or delete.
        /// </summary>
        /// <param name="cubeStatus">The status the server reports for the cube.</param>
        /// <param name="refuse">The status code and body to answer a request with, given its request line, or null to answer as usual.</param>
        private static LoopbackEssbaseStub Stub( string cubeStatus = "started", Func<string, (HttpStatusCode StatusCode, string Body)?> refuse = null )
        {
            var cube = cubeStatus is null ? @"{""name"":""Basic"",""type"":""BSO""}" : $@"{{""name"":""Basic"",""type"":""BSO"",""status"":""{cubeStatus}""}}";

            return new LoopbackEssbaseStub()
            {
                ResponseProvider = requestLine => refuse?.Invoke(requestLine) ?? requestLine.Split(' ') switch
                {
                    [ "GET", var path, .. ] when path.EndsWith("/applications/Sample")                 => (HttpStatusCode.OK, @"{""name"":""Sample"",""status"":""started""}"),
                    [ "GET", var path, .. ] when path.EndsWith("/applications/Sample/databases/Basic") => (HttpStatusCode.OK, cube),
                    [ "GET", .. ]                                                                      => (HttpStatusCode.NotFound, @"{""message"":""Not Found""}"),
                    _                                                                                  => (HttpStatusCode.OK, string.Empty)
                }
            };
        }

        #endregion
    }
}
