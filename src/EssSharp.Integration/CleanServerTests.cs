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
    [CollectionDefinition(nameof(CleanServerTests), DisableParallelization = true), CollectionPriority(3)]
    public class CleanServerTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// Tests for ability to delete server objects/reset a server for subsequent testing.
    /// </summary>
    [Collection(nameof(CleanServerTests)), Trait("type", "clean")]
    public class CleanServerTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public CleanServerTests( ITestOutputHelper output ) : base(output) { }

        [Fact(DisplayName = "CleanServerTests - 01 - Essbase_AfterConnection_CanRemoveLocks"), Priority(01)]
        public async Task Essbase_AfterConnection_CanRemoveLocks()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the list of existing applications.
            foreach ( var application in await server.GetApplicationsAsync(TestContext.Current.CancellationToken) )
            {
                // Get the list of existing cubes.
                foreach ( var cube in await application.GetCubesAsync(TestContext.Current.CancellationToken) )
                {
                    // Get the list of existing locks and unlock them.
                    foreach ( var essLock in await cube.GetLockedObjectsAsync(TestContext.Current.CancellationToken) )
                        await essLock.UnlockAsync(TestContext.Current.CancellationToken);

                    // Assert that the (refreshed) list of existing locks is empty.
                    Assert.Empty(await cube.GetLockedObjectsAsync(TestContext.Current.CancellationToken));
                }
            }
        }

        [Fact(DisplayName = "CleanServerTests - 02 - Essbase_AfterConnection_CanRemoveScripts"), Priority(02)]
        public async Task Essbase_AfterConnection_CanRemoveScripts()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the list of existing applications.
            foreach ( var application in await server.GetApplicationsAsync(TestContext.Current.CancellationToken) )
            {
                // Get the list of existing cubes.
                foreach ( var cube in await application.GetCubesAsync(TestContext.Current.CancellationToken) )
                {
                    // ASO cubes cannot carry scripts.
                    if ( cube.CubeType is EssCubeType.ASO )
                        continue;

                    // Get and delete all existing calc scripts.
                    foreach ( var script in await cube.GetScriptsAsync<IEssCalcScript>(cancellationToken: TestContext.Current.CancellationToken) )
                        await script.DeleteAsync(TestContext.Current.CancellationToken);

                    // Assert that the (refreshed) list of calc scripts is empty.
                    Assert.Empty(await cube.GetScriptsAsync<IEssCalcScript>(cancellationToken: TestContext.Current.CancellationToken));

                    // Get and delete all existing maxl scripts.
                    foreach ( var script in await cube.GetScriptsAsync<IEssMaxlScript>(cancellationToken: TestContext.Current.CancellationToken) )
                        await script.DeleteAsync(TestContext.Current.CancellationToken);

                    // Assert that the (refreshed) list of maxl scripts is empty.
                    Assert.Empty(await cube.GetScriptsAsync<IEssMaxlScript>(cancellationToken: TestContext.Current.CancellationToken));

                    // Get and delete all existing mdx scripts.
                    foreach ( var script in await cube.GetScriptsAsync<IEssMdxScript>(cancellationToken: TestContext.Current.CancellationToken) )
                        await script.DeleteAsync(TestContext.Current.CancellationToken);

                    // Assert that the (refreshed) list of mdx scripts is empty.
                    Assert.Empty(await cube.GetScriptsAsync<IEssMdxScript>(cancellationToken: TestContext.Current.CancellationToken));

                    // Get and delete all existing report scripts.
                    foreach ( var script in await cube.GetScriptsAsync<IEssReportScript>(cancellationToken: TestContext.Current.CancellationToken) )
                        await script.DeleteAsync(TestContext.Current.CancellationToken);

                    // Assert that the (refreshed) list of report scripts is empty..
                    Assert.Empty(await cube.GetScriptsAsync<IEssReportScript>(cancellationToken: TestContext.Current.CancellationToken));
                }
            }
        }

        [Fact(DisplayName = "CleanServerTests - 03 - Essbase_AfterConnection_CanRemoveDrillthroughReports"), Priority(03)]
        public async Task Essbase_AfterConnection_CanRemoveDrillthroughReports()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the list of existing applications.
            foreach ( var application in await server.GetApplicationsAsync(TestContext.Current.CancellationToken) )
            {
                // Get the list of existing cubes.
                foreach ( var cube in await application.GetCubesAsync(TestContext.Current.CancellationToken) )
                {
                    // ASO cubes cannot carry scripts.
                    if ( cube.CubeType is EssCubeType.ASO )
                        continue;

                    // TODO: Support creation of drillthrough reports,
                    //       so that we can delete them as well. vvv
                    /*
                    // Get and delete all existing reports.
                    foreach ( var report in await cube.GetDrillthroughReportsAsync() )
                        await report.DeleteAsync();

                    // Assert that the (refreshed) list of reports is empty.
                    Assert.Empty(await cube.GetDrillthroughReportsAsync());
                    */
                }
            }
        }

        
        [Fact(DisplayName = "CleanServerTests - 04 - Essbase_AfterConnection_CanRemoveCubes"), Priority(04)]
        public async Task Essbase_AfterConnection_CanRemoveCubes()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get all existing applications.
            foreach ( var application in await server.GetApplicationsAsync(TestContext.Current.CancellationToken) )
            {
                // Get and delete all existing cubes.
                foreach ( var cube in await application.GetCubesAsync(TestContext.Current.CancellationToken) )
                    await application.DeleteCubeAsync(cube.Name, TestContext.Current.CancellationToken);

                // Assert that the (refreshed) list of cubes is empty.
                Assert.Empty(await application.GetCubesAsync(TestContext.Current.CancellationToken));
            }
        }

        [Fact(DisplayName = "CleanServerTests - 05 - Essbase_AfterConnection_CanRemoveApplications"), Priority(05)]
        public async Task Essbase_AfterConnection_CanRemoveApplications()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get and delete all existing applications.
            foreach ( var application in await server.GetApplicationsAsync(TestContext.Current.CancellationToken) )
                await application.DeleteAsync(TestContext.Current.CancellationToken);

            // Assert that the (refreshed) list of applications is empty.
            Assert.Empty(await server.GetApplicationsAsync(TestContext.Current.CancellationToken));
        }

        [Fact(DisplayName = "CleanServerTests - 06 - Essbase_AfterConnection_CanRemoveUsers"), Priority(06)]
        public async Task Essbase_AfterConnection_CanRemoveUsers()
        {
            // Get a service admin connection.
            var connection = GetEssConnection();

            // Get an unconnected server.
            var server = GetEssServer(connection);

            // Ask the server whether it is in Identity Cloud mode, where it does not manage its users and groups.
            var securityMode = await server.GetSecurityModeAsync(TestContext.Current.CancellationToken);

            // Assert that a server in Identity Cloud mode refuses to list its users, and to delete one it can look up.
            if (securityMode is EssSecurityMode.IdentityCloud)
            {
                await AssertUserManagementRefusedAsync(() => server.GetUsersAsync(TestContext.Current.CancellationToken));

                var identityUser = await server.GetUserAsync(GetEssConnection(EssServerRole.User).Username, TestContext.Current.CancellationToken);

                await AssertUserManagementRefusedAsync(() => identityUser.DeleteAsync(TestContext.Current.CancellationToken));
                return;
            }

            // If the connection uses an access-token, throw a not supported exception.
            if (connection is { AccessToken.Length: > 0 })
                throw new NotSupportedException("EssSharp tests do not support the deletion of all cloud users ");

            // The harness's OCI gateway gives a server that keeps its own users the stack's users it lacks, every two minutes
            // (Scripts/Oci/gateway/provision-essbase-users.py), and puts back the ones deleted here. A pass of it that lands
            // between the deletions and the listing below leaves a user behind, so the deletion is done again then.
            for ( int attempt = 1; ; attempt++ )
            {
                await DeleteEveryUserExceptAdminAsync(server);

                if ( attempt == 3 || (await server.GetUsersAsync(TestContext.Current.CancellationToken)).Count == 1 )
                    break;
            }

            // Get the full list of users.
            var users = await server.GetUsersAsync(TestContext.Current.CancellationToken);

            // Assert that the (refreshed) list of users contains a single user.
            Assert.Single(users);

            // Assert that the name of the only remaining user is "admin".
            Assert.Equal("admin", users.First()?.Name);
        }

        /// <summary>
        /// Deletes every user of the server except admin.
        /// </summary>
        /// <param name="server" />
        private static async Task DeleteEveryUserExceptAdminAsync( IEssServer server )
        {
            // Get and delete all existing users except admin.
            foreach ( var user in (await server.GetUsersAsync(TestContext.Current.CancellationToken)).Where(u => !string.Equals(u.Name, "admin")) )
            {
                try
                {
                    // Attempt to delete the user...
                    await user.DeleteAsync(TestContext.Current.CancellationToken);
                }
                catch ( Exception e )
                {
                    // Unless the user only partially exists, which can and does happen with persistent containers, throw.
                    if ( e.Message?.EndsWith("User does not exist.", StringComparison.OrdinalIgnoreCase) is not true )
                        throw;

                    try
                    {
                        // Attempt to recreate the user and then delete it as a workaround.
                        await user.Server.CreateUserAsync(new EssUserCreationOptions(id: user.Name, password: Guid.NewGuid().ToString("D").Substring(0, 20).TrimEnd('-'), user.Role), TestContext.Current.CancellationToken);
                        await user.DeleteAsync(TestContext.Current.CancellationToken);
                    }
                    catch
                    {
                        // Throw the original exception.
                        throw e;
                    }
                }
            }
        }

        [Fact(DisplayName = "CleanServerTests - 07 - Essbase_AfterConnection_CanRemoveUserPermissions"), Priority(07)]
        public async Task Essbase_AfterConnection_CanRemoveUserPermissions()
        {
            // Get a service admin connection.
            var connection = GetEssConnection();

            // If the connection uses an access-token, throw a not supported exception.
            if (connection is { AccessToken.Length: > 0 })
                throw new NotSupportedException("EssSharp tests do not support the deletion of all user permissions ");

            // Get an unconnected server.
            var server = GetEssServer(connection);

            // Get the list of existing applications.
            foreach ( var application in await server.GetApplicationsAsync(TestContext.Current.CancellationToken) )
            {
             // Get the list of existing locks and unlock them.
                foreach ( var essPermission in await application.GetPermissionsAsync(cancellationToken: TestContext.Current.CancellationToken) )
                    await essPermission.RemovePermissionsAsync(TestContext.Current.CancellationToken);

                // Assert that the (refreshed) list of existing locks is empty.
                Assert.Empty(await application.GetPermissionsAsync(cancellationToken: TestContext.Current.CancellationToken));   
            }
        }

        [Fact(DisplayName = "CleanServerTests - 08 - Essbase_AfterConnection_CanRemoveGroups"), Priority(08)]
        public async Task Essbase_AfterConnection_CanRemoveGroups()
        {
            // Get a service admin connection.
            var connection = GetEssConnection();

            // Get an unconnected server.
            var server = GetEssServer(connection);

            // Ask the server whether it is in Identity Cloud mode, where it does not manage its users and groups.
            var securityMode = await server.GetSecurityModeAsync(TestContext.Current.CancellationToken);

            // Assert that a server in Identity Cloud mode refuses to list its groups, and to delete one it can look up.
            if (securityMode is EssSecurityMode.IdentityCloud)
            {
                await AssertUserManagementRefusedAsync(() => server.GetGroupsAsync(TestContext.Current.CancellationToken));

                var identityGroup = await server.GetGroupAsync(GetTestGroupName(securityMode), TestContext.Current.CancellationToken);

                await AssertUserManagementRefusedAsync(() => identityGroup.DeleteAsync(TestContext.Current.CancellationToken));
                return;
            }

            // If the connection uses an access-token, throw a not supported exception.
            if (connection is { AccessToken.Length: > 0 })
                throw new NotSupportedException("EssSharp tests do not support the deletion of all cloud user groups ");

            // Get the list of existing applications.
            foreach ( var group in await server.GetGroupsAsync(TestContext.Current.CancellationToken) )
            {
                try
                {
                    // Attempt to delete the group...
                    await group.DeleteAsync(TestContext.Current.CancellationToken);
                }
                catch ( Exception e )
                {
                    // Unless the group only partially exists, which can and does happen with persistent containers, throw.
                    if ( e.Message?.EndsWith("Group does not exist.", StringComparison.OrdinalIgnoreCase) is not true )
                        throw;

                    try
                    {
                        // Attempt to recreate the group and then delete it as a workaround.
                        await group.Server.CreateGroupAsync(name: group.Name, role: group.Role, cancellationToken: TestContext.Current.CancellationToken);
                        await group.DeleteAsync(TestContext.Current.CancellationToken);
                    }
                    catch
                    {
                        // Throw the original exception.
                        throw e;
                    }
                }
            }

            // Assert that the (refreshed) list of existing locks is empty.
            Assert.Empty(await server.GetGroupsAsync(TestContext.Current.CancellationToken));
        }
    }
}
