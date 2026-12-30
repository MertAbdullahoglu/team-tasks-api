using Microsoft.AspNetCore.Diagnostics;

namespace TeamTasks.Api.Errors
{
    public class ApiExceptionHandler : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(
            HttpContext context, Exception exception, CancellationToken cancellationToken)
        {
            if (exception is not ApiException apiException)
            {
                // Unexpected errors get the default 500 response.
                return false;
            }

            await Results.Problem(apiException.Message, statusCode: apiException.StatusCode)
                .ExecuteAsync(context);
            return true;
        }
    }
}
