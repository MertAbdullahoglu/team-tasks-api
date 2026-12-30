namespace TeamTasks.Api.Models
{
    public class User
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public UserRole Role { get; set; }
    }
}
