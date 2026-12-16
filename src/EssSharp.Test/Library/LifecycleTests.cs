using System;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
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
        [InlineData("7",       EssApplicationStatus.Unknown)]
        [InlineData("-1",      EssApplicationStatus.Unknown)]
        [InlineData("1",       EssApplicationStatus.Unknown)]
        [InlineData("2",       EssApplicationStatus.Unknown)]
        [InlineData("Started,Unknown", EssApplicationStatus.Unknown)]
        [InlineData(" started ", EssApplicationStatus.Started)]
        [InlineData("\tstarted\r\n", EssApplicationStatus.Started)]
        [InlineData(null,      EssApplicationStatus.Unknown)]
        public async Task Status_ReadsTheStatusTheServerReports( string reported, EssApplicationStatus expected )
        {
            using var stub = Stub(cubeStatus: reported);

            var cube = await GetCubeAsync(stub);

            Assert.Equal(expected, cube.Status);
        }

        [Theory(DisplayName = "LifecycleTests - Application_Status_ReadsTheStatusTheServerReports_AndNumbersAreNotStatuses")]
        [InlineData("started", EssApplicationStatus.Started)]
        [InlineData("STOPPED", EssApplicationStatus.Stopped)]
        [InlineData("loading", EssApplicationStatus.Unknown)]
        [InlineData("7",       EssApplicationStatus.Unknown)]
        [InlineData("-1",      EssApplicationStatus.Unknown)]
        [InlineData("1",       EssApplicationStatus.Unknown)]
        [InlineData("2",       EssApplicationStatus.Unknown)]
        [InlineData("Stopped,Started", EssApplicationStatus.Unknown)]
        public async Task Application_Status_ReadsTheStatusTheServerReports_AndNumbersAreNotStatuses( string reported, EssApplicationStatus expected )
        {
            using var stub = Stub(applicationStatus: reported);

            var application = await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken);

            Assert.Equal(expected, application.Status);
        }

        #endregion

        #region Start and Stop

        [Fact(DisplayName = "LifecycleTests - StartAsync_PutsTheStartActionToTheCube_AndReportsItStarted")]
        public async Task StartAsync_PutsTheStartActionToTheCube_AndReportsItStarted()
        {
            using var stub = StartStopStub("stopped");

            var cube = await GetCubeAsync(stub);

            Assert.Equal(EssApplicationStatus.Stopped, cube.Status);

            await cube.StartAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"PUT {_basePath}/applications/Sample/databases/Basic?action=Start ", LastOperation(stub));
            Assert.Equal(EssApplicationStatus.Started, cube.Status);
        }

        [Fact(DisplayName = "LifecycleTests - StopAsync_PutsTheStopActionToTheCube_AndReportsItStopped")]
        public async Task StopAsync_PutsTheStopActionToTheCube_AndReportsItStopped()
        {
            using var stub = StartStopStub("started");

            var cube = await GetCubeAsync(stub);

            await cube.StopAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"PUT {_basePath}/applications/Sample/databases/Basic?action=Stop ", LastOperation(stub));
            Assert.Equal(EssApplicationStatus.Stopped, cube.Status);
        }

        [Fact(DisplayName = "LifecycleTests - StartAsync_Refused_ThrowsWithTheServersMessage_AndKeepsTheStatus")]
        public async Task StartAsync_Refused_ThrowsWithTheServersMessage_AndKeepsTheStatus()
        {
            // The server would report the cube started after any request to start it, so a status that is read after the refusal shows.
            var reported = "stopped";

            using var stub = Stub(status: () => reported, effect: requestLine => { if ( requestLine.StartsWith("PUT ") ) reported = "started"; }, refuse: requestLine => requestLine.StartsWith("PUT ")
                ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Invalid Action. Action is not supported.""}")
                : null);

            var cube      = await GetCubeAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => cube.StartAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to start cube ""Basic"".", exception.Message);
            Assert.Contains("Invalid Action. Action is not supported.", exception.Message);

            // The status is not read again after a refusal, so it is the status the cube had.
            Assert.StartsWith("PUT ", stub.Requests.Last());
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

            var request = LastOperation(stub);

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

            var request = LastOperation(stub);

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

            var request = LastOperation(stub);

            Assert.StartsWith($"POST {_basePath}/applications/Sample/databases/actions/rename ", request);

            var body = JObject.Parse(Body(request));

            Assert.Equal("Basic",   (string)body["from"]);
            Assert.Equal("Renamed", (string)body["to"]);

            Assert.Equal("Renamed", cube.Name);

            // What the cube does from then on, it does under its new name.
            await cube.StopAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"PUT {_basePath}/applications/Sample/databases/Renamed?action=Stop ", LastOperation(stub));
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

            var request = LastOperation(stub);

            Assert.StartsWith($"POST {_basePath}/applications/actions/rename ", request);

            var body = JObject.Parse(Body(request));

            Assert.Equal("Sample",  (string)body["from"]);
            Assert.Equal("Renamed", (string)body["to"]);

            Assert.Equal("Renamed", application.Name);
            Assert.Equal("Renamed", cube.Application.Name);

            // The application's cubes are in the renamed application from then on.
            await cube.StopAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"PUT {_basePath}/applications/Renamed/databases/Basic?action=Stop ", LastOperation(stub));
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

            Assert.StartsWith($"DELETE {_basePath}/applications/Sample/databases/Basic ", LastOperation(stub));
        }

        #endregion

        #region Status After An Operation

        [Fact(DisplayName = "LifecycleTests - StartAsync_ReportsTheStatusTheServerReports_NotTheOperationAsked")]
        public async Task StartAsync_ReportsTheStatusTheServerReports_NotTheOperationAsked()
        {
            // The server answers a start with 200, and then reports the cube stopped.
            using var stub = Stub(cubeStatus: "stopped");

            var cube = await GetCubeAsync(stub);

            await cube.StartAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"GET {_basePath}/applications/Sample/databases/Basic ", stub.Requests.Last());
            Assert.Equal(EssApplicationStatus.Stopped, cube.Status);
        }

        [Fact(DisplayName = "LifecycleTests - Cube_RenameAsync_ReportsTheStatusTheServerLeftTheCubeIn")]
        public async Task Cube_RenameAsync_ReportsTheStatusTheServerLeftTheCubeIn()
        {
            // The server stops a cube it renames.
            var status = "started";

            using var stub = Stub(status: () => status, effect: requestLine =>
            {
                if ( requestLine.StartsWith("POST ") && requestLine.Contains("/databases/actions/rename") )
                    status = "stopped";
            });

            var cube = await GetCubeAsync(stub);

            Assert.Equal(EssApplicationStatus.Started, cube.Status);

            await cube.RenameAsync("Renamed", TestContext.Current.CancellationToken);

            // The status is read from the server, under the name the cube now has.
            Assert.StartsWith($"GET {_basePath}/applications/Sample/databases/Renamed ", stub.Requests.Last());
            Assert.Equal(EssApplicationStatus.Stopped, cube.Status);
        }

        [Fact(DisplayName = "LifecycleTests - StartAsync_WhenTheCallerCancelsTheStatusRead_ThrowsTheCancellation_AndTheStatusIsNotKnown")]
        public async Task StartAsync_WhenTheCallerCancelsTheStatusRead_ThrowsTheCancellation_AndTheStatusIsNotKnown()
        {
            using var cancellation = new CancellationTokenSource();

            var armed = false;

            // The caller cancels while the server is answering the read of the status, which it answers late.
            using var stub = Stub(cubeStatus: "stopped", effect: requestLine =>
            {
                if ( armed && requestLine.StartsWith("GET ") )
                {
                    cancellation.Cancel();
                    Thread.Sleep(500);
                }
            });

            var cube = await GetCubeAsync(stub);

            Assert.Equal(EssApplicationStatus.Stopped, cube.Status);

            armed = true;

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.StartAsync(cancellation.Token));

            // The server has started the cube, so the status the cube had is not its status, and it does not say what is.
            Assert.Equal(EssApplicationStatus.Unknown, cube.Status);
        }

        [Theory(DisplayName = "LifecycleTests - StartAndStopAsync_WhenTheStatusCannotBeRead_StillSucceed_AndTheStatusIsNotKnown")]
        [InlineData(true)]
        [InlineData(false)]
        public async Task StartAndStopAsync_WhenTheStatusCannotBeRead_StillSucceed_AndTheStatusIsNotKnown( bool start )
        {
            var unreadable = false;

            using var stub = Stub(cubeStatus: "stopped", refuse: requestLine => unreadable && requestLine.StartsWith("GET ")
                ? (HttpStatusCode.NotFound, @"{""message"":""Not Found""}")
                : null);

            var cube = await GetCubeAsync(stub);

            unreadable = true;

            // The server has done what was asked, so the call does not fail because the answer to the question after it did.
            await (start ? cube.StartAsync(TestContext.Current.CancellationToken) : cube.StopAsync(TestContext.Current.CancellationToken));

            Assert.Equal(EssApplicationStatus.Unknown, cube.Status);
        }

        #endregion

        #region Whitespace

        [Theory(DisplayName = "LifecycleTests - Cube_RenameAsync_DropsTheWhitespaceAroundTheNewName")]
        [InlineData(" Renamed")]
        [InlineData("Renamed ")]
        [InlineData("  Renamed\t")]
        [InlineData("\r\nRenamed\r\n")]
        public async Task Cube_RenameAsync_DropsTheWhitespaceAroundTheNewName( string newName )
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub);

            await cube.RenameAsync(newName, TestContext.Current.CancellationToken);

            // The server drops it, and would have the cube under the name without it, so that is the name the cube takes.
            Assert.Equal("Renamed", (string)JObject.Parse(Body(LastOperation(stub)))["to"]);
            Assert.Equal("Renamed", cube.Name);

            await cube.StopAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"PUT {_basePath}/applications/Sample/databases/Renamed?action=Stop ", LastOperation(stub));
        }

        [Theory(DisplayName = "LifecycleTests - Application_RenameAsync_DropsTheWhitespaceAroundTheNewName")]
        [InlineData(" Renamed")]
        [InlineData("Renamed ")]
        public async Task Application_RenameAsync_DropsTheWhitespaceAroundTheNewName( string newName )
        {
            using var stub = Stub();

            var application = await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken);

            await application.RenameAsync(newName, TestContext.Current.CancellationToken);

            Assert.Equal("Renamed", (string)JObject.Parse(Body(LastOperation(stub)))["to"]);
            Assert.Equal("Renamed", application.Name);
        }

        [Theory(DisplayName = "LifecycleTests - RenameAsync_WithNothingButWhitespaceAndControlCharacters_Throws_AndAsksTheServerNothing")]
        [InlineData("\u0001")]
        [InlineData(" \u0001\n")]
        [InlineData("\u0000\u001f")]
        public async Task RenameAsync_WithNothingButWhitespaceAndControlCharacters_Throws_AndAsksTheServerNothing( string newName )
        {
            // The server drops them from both ends, which would leave the object with a name of nothing.
            using var stub = Stub();

            var application = await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken);
            var cube        = await application.GetCubeAsync("Basic", TestContext.Current.CancellationToken);
            var requests    = stub.Requests.Count;

            await Assert.ThrowsAsync<ArgumentException>(() => cube.RenameAsync(newName, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>(() => application.RenameAsync(newName, TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
            Assert.Equal("Basic",  cube.Name);
            Assert.Equal("Sample", application.Name);
        }

        [Theory(DisplayName = "LifecycleTests - RenameAsync_DropsTheControlCharactersAroundTheNewName_AsTheServerDoes")]
        [InlineData("\u0001Renamed")]
        [InlineData("Renamed\u0001")]
        [InlineData("\n\u001fRenamed ")]
        [InlineData("\u000bRenamed\u000c")]
        public async Task RenameAsync_DropsTheControlCharactersAroundTheNewName_AsTheServerDoes( string newName )
        {
            // The server drops the space and every control character before it from both ends of a name, and answers success.
            using var stub = Stub();

            var application = await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken);
            var cube        = await application.GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            await cube.RenameAsync(newName, TestContext.Current.CancellationToken);

            Assert.Equal("Renamed", (string)JObject.Parse(Body(LastOperation(stub)))["to"]);
            Assert.Equal("Renamed", cube.Name);

            await application.RenameAsync(newName, TestContext.Current.CancellationToken);

            Assert.Equal("Renamed", (string)JObject.Parse(Body(LastOperation(stub)))["to"]);
            Assert.Equal("Renamed", application.Name);
        }

        [Theory(DisplayName = "LifecycleTests - RenameAsync_WithAControlCharacterInsideTheName_SendsItAsGiven_ForTheServerToRefuse")]
        [InlineData("Re\u0001named")]
        [InlineData("Ren\tamed")]
        [InlineData("Re\u007fnamed")]
        public async Task RenameAsync_WithAControlCharacterInsideTheName_SendsItAsGiven_ForTheServerToRefuse( string newName )
        {
            // The server refuses a control character below the space inside a name, and takes the delete character and the C1 ones, so
            // the library leaves it to the server and does not decide on it.
            using var stub = Stub();

            var application = await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken);
            var cube        = await application.GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            await cube.RenameAsync(newName, TestContext.Current.CancellationToken);

            Assert.Equal(newName, (string)JObject.Parse(Body(LastOperation(stub)))["to"]);

            await application.RenameAsync(newName, TestContext.Current.CancellationToken);

            Assert.Equal(newName, (string)JObject.Parse(Body(LastOperation(stub)))["to"]);
        }

        [Fact(DisplayName = "LifecycleTests - Cube_RenameAsync_LeavesWhatTheServerDoesNotDropToTheServer")]
        public async Task Cube_RenameAsync_LeavesWhatTheServerDoesNotDropToTheServer()
        {
            // The server refuses a no-break space at the end of a name, where it drops a space. The name is sent as given, so that the
            // server refuses it, and not changed to a name the caller did not ask for.
            using var stub = Stub();

            var cube = await GetCubeAsync(stub);

            await cube.RenameAsync("Renamed\u00A0", TestContext.Current.CancellationToken);

            // The stub reads a request as ASCII, so a character beyond it reads as other characters, and the name is longer than the one
            // the caller gave only if what follows the name was sent.
            var sent = (string)JObject.Parse(Body(LastOperation(stub)))["to"];

            Assert.StartsWith("Renamed", sent);
            Assert.True(sent.Length > "Renamed".Length);
            Assert.Equal("Renamed\u00A0", cube.Name);
        }

        [Theory(DisplayName = "LifecycleTests - CopyAsync_LeavesTheCubesStatusAsItWas_AndReadsNothingAfterIt")]
        [InlineData("started", EssApplicationStatus.Started)]
        [InlineData("stopped", EssApplicationStatus.Stopped)]
        public async Task CopyAsync_LeavesTheCubesStatusAsItWas_AndReadsNothingAfterIt( string reported, EssApplicationStatus expected )
        {
            // A copy is a new cube, and the cube copied is as it was.
            using var stub = Stub(cubeStatus: reported);

            var cube = await GetCubeAsync(stub);

            await cube.CopyAsync("Basic2", cancellationToken: TestContext.Current.CancellationToken);

            Assert.StartsWith("POST ", stub.Requests.Last());
            Assert.Equal(expected, cube.Status);
        }

        [Theory(DisplayName = "LifecycleTests - Application_RenameAsync_LeavesTheApplicationsStatusAsItWas_AndReadsNothingAfterIt")]
        [InlineData("started", EssApplicationStatus.Started)]
        [InlineData("stopped", EssApplicationStatus.Stopped)]
        public async Task Application_RenameAsync_LeavesTheApplicationsStatusAsItWas_AndReadsNothingAfterIt( string reported, EssApplicationStatus expected )
        {
            using var stub = Stub(applicationStatus: reported);

            var application = await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken);

            await application.RenameAsync("Renamed", TestContext.Current.CancellationToken);

            Assert.StartsWith("POST ", stub.Requests.Last());
            Assert.Equal(expected, application.Status);
        }

        [Theory(DisplayName = "LifecycleTests - CopyAsync_WithABlankApplication_CopiesTheCubeToItsOwn")]
        [InlineData("")]
        [InlineData("  ")]
        [InlineData(null)]
        public async Task CopyAsync_WithABlankApplication_CopiesTheCubeToItsOwn( string applicationName )
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub);

            await cube.CopyAsync("Basic2", applicationName, TestContext.Current.CancellationToken);

            Assert.Equal("Sample", (string)JObject.Parse(Body(LastOperation(stub)))["to"]["application"]);
        }

        #endregion

        #region Refusals And Cancellation

        [Fact(DisplayName = "LifecycleTests - DeleteAsync_Refused_ThrowsWithTheServersMessage")]
        public async Task DeleteAsync_Refused_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(refuse: requestLine => requestLine.StartsWith("DELETE ")
                ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Database \""Basic\"" does not exist."",""errorCode"":1051032}")
                : null);

            var cube      = await GetCubeAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => cube.DeleteAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to delete cube ""Basic"".", exception.Message);
            Assert.Contains(@"does not exist", exception.Message);
        }

        [Fact(DisplayName = "LifecycleTests - EveryOperation_WhenCancelled_ThrowsTheCancellationUnwrapped_AndChangesNothing")]
        public async Task EveryOperation_WhenCancelled_ThrowsTheCancellationUnwrapped_AndChangesNothing()
        {
            using var stub      = Stub(cubeStatus: "stopped");
            using var cancelled = new CancellationTokenSource();

            var application = await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken);
            var cube        = await application.GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            cancelled.Cancel();

            // A caller that cancels is told so, as it is by every other member, and not given an exception that says the operation failed.
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.StartAsync(cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.StopAsync(cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.CopyAsync("Basic2", cancellationToken: cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.RenameAsync("Renamed", cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.DeleteAsync(cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => application.RenameAsync("Renamed", cancelled.Token));

            Assert.Equal("Basic",  cube.Name);
            Assert.Equal("Sample", application.Name);
            Assert.Equal(EssApplicationStatus.Stopped, cube.Status);
        }

        #endregion

        #region Synchronous Forms Do Not Deadlock

        [Fact(DisplayName = "LifecycleTests - TheSynchronousMembers_FinishForACallerWhoseSynchronizationContextNeverRuns")]
        public async Task TheSynchronousMembers_FinishForACallerWhoseSynchronizationContextNeverRuns()
        {
            using var stub = Stub();

            var application = await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken);
            var cube        = await application.GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            // The members block, and a caller on a window's thread would never be given back the thread that something awaited
            // without ConfigureAwait(false) needs to continue on, so none of what they await may continue on it.
            await BlockedContext.RunAsync(() =>
            {
                cube.Start();
                cube.Stop();
                cube.Copy("Basic2");
                cube.Rename("Renamed");
                cube.Delete();
                application.DeleteCube("Basic2");
                application.Rename("Renamed2");
            });

            Assert.Equal("Renamed2", application.Name);
        }

        #endregion

        #region Synchronous Forms

        [Fact(DisplayName = "LifecycleTests - TheSynchronousMembers_AreTheSynchronousFormsOfTheAsynchronousOnes")]
        public async Task TheSynchronousMembers_AreTheSynchronousFormsOfTheAsynchronousOnes()
        {
            using var stub = StartStopStub("stopped");

            var application = await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken);
            var cube        = await application.GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            cube.Start();
            Assert.StartsWith($"PUT {_basePath}/applications/Sample/databases/Basic?action=Start ", LastOperation(stub));
            Assert.Equal(EssApplicationStatus.Started, cube.Status);

            cube.Stop();
            Assert.StartsWith($"PUT {_basePath}/applications/Sample/databases/Basic?action=Stop ", LastOperation(stub));
            Assert.Equal(EssApplicationStatus.Stopped, cube.Status);

            cube.Copy("Basic2", "Other");
            Assert.StartsWith($"POST {_basePath}/applications/Sample/databases/actions/copy ", LastOperation(stub));
            Assert.Equal("Basic2", (string)JObject.Parse(Body(LastOperation(stub)))["to"]["database"]);
            Assert.Equal("Other",  (string)JObject.Parse(Body(LastOperation(stub)))["to"]["application"]);

            cube.Rename("Renamed");
            Assert.StartsWith($"POST {_basePath}/applications/Sample/databases/actions/rename ", LastOperation(stub));
            Assert.Equal("Renamed", (string)JObject.Parse(Body(LastOperation(stub)))["to"]);
            Assert.Equal("Renamed", cube.Name);

            cube.Delete();
            Assert.StartsWith($"DELETE {_basePath}/applications/Sample/databases/Renamed ", LastOperation(stub));

            application.Rename("Renamed");
            Assert.StartsWith($"POST {_basePath}/applications/actions/rename ", LastOperation(stub));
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
        /// Returns the last request that was not a get, which is the operation a test asked for: a start, stop or rename is
        /// followed by a get of the cube, which reads its status again.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static string LastOperation( LoopbackEssbaseStub stub ) => stub.Requests.Last(request => !request.StartsWith("GET "));

        /// <summary>
        /// Returns a stub of a server that starts and stops a cube when asked to, and then reports the cube started or stopped.
        /// </summary>
        /// <param name="initialStatus">The status the server reports for the cube until it is asked to start or stop it.</param>
        private static LoopbackEssbaseStub StartStopStub( string initialStatus )
        {
            var status = initialStatus;

            return Stub(status: () => status, effect: requestLine =>
            {
                if ( requestLine.StartsWith("PUT ") && requestLine.Contains("action=Start") )
                    status = "started";
                else if ( requestLine.StartsWith("PUT ") && requestLine.Contains("action=Stop") )
                    status = "stopped";
            });
        }

        /// <summary>
        /// Returns a stub that answers a get of any application and any cube of it as the server describes them, with the application
        /// Sample as the one the tests ask for, and every other request with 200 and no body, as the server answers a start, stop,
        /// copy, rename or delete.
        /// </summary>
        /// <param name="cubeStatus">The status the server reports for every cube.</param>
        /// <param name="refuse">The status code and body to answer a request with, given its request line, or null to answer as usual.</param>
        /// <param name="status">Gives the status the server reports for every cube each time it is asked, in place of <paramref name="cubeStatus" />.</param>
        /// <param name="effect">Called with each request line before it is answered, to change what the server holds as the request would.</param>
        /// <param name="applicationStatus">The status the server reports for every application.</param>
        private static LoopbackEssbaseStub Stub( string cubeStatus = "started", Func<string, (HttpStatusCode StatusCode, string Body)?> refuse = null, Func<string> status = null, Action<string> effect = null, string applicationStatus = "started" ) =>
            new LoopbackEssbaseStub()
            {
                ResponseProvider = requestLine =>
                {
                    effect?.Invoke(requestLine);

                    if ( refuse?.Invoke(requestLine) is { } refusal )
                        return refusal;

                    var parts = requestLine.Split(' ');
                    var path  = (parts.ElementAtOrDefault(1) ?? string.Empty).Split('?')[0];

                    if ( parts[0] != "GET" )
                        return (HttpStatusCode.OK, string.Empty);

                    if ( Regex.Match(path, @"/applications/[^/]+/databases/(?<cube>[^/]+)$") is { Success: true } cube )
                    {
                        var reported = status is null ? cubeStatus : status();

                        return (HttpStatusCode.OK, reported is null
                            ? $@"{{""name"":""{cube.Groups["cube"].Value}"",""type"":""BSO""}}"
                            : $@"{{""name"":""{cube.Groups["cube"].Value}"",""type"":""BSO"",""status"":""{reported}""}}");
                    }

                    if ( Regex.Match(path, @"/applications/(?<application>[^/]+)$") is { Success: true } application )
                        return (HttpStatusCode.OK, $@"{{""name"":""{application.Groups["application"].Value}"",""status"":""{applicationStatus}""}}");

                    return (HttpStatusCode.NotFound, @"{""message"":""Not Found""}");
                }
            };

        #endregion
    }
}
