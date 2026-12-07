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
    [CollectionDefinition(nameof(StackUserTests), DisableParallelization = true), CollectionPriority(14)]
    public class StackUserTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// The stack's users, which the harness's OCI gateway provisions from <c>Scripts/Oci/gateway/users.json</c> however
    /// Essbase keeps its users: a service administrator and a user who reads Sample and no more. On a server in Identity
    /// Cloud mode the gateway gives the identity service's users their roles; on a server that keeps its own users it
    /// creates them first. Either way each signs on with a name and password. The gateway provisions every two minutes,
    /// and the tests before these delete the users of a server that keeps its own, so each test waits for the gateway's
    /// next pass.
    /// </summary>
    [Collection(nameof(StackUserTests)), Trait("type", "execute")]
    public class StackUserTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public StackUserTests( ITestOutputHelper output ) : base(output) { }

        /// <summary>
        /// How long the gateway may take to provision a user: its two minutes between passes, twice over.
        /// </summary>
        private static readonly TimeSpan ProvisioningTimeout = TimeSpan.FromMinutes(5);

        [Fact(DisplayName = @"StackUserTests - 01 - Essbase_StackAdministrator_SignsOnWithAPassword_AsAServiceAdministrator"), Priority(01)]
        public async Task Essbase_StackAdministrator_SignsOnWithAPassword_AsAServiceAdministrator()
        {
            Assert.SkipUnless(IntegrationTestOciGateway.IsRunning, "The harness's OCI gateway, which provisions the stack's users, is not running.");

            var administrator = StackUser(EssServerRole.ServiceAdministrator);

            await EventuallyAsync($@"{administrator.Username} signs on as a service administrator", async () =>
            {
                var user = await GetEssServer().GetUserAsync(administrator.Username, TestContext.Current.CancellationToken);

                Assert.Equal(EssServerRole.ServiceAdministrator, user.Role);

                // Only a service administrator creates and deletes a server variable.
                var variable = await ServerOf(administrator).CreateVariableAsync(@"StackUserTestsVariable", @"1", TestContext.Current.CancellationToken);

                await variable.DeleteAsync(TestContext.Current.CancellationToken);
            });
        }

        [Fact(DisplayName = @"StackUserTests - 02 - Essbase_StackReader_SignsOnWithAPassword_AndReadsSample"), Priority(02)]
        public async Task Essbase_StackReader_SignsOnWithAPassword_AndReadsSample()
        {
            Assert.SkipUnless(IntegrationTestOciGateway.IsRunning, "The harness's OCI gateway, which provisions the stack's users, is not running.");

            var reader = StackUser(EssServerRole.User);

            await EventuallyAsync($@"{reader.Username} signs on as a user with db_access on Sample", async () =>
            {
                var server = GetEssServer();
                var user   = await server.GetUserAsync(reader.Username, TestContext.Current.CancellationToken);

                Assert.Equal(EssServerRole.User, user.Role);

                var sample      = await server.GetApplicationAsync(@"Sample", TestContext.Current.CancellationToken);
                var permissions = await sample.GetPermissionsAsync(EssPermissionType.User, new[] { EssApplicationRole.db_access }, cancellationToken: TestContext.Current.CancellationToken);

                Assert.Contains(permissions, permission => string.Equals(permission.Name, reader.Username, StringComparison.OrdinalIgnoreCase));

                // The reader sees Sample, signed on with the name and password.
                var applications = await ServerOf(reader).GetApplicationsAsync(TestContext.Current.CancellationToken);

                Assert.Contains(applications, application => string.Equals(application.Name, @"Sample", StringComparison.OrdinalIgnoreCase));
            });
        }

        #region Private Methods

        /// <summary>
        /// The stack's user with the given role, as the OAuth settings name the stack's users (<c>alice</c> and <c>bob</c>
        /// by default), whether or not the OAuth tests run.
        /// </summary>
        private static IntegrationTestOAuthUser StackUser( EssServerRole role ) =>
            (IntegrationTestFactory.OAuth?.Users ?? new IntegrationTestOAuthSettings().Users).FirstOrDefault(user => user.Role == role)
            ?? throw new InvalidOperationException($@"OAuth:Users names no user with the {role} role.");

        /// <summary>
        /// An unconnected server that signs on with the given user's name and password.
        /// </summary>
        private IEssServer ServerOf( IntegrationTestOAuthUser user ) =>
            new EssServerFactory().CreateEssServer(GetEssConnection().Server, username: user.Username, password: user.Password, connect: false);

        /// <summary>
        /// Runs the given assertions until they pass, every ten seconds for as long as the gateway may take to provision,
        /// and then once more so that the failure is theirs.
        /// </summary>
        /// <param name="what">What is waited for, for the test's output.</param>
        /// <param name="assertions" />
        private static async Task EventuallyAsync( string what, Func<Task> assertions )
        {
            var deadline = DateTime.UtcNow.Add(ProvisioningTimeout);

            while (DateTime.UtcNow < deadline)
            {
                try
                {
                    await assertions();
                    return;
                }
                catch (Exception e) when (e is not OperationCanceledException)
                {
                    TestContext.Current.TestOutputHelper?.WriteLine($@"Not yet: {what} ({e.Message})");
                }

                await Task.Delay(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            }

            await assertions();
        }

        #endregion
    }
}
