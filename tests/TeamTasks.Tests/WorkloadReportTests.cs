using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using TeamTasks.Api.Contracts;
using TeamTasks.Api.Data;
using TeamTasks.Api.Models;

namespace TeamTasks.Tests
{
    public class WorkloadReportTests : IDisposable
    {
        private readonly TestApi _api = new();

        public void Dispose()
        {
            _api.Dispose();
        }

        [Fact]
        public async Task ReportCountsOpenAndOverdueTasksForEveryUser()
        {
            await _api.CreateTaskAsync(TestApi.Mehmet, dueDate: "2099-01-01");
            await _api.CreateTaskAsync(TestApi.Mehmet, dueDate: "2020-01-01"); // overdue

            // A task that is done is neither open nor overdue, even if its due date has passed.
            AddFinishedTask(TestApi.Mehmet, finishedDaysAgo: 1, durationHours: 10);

            var report = await GetReportAsync();

            Assert.Equal(["Ayşe", "Mehmet", "Zeynep", "Can"], report.Select(row => row.UserName));
            Assert.Equal(2, report[1].OpenTaskCount);
            Assert.Equal(1, report[1].OverdueTaskCount);

            // Zeynep has no tasks but is still in the report.
            Assert.Equal(new WorkloadResponse(TestApi.Zeynep, "Zeynep", 0, 0, null), report[2]);
        }

        [Fact]
        public async Task AverageUsesOnlyTasksFinishedInTheLast30Days()
        {
            AddFinishedTask(TestApi.Mehmet, finishedDaysAgo: 1, durationHours: 10);
            AddFinishedTask(TestApi.Mehmet, finishedDaysAgo: 29, durationHours: 20);
            AddFinishedTask(TestApi.Mehmet, finishedDaysAgo: 31, durationHours: 500);

            var report = await GetReportAsync();

            Assert.Equal(15, report[1].AverageCompletionHours);
        }

        // Written directly to the database because the API always uses the current time.
        private void AddFinishedTask(int userId, int finishedDaysAgo, int durationHours)
        {
            var finishedAt = DateTime.UtcNow.AddDays(-finishedDaysAgo);
            var task = new TaskItem
            {
                Title = "Finished task",
                AssigneeId = userId,
                DueDate = new DateOnly(2020, 1, 1),
                Status = TaskItemStatus.Done,
                StatusChanges =
                [
                    new StatusChange
                    {
                        ChangedById = userId,
                        FromStatus = TaskItemStatus.ToDo,
                        ToStatus = TaskItemStatus.InProgress,
                        ChangedAt = finishedAt.AddHours(-durationHours)
                    },
                    new StatusChange
                    {
                        ChangedById = userId,
                        FromStatus = TaskItemStatus.InProgress,
                        ToStatus = TaskItemStatus.Done,
                        ChangedAt = finishedAt
                    }
                ]
            };

            using var scope = _api.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Tasks.Add(task);
            db.SaveChanges();
        }

        private async Task<List<WorkloadResponse>> GetReportAsync()
        {
            var response = await _api.SendAsync(HttpMethod.Get, "/api/reports/workload", TestApi.Ayse);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<List<WorkloadResponse>>())!;
        }
    }
}
