using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WarDudeTaskApi.Data;
using WarDudeTaskApi.Endpoints;
using WarDudeTaskApi.ErrorHandling;
using WarDudeTaskApi.Services;
using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using WarDudeTaskApi.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration
    .GetConnectionString("TaskDatabase")
    ?? throw new InvalidOperationException(
        "TaskDatabase connection string was not found."
    );

builder.Services.AddDbContext<TaskDbContext>(options =>
    options.UseNpgsql(connectionString)
);

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddAuthorization();

builder.Services.AddIdentityApiEndpoints<IdentityUser>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 12;
})
.AddEntityFrameworkStores<TaskDbContext>();


builder.Services.AddScoped<TaskService>();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    // General API protection
    options.GlobalLimiter =
        PartitionedRateLimiter.Create<HttpContext, string>(context =>
        {
            var userId = context.User.FindFirstValue(
                ClaimTypes.NameIdentifier
            );

            var ipAddress = context.Connection.RemoteIpAddress
                ?.ToString() ?? "unknown";

            var key = context.User.Identity?.IsAuthenticated == true
                && !string.IsNullOrWhiteSpace(userId)
                ? $"user:{userId}"
                : $"ip:{ipAddress}";

            return RateLimitPartition.GetFixedWindowLimiter(
                key,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 100,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }
            );
        });

    // Stricter authentication protection
    options.AddPolicy("auth", context =>
    {
        var ipAddress = context.Connection.RemoteIpAddress
            ?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(
            ipAddress,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }
        );
    });

    options.OnRejected = async (context, cancellationToken) =>
    {
        if (context.Lease.TryGetMetadata(
            MetadataName.RetryAfter,
            out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter =
                Math.Ceiling(retryAfter.TotalSeconds)
                    .ToString(CultureInfo.InvariantCulture);
        }

        await context.HttpContext.Response.WriteAsJsonAsync(
            new ApiResponse<object?>(
                "Too many requests. Please try again later.",
                false
            ),
            cancellationToken
        );
    };
});

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer(
        (document, context, cancellationToken) =>
        {
            document.Info.Title = "WarDude Task API";
            document.Info.Version = "v1";
            document.Info.Description =
                "A secure task management REST API built with ASP.NET Core.";

            document.Components ??= new OpenApiComponents();

            document.Components.SecuritySchemes ??=
                new Dictionary<string, IOpenApiSecurityScheme>();

            document.Components.SecuritySchemes["Bearer"] =
                new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    Description = "Enter your access token."
                };

            return Task.CompletedTask;
        });

    options.AddOperationTransformer(
        (operation, context, cancellationToken) =>
        {
            var metadata = context.Description
                .ActionDescriptor.EndpointMetadata;

            var requiresAuthorization =
                metadata.OfType<IAuthorizeData>().Any() &&
                !metadata.OfType<IAllowAnonymous>().Any();

            if (requiresAuthorization)
            {
                operation.Security ??= [];

                operation.Security.Add(
                    new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference(
                            "Bearer",
                            context.Document
                        )] = []
                    }
                );
            }

            return Task.CompletedTask;
        });
});


var keyDirectory =
    builder.Configuration["DataProtection:KeyDirectory"];

if (!string.IsNullOrWhiteSpace(keyDirectory))
{
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(
            new DirectoryInfo(keyDirectory)
        );
}


var app = builder.Build();

if (args.Contains("--migrate=true"))
{
    await using (var scope = app.Services.CreateAsyncScope())
    {
        var db = scope.ServiceProvider
            .GetRequiredService<TaskDbContext>();

        await db.Database.MigrateAsync();

        Console.WriteLine(
            "Database migrations completed successfully."
        );
    }

    await app.DisposeAsync();

    return;
}

app.UseExceptionHandler();

app.UseRouting();

app.UseAuthentication();

app.UseRateLimiter();

app.UseAuthorization();

app.MapGroup("/api/auth")
    .RequireRateLimiting("auth")
    .MapIdentityApi<IdentityUser>();

app.MapTaskEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.Run();

public partial class Program { }
