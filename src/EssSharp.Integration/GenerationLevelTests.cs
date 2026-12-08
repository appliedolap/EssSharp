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
    [CollectionDefinition(nameof(GenerationLevelTests), DisableParallelization = true), CollectionPriority(15)]
    public class GenerationLevelTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// The generations and levels of a dimension against Essbase: each is got by its number, and its name is edited, given back its
    /// default name, and refused names the server will not have. The tests work on a copy of Sample.Basic in an application they create
    /// themselves, under a name no other test uses, and delete the application at the end (and at the start, should a failed run have
    /// left it), so no cube the server holds is edited.
    /// </summary>
    [Collection(nameof(GenerationLevelTests)), Trait("type", "execute")]
    public class GenerationLevelTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public GenerationLevelTests( ITestOutputHelper output ) : base(output) { }

        private const string ApplicationName = @"esssharp_gen_a";
        private const string CopyName        = @"BasicCopy";

        [Fact(DisplayName = @"GenerationLevelTests - 01 - Essbase_GenerationAndLevel_CanBeGotByNumber_AsTheListsHaveThem"), Priority(01)]
        public async Task Essbase_GenerationAndLevel_CanBeGotByNumber_AsTheListsHaveThem()
        {
            var server = GetEssServer();

            try
            {
                var year = await CreateCopyOfSampleBasicAsync(server);

                var generations = await year.GetGenerationsAsync(TestContext.Current.CancellationToken);
                var levels      = await year.GetLevelsAsync(TestContext.Current.CancellationToken);

                Assert.Equal(new[] { 1, 2, 3 }, generations.Select(generation => generation.Number));
                Assert.Equal(new[] { 0, 1, 2 }, levels.Select(level => level.Number));

                // The generations are counted from 1 and the levels from 0, and each, got by its number, is what the list has.
                foreach ( var listed in generations )
                {
                    var found = await year.GetGenerationAsync(listed.Number, TestContext.Current.CancellationToken);

                    Assert.Equal(listed.Name,       found.Name);
                    Assert.Equal(listed.ActualName, found.ActualName);
                    Assert.False(found.IsLevel);
                    Assert.False(listed.IsLevel);
                    Assert.Equal(@"Year", found.Dimension.Name);
                }

                foreach ( var listed in levels )
                {
                    var found = await year.GetLevelAsync(listed.Number, TestContext.Current.CancellationToken);

                    Assert.Equal(listed.Name, found.Name);
                    Assert.True(found.IsLevel);
                    Assert.True(listed.IsLevel);
                    Assert.Equal(@"Year", found.Dimension.Name);
                }

                // The server refuses a number it has none of with HTTP 400, and the message says which.
                foreach ( var number in new[] { 0, 99 } )
                {
                    var exception = await Assert.ThrowsAsync<Exception>(() => year.GetGenerationAsync(number, TestContext.Current.CancellationToken));

                    Assert.StartsWith($@"Unable to get generation {number} of dimension ""Year"".", exception.Message);
                    Assert.Contains($"'{number}'", exception.Message);
                }

                var noLevel = await Assert.ThrowsAsync<Exception>(() => year.GetLevelAsync(99, TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to get level 99 of dimension ""Year"".", noLevel.Message);
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"GenerationLevelTests - 02 - Essbase_Generation_CanBeRenamed_GivenItsDefaultNameBack_AndRefusedNames"), Priority(02)]
        public async Task Essbase_Generation_CanBeRenamed_GivenItsDefaultNameBack_AndRefusedNames()
        {
            var server = GetEssServer();

            try
            {
                var year       = await CreateCopyOfSampleBasicAsync(server);
                var generation = await year.GetGenerationAsync(2, TestContext.Current.CancellationToken);

                Assert.Equal(@"Quarter", generation.Name);

                // The server drops the whitespace around a name, and the generation takes the name the server stored.
                Assert.Same(generation, await generation.EditAsync(@" My Quarter ", TestContext.Current.CancellationToken));

                Assert.Equal(@"My Quarter", generation.Name);
                Assert.Equal(@"My Quarter", generation.ActualName);
                Assert.Equal(2, generation.Number);

                // What the server holds, however it is asked for.
                Assert.Equal(@"My Quarter", (await year.GetGenerationAsync(2, TestContext.Current.CancellationToken)).Name);
                Assert.Equal(@"My Quarter", (await year.GetGenerationsAsync(TestContext.Current.CancellationToken))[1].Name);

                // A generation can change the case of its own name.
                await generation.EditAsync(@"MY QUARTER", TestContext.Current.CancellationToken);

                Assert.Equal(@"MY QUARTER", (await year.GetGenerationAsync(2, TestContext.Current.CancellationToken)).Name);

                // An empty name gives the default name back, and the generation has no name of its own.
                await generation.EditAsync(string.Empty, TestContext.Current.CancellationToken);

                Assert.Equal(@"Gen2", generation.Name);
                Assert.Equal(string.Empty, generation.ActualName);
                Assert.Equal(@"Gen2", (await year.GetGenerationAsync(2, TestContext.Current.CancellationToken)).Name);

                // The server cannot give the default name back to a generation that has it already.
                var already = await Assert.ThrowsAsync<Exception>(() => generation.EditAsync(string.Empty, TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to edit generation 2 of dimension ""Year"".", already.Message);
                Assert.Contains(@"Cannot find generation or level name", already.Message);
                Assert.Equal(@"Gen2", generation.Name);

                // The server refuses a name another generation has, without regard to case, a name that is a member's, and a name of nothing
                // but whitespace. The generation keeps its name.
                await generation.EditAsync(@"Qtr", TestContext.Current.CancellationToken);

                foreach ( var (refused, reason) in new[] { (@"Months", @"already exists"), (@"MONTHS", @"already exists"), (@"Qtr1", @"member or alias"), (@"   ", @"Invalid generation or level name") } )
                {
                    var exception = await Assert.ThrowsAsync<Exception>(() => generation.EditAsync(refused, TestContext.Current.CancellationToken));

                    Assert.StartsWith(@"Unable to edit generation 2 of dimension ""Year"".", exception.Message);
                    Assert.Contains(reason, exception.Message);
                    Assert.Equal(@"Qtr", generation.Name);
                }

                // The server takes a name of 1,024 characters and refuses one of 1,025.
                await generation.EditAsync(new string('a', 1024), TestContext.Current.CancellationToken);

                Assert.Equal(1024, generation.Name.Length);

                var tooLong = await Assert.ThrowsAsync<Exception>(() => generation.EditAsync(new string('a', 1025), TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to edit generation 2 of dimension ""Year"".", tooLong.Message);
                Assert.Equal(1024, generation.Name.Length);

                await generation.EditAsync(@"Qtr", TestContext.Current.CancellationToken);

                // The edit is kept when the cube is stopped and started.
                var cube = await (await server.GetApplicationAsync(ApplicationName, TestContext.Current.CancellationToken)).GetCubeAsync(CopyName, TestContext.Current.CancellationToken);

                await cube.StopAsync(TestContext.Current.CancellationToken);
                await cube.StartAsync(TestContext.Current.CancellationToken);

                Assert.Equal(@"Qtr", (await year.GetGenerationAsync(2, TestContext.Current.CancellationToken)).Name);
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"GenerationLevelTests - 03 - Essbase_Level_CanBeRenamed_AndSharesItsNamesWithTheGenerations"), Priority(03)]
        public async Task Essbase_Level_CanBeRenamed_AndSharesItsNamesWithTheGenerations()
        {
            var server = GetEssServer();

            try
            {
                var year  = await CreateCopyOfSampleBasicAsync(server);
                var level = await year.GetLevelAsync(1, TestContext.Current.CancellationToken);

                Assert.Equal(@"Lev1", level.Name);

                // A level has its default name to begin with, which the server will not give back.
                var already = await Assert.ThrowsAsync<Exception>(() => level.EditAsync(string.Empty, TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to edit level 1 of dimension ""Year"".", already.Message);
                Assert.Contains(@"Cannot find generation or level name", already.Message);
                Assert.Equal(@"Lev1", level.Name);

                // The server does not report an actual name for a level.
                Assert.Same(level, await level.EditAsync(@" Quarters ", TestContext.Current.CancellationToken));

                Assert.Equal(@"Quarters", level.Name);
                Assert.Null(level.ActualName);
                Assert.True(level.IsLevel);
                Assert.Equal(1, level.Number);

                Assert.Equal(@"Quarters", (await year.GetLevelAsync(1, TestContext.Current.CancellationToken)).Name);
                Assert.Equal(@"Quarters", (await year.GetLevelsAsync(TestContext.Current.CancellationToken))[1].Name);

                // The generation 2 is not the level 1: this edit is of the level, and the generation is as it was.
                Assert.Equal(@"Quarter", (await year.GetGenerationAsync(2, TestContext.Current.CancellationToken)).Name);

                // Generations and levels have names from the same set: the server refuses a level a name a generation has.
                var exception = await Assert.ThrowsAsync<Exception>(() => level.EditAsync(@"Months", TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to edit level 1 of dimension ""Year"".", exception.Message);
                Assert.Contains(@"already exists", exception.Message);
                Assert.Equal(@"Quarters", level.Name);

                // An empty name gives the default name back.
                await level.EditAsync(string.Empty, TestContext.Current.CancellationToken);

                Assert.Equal(@"Lev1", level.Name);
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
            }
        }

        #region Helpers

        /// <summary>
        /// Copies Sample.Basic into a new application, which is deleted first if a failed run left it, and returns the copy's dimension
        /// Year. Sample.Basic is only read.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task<IEssDimension> CreateCopyOfSampleBasicAsync( IEssServer server )
        {
            await DeleteApplicationIfPresentAsync(server);

            var application = await server.CreateApplicationAsync(ApplicationName, @"Placeholder", cancellationToken: TestContext.Current.CancellationToken);
            var sample      = await server.GetApplicationAsync(@"Sample", TestContext.Current.CancellationToken).GetCubeAsync(@"Basic", TestContext.Current.CancellationToken);

            await sample.CopyAsync(CopyName, ApplicationName, TestContext.Current.CancellationToken);

            var copy = await application.GetCubeAsync(CopyName, TestContext.Current.CancellationToken);

            return (await copy.GetDimensionsAsync(TestContext.Current.CancellationToken)).Single(dimension => dimension.Name == @"Year");
        }

        private static async Task DeleteApplicationIfPresentAsync( IEssServer server )
        {
            var existing = (await server.GetApplicationsAsync(TestContext.Current.CancellationToken)).FirstOrDefault(candidate => candidate.Name == ApplicationName);

            if ( existing != null )
                await existing.DeleteAsync(TestContext.Current.CancellationToken);
        }

        #endregion
    }
}
