using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using Xunit;

namespace KanbanApp.Tests;

public class KanbanTests : IDisposable
{
    private readonly IWebDriver _driver;
    private readonly WebDriverWait _wait;
    private readonly string BaseUrl;

    public KanbanTests()
    {
        // Use environment variable for Docker, fallback to localhost for local testing
        BaseUrl = Environment.GetEnvironmentVariable("WEBAPP_URL") ?? "http://localhost:5000";
        var options = new ChromeOptions();
        options.AddArgument("--headless=new");
        options.AddArgument("--no-sandbox");
        options.AddArgument("--disable-dev-shm-usage");
        options.AddArgument("--window-size=1920,1080");
        options.AddArgument("--disable-gpu");
        options.AddArgument("--disable-extensions");
        
        _driver = new ChromeDriver(options);
        _driver.Manage().Window.Size = new System.Drawing.Size(1920, 1080);
        _wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(10));
    }
    
    private void ClearAllTasks()
    {
        try
        {
            using var httpClient = new System.Net.Http.HttpClient();
            httpClient.PostAsync($"{BaseUrl}/Home/ClearAll", null).Wait();
            Console.WriteLine("[SETUP] Cleared all tasks from previous tests");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SETUP] Failed to clear tasks: {ex.Message}");
        }
    }
    
    private void ClickElementJS(IWebElement element)
    {
        IJavaScriptExecutor js = (IJavaScriptExecutor)_driver;
        js.ExecuteScript("arguments[0].click();", element);
    }
    
    private void SubmitFormJS(IWebElement button)
    {
        IJavaScriptExecutor js = (IJavaScriptExecutor)_driver;
        Console.WriteLine($"[ACTION] Submitting form via JavaScript...");
        
        // Log form details before submission
        var formAction = (string)js.ExecuteScript("return arguments[0].closest('form').action;", button);
        Console.WriteLine($"[ACTION] Form action: {formAction}");
        
        // Get a reference element that will become stale when page reloads
        var bodyElement = _driver.FindElement(By.TagName("body"));
        
        js.ExecuteScript("arguments[0].closest('form').submit();", button);
        Console.WriteLine($"[ACTION] Form submitted, waiting for page reload...");
        
        // Wait for the page to reload by checking if body becomes stale
        var endTime = DateTime.Now.AddSeconds(5);
        while (DateTime.Now < endTime)
        {
            try
            {
                // Try to access the element - if it throws StaleElementReferenceException, page reloaded
                var text = bodyElement.Text;
                Thread.Sleep(100);
            }
            catch (StaleElementReferenceException)
            {
                Console.WriteLine($"[ACTION] Page reload detected");
                // Wait a bit more for the new page to fully load
                Thread.Sleep(500);
                return;
            }
        }
        
        Console.WriteLine($"[WARNING] Page may not have reloaded after form submission");
    }
    
    private bool ElementContainsText(By locator, string text)
    {
        try
        {
            var element = _driver.FindElement(locator);
            return element.Text.Contains(text);
        }
        catch
        {
            return false;
        }
    }
    
    private bool ElementDoesNotContainText(By locator, string text)
    {
        try
        {
            var element = _driver.FindElement(locator);
            return !element.Text.Contains(text);
        }
        catch (StaleElementReferenceException)
        {
            // Page is updating/reloading, keep waiting
            return false;
        }
        catch (NoSuchElementException)
        {
            // If the column itself is gone, text is not there
            return true;
        }
    }
    
    private void WaitForTextInElement(By locator, string text)
    {
        var endTime = DateTime.Now.AddSeconds(10);
        while (DateTime.Now < endTime)
        {
            if (ElementContainsText(locator, text))
            {
                Console.WriteLine($"[SUCCESS] Found text '{text}' in element {locator}");
                return;
            }
            Thread.Sleep(100);
        }
        
        // Log what we actually found
        try
        {
            var element = _driver.FindElement(locator);
            Console.WriteLine($"[TIMEOUT] Expected text '{text}' in {locator}");
            Console.WriteLine($"[TIMEOUT] Actual content: {element.Text}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[TIMEOUT] Could not find element {locator}: {ex.Message}");
        }
        
        throw new Exception($"Timeout waiting for text '{text}' in element {locator}");
    }
    
    private void WaitForTextNotInElement(By locator, string text)
    {
        var endTime = DateTime.Now.AddSeconds(10);
        while (DateTime.Now < endTime)
        {
            if (ElementDoesNotContainText(locator, text))
            {
                Console.WriteLine($"[SUCCESS] Text '{text}' is no longer in element {locator}");
                return;
            }
            Thread.Sleep(100);
        }
        
        // Log what we actually found
        try
        {
            var element = _driver.FindElement(locator);
            Console.WriteLine($"[TIMEOUT] Expected text '{text}' to disappear from {locator}");
            Console.WriteLine($"[TIMEOUT] Actual content: {element.Text}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[TIMEOUT] Could not find element {locator}: {ex.Message}");
        }
        
        throw new Exception($"Timeout waiting for text '{text}' to disappear from element {locator}");
    }

    [Fact]
    public void CreateAndMoveTask_ShouldUpdateBoard()
    {
        Console.WriteLine("\n========== TEST: CreateAndMoveTask_ShouldUpdateBoard ==========");
        
        // Clear all tasks from previous tests
        ClearAllTasks();
        
        // Navigate to the application
        _driver.Navigate().GoToUrl(BaseUrl);
        Console.WriteLine($"[NAVIGATE] Navigated to {BaseUrl}");
        
        // Enter task details
        var titleInput = _driver.FindElement(By.Id("inputTitle"));
        var assigneeInput = _driver.FindElement(By.Id("inputAssignee"));
        var createButton = _driver.FindElement(By.Id("btnCreate"));

        titleInput.SendKeys("Test Task");
        assigneeInput.SendKeys("User1");
        Console.WriteLine("[ACTION] Creating task 'Test Task'...");
        createButton.Click();

        // Wait for task to appear in To Do column
        Console.WriteLine("[WAIT] Waiting for task to appear in To Do column...");
        WaitForTextInElement(By.Id("colTodo"), "Test Task");
        WaitForTextInElement(By.Id("colTodo"), "User1");

        // Verify task appears in To Do column
        var todoColumn = _driver.FindElement(By.Id("colTodo"));
        Assert.Contains("Test Task", todoColumn.Text);
        Assert.Contains("User1", todoColumn.Text);

        // Find and submit the Move form using JavaScript
        Console.WriteLine("[ACTION] Finding Move button...");
        var moveButton = todoColumn.FindElement(By.ClassName("btn-move-right"));
        Console.WriteLine("[ACTION] Clicking Move button to move task to In Progress...");
        SubmitFormJS(moveButton);

        // Wait for task to move to In Progress
        Console.WriteLine("[WAIT] Waiting for task to appear in In Progress column...");
        WaitForTextInElement(By.Id("colInProgress"), "Test Task");
        WaitForTextNotInElement(By.Id("colTodo"), "Test Task");

        // Verify task moved to In Progress
        var todoColumnAfter = _driver.FindElement(By.Id("colTodo"));
        var inProgressColumn = _driver.FindElement(By.Id("colInProgress"));
        
        Assert.DoesNotContain("Test Task", todoColumnAfter.Text);
        Assert.Contains("Test Task", inProgressColumn.Text);
        Assert.Contains("User1", inProgressColumn.Text);
    }

    [Fact]
    public void EditTask_ShouldUpdateTaskDetails()
    {
        Console.WriteLine("\n========== TEST: EditTask_ShouldUpdateTaskDetails ==========");
        
        // Clear all tasks from previous tests
        ClearAllTasks();
        
        // Navigate and create a task
        _driver.Navigate().GoToUrl(BaseUrl);
        Console.WriteLine($"[NAVIGATE] Navigated to {BaseUrl}");

        var titleInput = _driver.FindElement(By.Id("inputTitle"));
        var assigneeInput = _driver.FindElement(By.Id("inputAssignee"));
        var descriptionInput = _driver.FindElement(By.Id("inputDescription"));
        var createButton = _driver.FindElement(By.Id("btnCreate"));

        titleInput.SendKeys("Original Task");
        assigneeInput.SendKeys("John Doe");
        descriptionInput.SendKeys("Original Description");
        createButton.Click();

        // Wait for task to appear
        WaitForTextInElement(By.Id("colTodo"), "Original Task");

        // Click Edit button using JavaScript
        var todoColumn = _driver.FindElement(By.Id("colTodo"));
        var editButton = todoColumn.FindElement(By.ClassName("btn-edit"));
        ClickElementJS(editButton);

        // Wait for modal to appear and be ready
        Thread.Sleep(300);

        // Edit task details
        var editTitleInput = _driver.FindElement(By.Id("editTitle"));
        var editAssigneeInput = _driver.FindElement(By.Id("editAssignee"));
        var editDescriptionInput = _driver.FindElement(By.Id("editDescription"));

        editTitleInput.Clear();
        editTitleInput.SendKeys("Updated Task");
        
        editAssigneeInput.Clear();
        editAssigneeInput.SendKeys("Jane Smith");
        
        editDescriptionInput.Clear();
        editDescriptionInput.SendKeys("Updated Description");

        // Save changes
        var saveButton = _driver.FindElement(By.CssSelector("#editModal .btn-primary"));
        saveButton.Click();

        // Wait for updated task to appear
        WaitForTextInElement(By.Id("colTodo"), "Updated Task");
        WaitForTextNotInElement(By.Id("colTodo"), "Original Task");

        // Verify updated task
        var todoColumnAfter = _driver.FindElement(By.Id("colTodo"));
        Assert.Contains("Updated Task", todoColumnAfter.Text);
        Assert.Contains("Jane Smith", todoColumnAfter.Text);
        Assert.Contains("Updated Description", todoColumnAfter.Text);
        Assert.DoesNotContain("Original Task", todoColumnAfter.Text);
    }

    [Fact]
    public void DeleteTask_ShouldRemoveTaskFromBoard()
    {
        Console.WriteLine("\n========== TEST: DeleteTask_ShouldRemoveTaskFromBoard ==========");
        
        // Clear all tasks from previous tests
        ClearAllTasks();
        
        // Navigate and create a task
        _driver.Navigate().GoToUrl(BaseUrl);
        Console.WriteLine($"[NAVIGATE] Navigated to {BaseUrl}");

        var titleInput = _driver.FindElement(By.Id("inputTitle"));
        var assigneeInput = _driver.FindElement(By.Id("inputAssignee"));
        var createButton = _driver.FindElement(By.Id("btnCreate"));

        titleInput.SendKeys("Task to Delete");
        assigneeInput.SendKeys("Test User");
        Console.WriteLine("[ACTION] Creating task 'Task to Delete'...");
        createButton.Click();

        // Wait for task to appear
        Console.WriteLine("[WAIT] Waiting for task to appear in To Do column...");
        WaitForTextInElement(By.Id("colTodo"), "Task to Delete");

        // Verify task exists
        var todoColumnBefore = _driver.FindElement(By.Id("colTodo"));
        Assert.Contains("Task to Delete", todoColumnBefore.Text);
        Console.WriteLine("[VERIFY] Task 'Task to Delete' exists in To Do column");

        // Submit the Delete form using JavaScript
        Console.WriteLine("[ACTION] Finding Delete button...");
        var deleteButton = todoColumnBefore.FindElement(By.CssSelector(".btn-danger"));
        Console.WriteLine("[ACTION] Clicking Delete button...");
        SubmitFormJS(deleteButton);

        // Wait for task to be removed
        Console.WriteLine("[WAIT] Waiting for task to be removed from To Do column...");
        WaitForTextNotInElement(By.Id("colTodo"), "Task to Delete");

        // Verify task is removed
        var todoColumnAfter = _driver.FindElement(By.Id("colTodo"));
        Assert.DoesNotContain("Task to Delete", todoColumnAfter.Text);
    }

    [Fact]
    public void CreateMultipleTasks_ShouldDisplayInCorrectColumns()
    {
        Console.WriteLine("\n========== TEST: CreateMultipleTasks_ShouldDisplayInCorrectColumns ==========");
        
        // Clear all tasks from previous tests
        ClearAllTasks();
        
        // Navigate to the application
        _driver.Navigate().GoToUrl(BaseUrl);
        Console.WriteLine($"[NAVIGATE] Navigated to {BaseUrl}");

        // Create first task
        var titleInput = _driver.FindElement(By.Id("inputTitle"));
        var assigneeInput = _driver.FindElement(By.Id("inputAssignee"));
        var createButton = _driver.FindElement(By.Id("btnCreate"));

        titleInput.SendKeys("Task 1");
        assigneeInput.SendKeys("User 1");
        createButton.Click();

        // Wait for first task
        WaitForTextInElement(By.Id("colTodo"), "Task 1");

        // Create second task
        titleInput = _driver.FindElement(By.Id("inputTitle"));
        assigneeInput = _driver.FindElement(By.Id("inputAssignee"));
        createButton = _driver.FindElement(By.Id("btnCreate"));

        titleInput.SendKeys("Task 2");
        assigneeInput.SendKeys("User 2");
        createButton.Click();

        // Wait for second task
        WaitForTextInElement(By.Id("colTodo"), "Task 2");

        // Verify both tasks are in To Do column
        var todoColumn = _driver.FindElement(By.Id("colTodo"));
        Assert.Contains("Task 1", todoColumn.Text);
        Assert.Contains("User 1", todoColumn.Text);
        Assert.Contains("Task 2", todoColumn.Text);
        Assert.Contains("User 2", todoColumn.Text);

        // Submit the Move form for first task using JavaScript
        var moveButtons = _driver.FindElements(By.ClassName("btn-move-right"));
        SubmitFormJS(moveButtons[0]);

        // Wait for Task 1 to move
        WaitForTextInElement(By.Id("colInProgress"), "Task 1");
        WaitForTextNotInElement(By.Id("colTodo"), "Task 1");

        // Verify Task 1 is in In Progress and Task 2 is still in To Do
        var inProgressColumn = _driver.FindElement(By.Id("colInProgress"));
        Assert.Contains("Task 1", inProgressColumn.Text);

        var todoColumnAfter = _driver.FindElement(By.Id("colTodo"));
        Assert.DoesNotContain("Task 1", todoColumnAfter.Text);
        Assert.Contains("Task 2", todoColumnAfter.Text);
    }

    public void Dispose()
    {
        _driver.Quit();
        _driver.Dispose();
    }
}
