namespace TeamTasks.Api.Models
{
    public class TaskItem
    {
        public int Id { get; set; }
        public required string Title { get; set; }
        public TaskPriority Priority { get; set; }
        public DateOnly DueDate { get; set; }
        public TaskItemStatus Status { get; set; } = TaskItemStatus.ToDo;
        public int AssigneeId { get; set; }
        public User? Assignee { get; set; }

        // Görevlerden tüm Alt görevlere ve durum değişikliklerine erişebilmek için listeler.
        public List<SubTask> SubTasks { get; set; } = [];
        public List<StatusChange> StatusChanges { get; set; } = [];
    }
}
