using System.Net;
using System.Net.Http.Json;
using DCS.Integration.Tests.Infrastructure;
using FluentAssertions;

namespace DCS.Integration.Tests.Documents;

[Collection("Api")]
public class CreateDocumentTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public CreateDocumentTests(ApiFactory factory) => _factory = factory;

    private static object ValidRequest(string code = "DOC-INT-001") => new
    {
        documentCode        = code,
        title               = "Integration Test Policy",
        categoryId          = Guid.NewGuid(), // will fail FK — seeding needed; acceptable for contract test
        confidentialityLevel = "internal",
        tags                = new[] { "test" },
    };

    [Fact]
    public async Task CreateDocument_Unauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/documents", ValidRequest());
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateDocument_MissingTitle_Returns422()
    {
        var client = _factory.CreateAuthenticatedClient();
        var response = await client.PostAsJsonAsync("/api/v1/documents", new
        {
            documentCode         = "DOC-INT-002",
            title                = "",
            categoryId           = Guid.NewGuid(),
            confidentialityLevel = "internal",
        });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task CreateDocument_InvalidConfidentialityLevel_Returns422()
    {
        var client = _factory.CreateAuthenticatedClient();
        var response = await client.PostAsJsonAsync("/api/v1/documents", new
        {
            documentCode         = "DOC-INT-003",
            title                = "Test",
            categoryId           = Guid.NewGuid(),
            confidentialityLevel = "top_secret", // invalid
        });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task CreateDocument_InvalidDocumentCode_Returns422()
    {
        var client = _factory.CreateAuthenticatedClient();
        var response = await client.PostAsJsonAsync("/api/v1/documents", new
        {
            documentCode         = "invalid code!@#",
            title                = "Test",
            categoryId           = Guid.NewGuid(),
            confidentialityLevel = "internal",
        });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }
}
