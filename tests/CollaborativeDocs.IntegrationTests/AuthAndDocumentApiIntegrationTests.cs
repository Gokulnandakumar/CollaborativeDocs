using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CollaborativeDocs.Contracts.Auth;
using CollaborativeDocs.Contracts.Common;
using CollaborativeDocs.Contracts.Documents;
using CollaborativeDocs.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CollaborativeDocs.IntegrationTests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly InMemoryDatabaseRoot _dbRoot = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            var descriptors = services.Where(
                d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>) ||
                     d.ServiceType == typeof(DbContextOptions) ||
                     d.ServiceType == typeof(ApplicationDbContext)).ToList();

            foreach (var descriptor in descriptors)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseInMemoryDatabase("CollaborativeDocs_IntegrationDb", _dbRoot);
            });
        });

        builder.UseEnvironment("Testing");
    }
}

public class AuthAndDocumentApiIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthAndDocumentApiIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CompleteUserLifecycle_Register_Login_CreateDocument_QueryDocument()
    {
        var testEmail = $"user_{Guid.NewGuid():N}@test.com";

        // 1. Register User
        var registerRequest = new RegisterRequest(testEmail, "Password123!", "Integration User");
        var registerRes = await _client.PostAsJsonAsync("/api/auth/register", registerRequest);

        registerRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var authResponse = await registerRes.Content.ReadFromJsonAsync<AuthResponse>();
        authResponse.Should().NotBeNull();
        authResponse!.AccessToken.Should().NotBeNullOrEmpty();
        authResponse.User.Email.Should().Be(testEmail.ToLowerInvariant());

        // 2. Login User
        var loginRequest = new LoginRequest(testEmail, "Password123!");
        var loginRes = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);

        loginRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var loginAuthResponse = await loginRes.Content.ReadFromJsonAsync<AuthResponse>();
        loginAuthResponse.Should().NotBeNull();
        loginAuthResponse!.AccessToken.Should().NotBeNullOrEmpty();

        // 3. Create Document with Bearer Token
        var authClient = _client;
        authClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", loginAuthResponse.AccessToken);

        var createDocRequest = new CreateDocumentRequest("Integration Document", "# Hello World from Integration Test");
        var createDocRes = await authClient.PostAsJsonAsync("/api/documents", createDocRequest);

        createDocRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var docDto = await createDocRes.Content.ReadFromJsonAsync<DocumentDto>();
        docDto.Should().NotBeNull();
        docDto!.Title.Should().Be("Integration Document");
        docDto.CurrentVersion.Should().Be(1);

        // 4. Query Document by ID
        var getDocRes = await authClient.GetAsync($"/api/documents/{docDto.Id}");
        getDocRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var fetchedDoc = await getDocRes.Content.ReadFromJsonAsync<DocumentDto>();
        fetchedDoc.Should().NotBeNull();
        fetchedDoc!.Id.Should().Be(docDto.Id);
        fetchedDoc.MarkdownText.Should().Be("# Hello World from Integration Test");

        // 5. Query Paginated User Documents
        var listRes = await authClient.GetAsync("/api/documents?page=1&pageSize=10");
        listRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var pagedList = await listRes.Content.ReadFromJsonAsync<PagedResult<DocumentSummaryDto>>();
        pagedList.Should().NotBeNull();
        pagedList!.Items.Should().Contain(d => d.Id == docDto.Id);
    }
}
