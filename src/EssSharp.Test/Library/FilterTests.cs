using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using Newtonsoft.Json.Linq;
using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of the filters of a cube and their permissions, against a loopback stub that answers as the server does: the
    /// name of a filter that was made, copied or renamed, nothing for a change, a deletion, a check or a replacement of permissions,
    /// the names of the filters in a list, and a refusal with the server's message.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class FilterTests
    {
        private const string _root    = "/essbase/rest/v1/applications/Sample";
        private const string _filters = _root + "/databases/Basic/filters";

        #region Make And Check

        [Fact(DisplayName = "FilterTests - CreateFilterAsync_PostsTheNameAndTheRows_AndGivesTheFilterByTheNameTheServerAnswers")]
        public async Task CreateFilterAsync_PostsTheNameAndTheRows_AndGivesTheFilterByTheNameTheServerAnswers()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.OK, @"{""name"":""Answered""}") : null);

            var cube   = await GetCubeAsync(stub);
            var filter = await cube.CreateFilterAsync(" Made ", Rows(), TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();

            Assert.Equal($"POST {_filters} HTTP/1.1", RequestLine(request));
            Assert.Contains("Content-Type: application/json", request);

            var body = JObject.Parse(Body(request));

            Assert.Equal(" Made ", (string)body["name"]);
            Assert.Equal(new[] { ("Read", "@IDESCENDANTS(\"East\")"), ("None", "East, Sales"), ("Write", "West"), ("MetaRead", "Central") },
                         body["rows"].Select(row => ((string)row["access"], (string)row["mbrSpec"])));

            // The name is the one the server answers, which trims it and keeps its case.
            Assert.Equal("Answered", filter.Name);
            Assert.Equal(EssType.Filter, filter.Type);
            Assert.Same(cube, filter.Cube);
        }

        [Fact(DisplayName = "FilterTests - CreateFilterAsync_WhenTheAnswerHasNoName_GivesTheTrimmedNameItWasGiven")]
        public async Task CreateFilterAsync_WhenTheAnswerHasNoName_GivesTheTrimmedNameItWasGiven()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.OK, "{}") : null);

            var filter = await (await GetCubeAsync(stub)).CreateFilterAsync(" Made ", Rows(), TestContext.Current.CancellationToken);

            Assert.Equal("Made", filter.Name);
        }

        [Fact(DisplayName = "FilterTests - ValidateFilterAsync_PostsTheNameAndTheRows_ToTheValidateEndpoint_AndGivesNothing")]
        public async Task ValidateFilterAsync_PostsTheNameAndTheRows_ToTheValidateEndpoint_AndGivesNothing()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.OK, string.Empty) : null);

            await (await GetCubeAsync(stub)).ValidateFilterAsync("Checked", new[] { new EssFilterRow(EssFilterAccess.Read, "East") }, TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();
            var body    = JObject.Parse(Body(request));

            Assert.Equal($"POST {_filters}/filterops/validate HTTP/1.1", RequestLine(request));
            Assert.Equal("Checked", (string)body["name"]);
            Assert.Equal(new[] { ("Read", "East") }, body["rows"].Select(row => ((string)row["access"], (string)row["mbrSpec"])));
        }

        [Fact(DisplayName = "FilterTests - ARowsMemberSpecification_IsSentAsItIs_SpacesAndNewLinesIncluded")]
        public async Task ARowsMemberSpecification_IsSentAsItIs_SpacesAndNewLinesIncluded()
        {
            using var stub = Stub();

            await (await GetCubeAsync(stub)).CreateFilterAsync("Made", new[] { new EssFilterRow(EssFilterAccess.Read, "  East \n West ") }, TestContext.Current.CancellationToken);

            Assert.Equal("  East \n West ", (string)JObject.Parse(Body(stub.Requests.Last()))["rows"][0]["mbrSpec"]);
        }

        [Fact(DisplayName = "FilterTests - EveryAccess_IsSentByItsName_AsTheServerKnowsIt")]
        public async Task EveryAccess_IsSentByItsName_AsTheServerKnowsIt()
        {
            using var stub = Stub();

            var rows = Enum.GetValues(typeof(EssFilterAccess)).Cast<EssFilterAccess>().Select(access => new EssFilterRow(access, "East")).ToList();

            await (await GetCubeAsync(stub)).CreateFilterAsync("Made", rows, TestContext.Current.CancellationToken);

            Assert.Equal(new[] { "None", "Read", "Write", "MetaRead" }, JObject.Parse(Body(stub.Requests.Last()))["rows"].Select(row => (string)row["access"]));
        }

        [Fact(DisplayName = "FilterTests - ARowToString_GivesItsAccessAndItsMemberSpecification")]
        public void ARowToString_GivesItsAccessAndItsMemberSpecification() =>
            Assert.Equal("EssFilterRow { Access = MetaRead, MemberSpecification = East, Sales }", new EssFilterRow(EssFilterAccess.MetaRead, "East, Sales").ToString());

        #endregion

        #region Validation

        public static IEnumerable<object[]> BadRows()
        {
            yield return new object[] { null,                                                                                                  typeof(ArgumentNullException), "Rows are required" };
            yield return new object[] { new EssFilterRow[0],                                                                                   typeof(ArgumentException),     "At least one row" };
            yield return new object[] { new EssFilterRow[] { null },                                                                           typeof(ArgumentException),     "cannot be null" };
            yield return new object[] { new[] { new EssFilterRow((EssFilterAccess)99, "East") },                                               typeof(ArgumentException),     "is not one of EssFilterAccess" };
            yield return new object[] { new[] { new EssFilterRow(EssFilterAccess.Read, null) },                                                typeof(ArgumentException),     "needs a member specification" };
            yield return new object[] { new[] { new EssFilterRow(EssFilterAccess.Read, "") },                                                  typeof(ArgumentException),     "needs a member specification" };
            yield return new object[] { new[] { new EssFilterRow(EssFilterAccess.Read, "   ") },                                               typeof(ArgumentException),     "needs a member specification" };
            yield return new object[] { new[] { new EssFilterRow(EssFilterAccess.Read, "East"), new EssFilterRow(EssFilterAccess.Write, "\t") }, typeof(ArgumentException),     "needs a member specification" };
        }

        [Theory(DisplayName = "FilterTests - EveryMemberThatTakesRows_GivenBadRows_Throws_AndAsksTheServerNothing")]
        [MemberData(nameof(BadRows))]
        public async Task EveryMemberThatTakesRows_GivenBadRows_Throws_AndAsksTheServerNothing( IEnumerable<EssFilterRow> rows, Type type, string message )
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var filter   = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;
            var ct       = TestContext.Current.CancellationToken;

            foreach ( var call in new Func<Task>[] { () => cube.CreateFilterAsync("Made", rows, ct), () => cube.ValidateFilterAsync("Made", rows, ct), () => filter.EditAsync(rows, ct) } )
            {
                var exception = await Assert.ThrowsAnyAsync<ArgumentException>(call);

                Assert.Equal(type, exception.GetType());
                Assert.Contains(message, exception.Message);
                Assert.Equal("rows", exception.ParamName);
            }

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Theory(DisplayName = "FilterTests - ANameThatIsBlank_Throws_AndAsksTheServerNothing")]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public async Task ANameThatIsBlank_Throws_AndAsksTheServerNothing( string name )
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var requests = stub.Requests.Count;
            var ct       = TestContext.Current.CancellationToken;

            foreach ( var call in new Func<Task>[] { () => cube.CreateFilterAsync(name, Rows(), ct), () => cube.ValidateFilterAsync(name, Rows(), ct), () => cube.GetFilterAsync(name, ct) } )
                Assert.Equal("name", (await Assert.ThrowsAsync<ArgumentException>(call)).ParamName);

            Assert.Equal(requests, stub.Requests.Count);
        }

        #endregion

        #region Get

        [Fact(DisplayName = "FilterTests - GetFilterAsync_AsksForTheFilterByItsName_AndGivesItByTheNameTheServerAnswers")]
        public async Task GetFilterAsync_AsksForTheFilterByItsName_AndGivesItByTheNameTheServerAnswers()
        {
            // The server answers the name that it was asked for, as it was asked, so the stub answers another one to show that the filter
            // has the one it is answered.
            using var stub = Stub(refuse: line => line == $"GET {_filters}/existing HTTP/1.1" ? (HttpStatusCode.OK, @"{""name"":""Existing""}") : null);

            var filter = await (await GetCubeAsync(stub)).GetFilterAsync("existing", TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_filters}/existing HTTP/1.1", RequestLine(stub.Requests.Last()));
            Assert.Equal("Existing", filter.Name);
            Assert.Equal(EssType.Filter, filter.Type);
        }

        [Fact(DisplayName = "FilterTests - GetFilterAsync_PutsAnAccentedName_InThePathEncoded")]
        public async Task GetFilterAsync_PutsAnAccentedName_InThePathEncoded()
        {
            using var stub = Stub();

            var filter = await (await GetCubeAsync(stub)).GetFilterAsync("über", TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_filters}/%C3%BCber HTTP/1.1", RequestLine(stub.Requests.Last()));
            Assert.Equal("über", filter.Name);
        }

        [Fact(DisplayName = "FilterTests - GetFilterAsync_WhenTheAnswerHasNoName_GivesTheNameItWasAsked")]
        public async Task GetFilterAsync_WhenTheAnswerHasNoName_GivesTheNameItWasAsked()
        {
            using var stub = Stub(refuse: line => line == $"GET {_filters}/Existing HTTP/1.1" ? (HttpStatusCode.OK, "{}") : null);

            Assert.Equal("Existing", (await (await GetCubeAsync(stub)).GetFilterAsync("Existing", TestContext.Current.CancellationToken)).Name);
        }

        [Fact(DisplayName = "FilterTests - GetFilterAsync_SendsTheNameAsItIsGiven_PaddingIncluded_AndGivesTheNameTheServerAnswersWithoutOne")]
        public async Task GetFilterAsync_SendsTheNameAsItIsGiven_PaddingIncluded_AndGivesTheNameTheServerAnswersWithoutOne()
        {
            using var stub = Stub(refuse: line => line == $"GET {_filters}/%20padded%20 HTTP/1.1" ? (HttpStatusCode.OK, "{}") : null);

            var filter = await (await GetCubeAsync(stub)).GetFilterAsync(" padded ", TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_filters}/%20padded%20 HTTP/1.1", RequestLine(stub.Requests.Last()));
            Assert.Equal(" padded ", filter.Name);
        }

        [Fact(DisplayName = "FilterTests - GetFiltersAsync_GivesAFilterForEachName_AndSkipsAnEntryThatIsNull")]
        public async Task GetFiltersAsync_GivesAFilterForEachName_AndSkipsAnEntryThatIsNull()
        {
            using var stub = Stub(refuse: line => line == $"GET {_filters} HTTP/1.1" ? (HttpStatusCode.OK, @"{""items"":[{""name"":""f1""},null,{""name"":""f2""}]}") : null);

            var filters = await (await GetCubeAsync(stub)).GetFiltersAsync(TestContext.Current.CancellationToken);

            Assert.Equal(new[] { "f1", "f2" }, filters.Select(filter => filter.Name));
            Assert.All(filters, filter => Assert.Equal(EssType.Filter, filter.Type));
        }

        [Theory(DisplayName = "FilterTests - GetFiltersAsync_OfACubeWithNone_GivesAnEmptyList")]
        [InlineData(@"{""items"":[]}")]
        [InlineData(@"{}")]
        public async Task GetFiltersAsync_OfACubeWithNone_GivesAnEmptyList( string answer )
        {
            using var stub = Stub(refuse: line => line == $"GET {_filters} HTTP/1.1" ? (HttpStatusCode.OK, answer) : null);

            Assert.Empty(await (await GetCubeAsync(stub)).GetFiltersAsync(TestContext.Current.CancellationToken));
        }

        [Fact(DisplayName = "FilterTests - GetRowsAsync_GivesTheRowsInTheOrderTheServerGivesThem_WithTheirAccess")]
        public async Task GetRowsAsync_GivesTheRowsInTheOrderTheServerGivesThem_WithTheirAccess()
        {
            using var stub = Stub(refuse: line => line == $"GET {_filters}/Existing/rows HTTP/1.1"
                ? (HttpStatusCode.OK, @"{""items"":[{""access"":""None"",""mbrSpec"":""East""},{""access"":""read"",""mbrSpec"":""West""},{""access"":""MetaRead"",""mbrSpec"":""South""},{""access"":""Write"",""mbrSpec"":""A, B""},null]}")
                : null);

            var rows = await (await GetExistingAsync(stub)).GetRowsAsync(TestContext.Current.CancellationToken);

            Assert.Equal(new[] { (EssFilterAccess.None, "East"), (EssFilterAccess.Read, "West"), (EssFilterAccess.MetaRead, "South"), (EssFilterAccess.Write, "A, B") },
                         rows.Select(row => (row.Access, row.MemberSpecification)));
        }

        [Fact(DisplayName = "FilterTests - GetRowsAsync_GivesAMemberSpecificationAsTheServerAnswersIt_SpacesAndNewLinesIncluded")]
        public async Task GetRowsAsync_GivesAMemberSpecificationAsTheServerAnswersIt_SpacesAndNewLinesIncluded()
        {
            using var stub = Stub(refuse: line => line == $"GET {_filters}/Existing/rows HTTP/1.1" ? (HttpStatusCode.OK, @"{""items"":[{""access"":""Read"",""mbrSpec"":"" East \n West ""}]}") : null);

            var rows = await (await GetExistingAsync(stub)).GetRowsAsync(TestContext.Current.CancellationToken);

            Assert.Equal(" East \n West ", Assert.Single(rows).MemberSpecification);
        }

        [Theory(DisplayName = "FilterTests - GetRowsAsync_GivenAnAccessItDoesNotKnow_Throws_WithTheRow")]
        [InlineData(@"""Banana""")]
        [InlineData(@"""99""")]
        [InlineData(@"""1""")]
        [InlineData(@"""Read, Write""")]
        [InlineData(@""" Read """)]
        [InlineData(@"""""")]
        [InlineData("null")]
        public async Task GetRowsAsync_GivenAnAccessItDoesNotKnow_Throws_WithTheRow( string access )
        {
            using var stub = Stub(refuse: line => line == $"GET {_filters}/Existing/rows HTTP/1.1" ? (HttpStatusCode.OK, $@"{{""items"":[{{""access"":{access},""mbrSpec"":""East""}}]}}") : null);

            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await GetExistingAsync(stub)).GetRowsAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to get the rows of filter ""Existing"" of cube ""Basic"".", exception.Message);
            Assert.Contains(@"for ""East""", exception.Message);
        }

        [Fact(DisplayName = "FilterTests - GetRowsAsync_OfAFilterWithNoRows_GivesAnEmptyList")]
        public async Task GetRowsAsync_OfAFilterWithNoRows_GivesAnEmptyList()
        {
            using var stub = Stub(refuse: line => line == $"GET {_filters}/Existing/rows HTTP/1.1" ? (HttpStatusCode.OK, "{}") : null);

            Assert.Empty(await (await GetExistingAsync(stub)).GetRowsAsync(TestContext.Current.CancellationToken));
        }

        #endregion

        #region Change

        [Fact(DisplayName = "FilterTests - EditAsync_PutsTheFiltersNameAndTheRows_ToTheFilter")]
        public async Task EditAsync_PutsTheFiltersNameAndTheRows_ToTheFilter()
        {
            using var stub = Stub();

            var filter = await GetExistingAsync(stub);

            await filter.EditAsync(new[] { new EssFilterRow(EssFilterAccess.Write, "West") }, TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();
            var body    = JObject.Parse(Body(request));

            Assert.Equal($"PUT {_filters}/Existing HTTP/1.1", RequestLine(request));
            Assert.Equal("Existing", (string)body["name"]);
            Assert.Equal(new[] { ("Write", "West") }, body["rows"].Select(row => ((string)row["access"], (string)row["mbrSpec"])));
        }

        [Fact(DisplayName = "FilterTests - CopyAsync_PostsTheNames_AndGivesTheCopyByTheNameTheServerAnswers_AndLeavesTheFilterAlone")]
        public async Task CopyAsync_PostsTheNames_AndGivesTheCopyByTheNameTheServerAnswers_AndLeavesTheFilterAlone()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.OK, @"{""name"":""Server""}") : null);

            var filter = await GetExistingAsync(stub);
            var copy   = await filter.CopyAsync(" Copied ", TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();
            var body    = JObject.Parse(Body(request));

            Assert.Equal($"POST {_filters}/filterops/copy HTTP/1.1", RequestLine(request));
            Assert.Equal("Existing", (string)body["from"]);
            Assert.Equal(" Copied ", (string)body["to"]);

            Assert.Equal("Server", copy.Name);
            Assert.Equal("Existing", filter.Name);
            Assert.NotSame(filter, copy);
            Assert.Same(filter.Cube, copy.Cube);
        }

        [Fact(DisplayName = "FilterTests - CopyAsync_WhenTheAnswerHasNoName_GivesTheTrimmedNameItWasGiven")]
        public async Task CopyAsync_WhenTheAnswerHasNoName_GivesTheTrimmedNameItWasGiven()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.OK, "{}") : null);

            Assert.Equal("Copied", (await (await GetExistingAsync(stub)).CopyAsync(" Copied ", TestContext.Current.CancellationToken)).Name);
        }

        [Fact(DisplayName = "FilterTests - RenameAsync_PostsTheNames_AndTheFilterHasTheNameTheServerAnswers")]
        public async Task RenameAsync_PostsTheNames_AndTheFilterHasTheNameTheServerAnswers()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.OK, @"{""name"":""Server""}") : null);

            var filter = await GetExistingAsync(stub);

            await filter.RenameAsync(" Renamed ", TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();
            var body    = JObject.Parse(Body(request));

            Assert.Equal($"POST {_filters}/filterops/rename HTTP/1.1", RequestLine(request));
            Assert.Equal("Existing", (string)body["from"]);
            Assert.Equal(" Renamed ", (string)body["to"]);
            Assert.Equal("Server", filter.Name);

            // The filter is the one of the new name for what it asks of the server from now on.
            await filter.GetRowsAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_filters}/Server/rows HTTP/1.1", RequestLine(stub.Requests.Last()));
        }

        [Fact(DisplayName = "FilterTests - RenameAsync_WhenTheAnswerHasNoName_GivesTheTrimmedNameItWasGiven")]
        public async Task RenameAsync_WhenTheAnswerHasNoName_GivesTheTrimmedNameItWasGiven()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.OK, "{}") : null);

            var filter = await GetExistingAsync(stub);

            await filter.RenameAsync(" Renamed ", TestContext.Current.CancellationToken);

            Assert.Equal("Renamed", filter.Name);
        }

        [Fact(DisplayName = "FilterTests - ARenameTheServerRefuses_ThrowsWithTheServersMessage_AndTheFilterKeepsItsName")]
        public async Task ARenameTheServerRefuses_ThrowsWithTheServersMessage_AndTheFilterKeepsItsName()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Filter 'Other' already exists in 'Sample'-'Basic'""}") : null);

            var filter    = await GetExistingAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => filter.RenameAsync("Other", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to rename filter ""Existing"" of cube ""Basic"" to ""Other"". The request failed with status code 400 (BadRequest). ", exception.Message);
            Assert.Contains("Filter 'Other' already exists in 'Sample'-'Basic'", exception.Message);
            Assert.Equal("Existing", filter.Name);
        }

        [Theory(DisplayName = "FilterTests - ANewNameThatIsBlankOrTheFiltersOwn_Throws_AndAsksTheServerNothing")]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("Existing")]
        [InlineData("existing")]
        [InlineData(" EXISTING ")]
        public async Task ANewNameThatIsBlankOrTheFiltersOwn_Throws_AndAsksTheServerNothing( string newName )
        {
            using var stub = Stub();

            var filter   = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;

            Assert.Equal("newName", (await Assert.ThrowsAsync<ArgumentException>(() => filter.CopyAsync(newName, TestContext.Current.CancellationToken))).ParamName);
            Assert.Equal("newName", (await Assert.ThrowsAsync<ArgumentException>(() => filter.RenameAsync(newName, TestContext.Current.CancellationToken))).ParamName);

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "FilterTests - DeleteAsync_DeletesTheFilterByItsName")]
        public async Task DeleteAsync_DeletesTheFilterByItsName()
        {
            using var stub = Stub();

            await (await GetExistingAsync(stub)).DeleteAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"DELETE {_filters}/Existing HTTP/1.1", RequestLine(stub.Requests.Last()));
        }

        #endregion

        #region Permissions

        [Fact(DisplayName = "FilterTests - CreatePermissionAsync_PostsTheIdAsAUser_AndGivesAPermissionOfTheKind")]
        public async Task CreatePermissionAsync_PostsTheIdAsAUser_AndGivesAPermissionOfTheKind()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") && line.Contains("/permissions ") ? (HttpStatusCode.OK, @"{""id"":""alice""}") : null);

            var filter     = await GetExistingAsync(stub);
            var permission = await filter.CreatePermissionAsync("alice", cancellationToken: TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();
            var body    = JObject.Parse(Body(request));

            Assert.Equal($"POST {_filters}/Existing/permissions HTTP/1.1", RequestLine(request));
            Assert.Equal("alice", (string)body["id"]);
            Assert.False((bool)(body["group"] ?? false));

            Assert.Equal("alice", permission.Name);
            Assert.Equal(EssPermissionType.User, permission.PermissionType);
            Assert.Equal(EssType.FilterPermission, permission.Type);
            Assert.Same(filter, permission.Filter);
        }

        [Fact(DisplayName = "FilterTests - CreatePermissionAsync_GivenAGroup_PostsItAsAGroup_AndGivesAGroupsPermission_WhateverTheAnswerSays")]
        public async Task CreatePermissionAsync_GivenAGroup_PostsItAsAGroup_AndGivesAGroupsPermission_WhateverTheAnswerSays()
        {
            // The answer to a group does say that it is one, but the answer to a user does not say that it is not, and the library does not need it to.
            using var stub = Stub(refuse: line => line.StartsWith("POST ") && line.Contains("/permissions ") ? (HttpStatusCode.OK, @"{""id"":""devs""}") : null);

            var permission = await (await GetExistingAsync(stub)).CreatePermissionAsync("devs", isGroup: true, TestContext.Current.CancellationToken);

            var body = JObject.Parse(Body(stub.Requests.Last()));

            Assert.Equal("devs", (string)body["id"]);
            Assert.True((bool)body["group"]);

            Assert.Equal("devs", permission.Name);
            Assert.Equal(EssPermissionType.Group, permission.PermissionType);
        }

        [Fact(DisplayName = "FilterTests - CreatePermissionAsync_WhenTheAnswerHasNoId_GivesTheIdItWasGiven")]
        public async Task CreatePermissionAsync_WhenTheAnswerHasNoId_GivesTheIdItWasGiven()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") && line.Contains("/permissions ") ? (HttpStatusCode.OK, "{}") : null);

            Assert.Equal("alice", (await (await GetExistingAsync(stub)).CreatePermissionAsync("alice", cancellationToken: TestContext.Current.CancellationToken)).Name);
        }

        [Fact(DisplayName = "FilterTests - APermissionsId_IsSentAsItIsGiven_PaddingIncluded_ToGiveAndToReplace")]
        public async Task APermissionsId_IsSentAsItIsGiven_PaddingIncluded_ToGiveAndToReplace()
        {
            using var stub = Stub(refuse: line => line == $"GET {_filters}/Existing/permissions HTTP/1.1" ? (HttpStatusCode.OK, @"{""items"":[]}") : null);

            var filter = await GetExistingAsync(stub);

            await filter.CreatePermissionAsync(" alice ", cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(" alice ", (string)JObject.Parse(Body(stub.Requests.Last()))["id"]);

            await filter.ReplacePermissionsAsync(new[] { " bob " }, new[] { " devs " }, TestContext.Current.CancellationToken);

            Assert.Equal(new[] { " bob ", " devs " }, JObject.Parse(Body(stub.Requests.Last(request => request.StartsWith("PUT "))))["items"].Select(item => (string)item["id"]));
        }

        [Theory(DisplayName = "FilterTests - CreatePermissionAsync_GivenABlankId_Throws_AndAsksTheServerNothing")]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public async Task CreatePermissionAsync_GivenABlankId_Throws_AndAsksTheServerNothing( string id )
        {
            using var stub = Stub();

            var filter   = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;

            Assert.Equal("id", (await Assert.ThrowsAsync<ArgumentException>(() => filter.CreatePermissionAsync(id, cancellationToken: TestContext.Current.CancellationToken))).ParamName);
            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "FilterTests - GetPermissionsAsync_GivesAPermissionForEachUserAndGroup")]
        public async Task GetPermissionsAsync_GivesAPermissionForEachUserAndGroup()
        {
            using var stub = Stub(refuse: line => line == $"GET {_filters}/Existing/permissions HTTP/1.1"
                ? (HttpStatusCode.OK, @"{""items"":[{""id"":""devs"",""group"":true},null,{""id"":""alice"",""name"":""Alice Admin""}]}")
                : null);

            var permissions = await (await GetExistingAsync(stub)).GetPermissionsAsync(TestContext.Current.CancellationToken);

            Assert.Equal(new[] { ("devs", EssPermissionType.Group), ("alice", EssPermissionType.User) }, permissions.Select(permission => (permission.Name, permission.PermissionType)));
        }

        [Fact(DisplayName = "FilterTests - RemoveAsync_DeletesThePermission_ByIdAndKind")]
        public async Task RemoveAsync_DeletesThePermission_ByIdAndKind()
        {
            using var stub = Stub(refuse: line => line == $"GET {_filters}/Existing/permissions HTTP/1.1"
                ? (HttpStatusCode.OK, @"{""items"":[{""id"":""devs"",""group"":true},{""id"":""alice""}]}")
                : null);

            var permissions = await (await GetExistingAsync(stub)).GetPermissionsAsync(TestContext.Current.CancellationToken);

            await permissions[1].RemoveAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"DELETE {_filters}/Existing/permissions/alice?group=false HTTP/1.1", RequestLine(stub.Requests.Last()));

            await permissions[0].RemoveAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"DELETE {_filters}/Existing/permissions/devs?group=true HTTP/1.1", RequestLine(stub.Requests.Last()));
        }

        [Fact(DisplayName = "FilterTests - ARemovalOfAPermissionTheServerRefuses_ThrowsWithTheServersMessage")]
        public async Task ARemovalOfAPermissionTheServerRefuses_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(refuse: line => line == $"GET {_filters}/Existing/permissions HTTP/1.1" ? (HttpStatusCode.OK, @"{""items"":[{""id"":""alice""}]}")
                                                : line.StartsWith("DELETE ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""User 'alice' does not exist""}") : null);

            var permission = (await (await GetExistingAsync(stub)).GetPermissionsAsync(TestContext.Current.CancellationToken)).Single();
            var exception  = await Assert.ThrowsAsync<Exception>(() => permission.RemoveAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to remove the permission of user alice on filter ""Existing"". The request failed with status code 400 (BadRequest). ", exception.Message);
            Assert.Contains("User 'alice' does not exist", exception.Message);
        }

        [Fact(DisplayName = "FilterTests - ReplacePermissionsAsync_PutsTheUsersThenTheGroups_AndGivesWhatTheServerHoldsAfterwards")]
        public async Task ReplacePermissionsAsync_PutsTheUsersThenTheGroups_AndGivesWhatTheServerHoldsAfterwards()
        {
            // The server answers a replacement with nothing, and leaves out what it does not take, so what it holds is a part of what was given.
            using var stub = Stub(refuse: line => line == $"GET {_filters}/Existing/permissions HTTP/1.1" ? (HttpStatusCode.OK, @"{""items"":[{""id"":""alice""}]}") : null);

            var filter   = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;

            var held = await filter.ReplacePermissionsAsync(new[] { "alice", "nobody" }, new[] { "devs" }, TestContext.Current.CancellationToken);

            var sent = stub.Requests.Skip(requests).ToList();

            Assert.Equal(new[] { $"PUT {_filters}/Existing/permissions HTTP/1.1", $"GET {_filters}/Existing/permissions HTTP/1.1" }, sent.Select(RequestLine));
            Assert.Equal(new[] { ("alice", false), ("nobody", false), ("devs", true) },
                         JObject.Parse(Body(sent[0]))["items"].Select(item => ((string)item["id"], (bool)(item["group"] ?? false))));

            Assert.Equal(new[] { "alice" }, held.Select(permission => permission.Name));
        }

        [Fact(DisplayName = "FilterTests - ReplacePermissionsAsync_GivenNoIds_SendsAnEmptyList_ToLeaveTheFilterWithNone")]
        public async Task ReplacePermissionsAsync_GivenNoIds_SendsAnEmptyList_ToLeaveTheFilterWithNone()
        {
            using var stub = Stub(refuse: line => line == $"GET {_filters}/Existing/permissions HTTP/1.1" ? (HttpStatusCode.OK, @"{""items"":[]}") : null);

            var filter = await GetExistingAsync(stub);

            Assert.Empty(await filter.ReplacePermissionsAsync(Array.Empty<string>(), cancellationToken: TestContext.Current.CancellationToken));

            var put = stub.Requests.Last(request => request.StartsWith("PUT "));

            Assert.Equal(JTokenType.Array, JObject.Parse(Body(put))["items"].Type);
            Assert.Empty(JObject.Parse(Body(put))["items"]);
        }

        [Fact(DisplayName = "FilterTests - ReplacePermissionsAsync_GivenNullUsers_OrABlankId_Throws_AndAsksTheServerNothing")]
        public async Task ReplacePermissionsAsync_GivenNullUsers_OrABlankId_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            var filter   = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;
            var ct       = TestContext.Current.CancellationToken;

            Assert.Equal("userIds",  (await Assert.ThrowsAsync<ArgumentNullException>(() => filter.ReplacePermissionsAsync(null, cancellationToken: ct))).ParamName);
            Assert.Equal("userIds",  (await Assert.ThrowsAsync<ArgumentException>(() => filter.ReplacePermissionsAsync(new[] { "alice", " " }, cancellationToken: ct))).ParamName);
            Assert.Equal("groupIds", (await Assert.ThrowsAsync<ArgumentException>(() => filter.ReplacePermissionsAsync(new[] { "alice" }, new string[] { null }, ct))).ParamName);

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "FilterTests - ReplacePermissionsAsync_WhenTheServerRefuses_Throws_AndDoesNotReadBack")]
        public async Task ReplacePermissionsAsync_WhenTheServerRefuses_Throws_AndDoesNotReadBack()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.InternalServerError, "Request failed.") : null);

            var filter   = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;

            var exception = await Assert.ThrowsAsync<Exception>(() => filter.ReplacePermissionsAsync(new[] { "alice" }, cancellationToken: TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to replace the permissions on filter ""Existing"" of cube ""Basic"".", exception.Message);
            Assert.Equal(requests + 1, stub.Requests.Count);
        }

        #endregion

        #region Refusals

        [Fact(DisplayName = "FilterTests - ARequestTheServerRefuses_ThrowsWithTheServersMessage_ForEveryMember")]
        public async Task ARequestTheServerRefuses_ThrowsWithTheServersMessage_ForEveryMember()
        {
            var refusing = false;

            using var stub = Stub(refuse: line => refusing && line.Contains("/filters") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Filter 'x' does not exist in 'Sample'-'Basic'""}") : null);

            var cube   = await GetCubeAsync(stub);
            var filter = await GetExistingAsync(stub);
            var ct     = TestContext.Current.CancellationToken;
            var rows   = Rows();

            refusing = true;

            var failures = new (string Prefix, Func<Task> Call)[]
            {
                (@"Unable to create filter ""f"" in cube ""Basic"". ",                        () => cube.CreateFilterAsync("f", rows, ct)),
                (@"Unable to get filter ""f"" of cube ""Basic"". ",                           () => cube.GetFilterAsync("f", ct)),
                (@"Unable to get the filters of cube ""Basic"". ",                            () => cube.GetFiltersAsync(ct)),
                (@"Unable to validate filter ""f"" of cube ""Basic"". ",                      () => cube.ValidateFilterAsync("f", rows, ct)),
                (@"Unable to change the rows of filter ""Existing"" of cube ""Basic"". ",     () => filter.EditAsync(rows, ct)),
                (@"Unable to copy filter ""Existing"" of cube ""Basic"" to ""g"". ",          () => filter.CopyAsync("g", ct)),
                (@"Unable to rename filter ""Existing"" of cube ""Basic"" to ""g"". ",        () => filter.RenameAsync("g", ct)),
                (@"Unable to delete filter ""Existing"" of cube ""Basic"". ",                 () => filter.DeleteAsync(ct)),
                (@"Unable to get the rows of filter ""Existing"" of cube ""Basic"". ",        () => filter.GetRowsAsync(ct)),
                (@"Unable to get the permissions on filter ""Existing"" of cube ""Basic"". ", () => filter.GetPermissionsAsync(ct)),
                (@"Unable to give user alice filter ""Existing"" of cube ""Basic"". ",        () => filter.CreatePermissionAsync("alice", cancellationToken: ct)),
                (@"Unable to give group devs filter ""Existing"" of cube ""Basic"". ",        () => filter.CreatePermissionAsync("devs", isGroup: true, cancellationToken: ct)),
                (@"Unable to replace the permissions on filter ""Existing"" of cube ""Basic"". ", () => filter.ReplacePermissionsAsync(new[] { "alice" }, cancellationToken: ct))
            };

            foreach ( var (prefix, call) in failures )
            {
                var exception = await Assert.ThrowsAsync<Exception>(call);

                Assert.StartsWith(prefix + "The request failed with status code 400 (BadRequest). ", exception.Message);
                Assert.Contains("Filter 'x' does not exist in 'Sample'-'Basic'", exception.Message);
                Assert.NotNull(exception.InnerException);
            }
        }

        [Fact(DisplayName = "FilterTests - AnAnswerThatIsEmpty_IsRefused_ForEveryMemberThatGivesAFilterOrAPermission")]
        public async Task AnAnswerThatIsEmpty_IsRefused_ForEveryMemberThatGivesAFilterOrAPermission()
        {
            var empty = false;

            // A body that is JSON null is an answer that holds nothing.
            using var stub = Stub(refuse: line => empty && (line.StartsWith("POST ") || line.StartsWith("GET ")) ? (HttpStatusCode.OK, "null") : null);

            var cube   = await GetCubeAsync(stub);
            var filter = await GetExistingAsync(stub);
            var ct     = TestContext.Current.CancellationToken;

            empty = true;

            Assert.Contains("Received an empty or invalid response.", (await Assert.ThrowsAsync<Exception>(() => cube.CreateFilterAsync("f", Rows(), ct))).Message);
            Assert.Contains("Received an empty or invalid response.", (await Assert.ThrowsAsync<Exception>(() => cube.GetFilterAsync("f", ct))).Message);
            Assert.Contains("Received an empty or invalid response.", (await Assert.ThrowsAsync<Exception>(() => filter.CopyAsync("g", ct))).Message);
            Assert.Contains("Received an empty or invalid response.", (await Assert.ThrowsAsync<Exception>(() => filter.RenameAsync("g", ct))).Message);
            Assert.Contains("Received an empty or invalid response.", (await Assert.ThrowsAsync<Exception>(() => filter.CreatePermissionAsync("alice", cancellationToken: ct))).Message);

            // A filter that the server did not rename keeps its name.
            Assert.Equal("Existing", filter.Name);
        }

        #endregion

        #region Cancellation And Synchronous Members

        [Fact(DisplayName = "FilterTests - EveryMember_WhenCancelled_ThrowsTheCancellation_NotAWrappedException_AndSendsNothing")]
        public async Task EveryMember_WhenCancelled_ThrowsTheCancellation_NotAWrappedException_AndSendsNothing()
        {
            using var stub = Stub();

            var cube       = await GetCubeAsync(stub);
            var filter     = await GetExistingAsync(stub);
            var permission = await filter.CreatePermissionAsync("alice", cancellationToken: TestContext.Current.CancellationToken);
            var requests   = stub.Requests.Count;
            var rows       = Rows();

            using var cancelled = new CancellationTokenSource();

            cancelled.Cancel();

            var ct = cancelled.Token;

            foreach ( var call in new Func<Task>[]
            {
                () => cube.CreateFilterAsync("f", rows, ct),
                () => cube.GetFilterAsync("f", ct),
                () => cube.GetFiltersAsync(ct),
                () => cube.ValidateFilterAsync("f", rows, ct),
                () => filter.EditAsync(rows, ct),
                () => filter.CopyAsync("g", ct),
                () => filter.RenameAsync("g", ct),
                () => filter.DeleteAsync(ct),
                () => filter.GetRowsAsync(ct),
                () => filter.GetPermissionsAsync(ct),
                () => filter.CreatePermissionAsync("alice", cancellationToken: ct),
                () => filter.ReplacePermissionsAsync(new[] { "alice" }, cancellationToken: ct),
                () => permission.RemoveAsync(ct)
            } )
            {
                await Assert.ThrowsAnyAsync<OperationCanceledException>(call);
            }

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "FilterTests - TheReplacementOfPermissions_WhenCancelledWhileItsRequestIsBeingSent_ThrowsTheCancellation_AndDoesNotReadBack")]
        public async Task TheReplacementOfPermissions_WhenCancelledWhileItsRequestIsBeingSent_ThrowsTheCancellation_AndDoesNotReadBack()
        {
            using var cancelled = new CancellationTokenSource();

            using var stub = Stub(refuse: line =>
            {
                if ( line.StartsWith("PUT ") )
                    cancelled.Cancel();

                return null;
            });

            var filter   = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => filter.ReplacePermissionsAsync(new[] { "alice" }, cancellationToken: cancelled.Token));

            Assert.DoesNotContain(stub.Requests.Skip(requests), request => request.StartsWith("GET "));
        }

        [Fact(DisplayName = "FilterTests - TheReplacementOfPermissions_WhenCancelledWhileItsPermissionsAreBeingRead_ThrowsTheCancellation")]
        public async Task TheReplacementOfPermissions_WhenCancelledWhileItsPermissionsAreBeingRead_ThrowsTheCancellation()
        {
            using var cancelled = new CancellationTokenSource();

            using var stub = Stub(refuse: line =>
            {
                if ( line == $"GET {_filters}/Existing/permissions HTTP/1.1" )
                    cancelled.Cancel();

                return null;
            });

            var filter = await GetExistingAsync(stub);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => filter.ReplacePermissionsAsync(new[] { "alice" }, cancellationToken: cancelled.Token));
        }

        [Fact(DisplayName = "FilterTests - TheSynchronousMembers_DoWhatTheAsynchronousOnesDo_WithoutBlockingACallerOnAWindowsThread")]
        public async Task TheSynchronousMembers_DoWhatTheAsynchronousOnesDo_WithoutBlockingACallerOnAWindowsThread()
        {
            using var stub = Stub(refuse: line => line == $"GET {_filters}/Existing/permissions HTTP/1.1" ? (HttpStatusCode.OK, @"{""items"":[{""id"":""alice""}]}")
                                                : line.StartsWith("POST ") && line.Contains("/permissions ") ? (HttpStatusCode.OK, @"{""id"":""alice""}")
                                                : line.StartsWith("POST ") ? (HttpStatusCode.OK, @"{""name"":""Other""}") : null);

            var cube     = await GetCubeAsync(stub);
            var filter   = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;
            var rows     = Rows();

            // A caller on a window's thread would never be given the thread back for anything awaited without ConfigureAwait(false).
            await BlockedContext.RunAsync(() =>
            {
                cube.CreateFilter("f", rows);
                Assert.Equal("Existing", cube.GetFilter("Existing").Name);
                Assert.Equal(2, cube.GetFilters().Count);
                cube.ValidateFilter("f", rows);
                filter.Edit(rows);
                Assert.Equal("Other", filter.Copy("Other").Name);
                Assert.Empty(filter.GetRows());

                var permission = filter.CreatePermission("alice");

                Assert.Single(filter.GetPermissions());
                Assert.Single(filter.ReplacePermissions(new[] { "alice" }));
                permission.Remove();
                filter.Rename("Other");
                filter.Delete();
            });

            Assert.Equal(requests + 14, stub.Requests.Count);
        }

        [Fact(DisplayName = "FilterTests - ASynchronousMemberTheServerRefuses_ThrowsTheException_NotAnAggregateOfIt")]
        public async Task ASynchronousMemberTheServerRefuses_ThrowsTheException_NotAnAggregateOfIt()
        {
            var refusing = false;

            using var stub = Stub(refuse: line => refusing && line.Contains("/filters") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""nope"",""errorCode"":1}") : null);

            var cube   = await GetCubeAsync(stub);
            var filter = await GetExistingAsync(stub);
            var rows   = Rows();

            refusing = true;

            await BlockedContext.RunAsync(() =>
            {
                foreach ( var call in new Action[] { () => cube.CreateFilter("f", rows), () => cube.GetFilter("f"), () => cube.GetFilters(), () => cube.ValidateFilter("f", rows), () => filter.Edit(rows),
                                                     () => filter.Copy("g"), () => filter.Rename("g"), () => filter.Delete(), () => filter.GetRows(), () => filter.GetPermissions(),
                                                     () => filter.CreatePermission("alice"), () => filter.ReplacePermissions(new[] { "alice" }) } )
                    Assert.Equal(typeof(Exception), Assert.ThrowsAny<Exception>(call).GetType());
            });
        }

        [Fact(DisplayName = "FilterTests - ASynchronousMemberGivenBadArguments_ThrowsTheArgumentException_NotAnAggregateOfIt")]
        public async Task ASynchronousMemberGivenBadArguments_ThrowsTheArgumentException_NotAnAggregateOfIt()
        {
            using var stub = Stub();

            var cube   = await GetCubeAsync(stub);
            var filter = await GetExistingAsync(stub);

            await BlockedContext.RunAsync(() =>
            {
                Assert.Equal(typeof(ArgumentNullException), Assert.ThrowsAny<Exception>(() => cube.CreateFilter("f", null)).GetType());
                Assert.Equal(typeof(ArgumentException),     Assert.ThrowsAny<Exception>(() => cube.ValidateFilter(" ", Rows())).GetType());
                Assert.Equal(typeof(ArgumentException),     Assert.ThrowsAny<Exception>(() => cube.GetFilter("")).GetType());
                Assert.Equal(typeof(ArgumentException),     Assert.ThrowsAny<Exception>(() => filter.Edit(new EssFilterRow[0])).GetType());
                Assert.Equal(typeof(ArgumentException),     Assert.ThrowsAny<Exception>(() => filter.Copy("existing")).GetType());
                Assert.Equal(typeof(ArgumentException),     Assert.ThrowsAny<Exception>(() => filter.Rename(null)).GetType());
                Assert.Equal(typeof(ArgumentException),     Assert.ThrowsAny<Exception>(() => filter.CreatePermission(" ")).GetType());
                Assert.Equal(typeof(ArgumentNullException), Assert.ThrowsAny<Exception>(() => filter.ReplacePermissions(null)).GetType());
            });
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Gives the rows that the tests make a filter of: one of each access.
        /// </summary>
        private static List<EssFilterRow> Rows() => new List<EssFilterRow>
        {
            new EssFilterRow(EssFilterAccess.Read,     "@IDESCENDANTS(\"East\")"),
            new EssFilterRow(EssFilterAccess.None,     "East, Sales"),
            new EssFilterRow(EssFilterAccess.Write,    "West"),
            new EssFilterRow(EssFilterAccess.MetaRead, "Central")
        };

        /// <summary>
        /// Gets the application Sample from the stub.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static async Task<IEssApplication> GetApplicationAsync( LoopbackEssbaseStub stub ) =>
            await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken);

        /// <summary>
        /// Gets the cube Basic of the application Sample from the stub.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static async Task<IEssCube> GetCubeAsync( LoopbackEssbaseStub stub ) =>
            await (await GetApplicationAsync(stub)).GetCubeAsync("Basic", TestContext.Current.CancellationToken);

        /// <summary>
        /// Gets the filter Existing of the cube from the stub, which has two filters, Existing and Other.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static async Task<IEssFilter> GetExistingAsync( LoopbackEssbaseStub stub ) =>
            await (await GetCubeAsync(stub)).GetFilterAsync("Existing", TestContext.Current.CancellationToken);

        /// <summary>
        /// Returns the request line of a request as it arrived.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static string RequestLine( string request ) => request.Substring(0, request.IndexOf("\r\n", StringComparison.Ordinal));

        /// <summary>
        /// Returns the body of a request as it arrived.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static string Body( string request ) => request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);

        /// <summary>
        /// Starts a stub that answers as the server does for the application Sample and its cube Basic, and for the filters of the cube,
        /// and answers what the function gives it a different answer for.
        /// </summary>
        /// <param name="refuse">Gives the status and the body to answer a request line with, or null to answer as the stub does.</param>
        private static LoopbackEssbaseStub Stub( Func<string, (HttpStatusCode StatusCode, string Body)?> refuse = null ) => new LoopbackEssbaseStub()
        {
            ResponseProvider = requestLine =>
            {
                if ( refuse?.Invoke(requestLine) is { } answer )
                    return answer;

                var parts = requestLine.Split(' ');
                var path  = parts[1].Split('?')[0];

                switch ( parts[0] )
                {
                    case "GET":
                        if ( path == "/essbase/rest/v1/applications/Sample" )
                            return (HttpStatusCode.OK, @"{""name"":""Sample"",""status"":""started""}");

                        if ( path == "/essbase/rest/v1/applications/Sample/databases/Basic" )
                            return (HttpStatusCode.OK, @"{""name"":""Basic"",""type"":""BSO"",""status"":""started""}");

                        if ( path == _filters )
                            return (HttpStatusCode.OK, @"{""items"":[{""name"":""Existing""},{""name"":""Other""}]}");

                        if ( path.EndsWith("/rows") || path.EndsWith("/permissions") )
                            return (HttpStatusCode.OK, @"{""items"":[]}");

                        // The server answers the name of the filter that it was asked for, as it was asked.
                        if ( Regex.Match(path, "^" + Regex.Escape(_filters) + "/(?<name>[^/]+)$") is { Success: true } match )
                            return (HttpStatusCode.OK, new JObject { ["name"] = Uri.UnescapeDataString(match.Groups["name"].Value) }.ToString());

                        break;

                    // The server answers a change of rows, a replacement of permissions and a check with nothing, and a made filter, a copy and a renamed one
                    // with the name.
                    case "PUT":
                        return (HttpStatusCode.OK, string.Empty);

                    case "POST":
                        return (HttpStatusCode.OK, @"{""name"":""Answered""}");

                    case "DELETE":
                        return (HttpStatusCode.NoContent, string.Empty);
                }

                return (HttpStatusCode.NotFound, @"{""message"":""Not Found""}");
            }
        };

        #endregion
    }
}
