using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using WarDudeTaskApi.Data;
using WarDudeTaskApi.DTOs;
using Xunit;

namespace WarDudeTaskApi.Tests;

public class TaskApiIntegrationTests
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public TaskApiIntegrationTests(
        WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private HttpClient CreateClient()
    {
        return _factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                HandleCookies = false
            }
        );
    }

    private async Task PrepareDatabaseAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<TaskDbContext>();

        var connection = new NpgsqlConnectionStringBuilder(
            db.Database.GetConnectionString()
            ?? throw new InvalidOperationException(
                "Database connection string is missing."
            )
        );

        // Safety checks before modifying the database.
        Assert.Equal("wardude_task_api_tests", connection.Database);
        Assert.Equal("wardude_task_test_user", connection.Username);
        Assert.Equal("127.0.0.1", connection.Host);
        Assert.Equal(5432, connection.Port);

        await db.Database.MigrateAsync();
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync()
    {
        var client = CreateClient();

        var email = $"{Guid.NewGuid():N}@example.com";
        var password = $"Test@{Guid.NewGuid():N}1";

        using var registration = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { email, password }
        );

        Assert.Equal(HttpStatusCode.OK, registration.StatusCode);

        using var login = await client.PostAsJsonAsync(
            "/api/auth/login?useCookies=false",
            new { email, password }
        );

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var loginData = await login.Content
            .ReadFromJsonAsync<JsonElement>();

        var token = loginData
            .GetProperty("accessToken")
            .GetString();

        Assert.False(string.IsNullOrWhiteSpace(token));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    [Fact]
    public async Task GetTasks_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var client = CreateClient();

        using var response = await client.GetAsync("/api/tasks");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode
        );
    }

    [Fact]
    public async Task Users_CannotAccessOtherUsersTasks()
    {
        await PrepareDatabaseAsync();

        // Arrange
        using var clientA = await CreateAuthenticatedClientAsync();
        using var clientB = await CreateAuthenticatedClientAsync();

        // User A creates a task.
        using var creation = await clientA.PostAsJsonAsync(
            "/api/tasks",
            new
            {
                title = "Private task",
                description = "Belongs to user A"
            }
        );

        Assert.Equal(
            HttpStatusCode.Created,
            creation.StatusCode
        );

        var created = await creation.Content
            .ReadFromJsonAsync<ApiResponse<TaskResponse>>();

        Assert.NotNull(created);
        Assert.NotNull(created.Data);

        var taskId = created.Data.Id;

        // User B attempts to list tasks.
        using var listing = await clientB.GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.OK, listing.StatusCode);

        var listed = await listing.Content
            .ReadFromJsonAsync<
                ApiResponse<PagedResponse<TaskResponse>>>();

        Assert.NotNull(listed);
        Assert.NotNull(listed.Data);
        Assert.Empty(listed.Data.Items);
        Assert.Equal(0, listed.Data.TotalCount);

        // User B attempts to retrieve user A's task.
        using var retrieval = await clientB.GetAsync(
            $"/api/tasks/{taskId}"
        );

        Assert.Equal(
            HttpStatusCode.NotFound,
            retrieval.StatusCode
        );

        // User B attempts to modify user A's task.
        using var update = await clientB.PutAsJsonAsync(
            $"/api/tasks/{taskId}",
            new
            {
                title = "Unauthorized modification",
                description = "",
                isCompleted = true
            }
        );

        Assert.Equal(
            HttpStatusCode.NotFound,
            update.StatusCode
        );

        // User B attempts to delete user A's task.
        using var deletion = await clientB.DeleteAsync(
            $"/api/tasks/{taskId}"
        );

        Assert.Equal(
            HttpStatusCode.NotFound,
            deletion.StatusCode
        );

        // User A verifies the task remains unchanged.
        using var ownerResponse = await clientA.GetAsync(
            $"/api/tasks/{taskId}"
        );

        Assert.Equal(
            HttpStatusCode.OK,
            ownerResponse.StatusCode
        );

        var ownerTask = await ownerResponse.Content
            .ReadFromJsonAsync<ApiResponse<TaskResponse>>();

        Assert.NotNull(ownerTask);
        Assert.NotNull(ownerTask.Data);

        Assert.Equal(created.Data, ownerTask.Data);

        // The actual owner can delete the task.
        using var ownerDeletion = await clientA.DeleteAsync(
            $"/api/tasks/{taskId}"
        );

        Assert.Equal(
            HttpStatusCode.OK,
            ownerDeletion.StatusCode
        );
    }
}
