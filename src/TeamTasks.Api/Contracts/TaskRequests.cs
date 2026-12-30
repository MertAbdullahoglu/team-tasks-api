using System.ComponentModel.DataAnnotations;
using TeamTasks.Api.Models;

namespace TeamTasks.Api.Contracts
{
    // Used for both create and update. Status is not here because it has its own rules.
    // Values are nullable so that a missing field gives an error instead of a silent default.
    public record SaveTaskRequest(
        [Required, MaxLength(200)] string? Title,
        [Required] int? AssigneeId,
        [Required] TaskPriority? Priority,
        [Required] DateOnly? DueDate);

    public record AddSubTaskRequest(
        [Required, MaxLength(200)] string? Title);

    public record ChangeStatusRequest(
        [Required] TaskItemStatus? Status);

    public record TaskListQuery(
        TaskItemStatus? Status,
        int? AssigneeId,
        [Range(1, 1_000_000)] int Page = 1,
        [Range(1, 100)] int PageSize = 20);
}
