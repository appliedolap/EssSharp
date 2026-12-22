using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using EssSharp.Integration.Setup;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// Tests collection definition with <see cref="CollectionPriorityAttribute" /> for <see cref="TestCollectionOrderer" />
    /// </summary>
    [CollectionDefinition(nameof(ApplicationOperationTests), DisableParallelization = true), CollectionPriority(21)]
    public class ApplicationOperationTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// Shadow copies, promotion, encryption, the provisioning report, the names and tree of the applications, and the functions, currency
    /// settings and report scripts of a cube. The tests work on applications they create themselves, under names no other test uses, and
    /// delete them at the end (and at the start, should a failed run have left them). Sample.Basic is only read, and no setting of the
    /// server is changed.
    /// </summary>
    [Collection(nameof(ApplicationOperationTests)), Trait("type", "execute")]
    public class ApplicationOperationTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public ApplicationOperationTests( ITestOutputHelper output ) : base(output) { }

        private const string ApplicationName = @"esssharp_c16_a";
        private const string ShadowName      = @"esssharp_c16_s";
        private const string AsoName         = @"esssharp_c16_o";
        private const string CurrencyName    = @"esssharp_c16_c";
        private const string CurrencyZip     = @"esssharp_c16_currency.zip";
        private const string CubeName        = @"BasicCopy";

        [Fact(DisplayName = @"ApplicationOperationTests - 01 - Essbase_ShadowCopy_CanBeHidden_ChangedAndPromoted_AndAForcedDeletionLeavesTheOriginalReadOnly"), Priority(01)]
        public async Task Essbase_ShadowCopy_CanBeHidden_ChangedAndPromoted_AndAForcedDeletionLeavesTheOriginalReadOnly()
        {
            var server = GetEssServer();
            var token  = TestContext.Current.CancellationToken;

            try
            {
                var cube        = await CreateCopyOfSampleBasicAsync(server);
                var application = cube.Application;

                var shadow = await application.CreateShadowCopyAsync(ShadowName, hidden: true, cancellationToken: token);

                // A hidden copy is named only by the names that include hidden applications.
                Assert.Equal(ShadowName, shadow.Name);
                Assert.Contains(ShadowName, await server.GetApplicationNamesAsync(EssApplicationVisibility.Hidden, token));
                Assert.Contains(ShadowName, await server.GetApplicationNamesAsync(cancellationToken: token));
                Assert.DoesNotContain(ShadowName, await server.GetApplicationNamesAsync(EssApplicationVisibility.Regular, token));
                Assert.Contains(ApplicationName, await server.GetApplicationNamesAsync(EssApplicationVisibility.Regular, token));
                Assert.DoesNotContain(await server.GetApplicationsAsync(token), candidate => candidate.Name == ShadowName);

                var tree = await server.GetApplicationTreeAsync(token);

                Assert.Contains(CubeName, Assert.Single(tree, item => item.Name == ApplicationName).Cubes);
                Assert.DoesNotContain(tree, item => item.Name == ShadowName);

                // The original is read-only while it has a copy.
                await Assert.ThrowsAsync<Exception>(() => cube.ClearDataFromCubeAsync(cancellationToken: token));

                var exists = await Assert.ThrowsAsync<Exception>(() => application.CreateShadowCopyAsync(ShadowName, cancellationToken: token));

                Assert.Contains(@"already exists", exists.Message);

                // What is changed in the copy is what the original has once the copy is promoted, and the original can be written again.
                await (await shadow.GetCubeAsync(CubeName, token)).AddMembersAsync(new[] { new EssMemberCreationOptions(@"Atlantis", @"Market") }, cancellationToken: token);

                await application.PromoteShadowCopyAsync(ShadowName, cancellationToken: token);

                Assert.DoesNotContain(ShadowName, await server.GetApplicationNamesAsync(cancellationToken: token));
                Assert.Equal(@"Atlantis", (await cube.GetMemberAsync(@"Atlantis", cancellationToken: token)).Name);
                await cube.ClearDataFromCubeAsync(cancellationToken: token);

                // Deleting a copy does not make the original writable again, and stopping and starting it does.
                var second = await application.CreateShadowCopyAsync(ShadowName, cancellationToken: token);

                Assert.Contains(await server.GetApplicationsAsync(token), candidate => candidate.Name == ShadowName);

                await second.ForceDeleteAsync(token);

                Assert.DoesNotContain(ShadowName, await server.GetApplicationNamesAsync(cancellationToken: token));
                await Assert.ThrowsAsync<Exception>(() => cube.ClearDataFromCubeAsync(cancellationToken: token));

                await application.StopAsync(token);
                await application.StartAsync(token);
                await cube.ClearDataFromCubeAsync(cancellationToken: token);

                var missing = await Assert.ThrowsAsync<Exception>(() => application.PromoteShadowCopyAsync(ShadowName, cancellationToken: token));

                Assert.StartsWith($@"Unable to promote ""{ShadowName}"" over application ""{ApplicationName}"".", missing.Message);
            }
            finally
            {
                await DeleteApplicationsAsync(server);
            }
        }

        [Fact(DisplayName = @"ApplicationOperationTests - 02 - Essbase_Application_CanReportItsEncryptionAndProvisioning"), Priority(02)]
        public async Task Essbase_Application_CanReportItsEncryptionAndProvisioning()
        {
            var server = GetEssServer();
            var token  = TestContext.Current.CancellationToken;

            try
            {
                var application = (await CreateCopyOfSampleBasicAsync(server)).Application;

                using ( var report = await application.ExportProvisioningReportAsync(token) )
                using ( var copy = new MemoryStream() )
                {
                    await report.CopyToAsync(copy, token);

                    // A workbook is a zip file.
                    Assert.Equal(new byte[] { (byte)'P', (byte)'K' }, copy.ToArray().Take(2));
                }

                Assert.NotNull(await server.GetSupportedFederatedPartitionTypesAsync(token));

                var encryption = await application.GetEncryptionAsync(token);

                Assert.Equal(0, encryption.Mode);

                // A server that can encrypt needs a key this test does not have.
                if ( encryption.AvailableTypes.Count > 0 )
                    return;

                var encrypt = await Assert.ThrowsAsync<Exception>(() => application.EncryptAsync(@"esssharp-vault", @"esssharp-key", token));
                var decrypt = await Assert.ThrowsAsync<Exception>(() => application.DecryptAsync(token));

                Assert.Contains(@"not supported", encrypt.Message);
                Assert.Contains(@"not supported", decrypt.Message);
            }
            finally
            {
                await DeleteApplicationsAsync(server);
            }
        }

        [Fact(DisplayName = @"ApplicationOperationTests - 03 - Essbase_Cube_CanListItsFunctions_SetItsCurrencySettings_AndRunAReportScript"), Priority(03)]
        public async Task Essbase_Cube_CanListItsFunctions_SetItsCurrencySettings_AndRunAReportScript()
        {
            var server = GetEssServer();
            var token  = TestContext.Current.CancellationToken;

            try
            {
                var cube = await CreateCopyOfSampleBasicAsync(server);

                var calculation = await cube.GetCalculationFunctionsAsync(token);
                var formula     = await cube.GetFormulaFunctionsAsync(token);
                var mdx         = await cube.GetMdxFunctionsAsync(token);

                Assert.Contains(calculation, function => function.Name == @"@ISMBR" && function.Group.Length > 0 && function.Syntax.Contains(@"@ISMBR") && function.Comment.Length > 0);
                Assert.Equal(calculation.Select(function => function.Name), formula.Select(function => function.Name));
                Assert.Contains(mdx, function => function.Name == @"Children" && function.Group.Length > 0 && function.Syntax.Contains(@"Children") && function.Comment.Length > 0);
                Assert.DoesNotContain(mdx, function => function.Name == @"@ISMBR");

                var settings = await cube.GetCurrencySettingsAsync(token);

                Assert.True(string.IsNullOrEmpty(settings.CurrencyDatabase));
                Assert.Equal(EssCurrencyConversionType.Division, settings.ConversionType);
                Assert.Equal(@"Year", settings.TimeMemberName);

                // A cube with no currency cube takes no conversion type member, and the empty cube of the application is not a currency cube.
                var member  = await Assert.ThrowsAsync<Exception>(() => cube.SetCurrencySettingsAsync(new EssCurrencySettings { ConversionTypeMemberName = @"Actual" }, token));
                var refused = await Assert.ThrowsAsync<Exception>(() => cube.SetCurrencySettingsAsync(new EssCurrencySettings { CurrencyDatabase = @"Placeholder" }, token));

                Assert.Contains(@"Currency Database Not Set", member.Message);
                Assert.StartsWith($@"Unable to set the currency settings of cube ""{CubeName}"".", refused.Message);

                // A name that is not ASCII comes back in the report's text as it is in the outline.
                await cube.AddMembersAsync(new[] { new EssMemberCreationOptions(@"Café", @"Market") }, cancellationToken: token);

                var script = await cube.CreateScriptAsync<IEssReportScript>(@"esssharp_rep", "<COLUMN (Year) <CHILDREN Year <ROW (Market) \"Café\" East !", cancellationToken: token);
                var text   = await script.GetReportTextAsync(cancellationToken: token);

                Assert.Contains(@"Qtr1", text);
                Assert.Contains(@"Café", text);
                Assert.Contains(@"East", text);

                // What is run is what is saved.
                script.Content = "<ROW (Market) West !";

                Assert.Equal(text, await script.GetReportTextAsync(lockForUpdate: true, token));

                script.Name = @"esssharp_missing";

                var missing = await Assert.ThrowsAsync<Exception>(() => script.GetReportTextAsync(cancellationToken: token));

                Assert.Contains(@"Unable to Open Report File", missing.Message);

                // An aggregate storage cube has the MDX functions for its formulas, and no currency settings.
                var aso = await (await server.CreateApplicationAsync(AsoName, @"Aso", new EssDatabaseCreationOptions(EssDatabaseType.ASO), token)).GetCubeAsync(@"Aso", token);

                Assert.Contains(await aso.GetFormulaFunctionsAsync(token), function => function.Name == @"Children");

                await Assert.ThrowsAsync<Exception>(() => aso.GetCurrencySettingsAsync(token));
            }
            finally
            {
                await DeleteApplicationsAsync(server);
            }
        }

        [Fact(DisplayName = @"ApplicationOperationTests - 04 - Essbase_Cube_CanBeGivenACurrencyCube"), Priority(04)]
        public async Task Essbase_Cube_CanBeGivenACurrencyCube()
        {
            var server = GetEssServer();
            var token  = TestContext.Current.CancellationToken;
            var user   = (await server.GetUserSessionAsync(includeToken: false, includeGroups: false, token)).UserId;
            var path   = $@"/users/{user}/{CurrencyZip}";

            try
            {
                await DeleteApplicationsAsync(server);

                // The gallery's currency sample holds a cube, Interntl, and the currency cube that goes with it, Xchgrate.
                var gallery = await server.GetFileAsync(@"/gallery/Technical/Currency Conversion/LCM_Sample_Currency.zip", token);

                await gallery.CopyAsync(path, overwrite: true, token);

                var options = new EssJobImportLcmOptions(applicationName: CurrencyName, cubeName: string.Empty, zipFileName: CurrencyZip) { TargetApplicationName = CurrencyName };

                await server.CreateJob(options).ExecuteAsync(token);

                var cube = await server.GetApplicationAsync(CurrencyName, token).GetCubeAsync(@"Interntl", token);

                await cube.SetCurrencySettingsAsync(new EssCurrencySettings { CurrencyDatabase = @"Xchgrate" }, token);
                await cube.SetCurrencySettingsAsync(new EssCurrencySettings { ConversionType = EssCurrencyConversionType.Multiplication }, token);

                var settings = await cube.GetCurrencySettingsAsync(token);

                Assert.Equal(@"Xchgrate", settings.CurrencyDatabase, ignoreCase: true);
                Assert.Equal(EssCurrencyConversionType.Multiplication, settings.ConversionType);

                // What is not given is left as it is, and an empty string does not take the currency cube away.
                await cube.SetCurrencySettingsAsync(new EssCurrencySettings { CurrencyDatabase = string.Empty, ConversionType = EssCurrencyConversionType.Division }, token);

                settings = await cube.GetCurrencySettingsAsync(token);

                Assert.Equal(@"Xchgrate", settings.CurrencyDatabase, ignoreCase: true);
                Assert.Equal(EssCurrencyConversionType.Division, settings.ConversionType);
            }
            finally
            {
                await DeleteApplicationsAsync(server);

                var home = await server.GetFolderAsync($@"/users/{user}", token);

                foreach ( var file in await home.GetFilesAsync(CurrencyZip, token) )
                    if ( string.Equals(file.Name, CurrencyZip, StringComparison.OrdinalIgnoreCase) )
                        await file.DeleteAsync(token);
            }
        }

        #region Private Methods

        /// <summary>
        /// Copies Sample.Basic into a new application, deleting first what a failed run left, and returns the copy. The application's own
        /// cube, Placeholder, has an empty outline. Sample.Basic is only read.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task<IEssCube> CreateCopyOfSampleBasicAsync( IEssServer server )
        {
            await DeleteApplicationsAsync(server);

            var application = await server.CreateApplicationAsync(ApplicationName, @"Placeholder", cancellationToken: TestContext.Current.CancellationToken);
            var sample      = await server.GetApplicationAsync(@"Sample", TestContext.Current.CancellationToken).GetCubeAsync(@"Basic", TestContext.Current.CancellationToken);

            await sample.CopyAsync(CubeName, ApplicationName, TestContext.Current.CancellationToken);

            return await application.GetCubeAsync(CubeName, TestContext.Current.CancellationToken);
        }

        /// <summary>
        /// Deletes the applications of these tests that the server has, the hidden ones too.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task DeleteApplicationsAsync( IEssServer server )
        {
            foreach ( var name in await server.GetApplicationNamesAsync() )
                if ( name == ApplicationName || name == ShadowName || name == AsoName || name == CurrencyName )
                    await (await server.GetApplicationAsync(name)).DeleteAsync();
        }

        #endregion
    }
}
