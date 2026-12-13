namespace WarDudeTaskApi.Validation;

public static class TaskRequestValidator
{
    public static string? Validate(string title, string description)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return "Task title is required.";
        }

        if (title.Length > 100)
        {
            return "Task title cannot exceed 100 characters.";
        }

        if (description.Length > 1000)
        {
            return "Task description cannot exceed 1000 characters.";
        }

        return null;
    }
}
