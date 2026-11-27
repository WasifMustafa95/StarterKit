namespace StarterAPI.Models
{
    public sealed record ApiErrorResponse(int StatusCode, string Message, Dictionary<string, string[]> Errors, string TraceId);
}
