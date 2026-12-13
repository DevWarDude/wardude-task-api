using WarDudeTaskApi.Validation;
using Xunit;

namespace WarDudeTaskApi.Tests;

public class TaskRequestValidatorTests
{
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void Validate_ShouldRejectEmptyTitle(string title)
    {
        var result = TaskRequestValidator.Validate(
            title,
            "Valid description"
        );

        Assert.Equal("Task title is required.", result);
    }

    [Fact]
    public void Validate_ShouldRejectLongTitle()
    {
        var title = new string('a', 101);

        var result = TaskRequestValidator.Validate(title, "");

        Assert.Equal(
            "Task title cannot exceed 100 characters.",
            result
        );
    }

    [Fact]
    public void Validate_ShouldRejectLongDescription()
    {
        var description = new string('a', 1001);

        var result = TaskRequestValidator.Validate(
            "Learn C#",
            description
        );

        Assert.Equal(
            "Task description cannot exceed 1000 characters.",
            result
        );
    }

    [Fact]
    public void Validate_ShouldAcceptValidTask()
    {
        var result = TaskRequestValidator.Validate(
            "Learn C#",
            "Practice backend development"
        );

        Assert.Null(result);
    }

    [Fact]
    public void Validate_ShouldAcceptEmptyDescription()
    {
        var result = TaskRequestValidator.Validate(
            "Learn C#",
            ""
        );

        Assert.Null(result);
    }

    [Fact]
    public void Validate_ShouldAcceptMaximumLengths()
    {
        var title = new string('a', 100);
        var description = new string('a', 1000);

        var result = TaskRequestValidator.Validate(
            title,
            description
        );

        Assert.Null(result);
    }
}
