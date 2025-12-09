using Microsoft.AspNetCore.Mvc;
using KanbanApp.Models;
using KanbanApp.Services;

namespace KanbanApp.Controllers;

public class HomeController : Controller
{
    private readonly KanbanService _kanbanService;

    public HomeController(KanbanService kanbanService)
    {
        _kanbanService = kanbanService;
    }

    public IActionResult Index()
    {
        var tasks = _kanbanService.GetAll();
        return View(tasks);
    }

    [HttpPost]
    public IActionResult Create(KanbanTask task)
    {
        if (!string.IsNullOrWhiteSpace(task.Title) && !string.IsNullOrWhiteSpace(task.Assignee))
        {
            _kanbanService.Add(task);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult MoveRight(int id)
    {
        _kanbanService.MoveRight(id);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult UpdateStatus(int id, Models.TaskStatus status)
    {
        _kanbanService.UpdateStatus(id, status);
        return Ok();
    }

    [HttpPost]
    public IActionResult Edit(KanbanTask task)
    {
        if (!string.IsNullOrWhiteSpace(task.Title) && !string.IsNullOrWhiteSpace(task.Assignee))
        {
            _kanbanService.Update(task);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        _kanbanService.Delete(id);
        return RedirectToAction(nameof(Index));
    }

    public IActionResult GetTask(int id)
    {
        var task = _kanbanService.GetById(id);
        if (task == null)
        {
            return NotFound();
        }
        return Json(task);
    }

    [HttpPost]
    public IActionResult ClearAll()
    {
        _kanbanService.Clear();
        return Ok();
    }
}

