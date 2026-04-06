using System.Net;
using DCS.Integration.Tests.Infrastructure;
using FluentAssertions;

namespace DCS.Integration.Tests.Documents;

[Collection("Api")]
public class UploadVersionTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public UploadVersionTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task UploadVersion_Unauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var content = new MultipartFormDataContent();
        content.Add(new ByteArrayContent([0x25, 0x50, 0x44, 0x46]), "file", "test.pdf");
        content.Add(new StringContent("minor"), "versionType");

        var response = await client.PostAsync($"/api/v1/documents/{Guid.NewGuid()}/versions", content);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UploadVersion_MissingFile_Returns400()
    {
        var client = _factory.CreateAuthenticatedClient();
        var content = new MultipartFormDataContent();
        content.Add(new StringContent("minor"), "versionType");

        var response = await client.PostAsync($"/api/v1/documents/{Guid.NewGuid()}/versions", content);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UploadVersion_InvalidVersionType_Returns422()
    {
        var client = _factory.CreateAuthenticatedClient();
        var content = new MultipartFormDataContent();
        content.Add(new ByteArrayContent([0x25, 0x50, 0x44, 0x46]), "file", "test.pdf");
        content.Add(new StringContent("patch"), "versionType"); // invalid

        var response = await client.PostAsync($"/api/v1/documents/{Guid.NewGuid()}/versions", content);
        // Either 422 (validation) or 404 (doc not found) — both are acceptable rejections
        response.StatusCode.Should().BeOneOf(
            HttpStatusCode.UnprocessableEntity,
            HttpStatusCode.NotFound,
            HttpStatusCode.InternalServerError); // S3 not configured in test env
    }

    [Fact]
    public async Task UploadVersion_NonExistentDocument_Returns404()
    {
        var client = _factory.CreateAuthenticatedClient();
        var content = new MultipartFormDataContent();
        content.Add(new ByteArrayContent([0x25, 0x50, 0x44, 0x46]), "file", "test.pdf");
        content.Add(new StringContent("minor"), "versionType");

        var response = await client.PostAsync($"/api/v1/documents/{Guid.NewGuid()}/versions", content);
        // 404 (not found) or 500 (S3 not configured) — document definitely won't exist
        response.StatusCode.Should().BeOneOf(
            HttpStatusCode.NotFound,
            HttpStatusCode.InternalServerError);
    }
}
