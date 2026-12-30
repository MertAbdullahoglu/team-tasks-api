using Microsoft.EntityFrameworkCore;
using TeamTasks.Api.Contracts;
using TeamTasks.Api.Data;

namespace TeamTasks.Api.Services
{
    public class ReportService
    {
        private readonly AppDbContext _db;

        public ReportService(AppDbContext db)
        {
            _db = db;
        }

        // Written in SQL because EF Core cannot translate (finished - started).TotalHours for SQLite,
        // and one query with joins is easier to read here than the LINQ workaround.
        // LEFT JOIN keeps the users who have no tasks.
        // A task starts once and finishes once, so joining its history twice does not repeat the task.
        public async Task<List<WorkloadResponse>> GetWorkloadAsync()
        {
            var now = DateTime.UtcNow;
            var today = DateOnly.FromDateTime(now);
            var finishedSince = now.AddDays(-30);

            return await _db.Database.SqlQuery<WorkloadResponse>($"""
                SELECT
                    u.Id AS UserId,
                    u.Name AS UserName,
                    COUNT(CASE WHEN t.Status <> 'Done' THEN 1 END) AS OpenTaskCount,
                    COUNT(CASE WHEN t.Status <> 'Done' AND t.DueDate < {today} THEN 1 END) AS OverdueTaskCount,
                    ROUND(AVG(CASE WHEN finished.ChangedAt >= {finishedSince}
                        THEN (julianday(finished.ChangedAt) - julianday(started.ChangedAt)) * 24
                        END), 2) AS AverageCompletionHours
                FROM Users u
                LEFT JOIN Tasks t ON t.AssigneeId = u.Id
                LEFT JOIN StatusChanges started
                    ON started.TaskItemId = t.Id AND started.ToStatus = 'InProgress'
                LEFT JOIN StatusChanges finished
                    ON finished.TaskItemId = t.Id AND finished.ToStatus = 'Done'
                GROUP BY u.Id, u.Name
                ORDER BY u.Id
                """).ToListAsync();
        }
    }
}
