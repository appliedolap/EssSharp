using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using EssSharp.Integration.Setup;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// Tests collection definition with <see cref="CollectionPriorityAttribute" /> for <see cref="TestCollectionOrderer" />
    /// </summary>
    [CollectionDefinition(nameof(VariableTests), DisableParallelization = true), CollectionPriority(19)]
    public class VariableTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// Substitution variables against Essbase: a variable of the server, of the application Sample and of the cube Sample.Basic
    /// is created, got by name, edited, cleared and deleted, and each scope finds only its own variables. The tests create the
    /// variables themselves, under names no other test uses, and delete them at the end, so the server is left as it was found.
    /// </summary>
    [Collection(nameof(VariableTests)), Trait("type", "execute")]
    public class VariableTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public VariableTests( ITestOutputHelper output ) : base(output) { }

        private const string ApplicationName      = @"Sample";
        private const string CubeName             = @"Basic";
        private const string ServerVariableName   = @"esssharp_server_variable";
        private const string ApplicationVariable  = @"esssharp_application_variable";
        private const string CubeVariableName     = @"esssharp_cube_variable";

        [Fact(DisplayName = @"VariableTests - 01 - Essbase_ServerVariable_CanBeGotEditedClearedAndDeleted"), Priority(01)]
        public async Task Essbase_ServerVariable_CanBeGotEditedClearedAndDeleted()
        {
            var server = GetEssServer();

            await DeleteIfPresentAsync(server.GetVariablesAsync(TestContext.Current.CancellationToken), ServerVariableName);

            var created = await server.CreateVariableAsync(ServerVariableName, @"one", TestContext.Current.CancellationToken);

            try
            {
                // The server finds a variable without regard to the case of its name, and answers with the name it holds.
                var variable = await server.GetVariableAsync(ServerVariableName.ToUpperInvariant(), TestContext.Current.CancellationToken);

                Assert.Equal(ServerVariableName, variable.Name);
                Assert.Equal(@"one", variable.Value);
                Assert.Equal(VariableScope.Server, variable.Scope);

                var edited = await variable.EditAsync(@"two", TestContext.Current.CancellationToken);

                Assert.Same(variable, edited);
                Assert.Equal(@"two", variable.Value);

                // The server holds the edited value, however it is asked for.
                Assert.Equal(@"two", (await server.GetVariableAsync(ServerVariableName, TestContext.Current.CancellationToken)).Value);
                Assert.Equal(@"two", Assert.Single(await server.GetVariablesAsync(TestContext.Current.CancellationToken), candidate => candidate.Name == ServerVariableName).Value);

                // The server takes a value of 256 characters and refuses one of 257, which leaves the value as it was, and it takes a value
                // of nothing but whitespace as it is given.
                var longest = new string('a', 256);

                await variable.EditAsync(longest, TestContext.Current.CancellationToken);

                var refusal = await Assert.ThrowsAsync<Exception>(() => variable.EditAsync(longest + "a", TestContext.Current.CancellationToken));

                Assert.StartsWith($@"Unable to edit the variable ""{ServerVariableName}"".", refusal.Message);
                Assert.Equal(longest, variable.Value);
                Assert.Equal(longest, (await server.GetVariableAsync(ServerVariableName, TestContext.Current.CancellationToken)).Value);

                await variable.EditAsync("   ", TestContext.Current.CancellationToken);

                Assert.Equal("   ", variable.Value);
                Assert.Equal("   ", (await server.GetVariableAsync(ServerVariableName, TestContext.Current.CancellationToken)).Value);

                // An empty value clears the variable, and the server then reports it as having none.
                await variable.EditAsync(string.Empty, TestContext.Current.CancellationToken);

                Assert.Null(variable.Value);
                Assert.Null((await server.GetVariableAsync(ServerVariableName, TestContext.Current.CancellationToken)).Value);
            }
            finally
            {
                await created.DeleteAsync(TestContext.Current.CancellationToken);
            }

            await AssertMissingAsync(server.GetVariableAsync(ServerVariableName, TestContext.Current.CancellationToken));
        }

        [Fact(DisplayName = @"VariableTests - 02 - Essbase_ApplicationVariable_CanBeGotEditedAndDeleted_AndIsNotTheServers"), Priority(02)]
        public async Task Essbase_ApplicationVariable_CanBeGotEditedAndDeleted_AndIsNotTheServers()
        {
            var server      = GetEssServer();
            var application = await server.GetApplicationAsync(ApplicationName, TestContext.Current.CancellationToken);

            await DeleteIfPresentAsync(application.GetVariablesAsync(cancellationToken: TestContext.Current.CancellationToken), ApplicationVariable);

            var created = await application.CreateApplicationVariableAsync(ApplicationVariable, @"one", TestContext.Current.CancellationToken);

            try
            {
                var variable = await application.GetVariableAsync(ApplicationVariable.ToUpperInvariant(), TestContext.Current.CancellationToken);

                Assert.Equal(ApplicationVariable, variable.Name);
                Assert.Equal(@"one", variable.Value);
                Assert.Equal(VariableScope.Application, variable.Scope);
                Assert.Same(application, variable.Application);

                Assert.Same(variable, await variable.EditAsync(@"two", TestContext.Current.CancellationToken));
                Assert.Equal(@"two", variable.Value);
                Assert.Equal(@"two", (await application.GetVariableAsync(ApplicationVariable, TestContext.Current.CancellationToken)).Value);

                // The server's variables are not the application's.
                await AssertMissingAsync(server.GetVariableAsync(ApplicationVariable, TestContext.Current.CancellationToken));
            }
            finally
            {
                await created.DeleteAsync(TestContext.Current.CancellationToken);
            }

            await AssertMissingAsync(application.GetVariableAsync(ApplicationVariable, TestContext.Current.CancellationToken));
        }

        [Fact(DisplayName = @"VariableTests - 03 - Essbase_CubeVariable_CanBeGotEditedAndDeleted_AndIsNotTheApplicationsOrTheServers"), Priority(03)]
        public async Task Essbase_CubeVariable_CanBeGotEditedAndDeleted_AndIsNotTheApplicationsOrTheServers()
        {
            var server      = GetEssServer();
            var application = await server.GetApplicationAsync(ApplicationName, TestContext.Current.CancellationToken);
            var cube        = await application.GetCubeAsync(CubeName, TestContext.Current.CancellationToken);

            await DeleteIfPresentAsync(cube.GetVariablesAsync(TestContext.Current.CancellationToken), CubeVariableName);

            var created = await cube.CreateCubeVariableAsync(CubeVariableName, @"one", TestContext.Current.CancellationToken);

            try
            {
                var variable = await cube.GetVariableAsync(CubeVariableName.ToUpperInvariant(), TestContext.Current.CancellationToken);

                Assert.Equal(CubeVariableName, variable.Name);
                Assert.Equal(@"one", variable.Value);
                Assert.Equal(VariableScope.Cube, variable.Scope);
                Assert.Same(cube, variable.Cube);

                Assert.Same(variable, await variable.EditAsync(@"two", TestContext.Current.CancellationToken));
                Assert.Equal(@"two", variable.Value);
                Assert.Equal(@"two", (await cube.GetVariableAsync(CubeVariableName, TestContext.Current.CancellationToken)).Value);

                // Neither the application nor the server holds the cube's variable.
                await AssertMissingAsync(application.GetVariableAsync(CubeVariableName, TestContext.Current.CancellationToken));
                await AssertMissingAsync(server.GetVariableAsync(CubeVariableName, TestContext.Current.CancellationToken));
            }
            finally
            {
                await created.DeleteAsync(TestContext.Current.CancellationToken);
            }

            await AssertMissingAsync(cube.GetVariableAsync(CubeVariableName, TestContext.Current.CancellationToken));
        }

        [Fact(DisplayName = @"VariableTests - 04 - Essbase_VariableDeletedByAnother_CannotBeEdited_AndKeepsItsValue"), Priority(04)]
        public async Task Essbase_VariableDeletedByAnother_CannotBeEdited_AndKeepsItsValue()
        {
            var server      = GetEssServer();
            var application = await server.GetApplicationAsync(ApplicationName, TestContext.Current.CancellationToken);
            var cube        = await application.GetCubeAsync(CubeName, TestContext.Current.CancellationToken);

            async Task CleanAsync()
            {
                await DeleteIfPresentAsync(server.GetVariablesAsync(TestContext.Current.CancellationToken), ServerVariableName);
                await DeleteIfPresentAsync(application.GetVariablesAsync(cancellationToken: TestContext.Current.CancellationToken), ApplicationVariable);
                await DeleteIfPresentAsync(cube.GetVariablesAsync(TestContext.Current.CancellationToken), CubeVariableName);
            }

            await CleanAsync();

            try
            {
                var variables = new IEssServerVariable[]
                {
                    await server.CreateVariableAsync(ServerVariableName, @"one", TestContext.Current.CancellationToken),
                    await application.CreateApplicationVariableAsync(ApplicationVariable, @"one", TestContext.Current.CancellationToken),
                    await cube.CreateCubeVariableAsync(CubeVariableName, @"one", TestContext.Current.CancellationToken)
                };

                // Another caller deletes each variable after this one has it.
                foreach ( var variable in variables )
                    await (await GetAgainAsync(server, application, cube, variable)).DeleteAsync(TestContext.Current.CancellationToken);

                foreach ( var variable in variables )
                {
                    var exception = await Assert.ThrowsAsync<Exception>(() => variable.EditAsync(@"two", TestContext.Current.CancellationToken));

                    Assert.StartsWith($@"Unable to edit the variable ""{variable.Name}"".", exception.Message);
                    Assert.Contains(@"does not exist", exception.Message);

                    // What the variable reports is what it last read from the server.
                    Assert.Equal(@"one", variable.Value);

                    await AssertMissingAsync(GetAgainAsync(server, application, cube, variable));
                }
            }
            finally
            {
                await CleanAsync();
            }
        }

        #region Helpers

        /// <summary>
        /// Deletes the variable of the given name from the list of variables of a scope, when the list has it, so that a test can
        /// start without a variable a failed run left behind.
        /// </summary>
        /// <param name="variables">The variables of the scope.</param>
        /// <param name="name">The name of the variable.</param>
        private static async Task DeleteIfPresentAsync<T>( Task<List<T>> variables, string name ) where T : IEssServerVariable
        {
            var existing = (await variables).FirstOrDefault(candidate => candidate.Name == name);

            if ( existing != null )
                await existing.DeleteAsync(TestContext.Current.CancellationToken);
        }

        /// <summary>
        /// Gets, from the server, the variable of the same name and scope as the given variable, as a caller that did not create
        /// the given variable would.
        /// </summary>
        /// <param name="server">The server.</param>
        /// <param name="application">The application Sample.</param>
        /// <param name="cube">The cube Sample.Basic.</param>
        /// <param name="variable">The variable.</param>
        private static async Task<IEssServerVariable> GetAgainAsync( IEssServer server, IEssApplication application, IEssCube cube, IEssServerVariable variable )
        {
            var token = TestContext.Current.CancellationToken;

            return variable.Scope switch
            {
                VariableScope.Server      => await server.GetVariableAsync(variable.Name, token),
                VariableScope.Application => await application.GetVariableAsync(variable.Name, token),
                _                         => await cube.GetVariableAsync(variable.Name, token)
            };
        }

        /// <summary>
        /// Asserts that getting a variable failed because the server does not have it. The server answers HTTP 400, not 404.
        /// </summary>
        /// <param name="get">The get of the variable.</param>
        private static async Task AssertMissingAsync<T>( Task<T> get ) where T : IEssServerVariable
        {
            var exception = await Assert.ThrowsAsync<Exception>(() => get);

            Assert.Contains(@"does not exist", exception.Message);
        }

        #endregion
    }
}
