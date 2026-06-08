namespace TallyPrimeAiAssistant.Core.Models;

public sealed class CompanyInfo
{
    public string Name { get; set; } = string.Empty;
}

public sealed class TallyHealth
{
    public bool IsReachable { get; set; }
    public string Endpoint { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public IReadOnlyList<CompanyInfo> Companies { get; set; } = Array.Empty<CompanyInfo>();
}

public sealed class TallyImportResult
{
    public bool Success => Errors == 0 && string.IsNullOrWhiteSpace(LineError);
    public int Created { get; set; }
    public int Altered { get; set; }
    public int Deleted { get; set; }
    public int Errors { get; set; }
    public string LineError { get; set; } = string.Empty;
    public string RawResponse { get; set; } = string.Empty;
}

public sealed class ToolExecutionResult
{
    public bool Success { get; set; }
    public string UserMessage { get; set; } = string.Empty;
    public string RawRequest { get; set; } = string.Empty;
    public string RawResponse { get; set; } = string.Empty;

    public static ToolExecutionResult Ok(string message, string request = "", string response = "")
    {
        return new ToolExecutionResult
        {
            Success = true,
            UserMessage = message,
            RawRequest = request,
            RawResponse = response
        };
    }

    public static ToolExecutionResult Fail(string message, string request = "", string response = "")
    {
        return new ToolExecutionResult
        {
            Success = false,
            UserMessage = message,
            RawRequest = request,
            RawResponse = response
        };
    }
}
