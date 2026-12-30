using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TeamTasks.Tests
{
    public class BusinessRuleTests : IDisposable
    {
        // xUnit creates this class again for every test, so each test starts with an empty database.
        private readonly TestApi _api = new();

        public void Dispose()
        {
            _api.Dispose();
        }

        [Fact]
        public async Task Rule1_StatusMovesForwardOneStepAtATime()
        {
            var taskId = await _api.CreateTaskAsync(TestApi.Mehmet);

            var start = await _api.ChangeStatusAsync(taskId, TestApi.Mehmet, "InProgress");
            var finish = await _api.ChangeStatusAsync(taskId, TestApi.Mehmet, "Done");

            Assert.Equal(HttpStatusCode.Created, start.StatusCode);
            Assert.Equal(HttpStatusCode.Created, finish.StatusCode);
        }

        [Fact]
        public async Task Rule1_StatusCannotSkipAStep()
        {
            var taskId = await _api.CreateTaskAsync(TestApi.Mehmet);

            var response = await _api.ChangeStatusAsync(taskId, TestApi.Mehmet, "Done");

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        }

        [Fact]
        public async Task Rule1_StatusCannotGoBack()
        {
            var taskId = await _api.CreateActiveTaskAsync(TestApi.Mehmet);

            var response = await _api.ChangeStatusAsync(taskId, TestApi.Mehmet, "ToDo");

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        }

        [Fact]
        public async Task Rule2_TaskCannotBeDoneUntilAllSubTasksAreCompleted()
        {
            var taskId = await _api.CreateActiveTaskAsync(TestApi.Mehmet);
            var first = await _api.AddSubTaskAsync(taskId);
            var second = await _api.AddSubTaskAsync(taskId);
            await _api.CompleteSubTaskAsync(taskId, first);

            var tooEarly = await _api.ChangeStatusAsync(taskId, TestApi.Mehmet, "Done");
            await _api.CompleteSubTaskAsync(taskId, second);
            var allCompleted = await _api.ChangeStatusAsync(taskId, TestApi.Mehmet, "Done");

            Assert.Equal(HttpStatusCode.Conflict, tooEarly.StatusCode);
            Assert.Equal(HttpStatusCode.Created, allCompleted.StatusCode);
        }

        [Theory]
        [InlineData(TestApi.Mehmet)]
        [InlineData(TestApi.Ayse)] // the limit also applies to managers
        public async Task Rule3_FourthTaskCannotBeStarted(int assigneeId)
        {
            for (var i = 0; i < 3; i++)
            {
                await _api.CreateActiveTaskAsync(assigneeId);
            }

            var fourthTaskId = await _api.CreateTaskAsync(assigneeId);

            var response = await _api.ChangeStatusAsync(fourthTaskId, TestApi.Ayse, "InProgress");

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        }

        [Fact]
        public async Task Rule3_LimitCannotBePassedByReassigningAnActiveTask()
        {
            for (var i = 0; i < 3; i++)
            {
                await _api.CreateActiveTaskAsync(TestApi.Mehmet);
            }

            var activeTaskId = await _api.CreateActiveTaskAsync(TestApi.Zeynep);
            var waitingTaskId = await _api.CreateTaskAsync(TestApi.Zeynep);

            var active = await _api.ReassignAsync(activeTaskId, TestApi.Mehmet);
            var waiting = await _api.ReassignAsync(waitingTaskId, TestApi.Mehmet);

            Assert.Equal(HttpStatusCode.Conflict, active.StatusCode);
            Assert.Equal(HttpStatusCode.OK, waiting.StatusCode); // it is not in progress yet
        }

        [Theory]
        [InlineData(TestApi.Mehmet, HttpStatusCode.Created)]   // assignee
        [InlineData(TestApi.Ayse, HttpStatusCode.Created)]     // manager
        [InlineData(TestApi.Zeynep, HttpStatusCode.Forbidden)] // another member
        public async Task Rule4_OnlyTheAssigneeOrAManagerCanChangeTheStatus(
            int userId, HttpStatusCode expected)
        {
            var taskId = await _api.CreateTaskAsync(TestApi.Mehmet);

            var response = await _api.ChangeStatusAsync(taskId, userId, "InProgress");

            Assert.Equal(expected, response.StatusCode);
        }

        [Fact]
        public async Task Rule5_OnlySuccessfulStatusChangesAreRecorded()
        {
            var taskId = await _api.CreateTaskAsync(TestApi.Mehmet);
            await _api.ChangeStatusAsync(taskId, TestApi.Zeynep, "InProgress"); // rejected
            await _api.ChangeStatusAsync(taskId, TestApi.Mehmet, "InProgress");
            await _api.ChangeStatusAsync(taskId, TestApi.Ayse, "Done");

            var response = await _api.SendAsync(
                HttpMethod.Get, $"/api/tasks/{taskId}/status-changes", TestApi.Can);
            var history = await response.Content.ReadFromJsonAsync<List<JsonElement>>();

            Assert.Equal(2, history!.Count);

            Assert.Equal("Mehmet", history[0].GetProperty("changedByName").GetString());
            Assert.Equal("ToDo", history[0].GetProperty("fromStatus").GetString());
            Assert.Equal("InProgress", history[0].GetProperty("toStatus").GetString());

            Assert.Equal("Ayşe", history[1].GetProperty("changedByName").GetString());
            Assert.Equal("InProgress", history[1].GetProperty("fromStatus").GetString());
            Assert.Equal("Done", history[1].GetProperty("toStatus").GetString());

            var changedAt = history[1].GetProperty("changedAt").GetDateTime();
            Assert.Equal(DateTime.UtcNow, changedAt, TimeSpan.FromMinutes(1));
        }

        [Theory]
        [InlineData(null)]
        [InlineData(99)]
        public async Task RequestWithoutAKnownUserIsRejected(int? userId)
        {
            var response = await _api.SendAsync(HttpMethod.Get, "/api/tasks", userId);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }
}
