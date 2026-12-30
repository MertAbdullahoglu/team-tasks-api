namespace TeamTasks.Api.Contracts
{
    // AverageCompletionHours is null when the user finished no task in the last 30 days.
    public record WorkloadResponse(
        int UserId,
        string UserName,
        int OpenTaskCount,
        int OverdueTaskCount,
        double? AverageCompletionHours);
}
