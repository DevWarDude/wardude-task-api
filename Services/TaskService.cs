using Microsoft.EntityFrameworkCore;
using WarDudeTaskApi.Data;
using WarDudeTaskApi.DTOs;
using WarDudeTaskApi.Mappings;
using WarDudeTaskApi.Models;

namespace WarDudeTaskApi.Services;

public class TaskService
{
    private readonly TaskDbContext _db;

    public TaskService(TaskDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResponse<TaskResponse>> GetAllAsync(
        string userId,
        string? search,
        bool? isCompleted,
        string sortBy,
        string sortOrder,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        IQueryable<TaskItem> query = _db.Task
            .AsNoTracking()
            .Where(t => t.UserId == userId);

        // Searching
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim()
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");

            var pattern = $"%{term}%";

            query = query.Where(t =>
                EF.Functions.ILike(t.Title, pattern, "\\") ||
                EF.Functions.ILike(t.Description, pattern, "\\"));
        }

        // Filtering
        if (isCompleted.HasValue)
        {
            query = query.Where(t =>
                t.IsCompleted == isCompleted.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        // Sorting
        query = (sortBy, sortOrder) switch
        {
            ("title", "asc") => query.OrderBy(t => t.Title)
                .ThenBy(t => t.Id),

            ("title", "desc") => query.OrderByDescending(t => t.Title)
                .ThenBy(t => t.Id),

            ("createdat", "asc") => query.OrderBy(t => t.CreatedAt)
                .ThenBy(t => t.Id),

            _ => query.OrderByDescending(t => t.CreatedAt)
                .ThenBy(t => t.Id)
        };

        // Pagination
        var offset = checked((page - 1) * pageSize);

        var tasks = await query
            .Skip(offset)
            .Take(pageSize)
            .Select(t => new TaskResponse(
                t.Id,
                t.Title,
                t.Description,
                t.IsCompleted,
                t.CreatedAt
            ))
            .ToListAsync(cancellationToken);

        var totalPages = (int)Math.Ceiling(
            totalCount / (double)pageSize
        );

        return new PagedResponse<TaskResponse>(
            tasks,
            page,
            pageSize,
            totalCount,
            totalPages
        );
    }

    public async Task<TaskResponse?> GetByIdAsync(
        int id,
        string userId,
        CancellationToken cancellationToken)
    {
        return await _db.Task
            .AsNoTracking()
            .Where(t => t.Id == id && t.UserId == userId)
            .Select(t => new TaskResponse(
                t.Id,
                t.Title,
                t.Description,
                t.IsCompleted,
                t.CreatedAt
            ))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<TaskResponse> CreateAsync(
    string userId,
    string title,
    string description,
    CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var task = new TaskItem
        {
            Title = title,
            Description = description,
            UserId = userId,
            CreatedAt = now.AddTicks(
                -(now.Ticks % TimeSpan.TicksPerMicrosecond)
            )
        };

        _db.Task.Add(task);

        await _db.SaveChangesAsync(cancellationToken);

        return task.ToResponse();
    }

    public async Task<TaskResponse?> UpdateAsync(
        int id,
        string userId,
        string title,
        string description,
        bool isCompleted,
        CancellationToken cancellationToken)
    {
        var task = await _db.Task.FirstOrDefaultAsync(
            t => t.Id == id && t.UserId == userId,
            cancellationToken
        );

        if (task is null)
        {
            return null;
        }

        task.Title = title;
        task.Description = description;
        task.IsCompleted = isCompleted;

        await _db.SaveChangesAsync(cancellationToken);

        return task.ToResponse();
    }

    public async Task<bool> DeleteAsync(
        int id,
        string userId,
        CancellationToken cancellationToken)
    {
        var task = await _db.Task.FirstOrDefaultAsync(
            t => t.Id == id && t.UserId == userId,
            cancellationToken
        );

        if (task is null)
        {
            return false;
        }

        _db.Task.Remove(task);

        await _db.SaveChangesAsync(cancellationToken);

        return true;
    }
}
