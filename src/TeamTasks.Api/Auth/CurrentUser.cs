using TeamTasks.Api.Models;

namespace TeamTasks.Api.Auth
{
    // Holds the user who sent the current request. Filled by CurrentUserMiddleware.
    public class CurrentUser
    {
        private User? _user;

        public User User
        {
            get => _user ?? throw new InvalidOperationException("The current user has not been set.");
            set => _user = value;
        }
    }
}
