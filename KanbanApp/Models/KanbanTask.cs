namespace KanbanApp.Models;

public enum TaskStatus
{
    Todo = 0,
    InProgress = 1,
    Done = 2
}

public class KanbanTask
{
    public int Id { get; set; }
    
    public string Title { get; set; } = string.Empty;
    
    public string Assignee { get; set; } = string.Empty;
    
    public string Description { get; set; } = string.Empty;
    
    public TaskStatus Status { get; set; } = TaskStatus.Todo;
}

