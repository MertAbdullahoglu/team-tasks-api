namespace TeamTasks.Api.Models
{
    public class StatusChange
    {
        public int Id { get; set; }
        public int TaskItemId { get; set; }
        public TaskItem? TaskItem { get; set; }
        public int ChangedById { get; set; }
        public User? ChangedBy { get; set; }
        public TaskItemStatus FromStatus { get; set; }
        public TaskItemStatus ToStatus { get; set; }
        public DateTime ChangedAt { get; set; }
    }
}
