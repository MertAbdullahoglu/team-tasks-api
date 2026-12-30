using Microsoft.AspNetCore.Mvc;
using TeamTasks.Api.Contracts;
using TeamTasks.Api.Services;

namespace TeamTasks.Api.Controllers
{
    [ApiController]
    [Route("api/tasks")]
    public class TasksController : ControllerBase
    {
        private readonly TaskService _taskService;

        public TasksController(TaskService taskService)
        {
            _taskService = taskService;
        }

        [HttpGet]
        public async Task<PagedResponse<TaskSummaryResponse>> GetList([FromQuery] TaskListQuery query)
        {
            return await _taskService.GetListAsync(query);
        }

        [HttpGet("{id}")]
        public async Task<TaskDetailResponse> Get(int id)
        {
            return await _taskService.GetAsync(id);
        }

        [HttpPost]
        public async Task<ActionResult<TaskDetailResponse>> Create(SaveTaskRequest request)
        {
            var task = await _taskService.CreateAsync(request);
            return CreatedAtAction(nameof(Get), new { id = task.Id }, task);
        }

        [HttpPut("{id}")]
        public async Task<TaskDetailResponse> Update(int id, SaveTaskRequest request)
        {
            return await _taskService.UpdateAsync(id, request);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _taskService.DeleteAsync(id);
            return NoContent();
        }

        [HttpPost("{id}/subtasks")]
        public async Task<ActionResult<SubTaskResponse>> AddSubTask(int id, AddSubTaskRequest request)
        {
            var subTask = await _taskService.AddSubTaskAsync(id, request);
            return CreatedAtAction(nameof(Get), new { id }, subTask);
        }

        [HttpPost("{id}/subtasks/{subTaskId}/complete")]
        public async Task<SubTaskResponse> CompleteSubTask(int id, int subTaskId)
        {
            return await _taskService.CompleteSubTaskAsync(id, subTaskId);
        }

        [HttpPost("{id}/status-changes")]
        public async Task<ActionResult<StatusChangeResponse>> ChangeStatus(int id, ChangeStatusRequest request)
        {
            var change = await _taskService.ChangeStatusAsync(id, request.Status!.Value);
            return CreatedAtAction(nameof(GetStatusChanges), new { id }, change);
        }

        [HttpGet("{id}/status-changes")]
        public async Task<List<StatusChangeResponse>> GetStatusChanges(int id)
        {
            return await _taskService.GetStatusChangesAsync(id);
        }
    }
}
