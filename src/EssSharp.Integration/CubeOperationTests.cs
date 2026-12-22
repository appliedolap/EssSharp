using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Integration.Setup;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// Tests collection definition with <see cref="CollectionPriorityAttribute" /> for <see cref="TestCollectionOrderer" />
    /// </summary>
    [CollectionDefinition(nameof(CubeOperationTests), DisableParallelization = true), CollectionPriority(16)]
    public class CubeOperationTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// The sandbox dimension, the drill-through definitions, the audit trail, the logs and the lookups of a server, an application
    /// and a cube against Essbase. Each test works on a copy of Sample.Basic in an application it creates itself, under a name no
    /// other test uses, and deletes the application at the end (and at the start, should a failed run have left it).
    /// </summary>
    [Collection(nameof(CubeOperationTests)), Trait("type", "execute")]
    public class CubeOperationTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public CubeOperationTests( ITestOutputHelper output ) : base(output) { }

        private const string ApplicationName = @"esssharp_c12_it";
        private const string CopyName        = @"BasicCopy";

        #region Sandbox

        [Fact(DisplayName = @"CubeOperationTests - 01 - Essbase_Sandbox_CanBeCreated_Extended_AndDeleted"), Priority(01)]
        public async Task Essbase_Sandbox_CanBeCreated_Extended_AndDeleted()
        {
            var server = GetEssServer();
            var token  = TestContext.Current.CancellationToken;

            try
            {
                var cube = await CreateCopyOfSampleBasicAsync(server);

                Assert.Equal(0, (await cube.GetSandboxAsync(token)).Total);

                // Members can only be added to, or deleted with, a sandbox that exists.
                var missing = await Assert.ThrowsAsync<Exception>(() => cube.AddSandboxMembersAsync(2, token));

                Assert.StartsWith($@"Unable to add sandbox members to cube ""{CopyName}"".", missing.Message);

                await Assert.ThrowsAsync<Exception>(() => cube.DeleteSandboxAsync(token));

                await cube.CreateSandboxAsync(3, token);

                var created = await cube.GetSandboxAsync(token);

                Assert.Equal((3, 3, 0), (created.Total, created.Available, created.Assigned));
                Assert.Contains((await cube.GetDimensionsAsync(token)), dimension => dimension.Name == @"Sandbox");

                await Assert.ThrowsAsync<Exception>(() => cube.CreateSandboxAsync(3, token));

                await cube.AddSandboxMembersAsync(2, token);

                Assert.Equal(5, (await cube.GetSandboxAsync(token)).Total);

                await cube.DeleteSandboxAsync(token);

                Assert.Equal(0, (await cube.GetSandboxAsync(token)).Total);
                Assert.DoesNotContain((await cube.GetDimensionsAsync(token)), dimension => dimension.Name == @"Sandbox");

                // The server chooses the size that is not given.
                await cube.CreateSandboxAsync(cancellationToken: token);

                Assert.Equal(100, (await cube.GetSandboxAsync(token)).Total);
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
            }
        }

        #endregion

        #region Drill-through definitions

        [Fact(DisplayName = @"CubeOperationTests - 02 - Essbase_DrillthroughReport_CanBeCreated_AndUpdated"), Priority(02)]
        public async Task Essbase_DrillthroughReport_CanBeCreated_AndUpdated()
        {
            var server = GetEssServer();
            var token  = TestContext.Current.CancellationToken;

            try
            {
                var cube = await CreateCopyOfSampleBasicAsync(server);

                var report = await cube.CreateDrillthroughReportAsync(new EssDrillthroughDetails()
                {
                    Name             = @"c12_url",
                    Type             = @"url",
                    Url              = @"http://example.com/first",
                    DrillableRegions = new List<string>() { @"""Sales""" }
                }, token);

                Assert.Equal(@"c12_url", report.Name);
                Assert.Equal(@"http://example.com/first", report.Details.Url);

                // What was read, changed and put back keeps what was not changed.
                var details = report.Details;

                details.Url = @"http://example.com/second";

                await report.UpdateAsync(details, token);

                var read = await cube.GetDrillthroughReportAsync(@"c12_url", true, token);

                Assert.Equal(@"http://example.com/second", read.Details.Url);
                Assert.Equal(details.DrillableRegions, read.Details.DrillableRegions);

                var duplicate = await Assert.ThrowsAsync<Exception>(() => cube.CreateDrillthroughReportAsync(details, token));

                Assert.Contains(@"already exists", duplicate.Message);

                // A report on a data source, as the copy of the cube has one, can be saved again under another name, with its mappings.
                var sample     = await cube.GetDrillthroughReportAsync(@"drillthrough_samplebasic", true, token);
                var definition = sample.Details;
                var columns    = definition.Columns.ToList();

                definition.Name              = @"c12_datasource";
                definition.UseTempTables     = true;
                definition.ColumnMappings    = new() { [columns[0]] = new() { Dimension = @"Market", Type = @"DIMENSION" } };
                definition.ParameterMappings = new() { [@"market"] = new() { Dimension = @"Market", Generation = @"Region", Type = @"generation", GenerationNumber = 2 } };

                var copy = await cube.CreateDrillthroughReportAsync(definition, token);

                await copy.GetDetailsAsync(token);

                Assert.Equal(sample.Details.DataSourceName, copy.Details.DataSourceName);
                Assert.Equal(columns, copy.Details.Columns);
                Assert.True(copy.Details.UseTempTables);
                Assert.Equal(@"DIMENSION", copy.Details.ColumnMappings[columns[0]].Type);
                Assert.Equal(@"GENERATION", copy.Details.ParameterMappings[@"market"].Type);
                Assert.Equal(2, copy.Details.ParameterMappings[@"market"].GenerationNumber);

                // An update replaces the definition, so a mapping that it leaves out is gone.
                var replacement = copy.Details;

                replacement.ParameterMappings = null;

                await copy.UpdateAsync(replacement, token);
                await copy.GetDetailsAsync(token);

                Assert.Empty(copy.Details.ParameterMappings);
                Assert.Single(copy.Details.ColumnMappings);

                await copy.DeleteAsync(token);

                var gone = await Assert.ThrowsAsync<Exception>(() => copy.UpdateAsync(replacement, token));

                Assert.Contains(@"is not present", gone.Message);
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
            }
        }

        #endregion

        #region Audit trail

        // Only a trail without records is tested: the test server ends the application's process when data is sent to a cube
        // whose application has the AUDITTRAIL DATA setting, so no record can be made on it.
        [Fact(DisplayName = @"CubeOperationTests - 03 - Essbase_AuditTrail_WithoutRecords_CanBeReadAndPurged"), Priority(03)]
        public async Task Essbase_AuditTrail_WithoutRecords_CanBeReadAndPurged()
        {
            var server = GetEssServer();
            var token  = TestContext.Current.CancellationToken;

            try
            {
                var cube = await CreateCopyOfSampleBasicAsync(server);

                foreach ( var fetchCount in new long?[] { null, 5 } )
                {
                    var csv = await cube.GetAuditDataAsync(fetchCount, token);

                    Assert.StartsWith(@"Number of Dimensions,Operation Type,User,Time,Members,", csv);
                    Assert.Single(csv.Split('\n', StringSplitOptions.RemoveEmptyEntries));
                }

                await cube.PurgeAuditDataAsync(DateTimeOffset.UtcNow, token);
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
            }
        }

        #endregion

        #region Logs and links

        // The server's own logs are not tested: the test server does not serve them, and answers HTTP 404.
        [Fact(DisplayName = @"CubeOperationTests - 04 - Essbase_ApplicationLogsAndLinks_CanBeRead"), Priority(04)]
        public async Task Essbase_ApplicationLogsAndLinks_CanBeRead()
        {
            var server = GetEssServer();
            var token  = TestContext.Current.CancellationToken;

            const string groupName = @"esssharp_c12_it_group";

            try
            {
                var cube = await CreateCopyOfSampleBasicAsync(server);

                Assert.Equal(new[] { @"all", @"latest" }, (await cube.Application.GetLogLinksAsync(token)).Select(link => link.Rel));

                using ( var archive = await cube.Application.DownloadLogFilesAsync(token) )
                {
                    var signature = new byte[2];

                    archive.ReadExactly(signature);

                    Assert.Equal(new[] { (byte)'P', (byte)'K' }, signature);
                }

                Assert.Equal(new[] { @"blocks", @"objects" }, (await cube.GetLockLinksAsync(token)).Select(link => link.Rel).OrderBy(rel => rel));
                Assert.Contains((await server.GetPreferenceLinksAsync(token)), link => link.Rel == @"grid");

                await server.DeleteGroupsAsync(new[] { groupName }, token);

                var group = await server.CreateGroupAsync(groupName, EssServerRole.User, cancellationToken: token);

                Assert.Equal(2, (await group.GetMemberLinksAsync(token)).Count);
            }
            finally
            {
                // What cleans up does not take the token of the test, so that a cancelled run cleans up too.
                await server.DeleteGroupsAsync(new[] { groupName }, CancellationToken.None);
                await DeleteApplicationIfPresentAsync(server);
            }
        }

        #endregion

        #region Permissions

        [Fact(DisplayName = @"CubeOperationTests - 05 - Essbase_Permissions_CanBeImported"), Priority(05)]
        public async Task Essbase_Permissions_CanBeImported()
        {
            var server = GetEssServer();
            var token  = TestContext.Current.CancellationToken;

            const string userId    = @"esssharp_c12_it_user";
            const string groupName = @"esssharp_c12_it_group";

            try
            {
                var cube = await CreateCopyOfSampleBasicAsync(server);

                await server.DeleteUsersAsync(new[] { userId }, token);
                await server.DeleteGroupsAsync(new[] { groupName }, token);
                await server.CreateUserAsync(new EssUserCreationOptions(userId, @"Passw0rd!2026", EssServerRole.User), token);
                await server.CreateGroupAsync(groupName, EssServerRole.User, cancellationToken: token);

                var csv = $"{userId},db_update\n{groupName},db_access,TRUE\n{groupName},db_access\n{GetEssConnection().Username},db_access\n{userId}\n";

                var results = await cube.Application.ImportPermissionsAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)), token);

                Assert.Equal(5, results.Count);
                Assert.Equal(new[] { userId, groupName }.OrderBy(id => id), results.Where(result => result.Succeeded).Select(result => result.Id).OrderBy(id => id));

                // A group that is not marked as one is read as a user, and the connected user cannot change their own role.
                Assert.Contains(results, result => !result.Succeeded && result.Id == groupName);
                Assert.Contains(results, result => !result.Succeeded && result.Message.StartsWith(@"User [", StringComparison.Ordinal));

                // A line with too few values is named by its number.
                Assert.Contains(results, result => !result.Succeeded && result.Id == @"5");

                var permissions = await cube.Application.GetPermissionsAsync(cancellationToken: token);

                Assert.Contains(permissions, permission => permission.Name == userId && permission.Role == EssApplicationRole.db_update);
                Assert.Contains(permissions, permission => permission.Name == groupName && permission.Role == EssApplicationRole.db_access);
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
                await server.DeleteUsersAsync(new[] { userId }, CancellationToken.None);
                await server.DeleteGroupsAsync(new[] { groupName }, CancellationToken.None);
            }
        }

        #endregion

        #region Outline and workbooks

        [Fact(DisplayName = @"CubeOperationTests - 06 - Essbase_DescendantsCountAndWorkbookFormat_CanBeRead"), Priority(06)]
        public async Task Essbase_DescendantsCountAndWorkbookFormat_CanBeRead()
        {
            var server = GetEssServer();
            var token  = TestContext.Current.CancellationToken;

            try
            {
                var cube = await CreateCopyOfSampleBasicAsync(server);

                Assert.Equal(24, await (await cube.GetMemberAsync(@"Market", cancellationToken: token)).GetDescendantsCountAsync(token));
                Assert.Equal(5,  await (await cube.GetMemberAsync(@"East", cancellationToken: token)).GetDescendantsCountAsync(token));
                Assert.Equal(0,  await (await cube.GetMemberAsync(@"New York", cancellationToken: token)).GetDescendantsCountAsync(token));

                // Only a cube on Autonomous Database has a pivot dimension.
                var refused = await Assert.ThrowsAsync<Exception>(() => cube.GetPivotDimensionAsync(token));

                Assert.IsType<WebException>(refused.InnerException);

                // An example workbook that the server comes with, which is only read.
                var workbook = await server.GetFileAsync(@"/gallery/Applications/Demo Samples/Block Storage/Sample_Basic.xlsx", token);
                var format   = await workbook.GetWorkbookDataFormatAsync(token);

                Assert.Equal(@"structured", format.DataFormat);
                Assert.Equal(@"Sample", format.ApplicationName);
                Assert.Equal(@"Basic", format.CubeName);
                Assert.Empty(format.SheetNames);
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
            }
        }

        #endregion

        #region Server

        // The server's configuration is not tested: the test server does not serve it, and answers HTTP 404. A purge of job
        // records applies to the whole server, so it is not tested either.
        [Fact(DisplayName = @"CubeOperationTests - 07 - Essbase_DatabaseSizesAndRoles_CanBeRead"), Priority(07)]
        public async Task Essbase_DatabaseSizesAndRoles_CanBeRead()
        {
            var server = GetEssServer();
            var token  = TestContext.Current.CancellationToken;

            try
            {
                await CreateCopyOfSampleBasicAsync(server);

                Assert.Contains(await server.GetDatabaseSizesAsync(token), size => size.ApplicationName == ApplicationName && size.CubeName == CopyName && size.IndexSize > 0);

                var roles = await server.GetRolesAsync(cancellationToken: token);

                Assert.Contains(@"User", roles.Single(set => set.Type == EssRoleType.Server).Roles);
                Assert.Contains(@"Database Manager", roles.Single(set => set.Type == EssRoleType.Application).Roles);
                Assert.Equal(EssRoleType.Application, Assert.Single(await server.GetRolesAsync(EssRoleType.Application, token)).Type);
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"CubeOperationTests - 08 - Essbase_APasswordAndJobStatistics_CanBeChangedAndRead"), Priority(08)]
        public async Task Essbase_APasswordAndJobStatistics_CanBeChangedAndRead()
        {
            var server = GetEssServer();
            var token  = TestContext.Current.CancellationToken;

            const string userId   = @"esssharp_c12_it_user";
            const string password = @"Passw0rd!2026";
            const string changed  = @"Passw0rd!2027";

            IEssServer Connect( string with ) => GetEssServer(new IntegrationTestSettingsConnection() { Server = GetEssConnection().Server, Username = userId, Password = with, Role = EssServerRole.User });

            try
            {
                await server.DeleteUsersAsync(new[] { userId }, token);
                await server.CreateUserAsync(new EssUserCreationOptions(userId, password, EssServerRole.User), token);

                var user = Connect(password);

                await Assert.ThrowsAsync<Exception>(() => user.ChangePasswordAsync(@"not the password", changed, token));
                await Assert.ThrowsAsync<Exception>(() => user.ChangePasswordAsync(password, @"short", token));

                await user.ChangePasswordAsync(password, changed, token);

                // The same connection goes on with the new password, and only the new one signs in.
                var statistics = await user.GetJobStatisticsAsync(userId, token);

                Assert.Equal(0, statistics.Succeeded + statistics.Failed + statistics.Warnings + statistics.Running);
                Assert.Equal(userId, (await Connect(changed).SignInAsync(cancellationToken: token)).UserId, ignoreCase: true);
                await Assert.ThrowsAsync<Exception>(() => Connect(password).SignInAsync(cancellationToken: token));

                // Another user's statistics are refused to a user who is not an administrator, and given to one.
                await Assert.ThrowsAsync<Exception>(() => user.GetJobStatisticsAsync(GetEssConnection().Username, token));
                Assert.Equal(0, (await server.GetJobStatisticsAsync(userId, token)).Running);
            }
            finally
            {
                await server.DeleteUsersAsync(new[] { userId }, CancellationToken.None);
            }
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Creates the application of these tests, with a copy of Sample.Basic in it, and returns the copy.
        /// </summary>
        private static async Task<IEssCube> CreateCopyOfSampleBasicAsync( IEssServer server )
        {
            var token = TestContext.Current.CancellationToken;

            await DeleteApplicationIfPresentAsync(server);

            var application = await server.CreateApplicationAsync(ApplicationName, @"Placeholder", cancellationToken: token);
            var sample      = await (await server.GetApplicationAsync(@"Sample", token)).GetCubeAsync(@"Basic", token);

            await sample.CopyAsync(CopyName, ApplicationName, token);

            return await application.GetCubeAsync(CopyName, token);
        }

        /// <summary>
        /// Deletes the application of these tests, if there is one. It cleans up also after a cancelled run.
        /// </summary>
        private static async Task DeleteApplicationIfPresentAsync( IEssServer server )
        {
            var token = CancellationToken.None;

            if ( (await server.GetApplicationsAsync(token)).FirstOrDefault(application => string.Equals(application.Name, ApplicationName, StringComparison.OrdinalIgnoreCase)) is { } existing )
                await existing.DeleteAsync(token);
        }

        #endregion
    }
}
