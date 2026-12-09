namespace TaskBoard.Api;

public enum Status { Todo, Doing, Done }

public enum Priority { Low, Medium, High }

public class TaskItem
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public Status Status { get; set; }
    public Priority Priority { get; set; }
    public int Position { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public record TaskInput(string? Title, string? Description, Priority Priority);

public record MoveInput(Status Status, int Index);
