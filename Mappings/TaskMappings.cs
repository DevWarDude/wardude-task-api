using WarDudeTaskApi.DTOs;
using WarDudeTaskApi.Models;

namespace WarDudeTaskApi.Mappings;

public static class TaskMappings
{
    public static TaskResponse ToResponse(this TaskItem task)
    {
        return new TaskResponse(
            task.Id,
            task.Title,
            task.Description,
            task.IsCompleted,
            task.CreatedAt
        );
    }
}
