using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Integration.Setup;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// Tests collection definition with <see cref="CollectionPriorityAttribute" /> for <see cref="TestCollectionOrderer" />
    /// </summary>
    [CollectionDefinition(nameof(ConnectionTests), DisableParallelization = true), CollectionPriority(24)]
    public class ConnectionTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// What the connections and the datasources of the server and of an application do against Essbase: how they are made, tested, changed,
    /// given a wallet and deleted, which names and options the server refuses, which of their properties the server keeps, and what the
    /// queries that stream their records give. The tests make connections and datasources of their own, and an application of their own, and
    /// delete all of them at the end (and at the start, should a failed run have left them), so no connection or datasource that the server
    /// holds is changed. They only read the connection and the datasource of Sample.Basic's transactions, which the stack defines.
    /// </summary>
    [Collection(nameof(ConnectionTests)), Trait("type", "execute")]
    public class ConnectionTests : IntegrationTestBase
    {
        private readonly ITestOutputHelper _output;

        /// <summary />
        /// <param name="output" />
        public ConnectionTests( ITestOutputHelper output ) : base(output) => _output = output;

        private const string Prefix      = @"esssharp_cn_";
        private const string Application = Prefix + @"app";
        private const string FileName    = Prefix + @"file";
        private const string PaddedName  = Prefix + @"padded";
        private const string SpecialName = Prefix + @"sp a#b%c é";
        private const string EssbaseName = Prefix + @"essbase";
        private const string OnlyHere    = Prefix + @"onlyhere";
        private const string SampleBasic = @"connection_samplebasic";

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact(DisplayName = @"ConnectionTests - 01 - Essbase_Connections_AreMadeTestedChangedGivenAWalletAndDeleted_AndTheNamesAndOptionsTheServerRefusesAreRefused"), Priority(01)]
        public async Task Essbase_Connections_AreMadeTestedChangedGivenAWalletAndDeleted_AndTheNamesAndOptionsTheServerRefusesAreRefused()
        {
            var server = GetEssServer();
            var login  = GetEssConnection();

            await RunAsync(server, async () =>
            {
                var before = await ConnectionNamesAsync(server);

                // A connection is made of what the options say, and the server fills in what it decides: the pool sizes, and the subtype of a connection to files.
                var file = await server.CreateConnectionAsync(new EssDatasourceConnectionOptions(FileName, EssDatasourceConnectionType.FILE) { Path = "/shared", Description = "Files" }, Token);

                Assert.Equal(FileName, file.Name);
                Assert.Equal(EssType.DatasourceConnection, file.Type);
                Assert.Equal(EssDatasourceConnectionType.FILE, file.ConnectionType);
                Assert.Equal(EssDatasourceConnectionSubtype.FILE, file.ConnectionSubtype);
                Assert.Equal("/shared", file.Path);
                Assert.Equal("Files", file.Description);
                Assert.Equal(5, file.MinPoolSize);
                Assert.Equal(50, file.MaxPoolSize);

                // The server trims a name and keeps a space inside it, and the symbols that a path of a request escapes.
                var padded  = await server.CreateConnectionAsync(new EssDatasourceConnectionOptions($" {PaddedName} ", EssDatasourceConnectionType.FILE) { Path = "/gallery" }, Token);
                var special = await server.CreateConnectionAsync(new EssDatasourceConnectionOptions(SpecialName, EssDatasourceConnectionType.FILE) { Path = "/shared" }, Token);

                Assert.Equal(PaddedName, padded.Name);
                Assert.Equal(SpecialName, special.Name);
                Assert.Equal(before.Concat(new[] { FileName, PaddedName, SpecialName }).Order(StringComparer.Ordinal), await ConnectionNamesAsync(server));
                Assert.Equal("/shared", (await server.GetConnectionAsync(SpecialName, Token)).Path);

                // A connection to Essbase is made without being connected to, so one to a host that is not there is made, and is refused by a test.
                var essbase = await server.CreateConnectionAsync(EssbaseOptions(login, login.Password), Token);

                Assert.Equal(EssDatasourceConnectionType.ESSBASE, essbase.ConnectionType);
                Assert.Equal(EssDatasourceConnectionSubtype.ESSBASE, essbase.ConnectionSubtype);
                Assert.Equal(login.Username, essbase.User);
                Assert.Equal("localhost", essbase.Host);

                await essbase.TestConnectionAsync(Token);
                await server.TestConnectionAsync(EssbaseOptions(login, login.Password), cancellationToken: Token);

                var unreachable = new EssDatasourceConnectionOptions(Prefix + "nohost", EssDatasourceConnectionType.ESSBASE) { Host = "esssharp-no-such-host.invalid", Port = 1423, User = "admin", Password = "x" };
                var nohost      = await server.CreateConnectionAsync(unreachable, Token);

                await RefusedAsync("Cannot connect", () => server.TestConnectionAsync(unreachable, cancellationToken: Token));
                await RefusedRawAsync("Cannot connect", () => nohost.TestConnectionAsync(Token));

                // A test makes nothing, takes the name of a connection the server has unless it is told to refuse it, and refuses what a creation refuses.
                await server.TestConnectionAsync(new EssDatasourceConnectionOptions(Prefix + "tested", EssDatasourceConnectionType.FILE) { Path = "/shared" }, validateName: true, cancellationToken: Token);
                await server.TestConnectionAsync(new EssDatasourceConnectionOptions(FileName, EssDatasourceConnectionType.FILE) { Path = "/shared" }, validateName: false, cancellationToken: Token);
                await RefusedAsync("already exists", () => server.TestConnectionAsync(new EssDatasourceConnectionOptions(FileName, EssDatasourceConnectionType.FILE) { Path = "/shared" }, validateName: true, cancellationToken: Token));
                await RefusedAsync("does not exist", () => server.TestConnectionAsync(new EssDatasourceConnectionOptions(Prefix + "tested", EssDatasourceConnectionType.FILE) { Path = "/nowhere" }, cancellationToken: Token));
                await file.TestConnectionAsync(Token);

                Assert.DoesNotContain(Prefix + "tested", await ConnectionNamesAsync(server));

                // A name the server has a connection of already is refused, and so are one with a symbol it does not take, a file connection with no path,
                // and a connection to a database that cannot be reached. None of them makes a connection.
                await RefusedAsync("already exists", () => server.CreateConnectionAsync(new EssDatasourceConnectionOptions(FileName, EssDatasourceConnectionType.FILE) { Path = "/shared" }, Token));
                await RefusedAsync("invalid special character", () => server.CreateConnectionAsync(new EssDatasourceConnectionOptions(Prefix + "a.b", EssDatasourceConnectionType.FILE) { Path = "/shared" }, Token));
                await RefusedAsync("invalid special character", () => server.CreateConnectionAsync(new EssDatasourceConnectionOptions(Prefix + "a/b", EssDatasourceConnectionType.FILE) { Path = "/shared" }, Token));
                await RefusedAsync("Path is empty", () => server.CreateConnectionAsync(new EssDatasourceConnectionOptions(Prefix + "nopath", EssDatasourceConnectionType.FILE), Token));
                await RefusedAsync("Unable to create connection", () => server.CreateConnectionAsync(new EssDatasourceConnectionOptions(Prefix + "nodb", EssDatasourceConnectionType.DB, EssDatasourceConnectionSubtype.ORACLE)
                    { Host = "esssharp-no-such-host.invalid", Port = 1521, User = "scott", Password = "tiger", Sid = "ORCL" }, Token));
                await RefusedAsync("No connection exists", () => server.GetConnectionAsync(Prefix + "missing", Token));

                // The library refuses a name of nothing but spaces, which the server takes for the empty name and makes a connection by.
                await Assert.ThrowsAsync<ArgumentException>(() => server.CreateConnectionAsync(new EssDatasourceConnectionOptions("   ", EssDatasourceConnectionType.FILE) { Path = "/shared" }, Token));

                Assert.Equal(before.Concat(new[] { FileName, PaddedName, SpecialName, EssbaseName, Prefix + "nohost" }).Order(StringComparer.Ordinal), await ConnectionNamesAsync(server));

                // A change replaces the whole connection: what the options leave out is cleared. The server never renames a connection, so the library
                // refuses a change by another name before it asks the server.
                await file.UpdateAsync(new EssDatasourceConnectionOptions { Type = EssDatasourceConnectionType.FILE, Path = "/gallery" }, Token);

                Assert.Equal(FileName, file.Name);
                Assert.Equal("/gallery", file.Path);
                Assert.True(string.IsNullOrEmpty(file.Description));

                var reread = await server.GetConnectionAsync(FileName, Token);

                Assert.Equal("/gallery", reread.Path);
                Assert.True(string.IsNullOrEmpty(reread.Description));

                await file.UpdateAsync(new EssDatasourceConnectionOptions(FileName, EssDatasourceConnectionType.FILE) { Path = "/shared", Description = "Files again" }, Token);

                Assert.Equal(("/shared", "Files again"), (file.Path, file.Description));

                await Assert.ThrowsAsync<ArgumentException>(() => file.UpdateAsync(new EssDatasourceConnectionOptions(PaddedName, EssDatasourceConnectionType.FILE) { Path = "/shared" }, Token));
                await RefusedAsync("Path is empty", () => file.UpdateAsync(new EssDatasourceConnectionOptions { Type = EssDatasourceConnectionType.FILE }, Token));

                Assert.Equal(("/shared", "Files again"), (file.Path, file.Description));

                // A wallet is kept as it is given, without being read, and is kept by the name of the connection.
                var wallet = await file.UploadWalletAsync(new MemoryStream(new byte[] { 80, 75, 3, 4, 0, 255, 128, 7 }), Token);

                Assert.Equal($"/system/wallets/{FileName}", wallet);
                Assert.Equal(new[] { "wallet.zip" }, (await (await server.GetFolderAsync(wallet, Token)).GetFilesAsync(cancellationToken: Token)).Select(item => item.Name));

                // Nothing depends on a connection that was made here, and the server answers no connection for one it does not have.
                Assert.Empty(await file.GetDependentConnectionsAsync(Token));

                await padded.DeleteConnectionAsync(Token);

                Assert.Empty(await padded.GetDependentConnectionsAsync(Token));
                await RefusedRawAsync("No connection exists", () => padded.DeleteConnectionAsync(Token));
                await RefusedRawAsync("No connection exists", () => padded.TestConnectionAsync(Token));

                // A connection of the AI of the stack depends on the connection to its database.
                if ( before.Contains("ess_ai_database") && before.Contains("ess_ai_genai") )
                    Assert.Equal(new[] { "ess_ai_genai" }, (await (await server.GetConnectionAsync("ess_ai_database", Token)).GetDependentConnectionsAsync(Token)).Select(connection => connection.Name));

                await file.DeleteConnectionAsync(Token);
                await special.DeleteConnectionAsync(Token);
                await essbase.DeleteConnectionAsync(Token);
                await nohost.DeleteConnectionAsync(Token);

                Assert.Equal(before, await ConnectionNamesAsync(server));

                // The wallet went with its connection.
                Assert.DoesNotContain(FileName, (await (await server.GetFolderAsync("/system/wallets", Token)).GetFoldersAsync(cancellationToken: Token)).Select(folder => folder.Name));
            });
        }

        [Fact(DisplayName = @"ConnectionTests - 02 - Essbase_Datasources_OfFilesAndOfACube_AreMadeReadChangedAndDeleted_AndTheOptionsTheServerRefusesAreRefused"), Priority(02)]
        public async Task Essbase_Datasources_OfFilesAndOfACube_AreMadeReadChangedAndDeleted_AndTheOptionsTheServerRefusesAreRefused()
        {
            var server = GetEssServer();
            var login  = GetEssConnection();

            await RunAsync(server, async () =>
            {
                var before = await DatasourceNamesAsync(server);

                var files   = await server.CreateConnectionAsync(new EssDatasourceConnectionOptions(FileName, EssDatasourceConnectionType.FILE) { Path = "/shared" }, Token);
                var essbase = await server.CreateConnectionAsync(EssbaseOptions(login, login.Password), Token);

                // A datasource of delimited files keeps what it is given, and the server fills in what it decides: the index of a column is none, which is -1.
                var delimited = await server.CreateDatasourceAsync(new EssDatasourceOptions(Prefix + "delimited", FileName, EssDatasourceType.DELIMITEDFILE)
                {
                    Description = "Sales by state",
                    Delimiter   = ";",
                    HeaderRow   = 1,
                    StartRow    = 3,
                    EndRow      = 90,
                    Columns     = new List<EssDatasourceColumn>
                    {
                        new EssDatasourceColumn("STATE",  EssDatasourceColumnType.STRING),
                        new EssDatasourceColumn("AMOUNT", EssDatasourceColumnType.DOUBLE),
                        new EssDatasourceColumn("WHEN",   EssDatasourceColumnType.DATE, format: "yyyy-MM-dd")
                    }
                }, Token);

                Assert.Equal(Prefix + "delimited", delimited.Name);
                Assert.Equal(EssType.Datasource, delimited.Type);
                Assert.Equal(EssDatasourceType.DELIMITEDFILE, delimited.DatasourceType);
                Assert.Equal(FileName, delimited.ConnectionName);
                Assert.Equal("Sales by state", delimited.Description);
                Assert.Equal(";", delimited.Delimiter);
                Assert.Equal(1, delimited.HeaderRow);
                Assert.Equal((3L, 90L), (delimited.StartRow, delimited.EndRow));
                Assert.Equal(new[] { ("STATE", EssDatasourceColumnType.STRING, (string)null), ("AMOUNT", EssDatasourceColumnType.DOUBLE, null), ("WHEN", EssDatasourceColumnType.DATE, "yyyy-MM-dd") },
                             delimited.Columns.Select(column => (column.Name, column.Type, column.Format)));
                Assert.All(delimited.Columns.Where(column => column.Name != "WHEN"), column => Assert.Equal(-1, column.Index));

                // A header row of none is 0, which is sent, and which the server takes for a datasource of a workbook as it does a header row of one.
                var workbook = await server.CreateDatasourceAsync(new EssDatasourceOptions(Prefix + "workbook", FileName, EssDatasourceType.EXCELFILE)
                {
                    HeaderRow = 0,
                    Sheet     = "Data",
                    Columns   = new List<EssDatasourceColumn> { new EssDatasourceColumn("STATE") }
                }, Token);

                Assert.Equal(0, workbook.HeaderRow);
                Assert.Equal("Data", workbook.Sheet);
                Assert.Equal(1L, workbook.StartRow);
                Assert.Equal(EssDatasourceType.EXCELFILE, workbook.DatasourceType);

                // A datasource of a cube names the application and the cube it reads, over a connection to Essbase.
                var cube = await server.CreateDatasourceAsync(new EssDatasourceOptions(Prefix + "cube", EssbaseName, EssDatasourceType.ESSBASE)
                {
                    ApplicationName = "Sample",
                    CubeName        = "Basic",
                    QueryText       = "SELECT {[Jan]} ON COLUMNS FROM Sample.Basic",
                    Columns         = new List<EssDatasourceColumn> { new EssDatasourceColumn("Jan", EssDatasourceColumnType.DOUBLE) }
                }, Token);

                Assert.Equal(EssDatasourceType.ESSBASE, cube.DatasourceType);
                Assert.Equal(("Sample", "Basic"), (cube.SourceApplicationName, cube.SourceCubeName));

                // The server trims the name of a datasource, and takes a space and the symbols a path escapes inside it.
                var padded  = await server.CreateDatasourceAsync(new EssDatasourceOptions($" {Prefix}padded ", FileName, EssDatasourceType.DELIMITEDFILE) { HeaderRow = 1, Columns = new List<EssDatasourceColumn> { new EssDatasourceColumn("A") } }, Token);
                var special = await server.CreateDatasourceAsync(new EssDatasourceOptions(Prefix + "sp a#b%c é", FileName, EssDatasourceType.DELIMITEDFILE) { HeaderRow = 1, Columns = new List<EssDatasourceColumn> { new EssDatasourceColumn("A") } }, Token);

                Assert.Equal(Prefix + "padded", padded.Name);
                Assert.Equal(Prefix + "sp a#b%c é", (await server.GetDatasourceAsync(Prefix + "sp a#b%c é", Token)).Name);

                var names = before.Concat(new[] { Prefix + "delimited", Prefix + "workbook", Prefix + "cube", Prefix + "padded", Prefix + "sp a#b%c é" }).Order(StringComparer.Ordinal).ToArray();

                Assert.Equal(names, await DatasourceNamesAsync(server));

                // The list has what the server lists of a datasource, which is not the columns.
                var listed = (await server.GetDatasourcesAsync(Token)).Single(datasource => datasource.Name == Prefix + "delimited");

                Assert.Equal(EssDatasourceType.DELIMITEDFILE, listed.DatasourceType);
                Assert.Equal(FileName, listed.ConnectionName);
                Assert.Empty(listed.Columns);

                // The server refuses a connection that is not there, a datasource with no columns, a file with no header row, a type it does not make, and a name it has.
                var columns = new List<EssDatasourceColumn> { new EssDatasourceColumn("A") };

                await RefusedAsync("No connection exists", () => server.CreateDatasourceAsync(new EssDatasourceOptions(Prefix + "bad1", Prefix + "missing", EssDatasourceType.DB) { Columns = columns }, Token));
                await RefusedAsync("No column information found", () => server.CreateDatasourceAsync(new EssDatasourceOptions(Prefix + "bad2", FileName, EssDatasourceType.DELIMITEDFILE) { HeaderRow = 1 }, Token));
                await RefusedAsync("Header row should be 0 or 1", () => server.CreateDatasourceAsync(new EssDatasourceOptions(Prefix + "bad3", FileName, EssDatasourceType.DELIMITEDFILE) { Columns = columns }, Token));
                await RefusedAsync("Header row should be 0 or 1", () => server.CreateDatasourceAsync(new EssDatasourceOptions(Prefix + "bad4", FileName, EssDatasourceType.DELIMITEDFILE) { HeaderRow = 2, Columns = columns }, Token));
                await RefusedAsync("not supported", () => server.CreateDatasourceAsync(new EssDatasourceOptions(Prefix + "bad5", FileName, EssDatasourceType.FIXEDWIDTHFILE) { HeaderRow = 1, Columns = columns }, Token));
                await RefusedAsync("already exists", () => server.CreateDatasourceAsync(new EssDatasourceOptions(Prefix + "delimited", FileName, EssDatasourceType.DELIMITEDFILE) { HeaderRow = 1, Columns = columns }, Token));
                await RefusedAsync("No datasource exists", () => server.GetDatasourceAsync(Prefix + "missing", Token));

                Assert.Equal(names, await DatasourceNamesAsync(server));

                // A change replaces the whole datasource, and the object has what the server answers. The server never renames a datasource, so the
                // library refuses a change by another name before it asks the server.
                await delimited.UpdateAsync(new EssDatasourceOptions { ConnectionName = FileName, Type = EssDatasourceType.DELIMITEDFILE, Delimiter = ",", HeaderRow = 0, Columns = columns }, Token);

                Assert.Equal(Prefix + "delimited", delimited.Name);
                Assert.True(string.IsNullOrEmpty(delimited.Description));
                Assert.Equal(",", delimited.Delimiter);
                Assert.Equal(0, delimited.HeaderRow);
                Assert.Equal(new[] { "A" }, delimited.Columns.Select(column => column.Name));
                Assert.Equal(new[] { "A" }, (await server.GetDatasourceAsync(Prefix + "delimited", Token)).Columns.Select(column => column.Name));

                await Assert.ThrowsAsync<ArgumentException>(() => delimited.UpdateAsync(new EssDatasourceOptions(Prefix + "workbook", FileName, EssDatasourceType.DELIMITEDFILE) { HeaderRow = 1, Columns = columns }, Token));
                await RefusedAsync("No column information found", () => delimited.UpdateAsync(new EssDatasourceOptions { ConnectionName = FileName, Type = EssDatasourceType.DELIMITEDFILE, HeaderRow = 1 }, Token));
                await RefusedAsync("No connection exists", () => delimited.UpdateAsync(new EssDatasourceOptions { ConnectionName = Prefix + "missing", Type = EssDatasourceType.DELIMITEDFILE, HeaderRow = 1, Columns = columns }, Token));

                Assert.Equal(",", delimited.Delimiter);

                // A connection with datasources over it is not deleted, and is once they are.
                await RefusedRawAsync("data sources are associated", () => files.DeleteConnectionAsync(Token));

                foreach ( var datasource in new[] { delimited, workbook, cube, padded, special } )
                    await datasource.DeleteAsync(Token);

                Assert.Equal(before, await DatasourceNamesAsync(server));
                await RefusedAsync("No datasource exists", () => delimited.DeleteAsync(Token));

                await files.DeleteConnectionAsync(Token);
                await essbase.DeleteConnectionAsync(Token);
            });
        }

        [Fact(DisplayName = @"ConnectionTests - 03 - Essbase_DatasourceOfADatabase_KeepsItsQueryAndParameters_AndItsQueriesStreamTheRecordsTheServerGives"), Priority(03)]
        public async Task Essbase_DatasourceOfADatabase_KeepsItsQueryAndParameters_AndItsQueriesStreamTheRecordsTheServerGives()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                Assert.SkipUnless((await ConnectionNamesAsync(server)).Contains(SampleBasic), $"The server has no {SampleBasic}, which the stack defines when it can reach a SampleBasic database.");

                var datasource = await server.CreateDatasourceAsync(new EssDatasourceOptions(Prefix + "db", SampleBasic, EssDatasourceType.DB)
                {
                    Description = "States",
                    QueryText   = "SELECT STATE FROM MARKET",
                    Columns     = new List<EssDatasourceColumn> { new EssDatasourceColumn("STATE") }
                }, Token);

                Assert.Equal(EssDatasourceType.DB, datasource.DatasourceType);
                Assert.Equal("SELECT STATE FROM MARKET", datasource.QueryText);
                Assert.Equal(new[] { "STATE" }, datasource.Columns.Select(column => column.Name));
                Assert.Empty(datasource.QueryParameters);

                // The parameters of a query are kept as they are given, with the substitution variable that one takes its value from.
                var parameterized = await server.CreateDatasourceAsync(new EssDatasourceOptions(Prefix + "dbp", SampleBasic, EssDatasourceType.DB)
                {
                    QueryText       = "SELECT STATE FROM MARKET WHERE STATE = ?",
                    Columns         = new List<EssDatasourceColumn> { new EssDatasourceColumn("STATE") },
                    QueryParameters = new List<EssDatasourceQueryParameter>
                    {
                        new EssDatasourceQueryParameter("state", EssDatasourceColumnType.STRING, "Ohio", required: true, index: 1),
                        new EssDatasourceQueryParameter("month", EssDatasourceColumnType.LONG, index: 2, subVariableName: "CurMonth")
                    }
                }, Token);

                Assert.Equal(new[] { ("state", EssDatasourceColumnType.STRING, "Ohio", true, 1, false, (string)null), ("month", EssDatasourceColumnType.LONG, null, false, 2, true, "CurMonth") },
                             parameterized.QueryParameters.OrderBy(parameter => parameter.Index).Select(parameter => (parameter.Name, parameter.Type, parameter.DefaultValue, parameter.Required, parameter.Index, parameter.UseSubVariable, parameter.SubVariableName)));

                // The list of datasources has the name, the type and the connection of a datasource, and neither its columns nor the parameters of its query, which the server
                // lists as none for a datasource that has some.
                var listed = (await server.GetDatasourcesAsync(Token)).Single(candidate => candidate.Name == Prefix + "dbp");

                Assert.Equal((EssDatasourceType.DB, SampleBasic), (listed.DatasourceType, listed.ConnectionName));
                Assert.Empty(listed.Columns);
                Assert.Empty(listed.QueryParameters);

                await parameterized.DeleteAsync(Token);

                // A parameter takes its default until the query gives it a value, which goes to the server by the name of the parameter, whichever way the query is run.
                // The query of this datasource has as many places as the datasource has parameters, which the one above does not, so it can be run.
                var asking = await server.CreateDatasourceAsync(new EssDatasourceOptions(Prefix + "dbq", SampleBasic, EssDatasourceType.DB)
                {
                    QueryText       = "SELECT STATE FROM MARKET WHERE STATE = ?",
                    Columns         = new List<EssDatasourceColumn> { new EssDatasourceColumn("STATE") },
                    QueryParameters = new List<EssDatasourceQueryParameter> { new EssDatasourceQueryParameter("state", EssDatasourceColumnType.STRING, "Ohio", required: true, index: 1) }
                }, Token);

                var defaulted = new EssDatasourceQueryInfo($"SELECT STATE FROM {Prefix}dbq");
                var asked     = new EssDatasourceQueryInfo($"SELECT STATE FROM {Prefix}dbq", parameters: new Dictionary<string, List<string>> { ["state"] = new List<string> { "New York" } });

                Assert.Equal("\"Ohio\"",     (await ReadAsync(await asking.QueryStreamAsync(defaulted, cancellationToken: Token))).Trim());
                Assert.Equal("\"New York\"", (await ReadAsync(await asking.QueryStreamAsync(asked, cancellationToken: Token))).Trim());
                Assert.Equal("New York<ESS-EOL>", await ReadAsync(await asking.QueryDelimitedStreamAsync(asked, cancellationToken: Token)));
                Assert.Contains("New York", await asking.QueryAsync(asked, Token));

                await asking.DeleteAsync(Token);

                // A query that names the datasource streams its records as comma separated values, with every value quoted, and the names of the columns first when they are asked for.
                var query = new EssDatasourceQueryInfo($"SELECT STATE FROM {Prefix}db WHERE STATE = 'Ohio'");

                Assert.Equal("\"Ohio\"", (await ReadAsync(await datasource.QueryStreamAsync(query, cancellationToken: Token))).Trim());
                Assert.Equal(new[] { "\"STATE\"", "\"Ohio\"" }, Lines(await ReadAsync(await datasource.QueryStreamAsync(query, includeHeaders: true, cancellationToken: Token))));
                Assert.Equal(new[] { "\"STATE\"" }, Lines(await ReadAsync(await datasource.QueryStreamAsync(query, metadataOnly: true, cancellationToken: Token))));

                // The delimiter of the query is not used by the server, which separates the values and the records as it does.
                var delimited = await ReadAsync(await datasource.QueryDelimitedStreamAsync(new EssDatasourceQueryInfo($"SELECT STATE, STATE FROM {Prefix}db WHERE STATE = 'Ohio'", "|"), cancellationToken: Token));

                Assert.Equal("Ohio!+-Ohio<ESS-EOL>", delimited);
                await RefusedAsync("Cannot deserialize", () => datasource.QueryDelimitedStreamAsync(new EssDatasourceQueryInfo("SELECT 1", "||"), cancellationToken: Token));

                // A query that needs no datasource is run as well. A query that fails is answered with a success and the text of the failure, which is thrown.
                Assert.Contains("1", await ReadAsync(await datasource.QueryStreamAsync(new EssDatasourceQueryInfo("SELECT 1"), cancellationToken: Token)));

                foreach ( var failing in new[] { "SELECT nothing FROM nowhere", "SELECT STATE FROM " + Prefix + "missing" } )
                {
                    var failed = await Assert.ThrowsAsync<Exception>(() => datasource.QueryStreamAsync(new EssDatasourceQueryInfo(failing), cancellationToken: Token));

                    Assert.StartsWith("Unable to stream the query of datasource", failed.Message);
                    Assert.Contains("Failed to stream", failed.Message);
                }

                await Assert.ThrowsAsync<ArgumentException>(() => datasource.QueryStreamAsync(new EssDatasourceQueryInfo(" "), cancellationToken: Token));

                // The datasource of the stack is only read, and is streamed the same way. It has the states that have sales, of which the database of the test stack has New York and California.
                Assert.Contains("\"New York\"", await ReadAsync(await (await server.GetDatasourceAsync("datasource_samplebasic", Token)).QueryStreamAsync(new EssDatasourceQueryInfo("SELECT STATE FROM datasource_samplebasic WHERE STATE = 'New York'"), cancellationToken: Token)));

                await datasource.DeleteAsync(Token);

                // A datasource is queried through the connection that it has, and so is not once it is deleted.
                await Assert.ThrowsAsync<Exception>(() => datasource.QueryStreamAsync(query, cancellationToken: Token));
            });
        }

        [Fact(DisplayName = @"ConnectionTests - 04 - Essbase_ConnectionsAndDatasourcesOfAnApplication_AreTheApplicationsAlone_AndTheDatasourcesUseTheConnectionsOfTheServer"), Priority(04)]
        public async Task Essbase_ConnectionsAndDatasourcesOfAnApplication_AreTheApplicationsAlone_AndTheDatasourcesUseTheConnectionsOfTheServer()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                await server.CreateConnectionAsync(new EssDatasourceConnectionOptions(FileName, EssDatasourceConnectionType.FILE) { Path = "/shared" }, Token);
                var application = await server.CreateApplicationAsync(Application, "Placeholder", cancellationToken: Token);

                Assert.Empty(await application.GetConnectionsAsync(Token));
                Assert.Empty(await application.GetDatasourcesAsync(Token));

                // An application may have a connection by the name of one of the server, which is another connection.
                var connection = await application.CreateConnectionAsync(new EssDatasourceConnectionOptions(FileName, EssDatasourceConnectionType.FILE) { Path = "/gallery", Description = "Of the application" }, Token);
                var onlyHere   = await application.CreateConnectionAsync(new EssDatasourceConnectionOptions($" {OnlyHere} ", EssDatasourceConnectionType.FILE) { Path = "/shared" }, Token);

                Assert.Same(application, connection.Application);
                Assert.Equal(OnlyHere, onlyHere.Name);
                Assert.Equal(("/gallery", "Of the application"), (connection.Path, connection.Description));

                // The connection of the server of that name is as it was made: the one of the application did not change it, as the server reads it.
                var ofServer = await server.GetConnectionAsync(FileName, Token);

                Assert.Equal(("/shared", string.Empty), (ofServer.Path, ofServer.Description ?? string.Empty));
                Assert.Equal(new[] { FileName, OnlyHere }, (await application.GetConnectionsAsync(Token)).Select(candidate => candidate.Name).Order(StringComparer.Ordinal));
                Assert.DoesNotContain(OnlyHere, await ConnectionNamesAsync(server));

                // The connections of an application are tested, changed and refused as those of the server are.
                await application.TestConnectionAsync(new EssDatasourceConnectionOptions(Prefix + "tested", EssDatasourceConnectionType.FILE) { Path = "/shared" }, validateName: true, cancellationToken: Token);
                await RefusedAsync("already exists", () => application.TestConnectionAsync(new EssDatasourceConnectionOptions(FileName, EssDatasourceConnectionType.FILE) { Path = "/shared" }, validateName: true, cancellationToken: Token));
                await RefusedAsync("does not exist", () => application.TestConnectionAsync(new EssDatasourceConnectionOptions(Prefix + "tested", EssDatasourceConnectionType.FILE) { Path = "/nowhere" }, cancellationToken: Token));
                await RefusedAsync("already exists", () => application.CreateConnectionAsync(new EssDatasourceConnectionOptions(FileName, EssDatasourceConnectionType.FILE) { Path = "/shared" }, Token));
                await RefusedAsync("invalid special character", () => application.CreateConnectionAsync(new EssDatasourceConnectionOptions(Prefix + "a.b", EssDatasourceConnectionType.FILE) { Path = "/shared" }, Token));

                await onlyHere.TestConnectionAsync(Token);
                await connection.UpdateAsync(new EssDatasourceConnectionOptions { Type = EssDatasourceConnectionType.FILE, Path = "/shared" }, Token);

                Assert.Equal("/shared", connection.Path);
                Assert.True(string.IsNullOrEmpty(connection.Description));
                Assert.Equal("/shared", (await application.GetConnectionAsync(FileName, Token)).Path);
                await RefusedAsync("Path is empty", () => connection.UpdateAsync(new EssDatasourceConnectionOptions { Type = EssDatasourceConnectionType.FILE }, Token));

                // The wallet of the connection of an application is kept by the name of the application and the connection, and the server tells no dependents of it.
                Assert.Equal($"/system/wallets/{Application}/{OnlyHere}", await onlyHere.UploadWalletAsync(new MemoryStream(new byte[] { 1, 2, 3 }), Token));
                await Assert.ThrowsAsync<NotSupportedException>(() => onlyHere.GetDependentConnectionsAsync(Token));

                // A datasource of an application is the application's, and has the connections of the server and not those of the application.
                var datasource = await application.CreateDatasourceAsync(new EssDatasourceOptions(Prefix + "app", FileName, EssDatasourceType.EXCELFILE)
                {
                    HeaderRow = 0,
                    Sheet     = "Data",
                    Columns   = new List<EssDatasourceColumn> { new EssDatasourceColumn("STATE") }
                }, Token);

                Assert.Same(application, datasource.Application);
                Assert.Equal($"{Application}.{Prefix}app", datasource.ToString());
                Assert.Equal((EssDatasourceType.EXCELFILE, FileName, 0, "Data"), (datasource.DatasourceType, datasource.ConnectionName, datasource.HeaderRow, datasource.Sheet));
                Assert.Equal(new[] { Prefix + "app" }, (await application.GetDatasourcesAsync(Token)).Select(candidate => candidate.Name));
                Assert.DoesNotContain(Prefix + "app", await DatasourceNamesAsync(server));

                await RefusedAsync("No connection exists", () => application.CreateDatasourceAsync(new EssDatasourceOptions(Prefix + "bad", OnlyHere, EssDatasourceType.EXCELFILE) { HeaderRow = 1, Columns = new List<EssDatasourceColumn> { new EssDatasourceColumn("A") } }, Token));
                await RefusedAsync("No datasource exists", () => application.GetDatasourceAsync(Prefix + "missing", Token));

                await datasource.UpdateAsync(new EssDatasourceOptions { ConnectionName = FileName, Type = EssDatasourceType.EXCELFILE, Description = "Changed", HeaderRow = 1, Sheet = "Other", Columns = new List<EssDatasourceColumn> { new EssDatasourceColumn("A") } }, Token);

                Assert.Equal(("Changed", 1, "Other"), (datasource.Description, datasource.HeaderRow, datasource.Sheet));
                Assert.Equal("Changed", (await application.GetDatasourceAsync(Prefix + "app", Token)).Description);

                // The stream of an application reads what it names: a query that needs no datasource, and the datasources of the server by their names.
                Assert.Contains("1", await ReadAsync(await datasource.QueryStreamAsync(new EssDatasourceQueryInfo("SELECT 1"), cancellationToken: Token)));
                await Assert.ThrowsAsync<NotSupportedException>(() => datasource.QueryDelimitedStreamAsync(new EssDatasourceQueryInfo("SELECT 1"), cancellationToken: Token));

                if ( (await ConnectionNamesAsync(server)).Contains(SampleBasic) )
                {
                    var queryable = await application.CreateDatasourceAsync(new EssDatasourceOptions(Prefix + "db", SampleBasic, EssDatasourceType.DB) { QueryText = "SELECT STATE FROM MARKET", Columns = new List<EssDatasourceColumn> { new EssDatasourceColumn("STATE") } }, Token);

                    // The datasource of an application is by the name of the application and the datasource, and a datasource of the server by its name.
                    Assert.Contains("\"Ohio\"", await ReadAsync(await queryable.QueryStreamAsync(new EssDatasourceQueryInfo($"SELECT STATE FROM {Application}.{Prefix}db WHERE STATE = 'Ohio'"), cancellationToken: Token)));
                    Assert.Contains("\"New York\"", await ReadAsync(await queryable.QueryStreamAsync(new EssDatasourceQueryInfo("SELECT STATE FROM datasource_samplebasic WHERE STATE = 'New York'"), cancellationToken: Token)));

                    await queryable.DeleteAsync(Token);
                }

                await datasource.DeleteAsync(Token);

                Assert.Empty(await application.GetDatasourcesAsync(Token));
                await RefusedAsync("No datasource exists", () => datasource.DeleteAsync(Token));

                await onlyHere.DeleteConnectionAsync(Token);
                await connection.DeleteConnectionAsync(Token);

                Assert.Empty(await application.GetConnectionsAsync(Token));
                Assert.Equal("/shared", (await server.GetConnectionAsync(FileName, Token)).Path);
            });
        }

        #region Helpers

        /// <summary>
        /// Runs the test with the applications, connections and datasources it uses cleaned away before it and after it, and without hiding why
        /// the test failed when the clean up after it fails as well.
        /// </summary>
        /// <param name="server">The server.</param>
        /// <param name="test">The test.</param>
        private async Task RunAsync( IEssServer server, Func<Task> test )
        {
            Exception failure = null;

            try
            {
                await CleanUpAsync(server);
                await test();
            }
            catch ( Exception exception )
            {
                failure = exception;
                throw;
            }
            finally
            {
                try
                {
                    await CleanUpAsync(server);
                }
                catch ( Exception cleanUp ) when ( failure is not null )
                {
                    _output.WriteLine($"The clean up failed as well: {cleanUp.Message}");
                }
            }
        }

        /// <summary>
        /// Asserts that the action is refused by the server: it throws an exception of the library, whose message has the server's refusal
        /// after it, which is HTTP 400, and the part of it that the given text names.
        /// </summary>
        /// <param name="reason">A part of the server's message.</param>
        /// <param name="action">The action.</param>
        private async Task RefusedAsync( string reason, Func<Task> action )
        {
            var exception = await Assert.ThrowsAsync<Exception>(action);

            _output.WriteLine(exception.Message);

            Assert.StartsWith("Unable to ", exception.Message);
            Assert.Contains("(BadRequest)", exception.Message);
            Assert.Contains(reason, exception.Message, StringComparison.OrdinalIgnoreCase);
            Assert.NotNull(exception.InnerException);
        }

        /// <summary>
        /// Asserts that the action is refused by the server, for a member of the library that gives the web exception of the refusal as it is.
        /// </summary>
        /// <param name="reason">A part of the server's message.</param>
        /// <param name="action">The action.</param>
        private async Task RefusedRawAsync( string reason, Func<Task> action )
        {
            var exception = await Assert.ThrowsAsync<System.Net.WebException>(action);

            _output.WriteLine(exception.Message);

            Assert.Contains("(BadRequest)", exception.Message);
            Assert.Contains(reason, exception.Message, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Gives the options of a connection to the server under test, as the server itself, signed in as the given user.
        /// </summary>
        /// <param name="login">The user to sign in as.</param>
        /// <param name="password">The password to sign in with.</param>
        private static EssDatasourceConnectionOptions EssbaseOptions( IntegrationTestSettingsConnection login, string password ) =>
            new EssDatasourceConnectionOptions(EssbaseName, EssDatasourceConnectionType.ESSBASE) { Host = "localhost", Port = 1423, User = login.Username, Password = password };

        /// <summary>
        /// Reads what the stream has to its end, and closes it.
        /// </summary>
        /// <param name="stream">The stream.</param>
        private static async Task<string> ReadAsync( Stream stream )
        {
            using ( stream )
            using ( var reader = new StreamReader(stream) )
                return await reader.ReadToEndAsync();
        }

        /// <summary>
        /// Returns the lines of the text that have something in them.
        /// </summary>
        /// <param name="text">The text.</param>
        private static string[] Lines( string text ) => text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

        /// <summary>
        /// Returns the names of the connections of the server, in order.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task<string[]> ConnectionNamesAsync( IEssServer server ) =>
            (await server.GetConnectionsAsync(Token)).Select(connection => connection.Name).Order(StringComparer.Ordinal).ToArray();

        /// <summary>
        /// Returns the names of the datasources of the server, in order.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task<string[]> DatasourceNamesAsync( IEssServer server ) =>
            (await server.GetDatasourcesAsync(Token)).Select(datasource => datasource.Name).Order(StringComparer.Ordinal).ToArray();

        /// <summary>
        /// Deletes the application, the datasources and the connections of these tests, if the server has them, which it does when a failed run
        /// left them. The datasources go first, as the server does not delete a connection that datasources are over.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task CleanUpAsync( IEssServer server )
        {
            if ( (await server.GetApplicationsAsync(CancellationToken.None)).FirstOrDefault(candidate => candidate.Name == Application) is { } application )
                await application.DeleteAsync(CancellationToken.None);

            foreach ( var datasource in (await server.GetDatasourcesAsync(CancellationToken.None)).Where(candidate => candidate.Name.StartsWith(Prefix, StringComparison.Ordinal)) )
                await datasource.DeleteAsync(CancellationToken.None);

            foreach ( var connection in (await server.GetConnectionsAsync(CancellationToken.None)).Where(candidate => candidate.Name.StartsWith(Prefix, StringComparison.Ordinal)) )
                await connection.DeleteConnectionAsync(CancellationToken.None);
        }

        #endregion
    }
}
