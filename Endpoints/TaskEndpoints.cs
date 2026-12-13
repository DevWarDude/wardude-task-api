using System.Security.Claims;
using WarDudeTaskApi.DTOs;
using WarDudeTaskApi.Services;
using WarDudeTaskApi.Validation;

namespace WarDudeTaskApi.Endpoints;

public static class TaskEndpoints
{
    public static void MapTaskEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/tasks")
            .RequireAuthorization()
            .WithTags("Tasks");

        group.MapGet("", GetAllTasks)
            .WithName("GetAllTasks")
            .WithSummary("Retrieve the authenticated user's tasks")
            .Produces<ApiResponse<PagedResponse<TaskResponse>>>(200)
            .Produces<ApiResponse<object?>>(400)
            .Produces(401)
            .Produces<ApiResponse<object?>>(429);

        group.MapGet("/{id:int}", GetTaskById)
            .WithName("GetTaskById")
            .WithSummary("Retrieve a task by ID")
            .Produces<ApiResponse<TaskResponse>>(200)
            .Produces(401)
            .Produces<ApiResponse<object?>>(404)
            .Produces<ApiResponse<object?>>(429);

        group.MapPost("", CreateTask)
            .WithName("CreateTask")
            .WithSummary("Create a new task")
            .Produces<ApiResponse<TaskResponse>>(201)
            .Produces<ApiResponse<object?>>(400)
            .Produces(401)
            .Produces<ApiResponse<object?>>(429);

        group.MapPut("/{id:int}", UpdateTask)
            .WithName("UpdateTask")
            .WithSummary("Update an existing task")
            .Produces<ApiResponse<TaskResponse>>(200)
            .Produces<ApiResponse<object?>>(400)
            .Produces(401)
            .Produces<ApiResponse<object?>>(404)
            .Produces<ApiResponse<object?>>(429);

        group.MapDelete("/{id:int}", DeleteTask)
            .WithName("DeleteTask")
            .WithSummary("Delete an existing task")
            .Produces<ApiResponse<object?>>(200)
            .Produces(401)
            .Produces<ApiResponse<object?>>(404)
            .Produces<ApiResponse<object?>>(429);
    }

    private static async Task<IResult> GetAllTasks(
        TaskService service,
        ClaimsPrincipal user,
        CancellationToken cancellationToken,
        string? search = null,
        bool? isCompleted = null,
        string? sortBy = null,
        string? sortOrder = null,
        int page = 1,
        int pageSize = 10)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Results.Unauthorized();
        }

        if (page < 1)
        {
            return Results.BadRequest(new ApiResponse<object?>(
                "Page must be greater than or equal to 1.",
                false
            ));
        }

        if (pageSize < 1 || pageSize > 100)
        {
            return Results.BadRequest(new ApiResponse<object?>(
                "Page size must be between 1 and 100.",
                false
            ));
        }

        var offset = ((long)page - 1) * pageSize;

        if (offset > int.MaxValue)
        {
            return Results.BadRequest(new ApiResponse<object?>(
                "Page number is too large.",
                false
            ));
        }

        sortBy = sortBy?.Trim().ToLowerInvariant() ?? "createdat";
        sortOrder = sortOrder?.Trim().ToLowerInvariant() ?? "desc";

        if (sortBy is not ("title" or "createdat"))
        {
            return Results.BadRequest(new ApiResponse<object?>(
                "Invalid sort field. Use title or createdAt.",
                false
            ));
        }

        if (sortOrder is not ("asc" or "desc"))
        {
            return Results.BadRequest(new ApiResponse<object?>(
                "Invalid sort order. Use asc or desc.",
                false
            ));
        }

        var response = await service.GetAllAsync(
            userId,
            search,
            isCompleted,
            sortBy,
            sortOrder,
            page,
            pageSize,
            cancellationToken
        );

        return Results.Ok(new ApiResponse<PagedResponse<TaskResponse>>(
            "Tasks retrieved successfully.",
            true,
            response
        ));
    }

    private static async Task<IResult> GetTaskById(
        int id,
        TaskService service,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Results.Unauthorized();
        }

        var task = await service.GetByIdAsync(
            id,
            userId,
            cancellationToken
        );

        if (task is null)
        {
            return Results.NotFound(new ApiResponse<object?>(
                $"Task with ID {id} was not found.",
                false
            ));
        }

        return Results.Ok(new ApiResponse<TaskResponse>(
            "Task retrieved successfully.",
            true,
            task
        ));
    }

    private static async Task<IResult> CreateTask(
        CreateTaskRequest request,
        TaskService service,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Results.Unauthorized();
        }

        var title = request.Title?.Trim() ?? string.Empty;
        var description = request.Description?.Trim() ?? string.Empty;

        var validationError = TaskRequestValidator.Validate(
            title,
            description
        );

        if (validationError is not null)
        {
            return Results.BadRequest(new ApiResponse<object?>(
                validationError,
                false
            ));
        }

        var task = await service.CreateAsync(
            userId,
            title,
            description,
            cancellationToken
        );

        return Results.Created(
            $"/api/tasks/{task.Id}",
            new ApiResponse<TaskResponse>(
                "Task created successfully.",
                true,
                task
            )
        );
    }

    private static async Task<IResult> UpdateTask(
        int id,
        UpdateTaskRequest request,
        TaskService service,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Results.Unauthorized();
        }

        var title = request.Title?.Trim() ?? string.Empty;
        var description = request.Description?.Trim() ?? string.Empty;

        var validationError = TaskRequestValidator.Validate(
            title,
            description
        );

        if (validationError is not null)
        {
            return Results.BadRequest(new ApiResponse<object?>(
                validationError,
                false
            ));
        }

        if (request.IsCompleted is null)
        {
            return Results.BadRequest(new ApiResponse<object?>(
                "Task completion status is required.",
                false
            ));
        }

        var task = await service.UpdateAsync(
            id,
            userId,
            title,
            description,
            request.IsCompleted.Value,
            cancellationToken
        );

        if (task is null)
        {
            return Results.NotFound(new ApiResponse<object?>(
                $"Task with ID {id} was not found.",
                false
            ));
        }

        return Results.Ok(new ApiResponse<TaskResponse>(
            "Task updated successfully.",
            true,
            task
        ));
    }

    private static async Task<IResult> DeleteTask(
        int id,
        TaskService service,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Results.Unauthorized();
        }

        var deleted = await service.DeleteAsync(
            id,
            userId,
            cancellationToken
        );

        if (!deleted)
        {
            return Results.NotFound(new ApiResponse<object?>(
                $"Task with ID {id} was not found.",
                false
            ));
        }

        return Results.Ok(new ApiResponse<object?>(
            "Task deleted successfully.",
            true
        ));
    }
}
