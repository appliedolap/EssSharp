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
    [CollectionDefinition(nameof(DatabaseVariableTests), DisableParallelization = true), CollectionPriority(41)]
    public class DatabaseVariableTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// The variables an application lists, against Essbase: asked for database variables too, it lists those of its cubes,
    /// each as a variable of its own cube. The test creates its variables itself, under a name no other test uses, and
    /// deletes them at the end, so the server is left as it was found.
    /// </summary>
    [Collection(nameof(DatabaseVariableTests)), Trait("type", "execute")]
    public class DatabaseVariableTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public DatabaseVariableTests( ITestOutputHelper output ) : base(output) { }

        private const string VariableName = @"esssharp_listed_variable";

        [Fact(DisplayName = @"DatabaseVariableTests - 01 - Essbase_AfterCubeCreation_AListedDatabaseVariableIsDeletedFromItsCube"), Priority(01)]
        public async Task Essbase_AfterCubeCreation_AListedDatabaseVariableIsDeletedFromItsCube()
        {
            var server = GetEssServer();

            var application = await server.GetApplicationAsync("Sample", TestContext.Current.CancellationToken);
            var cube = await application.GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            // The application and its cube each hold a variable of the same name.
            var applicationVariable = await application.CreateApplicationVariableAsync(VariableName, @"application", TestContext.Current.CancellationToken);
            var cubeVariable = default(IEssCubeVariable);

            try
            {
                cubeVariable = await cube.CreateCubeVariableAsync(VariableName, @"cube", TestContext.Current.CancellationToken);

                // Without the database variables, the application lists its own alone.
                var own = Assert.Single(await application.GetVariablesAsync(cancellationToken: TestContext.Current.CancellationToken), variable => variable.Name == VariableName);

                Assert.Equal((VariableScope.Application, @"application"), (own.Scope, own.Value));

                var listed = (await application.GetVariablesAsync(true, TestContext.Current.CancellationToken))
                    .Where(variable => variable.Name == VariableName)
                    .OrderBy(variable => variable.Value)
                    .ToList();

                Assert.Equal(new[] { (VariableScope.Application, @"application"), (VariableScope.Cube, @"cube") }, listed.Select(variable => (variable.Scope, variable.Value)));

                var database = Assert.IsAssignableFrom<IEssCubeVariable>(listed[1]);

                Assert.Equal("Basic", database.Cube.Name);

                // Deleting the listed database variable removes the cube's, and leaves the application's of the same name.
                await database.DeleteAsync(TestContext.Current.CancellationToken);
                cubeVariable = null;

                Assert.DoesNotContain(await cube.GetVariablesAsync(TestContext.Current.CancellationToken), variable => variable.Name == VariableName);
                Assert.Single(await application.GetVariablesAsync(cancellationToken: TestContext.Current.CancellationToken), variable => variable.Name == VariableName);
            }
            finally
            {
                if ( cubeVariable is not null )
                    await cubeVariable.DeleteAsync(TestContext.Current.CancellationToken);

                await applicationVariable.DeleteAsync(TestContext.Current.CancellationToken);
            }
        }
    }
}
