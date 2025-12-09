using KanbanApp.Models;

namespace KanbanApp.Services;

public class KanbanService
{
    private readonly List<KanbanTask> _tasks = new();
    private int _nextId = 1;

    public List<KanbanTask> GetAll()
    {
        return _tasks;
    }

    public void Add(KanbanTask task)
    {
        task.Id = _nextId++;
        _tasks.Add(task);
    }

    public void MoveRight(int id)
    {
        var task = _tasks.FirstOrDefault(t => t.Id == id);
        if (task != null && task.Status < Models.TaskStatus.Done)
        {
            task.Status = (Models.TaskStatus)((int)task.Status + 1);
        }
    }

    public void UpdateStatus(int id, Models.TaskStatus newStatus)
    {
        var task = _tasks.FirstOrDefault(t => t.Id == id);
        if (task != null)
        {
            task.Status = newStatus;
        }
    }

    public KanbanTask? GetById(int id)
    {
        return _tasks.FirstOrDefault(t => t.Id == id);
    }

    public void Update(KanbanTask updatedTask)
    {
        var task = _tasks.FirstOrDefault(t => t.Id == updatedTask.Id);
        if (task != null)
        {
            task.Title = updatedTask.Title;
            task.Assignee = updatedTask.Assignee;
            task.Description = updatedTask.Description;
        }
    }

    public void Delete(int id)
    {
        var task = _tasks.FirstOrDefault(t => t.Id == id);
        if (task != null)
        {
            _tasks.Remove(task);
        }
    }

    public void Clear()
    {
        _tasks.Clear();
        _nextId = 1;
    }
}

