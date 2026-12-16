using System;
using System.Linq;
using System.Threading.Tasks;

using EssSharp.Integration.Setup;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// Tests collection definition with <see cref="CollectionPriorityAttribute" /> for <see cref="TestCollectionOrderer" />
    /// </summary>
    [CollectionDefinition(nameof(LifecycleTests), DisableParallelization = true), CollectionPriority(20)]
    public class LifecycleTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// The lifecycle of a cube and of an application against Essbase: a cube is stopped, started, copied, renamed and deleted,
    /// and an application is renamed. The tests create the applications they work on, under names no other test uses, and
    /// delete them at the end (and at the start, should a failed run have left them), so the server is left as it was found.
    /// </summary>
    [Collection(nameof(LifecycleTests)), Trait("type", "execute")]
    public class LifecycleTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public LifecycleTests( ITestOutputHelper output ) : base(output) { }

        private const string CubeName            = @"Basic";
        private const string FirstApplication    = @"esssharp_life_a";
        private const string SecondApplication   = @"esssharp_life_b";
        private const string RenamedApplication  = @"esssharp_life_c";

        [Fact(DisplayName = @"LifecycleTests - 01 - Essbase_Cube_CanBeStoppedAndStarted_AndStartingItStartsItsApplication"), Priority(01)]
        public async Task Essbase_Cube_CanBeStoppedAndStarted_AndStartingItStartsItsApplication()
        {
            var server = GetEssServer();

            try
            {
                var application = await CreateApplicationAsync(server, FirstApplication);
                var cube        = await application.GetCubeAsync(CubeName, TestContext.Current.CancellationToken);

                Assert.Equal(EssApplicationStatus.Started, cube.Status);

                await cube.StopAsync(TestContext.Current.CancellationToken);

                // The cube reports the status it was left in, and the server agrees.
                Assert.Equal(EssApplicationStatus.Stopped, cube.Status);
                Assert.Equal(EssApplicationStatus.Stopped, (await application.GetCubeAsync(CubeName, TestContext.Current.CancellationToken)).Status);

                await cube.StartAsync(TestContext.Current.CancellationToken);

                Assert.Equal(EssApplicationStatus.Started, cube.Status);
                Assert.Equal(EssApplicationStatus.Started, (await application.GetCubeAsync(CubeName, TestContext.Current.CancellationToken)).Status);

                // The server accepts starting a cube that is started, and stopping one that is stopped.
                await cube.StartAsync(TestContext.Current.CancellationToken);
                await cube.StopAsync(TestContext.Current.CancellationToken);
                await cube.StopAsync(TestContext.Current.CancellationToken);

                Assert.Equal(EssApplicationStatus.Stopped, (await application.GetCubeAsync(CubeName, TestContext.Current.CancellationToken)).Status);

                // Starting a cube starts its application too, when the application is stopped.
                await application.StopAsync(TestContext.Current.CancellationToken);

                Assert.Equal(EssApplicationStatus.Stopped, (await server.GetApplicationAsync(FirstApplication, TestContext.Current.CancellationToken)).Status);

                await cube.StartAsync(TestContext.Current.CancellationToken);

                Assert.Equal(EssApplicationStatus.Started, (await server.GetApplicationAsync(FirstApplication, TestContext.Current.CancellationToken)).Status);
                Assert.Equal(EssApplicationStatus.Started, (await application.GetCubeAsync(CubeName, TestContext.Current.CancellationToken)).Status);
            }
            finally
            {
                await DeleteApplicationsIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"LifecycleTests - 02 - Essbase_Cube_CanBeCopiedWithinItsApplicationAndToAnother"), Priority(02)]
        public async Task Essbase_Cube_CanBeCopiedWithinItsApplicationAndToAnother()
        {
            var server = GetEssServer();

            try
            {
                var application = await CreateApplicationAsync(server, FirstApplication);
                var other       = await CreateApplicationAsync(server, SecondApplication);
                var cube        = await application.GetCubeAsync(CubeName, TestContext.Current.CancellationToken);

                // Within the cube's own application, which is where a copy goes unless another is named.
                await cube.CopyAsync(@"Basic2", cancellationToken: TestContext.Current.CancellationToken);

                Assert.Equal(new[] { @"Basic", @"Basic2" }, (await application.GetCubesAsync(TestContext.Current.CancellationToken)).Select(candidate => candidate.Name).Order());

                // A copy starts out stopped, and the cube copied is not. The server may start a copy by itself some seconds later, so the copy is
                // either, and a status the server reports is one of them, and never one the library does not know.
                Assert.Contains((await application.GetCubeAsync(@"Basic2", TestContext.Current.CancellationToken)).Status, new[] { EssApplicationStatus.Stopped, EssApplicationStatus.Started });
                Assert.Equal(EssApplicationStatus.Started, (await application.GetCubeAsync(@"Basic", TestContext.Current.CancellationToken)).Status);

                // To another application, which does not change the cube copied.
                await cube.CopyAsync(@"Basic3", SecondApplication, TestContext.Current.CancellationToken);

                Assert.Equal(new[] { @"Basic", @"Basic3" }, (await other.GetCubesAsync(TestContext.Current.CancellationToken)).Select(candidate => candidate.Name).Order());
                Assert.Equal(new[] { @"Basic", @"Basic2" }, (await application.GetCubesAsync(TestContext.Current.CancellationToken)).Select(candidate => candidate.Name).Order());

                // The server refuses a name the application has, without regard to case, and an application that does not exist.
                var exists = await Assert.ThrowsAsync<Exception>(() => cube.CopyAsync(@"BASIC2", cancellationToken: TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to copy cube ""Basic"" to ""BASIC2"".", exists.Message);
                Assert.Contains(@"already exists", exists.Message);

                var missing = await Assert.ThrowsAsync<Exception>(() => cube.CopyAsync(@"Basic4", @"esssharp_life_nowhere", TestContext.Current.CancellationToken));

                Assert.Contains(@"does not exist", missing.Message);

                // And a name the destination application has, when the copy goes to another application.
                var existsThere = await Assert.ThrowsAsync<Exception>(() => cube.CopyAsync(@"Basic3", SecondApplication, TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to copy cube ""Basic"" to ""Basic3"".", existsThere.Message);
                Assert.Contains(@"already exists", existsThere.Message);
            }
            finally
            {
                await DeleteApplicationsIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"LifecycleTests - 03 - Essbase_Cube_CanBeRenamed_AndKeepsItsNameWhenRefused"), Priority(03)]
        public async Task Essbase_Cube_CanBeRenamed_AndKeepsItsNameWhenRefused()
        {
            var server = GetEssServer();

            try
            {
                var application = await CreateApplicationAsync(server, FirstApplication);
                var cube        = await application.GetCubeAsync(CubeName, TestContext.Current.CancellationToken);

                await cube.CopyAsync(@"Basic2", cancellationToken: TestContext.Current.CancellationToken);

                await cube.RenameAsync(@"Renamed", TestContext.Current.CancellationToken);

                Assert.Equal(@"Renamed", cube.Name);
                Assert.Equal(new[] { @"Basic2", @"Renamed" }, (await application.GetCubesAsync(TestContext.Current.CancellationToken)).Select(candidate => candidate.Name).Order());

                // The server stops a cube it renames, and the cube reports the status the server left it in, as it was started.
                Assert.Equal(EssApplicationStatus.Stopped, (await application.GetCubeAsync(@"Renamed", TestContext.Current.CancellationToken)).Status);
                Assert.Equal(EssApplicationStatus.Stopped, cube.Status);

                // What the cube does from then on, it does under its new name.
                await cube.StopAsync(TestContext.Current.CancellationToken);

                Assert.Equal(EssApplicationStatus.Stopped, (await application.GetCubeAsync(@"Renamed", TestContext.Current.CancellationToken)).Status);

                // The server refuses a name the application has, without regard to case (so it refuses a change of case alone), and
                // a name with a space. The cube keeps its name.
                foreach ( var refused in new[] { @"Basic2", @"BASIC2", @"RENAMED", @"Not Allowed" } )
                {
                    var exception = await Assert.ThrowsAsync<Exception>(() => cube.RenameAsync(refused, TestContext.Current.CancellationToken));

                    Assert.StartsWith($@"Unable to rename cube ""Renamed"" to ""{refused}"".", exception.Message);
                    Assert.Equal(@"Renamed", cube.Name);
                }
            }
            finally
            {
                await DeleteApplicationsIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"LifecycleTests - 04 - Essbase_Cube_CanBeDeletedFromItsApplication"), Priority(04)]
        public async Task Essbase_Cube_CanBeDeletedFromItsApplication()
        {
            var server = GetEssServer();

            try
            {
                var application = await CreateApplicationAsync(server, FirstApplication);
                var cube        = await application.GetCubeAsync(CubeName, TestContext.Current.CancellationToken);

                await cube.CopyAsync(@"Basic2", cancellationToken: TestContext.Current.CancellationToken);

                // The copy is deleted, and the cube it was copied from is not.
                var copy = await application.GetCubeAsync(@"Basic2", TestContext.Current.CancellationToken);

                await copy.DeleteAsync(TestContext.Current.CancellationToken);

                Assert.Equal(new[] { @"Basic" }, (await application.GetCubesAsync(TestContext.Current.CancellationToken)).Select(candidate => candidate.Name));

                // Deleting it again is refused, with the server's reason.
                var exception = await Assert.ThrowsAsync<Exception>(() => copy.DeleteAsync(TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to delete cube ""Basic2"".", exception.Message);
                Assert.Contains(@"does not exist", exception.Message);
            }
            finally
            {
                await DeleteApplicationsIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"LifecycleTests - 05 - Essbase_Application_CanBeRenamed_AndKeepsItsNameWhenRefused"), Priority(05)]
        public async Task Essbase_Application_CanBeRenamed_AndKeepsItsNameWhenRefused()
        {
            var server = GetEssServer();

            try
            {
                var application = await CreateApplicationAsync(server, FirstApplication);
                var other       = await CreateApplicationAsync(server, SecondApplication);
                var cube        = await application.GetCubeAsync(CubeName, TestContext.Current.CancellationToken);

                await application.RenameAsync(RenamedApplication, TestContext.Current.CancellationToken);

                Assert.Equal(RenamedApplication, application.Name);
                Assert.Equal(RenamedApplication, cube.Application.Name);

                // The server has the application under its new name only.
                Assert.Equal(RenamedApplication, (await server.GetApplicationAsync(RenamedApplication, TestContext.Current.CancellationToken)).Name);
                await Assert.ThrowsAsync<Exception>(() => server.GetApplicationAsync(FirstApplication, TestContext.Current.CancellationToken));

                // The application's cubes are in the renamed application from then on.
                await cube.StopAsync(TestContext.Current.CancellationToken);

                Assert.Equal(EssApplicationStatus.Stopped, (await (await server.GetApplicationAsync(RenamedApplication, TestContext.Current.CancellationToken)).GetCubeAsync(CubeName, TestContext.Current.CancellationToken)).Status);

                // The server refuses a name another application has, without regard to case. The application keeps its name.
                foreach ( var refused in new[] { SecondApplication, SecondApplication.ToUpperInvariant() } )
                {
                    var exception = await Assert.ThrowsAsync<Exception>(() => application.RenameAsync(refused, TestContext.Current.CancellationToken));

                    Assert.StartsWith($@"Unable to rename application ""{RenamedApplication}"" to ""{refused}"".", exception.Message);
                    Assert.Contains(@"already exists", exception.Message);
                    Assert.Equal(RenamedApplication, application.Name);
                }
            }
            finally
            {
                await DeleteApplicationsIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"LifecycleTests - 06 - Essbase_Rename_DropsTheWhitespaceAroundTheNewName"), Priority(06)]
        public async Task Essbase_Rename_DropsTheWhitespaceAroundTheNewName()
        {
            var server = GetEssServer();

            try
            {
                var application = await CreateApplicationAsync(server, FirstApplication);
                var cube        = await application.GetCubeAsync(CubeName, TestContext.Current.CancellationToken);

                // The server drops the whitespace, and has the cube under the name without it, so the cube takes that name.
                await cube.RenameAsync(@" Spaced ", TestContext.Current.CancellationToken);

                Assert.Equal(@"Spaced", cube.Name);
                Assert.Equal(new[] { @"Spaced" }, (await application.GetCubesAsync(TestContext.Current.CancellationToken)).Select(candidate => candidate.Name));

                // It drops the control characters around a name as well, and refuses one inside a name, which leaves the cube as it was.
                await cube.RenameAsync("\u0001Trimmed\n", TestContext.Current.CancellationToken);

                Assert.Equal(@"Trimmed", cube.Name);
                Assert.Equal(new[] { @"Trimmed" }, (await application.GetCubesAsync(TestContext.Current.CancellationToken)).Select(candidate => candidate.Name));

                var inside = await Assert.ThrowsAsync<Exception>(() => cube.RenameAsync("Tri\u0001mmed", TestContext.Current.CancellationToken));

                Assert.Contains(@"below ASCII 32", inside.Message);
                Assert.Equal(@"Trimmed", cube.Name);

                // What the cube does from then on is done to a cube the server has.
                await cube.StartAsync(TestContext.Current.CancellationToken);

                Assert.Equal(EssApplicationStatus.Started, cube.Status);

                // And so for an application.
                await application.RenameAsync($"\n {RenamedApplication}\u0001", TestContext.Current.CancellationToken);

                Assert.Equal(RenamedApplication, application.Name);
                Assert.Equal(RenamedApplication, (await server.GetApplicationAsync(RenamedApplication, TestContext.Current.CancellationToken)).Name);

                await cube.StopAsync(TestContext.Current.CancellationToken);

                Assert.Equal(EssApplicationStatus.Stopped, cube.Status);
            }
            finally
            {
                await DeleteApplicationsIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"LifecycleTests - 07 - Essbase_RenamingACube_StopsIt_AndStartsItsStoppedApplication"), Priority(07)]
        public async Task Essbase_RenamingACube_StopsIt_AndStartsItsStoppedApplication()
        {
            var server = GetEssServer();

            try
            {
                var application = await CreateApplicationAsync(server, FirstApplication);
                var cube        = await application.GetCubeAsync(CubeName, TestContext.Current.CancellationToken);

                await application.StopAsync(TestContext.Current.CancellationToken);

                Assert.Equal(EssApplicationStatus.Stopped, (await server.GetApplicationAsync(FirstApplication, TestContext.Current.CancellationToken)).Status);

                await cube.RenameAsync(@"Renamed", TestContext.Current.CancellationToken);

                // The server started the application to rename the cube in it, and left the cube stopped, which is what the cube reports.
                Assert.Equal(EssApplicationStatus.Started, (await server.GetApplicationAsync(FirstApplication, TestContext.Current.CancellationToken)).Status);
                Assert.Equal(EssApplicationStatus.Stopped, (await application.GetCubeAsync(@"Renamed", TestContext.Current.CancellationToken)).Status);
                Assert.Equal(EssApplicationStatus.Stopped, cube.Status);
            }
            finally
            {
                await DeleteApplicationsIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"LifecycleTests - 08 - Essbase_AggregateStorageCube_CannotBeCopied"), Priority(08)]
        public async Task Essbase_AggregateStorageCube_CannotBeCopied()
        {
            var server = GetEssServer();

            try
            {
                await DeleteApplicationIfPresentAsync(server, FirstApplication);

                var application = await server.CreateApplicationAsync(FirstApplication, @"AsoCube", new EssDatabaseCreationOptions(EssDatabaseType.ASO), TestContext.Current.CancellationToken);
                var cube        = await application.GetCubeAsync(@"AsoCube", TestContext.Current.CancellationToken);

                // The server refuses to copy a cube of an aggregate storage application, and says so.
                var exception = await Assert.ThrowsAsync<Exception>(() => cube.CopyAsync(@"AsoCopy", cancellationToken: TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to copy cube ""AsoCube"" to ""AsoCopy"".", exception.Message);
                Assert.Contains(@"Aggregate storage", exception.Message);

                Assert.Equal(new[] { @"AsoCube" }, (await application.GetCubesAsync(TestContext.Current.CancellationToken)).Select(candidate => candidate.Name));
            }
            finally
            {
                await DeleteApplicationsIfPresentAsync(server);
            }
        }

        #region Helpers

        /// <summary>
        /// Creates a block storage application of the given name, with the cube Basic, after deleting an application of that name
        /// that a failed run left behind.
        /// </summary>
        /// <param name="server">The server.</param>
        /// <param name="name">The name of the application.</param>
        private static async Task<IEssApplication> CreateApplicationAsync( IEssServer server, string name )
        {
            await DeleteApplicationIfPresentAsync(server, name);

            return await server.CreateApplicationAsync(name, CubeName, cancellationToken: TestContext.Current.CancellationToken);
        }

        /// <summary>
        /// Deletes every application these tests create, under the name they create it or the name they rename it to.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task DeleteApplicationsIfPresentAsync( IEssServer server )
        {
            foreach ( var name in new[] { FirstApplication, SecondApplication, RenamedApplication } )
                await DeleteApplicationIfPresentAsync(server, name);
        }

        private static async Task DeleteApplicationIfPresentAsync( IEssServer server, string name )
        {
            var existing = (await server.GetApplicationsAsync(TestContext.Current.CancellationToken)).FirstOrDefault(candidate => candidate.Name == name);

            if ( existing != null )
                await existing.DeleteAsync(TestContext.Current.CancellationToken);
        }

        #endregion
    }
}
