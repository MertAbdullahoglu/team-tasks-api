using TeamTasks.Api.Models;

namespace TeamTasks.Api.Contracts
{
    public record TaskSummaryResponse(
        int Id,
        string Title,
        int AssigneeId,
        string AssigneeName,
        TaskPriority Priority,
        DateOnly DueDate,
        TaskItemStatus Status);

    public record TaskDetailResponse(
        int Id,
        string Title,
        int AssigneeId,
        string AssigneeName,
        TaskPriority Priority,
        DateOnly DueDate,
        TaskItemStatus Status,
        List<SubTaskResponse> SubTasks);

    public record SubTaskResponse(int Id, string Title, bool IsCompleted);

    public record StatusChangeResponse(
        int Id,
        int ChangedById,
        string ChangedByName,
        TaskItemStatus FromStatus,
        TaskItemStatus ToStatus,
        DateTime ChangedAt);

    public record PagedResponse<T>(List<T> Items, int Page, int PageSize, int TotalCount);
}
