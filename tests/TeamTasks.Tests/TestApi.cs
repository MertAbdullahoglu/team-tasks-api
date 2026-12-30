using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TeamTasks.Tests
{
    // Runs the API in memory with its own temporary SQLite file, so tests do not affect each other.
    public class TestApi : WebApplicationFactory<Program>
    {
        public const int Ayse = 1; // manager
        public const int Mehmet = 2;
        public const int Zeynep = 3;
        public const int Can = 4;

        private readonly string _databasePath =
            Path.Combine(Path.GetTempPath(), $"teamtasks-test-{Guid.NewGuid()}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("ConnectionStrings:Default", $"Data Source={_databasePath};Pooling=False");
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            File.Delete(_databasePath);
        }

        public async Task<HttpResponseMessage> SendAsync(
            HttpMethod method, string url, int? userId, object? body = null)
        {
            var request = new HttpRequestMessage(method, url);
            if (userId is not null)
            {
                request.Headers.Add("X-User-Id", userId.ToString());
            }

            if (body is not null)
            {
                request.Content = JsonContent.Create(body);
            }

            return await CreateClient().SendAsync(request);
        }

        public async Task<int> CreateTaskAsync(int assigneeId, string dueDate = "2099-01-01")
        {
            var response = await SendAsync(
                HttpMethod.Post, "/api/tasks", Ayse, NewTask(assigneeId, dueDate));
            response.EnsureSuccessStatusCode();
            return await ReadIdAsync(response);
        }

        // The manager starts the task, so the assignee does not matter.
        public async Task<int> CreateActiveTaskAsync(int assigneeId)
        {
            var taskId = await CreateTaskAsync(assigneeId);
            var response = await ChangeStatusAsync(taskId, Ayse, "InProgress");
            response.EnsureSuccessStatusCode();
            return taskId;
        }

        public async Task<int> AddSubTaskAsync(int taskId)
        {
            var response = await SendAsync(
                HttpMethod.Post, $"/api/tasks/{taskId}/subtasks", Ayse, new { title = "Subtask" });
            response.EnsureSuccessStatusCode();
            return await ReadIdAsync(response);
        }

        public async Task CompleteSubTaskAsync(int taskId, int subTaskId)
        {
            var response = await SendAsync(
                HttpMethod.Post, $"/api/tasks/{taskId}/subtasks/{subTaskId}/complete", Ayse);
            response.EnsureSuccessStatusCode();
        }

        public Task<HttpResponseMessage> ChangeStatusAsync(int taskId, int userId, string status)
        {
            return SendAsync(HttpMethod.Post, $"/api/tasks/{taskId}/status-changes", userId, new { status });
        }

        public Task<HttpResponseMessage> ReassignAsync(int taskId, int newAssigneeId)
        {
            return SendAsync(HttpMethod.Put, $"/api/tasks/{taskId}", Ayse, NewTask(newAssigneeId, "2099-01-01"));
        }

        private static object NewTask(int assigneeId, string dueDate)
        {
            return new { title = "Task", assigneeId, priority = "Medium", dueDate };
        }

        private static async Task<int> ReadIdAsync(HttpResponseMessage response)
        {
            var created = await response.Content.ReadFromJsonAsync<CreatedItem>();
            return created!.Id;
        }

        private record CreatedItem(int Id);
    }
}
