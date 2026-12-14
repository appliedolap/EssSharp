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
    [CollectionDefinition(nameof(ScriptOperationTests), DisableParallelization = true), CollectionPriority(17)]
    public class ScriptOperationTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// What a script can ask of Essbase beyond getting, saving and deleting it: getting its details again, having its content checked,
    /// uploading its content and, for a calc script, giving users and groups permissions on it and being renamed or copied by the
    /// server, which keeps its content, and its permissions when it renames it. The tests work on a copy of Sample.Basic
    /// in an application they create themselves, under a name no other test uses, with users and a group of their own for the
    /// permissions, and delete all of them at the end (and at the start, should a failed run have left them), so no script, cube or user
    /// the server holds is changed.
    /// </summary>
    [Collection(nameof(ScriptOperationTests)), Trait("type", "execute")]
    public class ScriptOperationTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public ScriptOperationTests( ITestOutputHelper output ) : base(output) { }

        private const string ApplicationName = @"esssharp_scr_a";
        private const string CopyName        = @"BasicCopy";
        private const string Password        = @"Passw0rd!2026";

        private static readonly string[] Users  = { @"esssharp_scr_updater", @"esssharp_scr_reader", @"esssharp_scr_manager" };
        private static readonly string[] Groups = { @"esssharp_scr_team", @"esssharp_scr_guests", @"esssharp_scr_owners" };

        [Fact(DisplayName = @"ScriptOperationTests - 01 - Essbase_Script_CanBeValidated_AsItIsInMemory_OrAsItIsSaved"), Priority(01)]
        public async Task Essbase_Script_CanBeValidated_AsItIsInMemory_OrAsItIsSaved()
        {
            var server = GetEssServer();

            try
            {
                var cube = await CreateCopyOfSampleBasicAsync(server);

                // A calc script that the cube can run is accepted, and nothing is stored by checking it.
                var calc = cube.CreateScript<IEssCalcScript>(@"scr_valid", "FIX (\"Jan\")\n CALC DIM(\"Measures\");\nENDFIX", saveToCube: false);

                await calc.ValidateAsync(TestContext.Current.CancellationToken);

                Assert.False(await calc.ExistsAsync(TestContext.Current.CancellationToken));

                // The server refuses what it cannot parse, and a member the cube does not have, and says why.
                calc.Content = @"CALC ALLL;";

                var syntax = await Assert.ThrowsAsync<Exception>(() => calc.ValidateAsync(TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to validate Calc script ""scr_valid"".", syntax.Message);
                Assert.Contains(@"Invalid Calc Script syntax", syntax.Message);

                calc.Content = "FIX (\"Nowhere\")\n CALC ALL;\nENDFIX";

                var member = await Assert.ThrowsAsync<Exception>(() => calc.ValidateAsync(TestContext.Current.CancellationToken));

                Assert.Contains(@"Nowhere", member.Message);

                // Content that is empty is refused, and content of only whitespace or a comment is accepted.
                calc.Content = string.Empty;

                Assert.Contains(@"null or empty", (await Assert.ThrowsAsync<Exception>(() => calc.ValidateAsync(TestContext.Current.CancellationToken))).Message);

                calc.Content = @"   ";
                await calc.ValidateAsync(TestContext.Current.CancellationToken);

                calc.Content = @"/* only a comment */";
                await calc.ValidateAsync(TestContext.Current.CancellationToken);

                // An MDX script is checked too, against the cube it names.
                var mdx = cube.CreateScript<IEssMdxScript>(@"scr_query", $"SELECT {{}} ON 0 FROM [{ApplicationName}.{CopyName}]", saveToCube: false);

                await mdx.ValidateAsync(TestContext.Current.CancellationToken);

                mdx.Content = @"SELECT FROM WHERE ;";

                Assert.Contains(@"Syntax error", (await Assert.ThrowsAsync<Exception>(() => mdx.ValidateAsync(TestContext.Current.CancellationToken))).Message);

                // A Report script is accepted, and a MaxL script is refused as an operation the server does not support.
                var report = cube.CreateScript<IEssReportScript>(@"scr_report", @"{ SUPALL }", saveToCube: false);
                var maxl   = cube.CreateScript<IEssMaxlScript>(@"scr_maxl", @"display application all;", saveToCube: false);

                await report.ValidateAsync(TestContext.Current.CancellationToken);

                Assert.Contains(@"not supported", (await Assert.ThrowsAsync<Exception>(() => maxl.ValidateAsync(TestContext.Current.CancellationToken))).Message);

                // A cube whose outline is empty has nothing to check a script against.
                var placeholder = await cube.Application.GetCubeAsync(@"Placeholder", TestContext.Current.CancellationToken);
                var empty       = placeholder.CreateScript<IEssCalcScript>(@"scr_empty", @"CALC ALL;", saveToCube: false);

                Assert.Contains(@"Database Outline Is Empty", (await Assert.ThrowsAsync<Exception>(() => empty.ValidateAsync(TestContext.Current.CancellationToken))).Message);

                // A Report script is refused for the same reason, though it is accepted where there is an outline.
                var emptyReport = placeholder.CreateScript<IEssReportScript>(@"scr_empty_report", @"{ SUPALL }", saveToCube: false);

                Assert.Contains(@"Database Outline Is Empty", (await Assert.ThrowsAsync<Exception>(() => emptyReport.ValidateAsync(TestContext.Current.CancellationToken))).Message);

                // The saved script is checked as it was saved, and the content in memory is not sent.
                var saved = await cube.CreateScriptAsync<IEssCalcScript>(@"scr_saved", @"CALC ALL;", cancellationToken: TestContext.Current.CancellationToken);

                await saved.ValidateSavedAsync(TestContext.Current.CancellationToken);

                saved.Content = @"CALC ALLL;";
                await saved.SaveAsync(TestContext.Current.CancellationToken);

                saved.Content = @"CALC ALL;";

                var stored = await Assert.ThrowsAsync<Exception>(() => saved.ValidateSavedAsync(TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to validate the saved Calc script ""scr_saved"".", stored.Message);
                Assert.Contains(@"Invalid Calc Script syntax", stored.Message);

                // It matches the name with regard to case, as getting a script does not, and it checks a calc script only.
                saved.Name = @"SCR_SAVED";

                Assert.Contains(@"not found", (await Assert.ThrowsAsync<Exception>(() => saved.ValidateSavedAsync(TestContext.Current.CancellationToken))).Message);

                saved.Name = @"scr_missing";

                Assert.Contains(@"does not exist", (await Assert.ThrowsAsync<Exception>(() => saved.ValidateSavedAsync(TestContext.Current.CancellationToken))).Message);

                var savedMdx = await cube.CreateScriptAsync<IEssMdxScript>(@"scr_query", $"SELECT {{}} ON 0 FROM [{ApplicationName}.{CopyName}]", cancellationToken: TestContext.Current.CancellationToken);

                Assert.Contains(@"not supported", (await Assert.ThrowsAsync<Exception>(() => savedMdx.ValidateSavedAsync(TestContext.Current.CancellationToken))).Message);

                var savedReport = await cube.CreateScriptAsync<IEssReportScript>(@"scr_report", @"{ SUPALL }", cancellationToken: TestContext.Current.CancellationToken);
                var savedMaxl   = await cube.CreateScriptAsync<IEssMaxlScript>(@"scr_maxl", @"display application all;", cancellationToken: TestContext.Current.CancellationToken);

                Assert.Contains(@"not supported", (await Assert.ThrowsAsync<Exception>(() => savedReport.ValidateSavedAsync(TestContext.Current.CancellationToken))).Message);
                Assert.Contains(@"not supported", (await Assert.ThrowsAsync<Exception>(() => savedMaxl.ValidateSavedAsync(TestContext.Current.CancellationToken))).Message);
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"ScriptOperationTests - 02 - Essbase_Script_CanBeRefreshed_WithoutLosingTheContentChangedInMemory"), Priority(02)]
        public async Task Essbase_Script_CanBeRefreshed_WithoutLosingTheContentChangedInMemory()
        {
            var server = GetEssServer();

            try
            {
                var cube = await CreateCopyOfSampleBasicAsync(server);

                var script = await cube.CreateScriptAsync<IEssCalcScript>(@"scr_refresh", @"CALC ALL;", cancellationToken: TestContext.Current.CancellationToken);
                var other  = await cube.GetScriptAsync<IEssCalcScript>(@"scr_refresh", cancellationToken: TestContext.Current.CancellationToken);
                var size   = script.Size;

                // Another handle on the script changes it on the server.
                other.Content = "FIX (\"Jan\")\n CALC DIM(\"Measures\");\nENDFIX\n/* longer */";
                await other.SaveAsync(TestContext.Current.CancellationToken);

                Assert.Equal(size, script.Size);

                // This one gets the size the server holds now, and keeps the content that was changed in it.
                script.Content = @"changed here, and not saved";

                Assert.Same(script, await script.RefreshAsync(TestContext.Current.CancellationToken));

                Assert.NotEqual(size, script.Size);
                Assert.Equal(other.Size, script.Size);
                Assert.Equal(@"changed here, and not saved", script.Content);

                // The server matches the name without regard to case, and answers the one it holds.
                script.Name = @"SCR_REFRESH";

                await script.RefreshAsync(TestContext.Current.CancellationToken);

                Assert.Equal(@"scr_refresh", script.Name);

                // The other types are got by their own.
                var mdx    = await cube.CreateScriptAsync<IEssMdxScript>(@"scr_query", $"SELECT {{}} ON 0 FROM [{ApplicationName}.{CopyName}]", cancellationToken: TestContext.Current.CancellationToken);
                var report = await cube.CreateScriptAsync<IEssReportScript>(@"scr_report", @"{ SUPALL }", cancellationToken: TestContext.Current.CancellationToken);
                var maxl   = await cube.CreateScriptAsync<IEssMaxlScript>(@"scr_maxl", @"display application all;", cancellationToken: TestContext.Current.CancellationToken);

                foreach ( var typed in new IEssScript[] { mdx, report, maxl } )
                    Assert.Same(typed, await typed.RefreshAsync(TestContext.Current.CancellationToken));

                // A script that is gone is refused, and keeps what it had.
                await other.DeleteAsync(TestContext.Current.CancellationToken);

                var gone = await Assert.ThrowsAsync<Exception>(() => script.RefreshAsync(TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to refresh Calc script ""scr_refresh"".", gone.Message);
                Assert.Contains(@"does not exist", gone.Message);
                Assert.Equal(@"changed here, and not saved", script.Content);
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"ScriptOperationTests - 03 - Essbase_Script_CanHaveItsContentUploaded_ToANewScript_OrToOneThatIsLocked"), Priority(03)]
        public async Task Essbase_Script_CanHaveItsContentUploaded_ToANewScript_OrToOneThatIsLocked()
        {
            var server = GetEssServer();

            try
            {
                var cube    = await CreateCopyOfSampleBasicAsync(server);
                var content = "/* héllo ✓ */\r\nCALC ALL;\r\n";

                // The server saves a new script, whichever the type, and the text comes back as it was sent: as UTF-8, and with its line endings.
                var script = cube.CreateScript<IEssCalcScript>(@"scr_upload", @"unsaved", saveToCube: false);

                await script.UploadContentAsync(content, TestContext.Current.CancellationToken);

                Assert.Equal(content, script.Content);
                Assert.True(script.Size > 0);
                Assert.True(await script.ExistsAsync(TestContext.Current.CancellationToken));
                Assert.Equal(content, (await cube.GetScriptAsync<IEssCalcScript>(@"scr_upload", getContent: true, TestContext.Current.CancellationToken)).Content);

                var mdx    = cube.CreateScript<IEssMdxScript>(@"scr_query", @"unsaved", saveToCube: false);
                var report = cube.CreateScript<IEssReportScript>(@"scr_report", @"unsaved", saveToCube: false);
                var maxl   = cube.CreateScript<IEssMaxlScript>(@"scr_maxl", @"unsaved", saveToCube: false);

                await mdx.UploadContentAsync($"SELECT {{}} ON 0 FROM [{ApplicationName}.{CopyName}]", TestContext.Current.CancellationToken);
                await report.UploadContentAsync(@"{ SUPALL }", TestContext.Current.CancellationToken);
                await maxl.UploadContentAsync(@"display application all;", TestContext.Current.CancellationToken);

                Assert.Equal(@"display application all;", (await cube.GetScriptAsync<IEssMaxlScript>(@"scr_maxl", getContent: true, TestContext.Current.CancellationToken)).Content);
                Assert.Equal(@"{ SUPALL }",               (await cube.GetScriptAsync<IEssReportScript>(@"scr_report", getContent: true, TestContext.Current.CancellationToken)).Content);

                // Whichever the type, a script that exists is not given content unless the user has it locked, and it is left as it was.
                foreach ( var typed in new IEssScript[] { mdx, report, maxl } )
                    Assert.Contains(@"is not locked", (await Assert.ThrowsAsync<Exception>(() => typed.UploadContentAsync(@"replaced", TestContext.Current.CancellationToken))).Message);

                Assert.Equal(@"display application all;", (await cube.GetScriptAsync<IEssMaxlScript>(@"scr_maxl", getContent: true, TestContext.Current.CancellationToken)).Content);

                // The server does not check what it is given, and an empty text is a script.
                var empty = cube.CreateScript<IEssCalcScript>(@"scr_nothing", @"unsaved", saveToCube: false);

                await empty.UploadContentAsync(string.Empty, TestContext.Current.CancellationToken);

                Assert.Equal(string.Empty, empty.Content);
                Assert.Equal(0, empty.Size);

                // A script that exists is not given content unless the user has it locked, and the script is left as it was.
                var refused = await Assert.ThrowsAsync<Exception>(() => script.UploadContentAsync(@"CALC DIM(""Year"");", TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to upload content to Calc script ""scr_upload"".", refused.Message);
                Assert.Contains(@"is not locked", refused.Message);
                Assert.Equal(content, script.Content);
                Assert.Equal(content, (await cube.GetScriptAsync<IEssCalcScript>(@"scr_upload", getContent: true, TestContext.Current.CancellationToken)).Content);

                await cube.CreateLockObjectAsync(new EssLockOptions(@"scr_upload", EssLockedFileType.CALCSCRIPT), TestContext.Current.CancellationToken);

                await script.UploadContentAsync(@"CALC DIM(""Year"");", TestContext.Current.CancellationToken);

                Assert.Equal(@"CALC DIM(""Year"");", script.Content);
                Assert.Equal(@"CALC DIM(""Year"");", (await cube.GetScriptAsync<IEssCalcScript>(@"scr_upload", getContent: true, TestContext.Current.CancellationToken)).Content);

                // The content of a script that is locked is not checked either: the server saves what it is given, invalid Calc included.
                await cube.CreateLockObjectAsync(new EssLockOptions(@"scr_upload", EssLockedFileType.CALCSCRIPT), TestContext.Current.CancellationToken);

                await script.UploadContentAsync(@"CALC ALLL; FIX ((", TestContext.Current.CancellationToken);

                Assert.Equal(@"CALC ALLL; FIX ((", (await cube.GetScriptAsync<IEssCalcScript>(@"scr_upload", getContent: true, TestContext.Current.CancellationToken)).Content);

                // The server released the lock with the upload, so the next one is refused as the first was.
                var again = await Assert.ThrowsAsync<Exception>(() => script.UploadContentAsync(@"CALC ALL;", TestContext.Current.CancellationToken));

                Assert.Contains(@"is not locked", again.Message);
                Assert.Equal(@"CALC ALLL; FIX ((", script.Content);

                // The text is not a null, and nothing is sent for one.
                await Assert.ThrowsAsync<ArgumentNullException>(() => script.UploadContentAsync(null, TestContext.Current.CancellationToken));
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"ScriptOperationTests - 04 - Essbase_CalcScript_CanGiveUsersAndGroupsPermissions_AndTakeThemBack"), Priority(04)]
        public async Task Essbase_CalcScript_CanGiveUsersAndGroupsPermissions_AndTakeThemBack()
        {
            var server = GetEssServer();

            Assert.SkipWhen(!await server.SupportsAsync(EssFeature.UserGroupManagement, TestContext.Current.CancellationToken), @"The server does not manage its own users and groups, so there are none to give permissions.");

            try
            {
                await DeletePrincipalsIfPresentAsync(server);

                var cube        = await CreateCopyOfSampleBasicAsync(server);
                var application = cube.Application;

                // A user who may update the cube, one who may only read it, one who manages it, and a group that may update it.
                foreach ( var (id, role) in new[] { (Users[0], EssApplicationRole.db_update), (Users[1], EssApplicationRole.db_access), (Users[2], EssApplicationRole.db_manager) } )
                {
                    await server.CreateUserAsync(new EssUserCreationOptions(id, Password, EssServerRole.User), TestContext.Current.CancellationToken);
                    await application.CreatePermissionsAsync(id, role, cancellationToken: TestContext.Current.CancellationToken);
                }

                // The same of groups: one that may update the cube, one that may only read it, and one that manages it.
                foreach ( var (name, role) in new[] { (Groups[0], EssApplicationRole.db_update), (Groups[1], EssApplicationRole.db_access), (Groups[2], EssApplicationRole.db_manager) } )
                {
                    await server.CreateGroupAsync(name, EssServerRole.User, cancellationToken: TestContext.Current.CancellationToken);
                    await application.CreatePermissionsAsync(name, role, isGroup: true, cancellationToken: TestContext.Current.CancellationToken);
                }

                var script = await cube.CreateScriptAsync<IEssCalcScript>(@"scr_permit", @"CALC ALL;", cancellationToken: TestContext.Current.CancellationToken);

                Assert.Empty(await script.GetPermissionsAsync(TestContext.Current.CancellationToken));

                // The user is given a permission, and the server stores one once however often it is given.
                var permission = await script.CreatePermissionAsync(Users[0], cancellationToken: TestContext.Current.CancellationToken);

                Assert.Equal(Users[0],               permission.Name);
                Assert.Equal(EssPermissionType.User, permission.PermissionType);
                Assert.Same(script,                  permission.Script);

                await script.CreatePermissionAsync(Users[0], cancellationToken: TestContext.Current.CancellationToken);

                var group = await script.CreatePermissionAsync(Groups[0], isGroup: true, TestContext.Current.CancellationToken);

                Assert.Equal(EssPermissionType.Group, group.PermissionType);

                var listed = await script.GetPermissionsAsync(TestContext.Current.CancellationToken);

                Assert.Equal(new[] { (Users[0], EssPermissionType.User), (Groups[0], EssPermissionType.Group) }, listed.Select(item => (item.Name, item.PermissionType)).OrderBy(item => item.PermissionType));

                // A user or group that may only read the cube is refused.
                var insufficient = await Assert.ThrowsAsync<Exception>(() => script.CreatePermissionAsync(Users[1], cancellationToken: TestContext.Current.CancellationToken));

                Assert.StartsWith($@"Unable to give user {Users[1]} a permission on calc script ""scr_permit"".", insufficient.Message);
                Assert.Contains(@"insufficient privilege", insufficient.Message);

                insufficient = await Assert.ThrowsAsync<Exception>(() => script.CreatePermissionAsync(Groups[1], isGroup: true, TestContext.Current.CancellationToken));

                Assert.StartsWith($@"Unable to give group {Groups[1]} a permission on calc script ""scr_permit"".", insufficient.Message);
                Assert.Contains(@"insufficient privilege", insufficient.Message);

                // One that manages it is answered, with nothing stored.
                Assert.Equal(Users[2], (await script.CreatePermissionAsync(Users[2], cancellationToken: TestContext.Current.CancellationToken)).Name);

                var owners = await script.CreatePermissionAsync(Groups[2], isGroup: true, TestContext.Current.CancellationToken);

                Assert.Equal(Groups[2], owners.Name);
                Assert.Equal(EssPermissionType.Group, owners.PermissionType);
                Assert.Equal(2, (await script.GetPermissionsAsync(TestContext.Current.CancellationToken)).Count);

                // The server looks an ID up as the kind it is given, so a user or group it does not have, and one it has as the other kind, are refused.
                Assert.Contains($@"User 'esssharp_scr_nobody' does not exist",    (await Assert.ThrowsAsync<Exception>(() => script.CreatePermissionAsync(@"esssharp_scr_nobody", cancellationToken: TestContext.Current.CancellationToken))).Message);
                Assert.Contains($@"User '{Groups[0]}' does not exist",            (await Assert.ThrowsAsync<Exception>(() => script.CreatePermissionAsync(Groups[0], cancellationToken: TestContext.Current.CancellationToken))).Message);
                Assert.Contains($@"Group 'esssharp_scr_nobody' does not exist",   (await Assert.ThrowsAsync<Exception>(() => script.CreatePermissionAsync(@"esssharp_scr_nobody", isGroup: true, TestContext.Current.CancellationToken))).Message);
                Assert.Contains($@"Group '{Users[0]}' does not exist",            (await Assert.ThrowsAsync<Exception>(() => script.CreatePermissionAsync(Users[0], isGroup: true, TestContext.Current.CancellationToken))).Message);

                // A permission is taken back by its kind, and the server answers the same when there is none.
                await group.RemoveAsync(TestContext.Current.CancellationToken);

                Assert.Equal(new[] { Users[0] }, (await script.GetPermissionsAsync(TestContext.Current.CancellationToken)).Select(item => item.Name));

                await group.RemoveAsync(TestContext.Current.CancellationToken);
                await permission.RemoveAsync(TestContext.Current.CancellationToken);

                Assert.Empty(await script.GetPermissionsAsync(TestContext.Current.CancellationToken));

                // The permissions go with the script.
                await script.CreatePermissionAsync(Users[0], cancellationToken: TestContext.Current.CancellationToken);
                await script.DeleteAsync(TestContext.Current.CancellationToken);

                var recreated = await cube.CreateScriptAsync<IEssCalcScript>(@"scr_permit", @"CALC ALL;", cancellationToken: TestContext.Current.CancellationToken);

                Assert.Empty(await recreated.GetPermissionsAsync(TestContext.Current.CancellationToken));

                // The permissions of a script that is not there are refused.
                await recreated.DeleteAsync(TestContext.Current.CancellationToken);

                Assert.Contains(@"does not exist", (await Assert.ThrowsAsync<Exception>(() => recreated.GetPermissionsAsync(TestContext.Current.CancellationToken))).Message);
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
                await DeletePrincipalsIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"ScriptOperationTests - 05 - Essbase_CalcScript_CanBeRenamedByTheServer_WhichKeepsItsContentAndPermissions"), Priority(05)]
        public async Task Essbase_CalcScript_CanBeRenamedByTheServer_WhichKeepsItsContentAndPermissions()
        {
            var server      = GetEssServer();
            var permissions = await server.SupportsAsync(EssFeature.UserGroupManagement, TestContext.Current.CancellationToken);

            try
            {
                await DeletePrincipalsIfPresentAsync(server);

                var cube = await CreateCopyOfSampleBasicAsync(server);

                async Task<List<string>> NamesAsync<T>() where T : class, IEssScript =>
                    (await cube.GetScriptsAsync<T>(getContent: false, TestContext.Current.CancellationToken)).Select(item => item.Name).ToList();

                // A user and a group that may update the cube, for the permissions that a script keeps when it is renamed.
                if ( permissions )
                {
                    await server.CreateUserAsync(new EssUserCreationOptions(Users[0], Password, EssServerRole.User), TestContext.Current.CancellationToken);
                    await cube.Application.CreatePermissionsAsync(Users[0], EssApplicationRole.db_update, cancellationToken: TestContext.Current.CancellationToken);

                    await server.CreateGroupAsync(Groups[0], EssServerRole.User, cancellationToken: TestContext.Current.CancellationToken);
                    await cube.Application.CreatePermissionsAsync(Groups[0], EssApplicationRole.db_update, isGroup: true, cancellationToken: TestContext.Current.CancellationToken);
                }

                async Task AssertPermissionsKeptAsync( IEssCalcScript script )
                {
                    if ( permissions )
                        Assert.Equal(new[] { Groups[0], Users[0] }, (await script.GetPermissionsAsync(TestContext.Current.CancellationToken)).Select(item => item.Name).OrderBy(name => name));
                }

                var created = await cube.CreateScriptAsync<IEssCalcScript>(@"scr_old", @"CALC ALL;", cancellationToken: TestContext.Current.CancellationToken);

                if ( permissions )
                {
                    await created.CreatePermissionAsync(Users[0], cancellationToken: TestContext.Current.CancellationToken);
                    await created.CreatePermissionAsync(Groups[0], isGroup: true, TestContext.Current.CancellationToken);
                }

                // A script got without its content has none to save, so the server renames it as it holds it, with its content and permissions.
                var listed = await cube.GetScriptAsync<IEssCalcScript>(@"scr_old", getContent: false, TestContext.Current.CancellationToken);

                await listed.RenameAsync(@"scr_new", TestContext.Current.CancellationToken);

                Assert.Equal(@"scr_new", listed.Name);
                Assert.Contains(@"scr_new", await NamesAsync<IEssCalcScript>());
                Assert.DoesNotContain(@"scr_old", await NamesAsync<IEssCalcScript>());
                Assert.Equal(@"CALC ALL;", (await cube.GetScriptAsync<IEssCalcScript>(@"scr_new", getContent: true, TestContext.Current.CancellationToken)).Content);

                await AssertPermissionsKeptAsync(listed);

                // A script with content in memory is saved first, so the content that was changed is the content of the renamed script.
                var loaded = await cube.GetScriptAsync<IEssCalcScript>(@"scr_new", getContent: true, TestContext.Current.CancellationToken);

                loaded.Content = @"CALC DIM(""Year"");";

                await loaded.RenameAsync(@"scr_newer", TestContext.Current.CancellationToken);

                Assert.Equal(@"scr_newer", loaded.Name);
                Assert.Equal(@"CALC DIM(""Year"");", loaded.Content);
                Assert.Contains(@"scr_newer", await NamesAsync<IEssCalcScript>());
                Assert.DoesNotContain(@"scr_new", await NamesAsync<IEssCalcScript>());
                Assert.Equal(@"CALC DIM(""Year"");", (await cube.GetScriptAsync<IEssCalcScript>(@"scr_newer", getContent: true, TestContext.Current.CancellationToken)).Content);

                await AssertPermissionsKeptAsync(loaded);

                // A script the cube does not have yet is saved, and then renamed, so the cube has it under the new name only.
                var fresh = cube.CreateScript<IEssCalcScript>(@"scr_fresh", @"CALC ALL;", saveToCube: false);

                await fresh.RenameAsync(@"scr_fresher", TestContext.Current.CancellationToken);

                Assert.Equal(@"scr_fresher", fresh.Name);
                Assert.Contains(@"scr_fresher", await NamesAsync<IEssCalcScript>());
                Assert.DoesNotContain(@"scr_fresh", await NamesAsync<IEssCalcScript>());

                // The server matches the name of the script it is asked to rename without regard to case.
                var shouting = await cube.GetScriptAsync<IEssCalcScript>(@"scr_fresher", getContent: false, TestContext.Current.CancellationToken);

                shouting.Name = @"SCR_FRESHER";

                await shouting.RenameAsync(@"scr_quiet", TestContext.Current.CancellationToken);

                Assert.Equal(@"scr_quiet", shouting.Name);
                Assert.Contains(@"scr_quiet", await NamesAsync<IEssCalcScript>());
                Assert.DoesNotContain(@"scr_fresher", await NamesAsync<IEssCalcScript>());

                // A script is not renamed onto one that exists, which is left as it was, and nothing of the script that was refused is changed.
                await cube.CreateScriptAsync<IEssCalcScript>(@"scr_other", @"CALC DIM(""Market"");", cancellationToken: TestContext.Current.CancellationToken);

                var refused = await Assert.ThrowsAsync<Exception>(() => loaded.RenameAsync(@"scr_other", TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to rename Calc script ""scr_newer"" to ""scr_other"".", refused.Message);
                Assert.Contains(@"already exists", refused.Message);
                Assert.Equal(@"scr_newer", loaded.Name);
                Assert.Equal(@"CALC DIM(""Market"");", (await cube.GetScriptAsync<IEssCalcScript>(@"scr_other", getContent: true, TestContext.Current.CancellationToken)).Content);

                // The extension of a calc script is not taken off a new name, as it is off the name of a script that is created, and the server refuses it.
                refused = await Assert.ThrowsAsync<Exception>(() => loaded.RenameAsync(@"scr_newer.csc", TestContext.Current.CancellationToken));

                Assert.Contains(@"invalid special character", refused.Message);
                Assert.Equal(@"scr_newer", loaded.Name);

                // A script that is not there is refused.
                var gone = await cube.GetScriptAsync<IEssCalcScript>(@"scr_quiet", getContent: false, TestContext.Current.CancellationToken);

                await gone.DeleteAsync(TestContext.Current.CancellationToken);

                refused = await Assert.ThrowsAsync<Exception>(() => gone.RenameAsync(@"scr_gone", TestContext.Current.CancellationToken));

                Assert.Contains(@"does not exist", refused.Message);
                Assert.Equal(@"scr_quiet", gone.Name);

                // A script that is locked is refused, though the signed-on user locked it, and is renamed once it is not.
                var other = await cube.GetScriptAsync<IEssCalcScript>(@"scr_other", getContent: false, TestContext.Current.CancellationToken);
                var locked = await cube.CreateLockObjectAsync(new EssLockOptions(@"scr_other", EssLockedFileType.CALCSCRIPT), TestContext.Current.CancellationToken);

                try
                {
                    refused = await Assert.ThrowsAsync<Exception>(() => other.RenameAsync(@"scr_other_two", TestContext.Current.CancellationToken));

                    Assert.Contains(@"is locked by user", refused.Message);
                    Assert.Equal(@"scr_other", other.Name);
                }
                finally
                {
                    await locked.UnlockAsync(TestContext.Current.CancellationToken);
                }

                await other.RenameAsync(@"scr_other_two", TestContext.Current.CancellationToken);

                Assert.Contains(@"scr_other_two", await NamesAsync<IEssCalcScript>());
                Assert.DoesNotContain(@"scr_other", await NamesAsync<IEssCalcScript>());

                // A script whose content is as the server gave it is not saved again, so a change made to the script since is not replaced.
                var stale  = await cube.GetScriptAsync<IEssCalcScript>(@"scr_other_two", getContent: true, TestContext.Current.CancellationToken);
                var editor = await cube.GetScriptAsync<IEssCalcScript>(@"scr_other_two", getContent: true, TestContext.Current.CancellationToken);

                editor.Content = @"CALC DIM(""Scenario"");";

                await editor.SaveAsync(TestContext.Current.CancellationToken);
                await stale.RenameAsync(@"scr_other_three", TestContext.Current.CancellationToken);

                Assert.Equal(@"CALC DIM(""Market"");", stale.Content);
                Assert.Equal(@"CALC DIM(""Scenario"");", (await cube.GetScriptAsync<IEssCalcScript>(@"scr_other_three", getContent: true, TestContext.Current.CancellationToken)).Content);

                // The server renames calc scripts only, so a script of another type is saved under the new name and the old one deleted, as it was.
                var mdx = await cube.CreateScriptAsync<IEssMdxScript>(@"scr_query", $"SELECT {{}} ON 0 FROM [{ApplicationName}.{CopyName}]", cancellationToken: TestContext.Current.CancellationToken);

                await mdx.RenameAsync(@"scr_query_two", TestContext.Current.CancellationToken);

                Assert.Equal(@"scr_query_two", mdx.Name);
                Assert.Contains(@"scr_query_two", await NamesAsync<IEssMdxScript>());
                Assert.DoesNotContain(@"scr_query", await NamesAsync<IEssMdxScript>());
                Assert.Equal($"SELECT {{}} ON 0 FROM [{ApplicationName}.{CopyName}]", (await cube.GetScriptAsync<IEssMdxScript>(@"scr_query_two", getContent: true, TestContext.Current.CancellationToken)).Content);

                // A script got without its content is renamed with the content the server holds.
                var withoutContent = await cube.GetScriptAsync<IEssMdxScript>(@"scr_query_two", cancellationToken: TestContext.Current.CancellationToken);

                await withoutContent.RenameAsync(@"scr_query_three", TestContext.Current.CancellationToken);

                Assert.DoesNotContain(@"scr_query_two", await NamesAsync<IEssMdxScript>());
                Assert.Equal($"SELECT {{}} ON 0 FROM [{ApplicationName}.{CopyName}]", (await cube.GetScriptAsync<IEssMdxScript>(@"scr_query_three", getContent: true, TestContext.Current.CancellationToken)).Content);

                // The server saves a script over one of the same name without refusing, so a new name that the cube has already is refused by the
                // library, which leaves both scripts as they were.
                var neighbour = await cube.CreateScriptAsync<IEssMdxScript>(@"scr_query_other", $"SELECT {{}} ON 1 FROM [{ApplicationName}.{CopyName}]", cancellationToken: TestContext.Current.CancellationToken);

                var occupied = await Assert.ThrowsAsync<Exception>(() => neighbour.RenameAsync(@"scr_query_three", TestContext.Current.CancellationToken));

                Assert.Contains(@"already has a script", occupied.Message);
                Assert.Equal(@"scr_query_other", neighbour.Name);
                Assert.Equal($"SELECT {{}} ON 1 FROM [{ApplicationName}.{CopyName}]", (await cube.GetScriptAsync<IEssMdxScript>(@"scr_query_other", getContent: true, TestContext.Current.CancellationToken)).Content);
                Assert.Equal($"SELECT {{}} ON 0 FROM [{ApplicationName}.{CopyName}]", (await cube.GetScriptAsync<IEssMdxScript>(@"scr_query_three", getContent: true, TestContext.Current.CancellationToken)).Content);
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
                await DeletePrincipalsIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"ScriptOperationTests - 06 - Essbase_CalcScript_CanBeCopiedByTheServer_WhichKeepsTheContentAndNotThePermissions"), Priority(06)]
        public async Task Essbase_CalcScript_CanBeCopiedByTheServer_WhichKeepsTheContentAndNotThePermissions()
        {
            var server      = GetEssServer();
            var permissions = await server.SupportsAsync(EssFeature.UserGroupManagement, TestContext.Current.CancellationToken);

            try
            {
                await DeletePrincipalsIfPresentAsync(server);

                var cube = await CreateCopyOfSampleBasicAsync(server);

                async Task<List<string>> NamesAsync<T>() where T : class, IEssScript =>
                    (await cube.GetScriptsAsync<T>(getContent: false, TestContext.Current.CancellationToken)).Select(item => item.Name).ToList();

                async Task<string> ContentAsync<T>( string name ) where T : class, IEssScript =>
                    (await cube.GetScriptAsync<T>(name, getContent: true, TestContext.Current.CancellationToken)).Content;

                // A user and a group that may update the cube, for the permissions that a copy does not take.
                if ( permissions )
                {
                    await server.CreateUserAsync(new EssUserCreationOptions(Users[0], Password, EssServerRole.User), TestContext.Current.CancellationToken);
                    await cube.Application.CreatePermissionsAsync(Users[0], EssApplicationRole.db_update, cancellationToken: TestContext.Current.CancellationToken);

                    await server.CreateGroupAsync(Groups[0], EssServerRole.User, cancellationToken: TestContext.Current.CancellationToken);
                    await cube.Application.CreatePermissionsAsync(Groups[0], EssApplicationRole.db_update, isGroup: true, cancellationToken: TestContext.Current.CancellationToken);
                }

                // The content has characters that are not ASCII, and is long, for the server to copy as it holds it.
                var content = string.Join("\n", Enumerable.Range(0, 2000).Select(line => $"/* line {line} héllo ✓ */ SET MSGLEVEL ERROR;")) + "\nCALC ALL;";
                var origin  = await cube.CreateScriptAsync<IEssCalcScript>(@"scr_origin", content, cancellationToken: TestContext.Current.CancellationToken);

                if ( permissions )
                {
                    await origin.CreatePermissionAsync(Users[0], cancellationToken: TestContext.Current.CancellationToken);
                    await origin.CreatePermissionAsync(Groups[0], isGroup: true, TestContext.Current.CancellationToken);
                }

                // A script got without its content is copied by the server, with its content and none of its permissions.
                var listed = await cube.GetScriptAsync<IEssCalcScript>(@"scr_origin", getContent: false, TestContext.Current.CancellationToken);
                var copy   = await listed.CopyAsync<IEssCalcScript>(@"scr_copy", TestContext.Current.CancellationToken);

                Assert.Equal(@"scr_copy",   copy.Name);
                Assert.Equal(@"scr_origin", listed.Name);
                Assert.Null(copy.Content);
                Assert.True(copy.Size > 0);
                Assert.Contains(@"scr_copy",   await NamesAsync<IEssCalcScript>());
                Assert.Contains(@"scr_origin", await NamesAsync<IEssCalcScript>());
                Assert.Equal(content, await ContentAsync<IEssCalcScript>(@"scr_copy"));
                Assert.Equal(content, await ContentAsync<IEssCalcScript>(@"scr_origin"));

                if ( permissions )
                {
                    Assert.Empty(await copy.GetPermissionsAsync(TestContext.Current.CancellationToken));
                    Assert.Equal(new[] { Groups[0], Users[0] }, (await origin.GetPermissionsAsync(TestContext.Current.CancellationToken)).Select(item => item.Name).OrderBy(name => name));
                }

                // The server matches the name of the script it is asked to copy without regard to case.
                var shouting = await cube.GetScriptAsync<IEssCalcScript>(@"scr_origin", getContent: false, TestContext.Current.CancellationToken);

                shouting.Name = @"SCR_ORIGIN";

                Assert.Equal(@"scr_copy_two", (await shouting.CopyAsync<IEssCalcScript>(@"scr_copy_two", TestContext.Current.CancellationToken)).Name);
                Assert.Equal(content, await ContentAsync<IEssCalcScript>(@"scr_copy_two"));

                // A script whose content was changed in memory is copied with the content in memory, and the script is left as it was.
                var loaded = await cube.GetScriptAsync<IEssCalcScript>(@"scr_origin", getContent: true, TestContext.Current.CancellationToken);

                loaded.Content = @"CALC DIM(""Year"");";

                var edited = await loaded.CopyAsync<IEssCalcScript>(@"scr_edited", TestContext.Current.CancellationToken);

                Assert.Equal(@"CALC DIM(""Year"");", edited.Content);
                Assert.Equal(@"CALC DIM(""Year"");", await ContentAsync<IEssCalcScript>(@"scr_edited"));
                Assert.Equal(content,                await ContentAsync<IEssCalcScript>(@"scr_origin"));

                // A copy onto a script that exists is refused, whatever the case, and the script is left as it was, whether the server copies or
                // the script is saved from memory.
                foreach ( var (source, name) in new[] { (listed, @"scr_edited"), (listed, @"SCR_EDITED"), (loaded, @"scr_copy"), (loaded, @"SCR_COPY") } )
                {
                    var refused = await Assert.ThrowsAsync<Exception>(() => source.CopyAsync<IEssCalcScript>(name, TestContext.Current.CancellationToken));

                    Assert.StartsWith($@"Unable to copy Calc script ""scr_origin"" to ""{name}"".", refused.Message);
                    Assert.Matches(@"already (exists|has a script)", refused.Message);
                }

                Assert.Equal(@"CALC DIM(""Year"");", await ContentAsync<IEssCalcScript>(@"scr_edited"));
                Assert.Equal(content,                await ContentAsync<IEssCalcScript>(@"scr_copy"));

                // The server refuses a name with a dot, as in the extension of a calc script, which is not taken off a new name, or a space.
                var invalid = await Assert.ThrowsAsync<Exception>(() => listed.CopyAsync<IEssCalcScript>(@"scr_copy.csc", TestContext.Current.CancellationToken));

                Assert.Contains(@"invalid special character", invalid.Message);

                invalid = await Assert.ThrowsAsync<Exception>(() => listed.CopyAsync<IEssCalcScript>(@"scr copy", TestContext.Current.CancellationToken));

                Assert.Contains(@"space character", invalid.Message);

                // A script that is not there is refused, and nothing is created.
                var gone = await cube.GetScriptAsync<IEssCalcScript>(@"scr_copy_two", getContent: false, TestContext.Current.CancellationToken);

                await gone.DeleteAsync(TestContext.Current.CancellationToken);

                var missing = await Assert.ThrowsAsync<Exception>(() => gone.CopyAsync<IEssCalcScript>(@"scr_gone", TestContext.Current.CancellationToken));

                Assert.Contains(@"does not exist", missing.Message);
                Assert.DoesNotContain(@"scr_gone", await NamesAsync<IEssCalcScript>());

                // A script that is locked is copied, unlike a rename, which the server refuses.
                var locked = await cube.CreateLockObjectAsync(new EssLockOptions(@"scr_origin", EssLockedFileType.CALCSCRIPT), TestContext.Current.CancellationToken);

                try
                {
                    await listed.CopyAsync<IEssCalcScript>(@"scr_copy_locked", TestContext.Current.CancellationToken);

                    Assert.Equal(content, await ContentAsync<IEssCalcScript>(@"scr_copy_locked"));
                }
                finally
                {
                    await locked.UnlockAsync(TestContext.Current.CancellationToken);
                }

                // The server copies calc scripts only, so a script of another type is saved under the new name, and the original is kept.
                var mdx = await cube.CreateScriptAsync<IEssMdxScript>(@"scr_query", $"SELECT {{}} ON 0 FROM [{ApplicationName}.{CopyName}]", cancellationToken: TestContext.Current.CancellationToken);

                await mdx.CopyAsync<IEssMdxScript>(@"scr_query_copy", TestContext.Current.CancellationToken);

                Assert.Equal(@"scr_query", mdx.Name);
                Assert.Contains(@"scr_query",      await NamesAsync<IEssMdxScript>());
                Assert.Contains(@"scr_query_copy", await NamesAsync<IEssMdxScript>());
                Assert.Equal($"SELECT {{}} ON 0 FROM [{ApplicationName}.{CopyName}]", await ContentAsync<IEssMdxScript>(@"scr_query_copy"));

                // A script got without its content is copied with the content the server holds.
                var withoutContent = await cube.GetScriptAsync<IEssMdxScript>(@"scr_query", cancellationToken: TestContext.Current.CancellationToken);

                await withoutContent.CopyAsync<IEssMdxScript>(@"scr_query_copy_two", TestContext.Current.CancellationToken);

                Assert.Equal($"SELECT {{}} ON 0 FROM [{ApplicationName}.{CopyName}]", await ContentAsync<IEssMdxScript>(@"scr_query_copy_two"));

                // The server saves a script over one of the same name without refusing, so a name that the cube has already is refused by the
                // library, which leaves both scripts as they were.
                var neighbour = await cube.CreateScriptAsync<IEssMdxScript>(@"scr_query_other", $"SELECT {{}} ON 1 FROM [{ApplicationName}.{CopyName}]", cancellationToken: TestContext.Current.CancellationToken);

                var occupied = await Assert.ThrowsAsync<Exception>(() => mdx.CopyAsync<IEssMdxScript>(@"scr_query_other", TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to copy MDX script ""scr_query"" to ""scr_query_other"".", occupied.Message);
                Assert.Contains(@"already has a script", occupied.Message);
                Assert.Equal($"SELECT {{}} ON 1 FROM [{ApplicationName}.{CopyName}]", await ContentAsync<IEssMdxScript>(@"scr_query_other"));
                Assert.Equal($"SELECT {{}} ON 0 FROM [{ApplicationName}.{CopyName}]", await ContentAsync<IEssMdxScript>(@"scr_query"));
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
                await DeletePrincipalsIfPresentAsync(server);
            }
        }

        #region Helpers

        /// <summary>
        /// Copies Sample.Basic into a new application, which is deleted first if a failed run left it, and returns the copy. The
        /// application's own cube, Placeholder, has an empty outline. Sample.Basic is only read.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task<IEssCube> CreateCopyOfSampleBasicAsync( IEssServer server )
        {
            await DeleteApplicationIfPresentAsync(server);

            var application = await server.CreateApplicationAsync(ApplicationName, @"Placeholder", cancellationToken: TestContext.Current.CancellationToken);
            var sample      = await server.GetApplicationAsync(@"Sample", TestContext.Current.CancellationToken).GetCubeAsync(@"Basic", TestContext.Current.CancellationToken);

            await sample.CopyAsync(CopyName, ApplicationName, TestContext.Current.CancellationToken);

            return await application.GetCubeAsync(CopyName, TestContext.Current.CancellationToken);
        }

        private static async Task DeleteApplicationIfPresentAsync( IEssServer server )
        {
            var existing = (await server.GetApplicationsAsync(TestContext.Current.CancellationToken)).FirstOrDefault(candidate => candidate.Name == ApplicationName);

            if ( existing != null )
                await existing.DeleteAsync(TestContext.Current.CancellationToken);
        }

        /// <summary>
        /// Deletes the users and the group the permissions test creates, if the server has them, which it does when a failed run left them.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task DeletePrincipalsIfPresentAsync( IEssServer server )
        {
            if ( !await server.SupportsAsync(EssFeature.UserGroupManagement, TestContext.Current.CancellationToken) )
                return;

            // Each is looked for by its own name, as the server answers a filter that is not a pattern with the one it names, so a
            // user or group of another name that the server cannot read is of no concern here.
            foreach ( var id in Users )
                foreach ( var user in await server.GetUsersAsync(id, cancellationToken: TestContext.Current.CancellationToken) )
                    await user.DeleteAsync(TestContext.Current.CancellationToken);

            foreach ( var name in Groups )
                foreach ( var group in await server.GetGroupsAsync(name, cancellationToken: TestContext.Current.CancellationToken) )
                    await group.DeleteAsync(TestContext.Current.CancellationToken);
        }

        #endregion
    }
}
