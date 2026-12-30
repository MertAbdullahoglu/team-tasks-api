using Microsoft.EntityFrameworkCore;
using TeamTasks.Api.Contracts;
using TeamTasks.Api.Data;
using TeamTasks.Api.Errors;
using TeamTasks.Api.Models;

namespace TeamTasks.Api.Services
{
    public class TaskService
    {
        private readonly AppDbContext _db;

        public TaskService(AppDbContext db)
        {
            _db = db;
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

            task.Title = request.Title!.Trim();
            task.Assignee = await FindAssigneeAsync(request.AssigneeId!.Value);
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
