using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using WarDudeTaskApi.DTOs;
using Xunit;

namespace WarDudeTaskApi.Tests;

public class RateLimitingTests
{
    [Theory]
    [InlineData("/api/auth/manage/info", 10)]
    [InlineData("/api/tasks", 100)]
    public async Task Requests_ExceedingLimit_ReturnTooManyRequests(
        string endpoint,
        int permitLimit)
    {
        // Arrange
        using var factory = new WebApplicationFactory<Program>();

        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                HandleCookies = false
            }
        );

        // Consume the available permits.
        for (var i = 0; i < permitLimit; i++)
        {
            using var response = await client.GetAsync(endpoint);

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode
            );
        }

        // Act
        using var rejected = await client.GetAsync(endpoint);

        // Assert
        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            rejected.StatusCode
        );

        Assert.NotNull(rejected.Headers.RetryAfter);

        var result = await rejected.Content
            .ReadFromJsonAsync<ApiResponse<object?>>();

        Assert.NotNull(result);
        Assert.False(result.Success);
    }
}
