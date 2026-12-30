namespace TeamTasks.Api.Errors
{
    // Thrown when a request must be rejected. ApiExceptionHandler turns it into an error response.
    public class ApiException : Exception
    {
        public int StatusCode { get; }

        public ApiException(int statusCode, string message) : base(message)
        {
            StatusCode = statusCode;
        }
    }
}
