using Microsoft.EntityFrameworkCore;
using TeamTasks.Api.Auth;
using TeamTasks.Api.Contracts;
using TeamTasks.Api.Data;
using TeamTasks.Api.Errors;
using TeamTasks.Api.Models;

namespace TeamTasks.Api.Services
{
    public class TaskService
    {
        private const int MaxActiveTasksPerUser = 3;

        private readonly AppDbContext _db;
        private readonly CurrentUser _currentUser;

        public TaskService(AppDbContext db, CurrentUser currentUser)
        {
            _db = db;
            _currentUser = currentUser;
        }

        public async Task<PagedResponse<TaskSummaryResponse>> GetListAsync(TaskListQuery query)
        {
            IQueryable<TaskItem> tasks = _db.Tasks;

            if (query.Status is not null)
            {
                tasks = tasks.Where(task => task.Status == query.Status);
            }

            if (query.AssigneeId is not null)
            {
                tasks = tasks.Where(task => task.AssigneeId == query.AssigneeId);
            }

            var totalCount = await tasks.CountAsync();
            var items = await tasks
                .OrderBy(task => task.Id)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(task => new TaskSummaryResponse(
                    task.Id,
                    task.Title,
                    task.AssigneeId,
                    task.Assignee!.Name,
                    task.Priority,
                    task.DueDate,
                    task.Status))
                .ToListAsync();

            return new PagedResponse<TaskSummaryResponse>(items, query.Page, query.PageSize, totalCount);
        }

        public async Task<TaskDetailResponse> GetAsync(int id)
        {
            return ToDetail(await FindTaskAsync(id));
        }

        public async Task<TaskDetailResponse> CreateAsync(SaveTaskRequest request)
        {
            var task = new TaskItem
            {
                Title = request.Title!.Trim(),
                Assignee = await FindAssigneeAsync(request.AssigneeId!.Value),
                Priority = request.Priority!.Value,
                DueDate = request.DueDate!.Value
            };

            _db.Tasks.Add(task);
            await _db.SaveChangesAsync();
            return ToDetail(task);
        }

        public async Task<TaskDetailResponse> UpdateAsync(int id, SaveTaskRequest request)
        {
            var task = await FindTaskAsync(id);
            var assignee = await FindAssigneeAsync(request.AssigneeId!.Value);

            // Rule 3 also applies here, otherwise the limit could be passed by reassigning a task.
            if (task.Status == TaskItemStatus.InProgress && assignee.Id != task.AssigneeId)
            {
                await EnsureCanTakeActiveTaskAsync(assignee);
            }

            task.Title = request.Title!.Trim();
            task.Assignee = assignee;
            task.Priority = request.Priority!.Value;
            task.DueDate = request.DueDate!.Value;

            await _db.SaveChangesAsync();
            return ToDetail(task);
        }

        public async Task DeleteAsync(int id)
        {
            var task = await FindTaskAsync(id);
            _db.Tasks.Remove(task);
            await _db.SaveChangesAsync();
        }

        public async Task<SubTaskResponse> AddSubTaskAsync(int taskId, AddSubTaskRequest request)
        {
            var task = await FindTaskAsync(taskId);

            // Otherwise a finished task could have an unfinished subtask (rule 2).
            if (task.Status == TaskItemStatus.Done)
            {
                throw new ApiException(
                    StatusCodes.Status409Conflict, "A subtask cannot be added to a task that is done.");
            }

            var subTask = new SubTask { Title = request.Title!.Trim() };

            task.SubTasks.Add(subTask);
            await _db.SaveChangesAsync();
            return ToResponse(subTask);
        }

        public async Task<SubTaskResponse> CompleteSubTaskAsync(int taskId, int subTaskId)
        {
            var task = await FindTaskAsync(taskId);
            var subTask = task.SubTasks.FirstOrDefault(subTask => subTask.Id == subTaskId)
                ?? throw new ApiException(
                    StatusCodes.Status404NotFound, $"Subtask {subTaskId} was not found in task {taskId}.");

            subTask.IsCompleted = true;
            await _db.SaveChangesAsync();
            return ToResponse(subTask);
        }

        public async Task<StatusChangeResponse> ChangeStatusAsync(int id, TaskItemStatus newStatus)
        {
            var task = await FindTaskAsync(id);
            var user = _currentUser.User;

            // Rule 4: only the assignee or a manager can change the status.
            if (user.Id != task.AssigneeId && user.Role != UserRole.Manager)
            {
                throw new ApiException(
                    StatusCodes.Status403Forbidden,
                    "Only the assignee or a manager can change the status of this task.");
            }

            // Rule 1: the status moves one step forward at a time and never goes back.
            if (newStatus != NextStatus(task.Status))
            {
                throw new ApiException(
                    StatusCodes.Status409Conflict,
                    $"A task cannot move from {task.Status} to {newStatus}.");
            }

            // Rule 2: all subtasks must be completed before the task is done.
            if (newStatus == TaskItemStatus.Done && task.SubTasks.Any(subTask => !subTask.IsCompleted))
            {
                throw new ApiException(
                    StatusCodes.Status409Conflict, "The task has subtasks that are not completed.");
            }

            // Rule 3: the limit belongs to the assignee, not to the user who sends the request.
            if (newStatus == TaskItemStatus.InProgress)
            {
                await EnsureCanTakeActiveTaskAsync(task.Assignee!);
            }

            // Rule 5: every status change is recorded.
            var change = new StatusChange
            {
                ChangedById = user.Id,
                FromStatus = task.Status,
                ToStatus = newStatus,
                ChangedAt = DateTime.UtcNow
            };

            task.StatusChanges.Add(change);
            task.Status = newStatus;

            await _db.SaveChangesAsync();
            return new StatusChangeResponse(
                change.Id, user.Id, user.Name, change.FromStatus, change.ToStatus, change.ChangedAt);
        }

        public async Task<List<StatusChangeResponse>> GetStatusChangesAsync(int taskId)
        {
            // Returns 404 if there is no such task.
            await FindTaskAsync(taskId);

            return await _db.StatusChanges
                .Where(change => change.TaskItemId == taskId)
                .OrderBy(change => change.Id)
                .Select(change => new StatusChangeResponse(
                    change.Id,
                    change.ChangedById,
                    change.ChangedBy!.Name,
                    change.FromStatus,
                    change.ToStatus,
                    change.ChangedAt))
                .ToListAsync();
        }

        private async Task EnsureCanTakeActiveTaskAsync(User assignee)
        {
            var activeTaskCount = await _db.Tasks.CountAsync(
                task => task.AssigneeId == assignee.Id && task.Status == TaskItemStatus.InProgress);

            if (activeTaskCount >= MaxActiveTasksPerUser)
            {
                throw new ApiException(
                    StatusCodes.Status409Conflict,
                    $"{assignee.Name} already has {MaxActiveTasksPerUser} tasks in progress.");
            }
        }

        private static TaskItemStatus? NextStatus(TaskItemStatus status)
        {
            return status switch
            {
                TaskItemStatus.ToDo => TaskItemStatus.InProgress,
                TaskItemStatus.InProgress => TaskItemStatus.Done,
                _ => null
            };
        }

        private async Task<TaskItem> FindTaskAsync(int id)
        {
            return await _db.Tasks
                .Include(task => task.Assignee)
                .Include(task => task.SubTasks)
                .FirstOrDefaultAsync(task => task.Id == id)
                ?? throw new ApiException(StatusCodes.Status404NotFound, $"Task {id} was not found.");
        }

        private async Task<User> FindAssigneeAsync(int userId)
        {
            return await _db.Users.FirstOrDefaultAsync(user => user.Id == userId)
                ?? throw new ApiException(
                    StatusCodes.Status400BadRequest, $"Assignee {userId} does not exist.");
        }

        private static TaskDetailResponse ToDetail(TaskItem task)
        {
            return new TaskDetailResponse(
                task.Id,
                task.Title,
                task.AssigneeId,
                task.Assignee!.Name,
                task.Priority,
                task.DueDate,
                task.Status,
                task.SubTasks.OrderBy(subTask => subTask.Id).Select(ToResponse).ToList());
        }

        private static SubTaskResponse ToResponse(SubTask subTask)
        {
            return new SubTaskResponse(subTask.Id, subTask.Title, subTask.IsCompleted);
        }
    }
}
