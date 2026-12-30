-- Puts back the indexes EF Core creates on its own, to compare them with the report indexes.
-- Run it on a copy of the database.
DROP INDEX IX_Tasks_AssigneeId_Status_DueDate;
DROP INDEX IX_StatusChanges_TaskItemId_ToStatus_ChangedAt;
CREATE INDEX IX_Tasks_AssigneeId ON Tasks (AssigneeId);
CREATE INDEX IX_StatusChanges_TaskItemId ON StatusChanges (TaskItemId);
