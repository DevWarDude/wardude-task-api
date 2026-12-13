using WarDudeTaskApi.Models;

namespace WarDudeTaskApi.DTOs;

public record ApiResponse<T>(
    string Message,
    bool Success,
    T? Data = default
);
