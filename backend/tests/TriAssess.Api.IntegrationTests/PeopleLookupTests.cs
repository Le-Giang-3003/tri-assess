using System.Net;
using System.Text.Json;
using TriAssess.Api.IntegrationTests.TestKit;
using TriAssess.Domain.Identity;

namespace TriAssess.Api.IntegrationTests;

[Collection(ApiTestCollection.Name)]
public sealed class PeopleLookupTests(ApiTestFixture fixture)
{
    [Theory]
    [InlineData(RoleNames.Ids.Admin)]
    [InlineData(RoleNames.Ids.Student)]
    [InlineData(RoleNames.Ids.Lecturer)]
    public async Task Lookup_is_not_an_alternate_user_directory_for_other_roles(int role)
    {
        var user = await fixture.Factory.CreateUserAsync($"lookup-denied-{role}@fpt.edu.vn", roleId: role, acknowledgePrivacyNotice: true);
        var client = await fixture.Factory.CreateAuthenticatedClientAsync(user.Id);
        (await client.GetAsync("/api/v1/people-lookup?q=lookup&kind=Student")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task PM_search_filters_profile_and_inactive_accounts_without_exposing_account_details()
    {
        var factory = fixture.Factory;
        var pm = await factory.CreateUserAsync("lookup-pm@fpt.edu.vn", roleId: RoleNames.Ids.ProgramManager, acknowledgePrivacyNotice: true);
        var student = await factory.CreateUserAsync("lookup-person-active@fpt.edu.vn");
        await factory.AddStudentProfileAsync(student.Id);
        var inactive = await factory.CreateUserAsync("lookup-person-disabled@fpt.edu.vn", isActive: false);
        await factory.AddStudentProfileAsync(inactive.Id);
        var lecturer = await factory.CreateUserAsync("lookup-person-lecturer@fpt.edu.vn", roleId: RoleNames.Ids.Lecturer);
        await factory.AddLecturerProfileAsync(lecturer.Id);
        var client = await factory.CreateAuthenticatedClientAsync(pm.Id);
        var response = await client.GetAsync("/api/v1/people-lookup?q=LOOKUP-PERSON&kind=Student");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var data = json.RootElement.GetProperty("data");
        data.GetArrayLength().Should().Be(1);
        data[0].GetProperty("id").GetInt32().Should().Be(student.Id);
        data[0].EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo("id", "fullName", "email", "code");
        (await client.GetAsync("/api/v1/users")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await client.GetAsync("/api/v1/people-lookup?q=lookup&kind=Admin")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var lecturerResponse = await client.GetAsync("/api/v1/people-lookup?q=lookup-person&kind=Lecturer");
        using var lecturerJson = JsonDocument.Parse(await lecturerResponse.Content.ReadAsStringAsync());
        lecturerJson.RootElement.GetProperty("data")[0].GetProperty("id").GetInt32().Should().Be(lecturer.Id);
    }
}
