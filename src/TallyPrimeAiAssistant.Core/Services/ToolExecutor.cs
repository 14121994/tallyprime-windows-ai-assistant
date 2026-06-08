using System.Text;
using TallyPrimeAiAssistant.Core.Models;
using TallyPrimeAiAssistant.Core.Tally;

namespace TallyPrimeAiAssistant.Core.Services;

public sealed class ToolExecutor
{
    private readonly ITallyClient _tallyClient;
    private readonly IAuditLogService _auditLog;

    public ToolExecutor(ITallyClient tallyClient, IAuditLogService auditLog)
    {
        _tallyClient = tallyClient;
        _auditLog = auditLog;
    }

    public async Task<ToolExecutionResult> ExecuteAsync(
        AssistantPlan plan,
        AssistantSettings settings,
        string userText,
        bool approved = false,
        CancellationToken cancellationToken = default)
    {
        if (plan.RequiresApproval && settings.RequireApprovalForWrites && !approved)
        {
            return ToolExecutionResult.Fail("This action needs approval before it can write to TallyPrime.");
        }

        var audit = new AuditRecord
        {
            UserText = userText,
            PlanTitle = plan.Title,
            ToolKind = plan.ToolKind,
            RequiredApproval = plan.RequiresApproval,
            Approved = approved
        };

        try
        {
            var result = await ExecuteCoreAsync(plan, settings, cancellationToken);
            audit.RequestXml = result.RawRequest;
            audit.ResponseText = result.RawResponse;
            audit.Success = result.Success;
            audit.Error = result.Success ? string.Empty : result.UserMessage;
            await _auditLog.AppendAsync(audit, cancellationToken);
            return result;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            var failed = ToolExecutionResult.Fail(exception.Message);
            audit.Success = false;
            audit.Error = exception.Message;
            await _auditLog.AppendAsync(audit, cancellationToken);
            return failed;
        }
    }

    private async Task<ToolExecutionResult> ExecuteCoreAsync(AssistantPlan plan, AssistantSettings settings, CancellationToken cancellationToken)
    {
        var companyName = FirstNonBlank(plan.CompanyName, settings.DefaultCompany);

        return plan.ToolKind switch
        {
            AssistantToolKind.CheckConnection => await CheckConnectionAsync(settings, cancellationToken),
            AssistantToolKind.ListCompanies => await ListCompaniesAsync(settings, cancellationToken),
            AssistantToolKind.ListLedgers => await ListLedgersAsync(settings, companyName, cancellationToken),
            AssistantToolKind.ExportReport => await ExportReportAsync(settings, companyName, plan.ReportName, cancellationToken),
            AssistantToolKind.CreateLedger => await CreateLedgerAsync(settings, companyName, plan.Ledger, cancellationToken),
            AssistantToolKind.CreateVoucher => await CreateVoucherAsync(settings, companyName, plan.Voucher, cancellationToken),
            _ => ToolExecutionResult.Fail(plan.Summary)
        };
    }

    private async Task<ToolExecutionResult> CheckConnectionAsync(AssistantSettings settings, CancellationToken cancellationToken)
    {
        var health = await _tallyClient.CheckHealthAsync(settings.Tally, cancellationToken);
        var companies = health.Companies.Count == 0
            ? string.Empty
            : Environment.NewLine + string.Join(Environment.NewLine, health.Companies.Select(company => $"  - {company.Name}"));

        return health.IsReachable
            ? ToolExecutionResult.Ok($"{health.Message}{companies}")
            : ToolExecutionResult.Fail(health.Message);
    }

    private async Task<ToolExecutionResult> ListCompaniesAsync(AssistantSettings settings, CancellationToken cancellationToken)
    {
        var companies = await _tallyClient.ListCompaniesAsync(settings.Tally, cancellationToken);
        if (companies.Count == 0)
        {
            return ToolExecutionResult.Ok("Connected, but TallyPrime did not return any companies.");
        }

        return ToolExecutionResult.Ok("Companies:" + Environment.NewLine + string.Join(Environment.NewLine, companies.Select(company => $"  - {company.Name}")));
    }

    private async Task<ToolExecutionResult> ListLedgersAsync(AssistantSettings settings, string companyName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(companyName))
        {
            return ToolExecutionResult.Fail("Set a default company before listing ledgers.");
        }

        var ledgers = await _tallyClient.ListLedgersAsync(settings.Tally, companyName, cancellationToken);
        if (ledgers.Count == 0)
        {
            return ToolExecutionResult.Ok("No ledgers were returned for the selected company.");
        }

        var builder = new StringBuilder();
        builder.AppendLine($"Ledgers in {companyName}:");
        foreach (var ledger in ledgers.Take(80))
        {
            builder.Append("  - ").Append(ledger.Name);
            if (!string.IsNullOrWhiteSpace(ledger.Parent))
            {
                builder.Append(" [").Append(ledger.Parent).Append(']');
            }

            if (!string.IsNullOrWhiteSpace(ledger.ClosingBalance))
            {
                builder.Append(" = ").Append(ledger.ClosingBalance);
            }

            builder.AppendLine();
        }

        if (ledgers.Count > 80)
        {
            builder.AppendLine($"  ... and {ledgers.Count - 80} more.");
        }

        return ToolExecutionResult.Ok(builder.ToString());
    }

    private async Task<ToolExecutionResult> ExportReportAsync(AssistantSettings settings, string companyName, string reportName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(companyName))
        {
            return ToolExecutionResult.Fail("Set a default company before exporting reports.");
        }

        if (string.IsNullOrWhiteSpace(reportName))
        {
            return ToolExecutionResult.Fail("No report name was selected.");
        }

        var (request, response) = await _tallyClient.ExportReportAsync(settings.Tally, companyName, reportName, cancellationToken);
        var preview = TallyXmlParser.GetShortText(response, settings.CommandPreviewMaxCharacters);
        return ToolExecutionResult.Ok($"{reportName} XML exported from {companyName}:{Environment.NewLine}{preview}", request, response);
    }

    private async Task<ToolExecutionResult> CreateLedgerAsync(AssistantSettings settings, string companyName, LedgerDraft? ledger, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(companyName))
        {
            return ToolExecutionResult.Fail("Set a default company before creating a ledger.");
        }

        if (ledger is null || string.IsNullOrWhiteSpace(ledger.Name))
        {
            return ToolExecutionResult.Fail("The ledger draft is missing a name.");
        }

        var (request, result) = await _tallyClient.CreateLedgerAsync(settings.Tally, companyName, ledger, cancellationToken);
        var message = result.Success
            ? $"Ledger \"{ledger.Name}\" was sent to TallyPrime. Created: {result.Created}, Altered: {result.Altered}."
            : $"TallyPrime rejected the ledger. {result.LineError}";

        return result.Success
            ? ToolExecutionResult.Ok(message, request, result.RawResponse)
            : ToolExecutionResult.Fail(message, request, result.RawResponse);
    }

    private async Task<ToolExecutionResult> CreateVoucherAsync(AssistantSettings settings, string companyName, VoucherDraft? voucher, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(companyName))
        {
            return ToolExecutionResult.Fail("Set a default company before creating a voucher.");
        }

        if (voucher is null)
        {
            return ToolExecutionResult.Fail("The voucher draft is missing.");
        }

        if (!voucher.IsBalanced)
        {
            return ToolExecutionResult.Fail("The voucher is not balanced. Debit and credit totals must match before posting.");
        }

        var (request, result) = await _tallyClient.ImportVoucherAsync(settings.Tally, companyName, voucher, cancellationToken);
        var message = result.Success
            ? $"Voucher was sent to TallyPrime. Created: {result.Created}, Altered: {result.Altered}."
            : $"TallyPrime rejected the voucher. {result.LineError}";

        return result.Success
            ? ToolExecutionResult.Ok(message, request, result.RawResponse)
            : ToolExecutionResult.Fail(message, request, result.RawResponse);
    }

    private static string FirstNonBlank(params string[] values)
    {
        return values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? string.Empty;
    }
}
