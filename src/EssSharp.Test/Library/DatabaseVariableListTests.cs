using System;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Tests that an application's list of variables can include those of its databases, each as a variable of its own
    /// database, against a loopback stub. Like Essbase, the stub lists database variables only when asked to, and then
    /// names the database of every variable, with "*" for the application's own.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class DatabaseVariableListTests
    {
        private const string ApplicationsOwn = @"{""items"":[{""name"":""Year"",""value"":""2026""}]}";

        private const string EveryVariable = @"{""items"":[
            {""name"":""Year"",""value"":""2026"",""dbName"":""*""},
            {""name"":""Year"",""value"":""2025"",""dbName"":""Basic""},
            {""name"":""Month"",""value"":""Jan"",""dbName"":""Other""}]}";

        [Fact(DisplayName = "DatabaseVariableListTests - GetVariablesAsync_WithoutDatabaseVariables_ReturnsOnlyTheApplicationsOwn")]
        public async Task GetVariablesAsync_WithoutDatabaseVariables_ReturnsOnlyTheApplicationsOwn()
        {
            using var stub = Stub();
            var application = await ApplicationAsync(stub);

            var variables = await application.GetVariablesAsync(cancellationToken: TestContext.Current.CancellationToken);

            var variable = Assert.Single(variables);
            Assert.Equal(("Year", "2026", VariableScope.Application), (variable.Name, variable.Value, variable.Scope));
            Assert.DoesNotContain(stub.Requests, request => request.Contains("/databases"));
        }

        [Fact(DisplayName = "DatabaseVariableListTests - GetVariablesAsync_WithDatabaseVariables_ReturnsEachAsAVariableOfItsDatabase")]
        public async Task GetVariablesAsync_WithDatabaseVariables_ReturnsEachAsAVariableOfItsDatabase()
        {
            using var stub = Stub();
            var application = await ApplicationAsync(stub);

            var variables = await application.GetVariablesAsync(true, TestContext.Current.CancellationToken);

            Assert.Equal(
                new[] { ("Year", "2026", VariableScope.Application, null), ("Year", "2025", VariableScope.Cube, "Basic"), ("Month", "Jan", VariableScope.Cube, "Other") },
                variables.Select(variable => (variable.Name, variable.Value, variable.Scope, (variable as IEssCubeVariable)?.Cube.Name)));

            // One list of the databases serves all of their variables.
            Assert.Single(stub.Requests, request => request.Contains("/applications/Sample/databases "));
        }

        [Fact(DisplayName = "DatabaseVariableListTests - DeleteAsync_OfAListedVariable_DeletesItWhereItIs")]
        public async Task DeleteAsync_OfAListedVariable_DeletesItWhereItIs()
        {
            using var stub = Stub();
            var application = await ApplicationAsync(stub);

            foreach ( var variable in await application.GetVariablesAsync(true, TestContext.Current.CancellationToken) )
                await variable.DeleteAsync(TestContext.Current.CancellationToken);

            // The application and a database each hold a "Year", and deleting one must leave the other.
            Assert.Equal(
                new[]
                {
                    "DELETE /essbase/rest/v1/applications/Sample/variables/Year",
                    "DELETE /essbase/rest/v1/applications/Sample/databases/Basic/variables/Year",
                    "DELETE /essbase/rest/v1/applications/Sample/databases/Other/variables/Month"
                },
                stub.Requests.Where(request => request.StartsWith("DELETE ")).Select(request => request.Substring(0, request.IndexOf(" HTTP/"))));
        }

        [Fact(DisplayName = "DatabaseVariableListTests - GetVariablesAsync_WhenNoDatabaseHasVariables_DoesNotListTheDatabases")]
        public async Task GetVariablesAsync_WhenNoDatabaseHasVariables_DoesNotListTheDatabases()
        {
            using var stub = Stub(everyVariable: @"{""items"":[{""name"":""Year"",""value"":""2026"",""dbName"":""*""}]}");
            var application = await ApplicationAsync(stub);

            var variables = await application.GetVariablesAsync(true, TestContext.Current.CancellationToken);

            Assert.Equal(VariableScope.Application, Assert.Single(variables).Scope);
            Assert.DoesNotContain(stub.Requests, request => request.Contains("/databases"));
        }

        [Fact(DisplayName = "DatabaseVariableListTests - GetVariablesAsync_WhenCancelledWhileListingTheDatabases_Throws")]
        public async Task GetVariablesAsync_WhenCancelledWhileListingTheDatabases_Throws()
        {
            using var stub = Stub();
            var application = await ApplicationAsync(stub);

            using var source = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            var answer = stub.ResponseProvider;

            stub.ResponseProvider = requestLine =>
            {
                if ( requestLine.Contains("/applications/Sample/databases ") )
                {
                    source.Cancel();

                    // Hold the answer, so the client sees the cancellation first.
                    Thread.Sleep(300);
                }

                return answer(requestLine);
            };

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => application.GetVariablesAsync(true, source.Token));
        }

        /// <summary>
        /// Returns a stub holding the application Sample, with two databases.
        /// </summary>
        /// <param name="everyVariable">The list the stub answers with when asked for database variables too.</param>
        private static LoopbackEssbaseStub Stub( string everyVariable = EveryVariable ) => new LoopbackEssbaseStub()
        {
            ResponseProvider = requestLine => requestLine.Split(' ') switch
            {
                [ "GET", var target, _ ] when target.EndsWith("/applications/Sample")           => (HttpStatusCode.OK, @"{""name"":""Sample""}"),
                [ "GET", var target, _ ] when target.EndsWith("/applications/Sample/databases") => (HttpStatusCode.OK, @"{""items"":[{""name"":""Basic""},{""name"":""Other""}]}"),
                [ "GET", var target, _ ] when target.Contains("/applications/Sample/variables") => (HttpStatusCode.OK, target.Contains("includeDatabaseVariables=true") ? everyVariable : ApplicationsOwn),
                _ => null
            }
        };

        /// <summary>
        /// Returns Sample from the given stub.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static async Task<IEssApplication> ApplicationAsync( LoopbackEssbaseStub stub ) =>
            await new EssServer(stub.BasePath, "admin", "password")
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken);
    }
}
