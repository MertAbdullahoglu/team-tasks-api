using TeamTasks.Api.Models;

namespace TeamTasks.Api.Data
{
    // Adds random tasks to measure the workload report. The active task limit is not applied here.
    public static class SampleDataSeeder
    {
        public static void AddTasks(AppDbContext db, int count)
        {
            var random = new Random();
            var userIds = db.Users.Select(user => user.Id).ToList();

            for (var number = 1; number <= count; number++)
            {
                var assigneeId = userIds[random.Next(userIds.Count)];
                db.Tasks.Add(CreateTask(number, assigneeId, random));
            }

            db.SaveChanges();
        }

        // About 30% ToDo, 10% InProgress and 60% Done (finished in the last 90 days).
        private static TaskItem CreateTask(int number, int assigneeId, Random random)
        {
            var now = DateTime.UtcNow;
            var task = new TaskItem
            {
                Title = $"Sample task {number}",
                AssigneeId = assigneeId,
                Priority = (TaskPriority)random.Next(3),
                DueDate = DateOnly.FromDateTime(now).AddDays(random.Next(-30, 30))
            };

            var percent = random.Next(100);
            if (percent < 60)
            {
                var finishedAt = now.AddDays(-90 * random.NextDouble());
                MoveTo(task, TaskItemStatus.InProgress, finishedAt.AddHours(-random.Next(1, 120)));
                MoveTo(task, TaskItemStatus.Done, finishedAt);
            }
            else if (percent < 70)
            {
                MoveTo(task, TaskItemStatus.InProgress, now.AddDays(-10 * random.NextDouble()));
            }

            return task;
        }

        private static void MoveTo(TaskItem task, TaskItemStatus newStatus, DateTime changedAt)
        {
            task.StatusChanges.Add(new StatusChange
            {
                ChangedById = task.AssigneeId,
                FromStatus = task.Status,
                ToStatus = newStatus,
                ChangedAt = changedAt
            });
            task.Status = newStatus;
        }
    }
}
