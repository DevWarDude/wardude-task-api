namespace WarDudeTaskApi.DTOs;

public record UpdateTaskRequest(
    string? Title = null,
    string? Description = null,
    bool? IsCompleted = null
);
