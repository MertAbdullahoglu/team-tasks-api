using Microsoft.EntityFrameworkCore;
using TeamTasks.Api.Data;

namespace TeamTasks.Api.Auth
{
    // Finds the user from the X-User-Id header and rejects the request if there is none.
    public class CurrentUserMiddleware
    {
        private const string HeaderName = "X-User-Id";

        private readonly RequestDelegate _next;

        public CurrentUserMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, AppDbContext db, CurrentUser currentUser)
        {
            if (!int.TryParse(context.Request.Headers[HeaderName], out var userId))
            {
                await RejectAsync(context, $"The {HeaderName} header is required and must be a user id.");
                return;
            }

            var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            if (user is null)
            {
                await RejectAsync(context, $"User {userId} was not found.");
                return;
            }

            currentUser.User = user;
            await _next(context);
        }

        private static Task RejectAsync(HttpContext context, string reason)
        {
            return Results.Problem(reason, statusCode: StatusCodes.Status401Unauthorized)
                .ExecuteAsync(context);
        }
    }
}
