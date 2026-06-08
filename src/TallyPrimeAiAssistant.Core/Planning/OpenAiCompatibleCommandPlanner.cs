using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using TallyPrimeAiAssistant.Core.Models;

namespace TallyPrimeAiAssistant.Core.Planning;

public sealed class OpenAiCompatibleCommandPlanner : IAiCommandPlanner
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;

    public OpenAiCompatibleCommandPlanner(HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? new HttpClient();
    }

    public async Task<AssistantPlan> CreatePlanAsync(string userText, AssistantSettings settings, CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            model = settings.Ai.Model,
            temperature = 0.1,
            messages = new[]
            {
                new { role = "system", content = BuildSystemPrompt() },
                new { role = "user", content = $"Default company: {settings.DefaultCompany}\nRequest: {userText}" }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, settings.Ai.Endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.Ai.ApiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(payload, SerializerOptions), Encoding.UTF8, "application/json");

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseText = await response.Content.ReadAsStringAsync(cancellationToken);
        using var document = JsonDocument.Parse(responseText);
        var content = document.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        var dto = JsonSerializer.Deserialize<CloudPlanDto>(StripJsonFence(content ?? string.Empty), SerializerOptions);
        return dto is null ? AssistantPlan.Unsupported(userText) : ToPlan(dto, settings);
    }

    private static AssistantPlan ToPlan(CloudPlanDto dto, AssistantSettings settings)
    {
        if (!Enum.TryParse<AssistantToolKind>(dto.ToolKind, ignoreCase: true, out var kind))
        {
            kind = AssistantToolKind.None;
        }

        var plan = new AssistantPlan
        {
            ToolKind = kind,
            Title = string.IsNullOrWhiteSpace(dto.Title) ? kind.ToString() : dto.Title,
            Summary = dto.Summary ?? string.Empty,
            CompanyName = string.IsNullOrWhiteSpace(dto.CompanyName) ? settings.DefaultCompany : dto.CompanyName,
            ReportName = dto.ReportName ?? string.Empty,
            RequiresApproval = kind is AssistantToolKind.CreateLedger or AssistantToolKind.CreateVoucher
        };

        if (dto.Ledger is not null)
        {
            plan.Ledger = new LedgerDraft
            {
                Name = dto.Ledger.Name ?? string.Empty,
                Parent = string.IsNullOrWhiteSpace(dto.Ledger.Parent) ? "Sundry Debtors" : dto.Ledger.Parent,
                MailingName = dto.Ledger.MailingName ?? dto.Ledger.Name ?? string.Empty,
                GstRegistrationType = dto.Ledger.GstRegistrationType ?? string.Empty,
                Gstin = dto.Ledger.Gstin ?? string.Empty,
                StateName = dto.Ledger.StateName ?? string.Empty,
                CountryName = string.IsNullOrWhiteSpace(dto.Ledger.CountryName) ? "India" : dto.Ledger.CountryName,
                OpeningBalance = dto.Ledger.OpeningBalance ?? string.Empty
            };
        }

        if (dto.Voucher is not null)
        {
            var date = DateOnly.FromDateTime(DateTime.Today);
            if (!string.IsNullOrWhiteSpace(dto.Voucher.Date))
            {
                if (DateOnly.TryParse(dto.Voucher.Date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
                {
                    date = parsedDate;
                }
            }

            plan.Voucher = new VoucherDraft
            {
                VoucherType = string.IsNullOrWhiteSpace(dto.Voucher.VoucherType) ? "Journal" : dto.Voucher.VoucherType,
                Date = date,
                VoucherNumber = dto.Voucher.VoucherNumber ?? string.Empty,
                PartyLedgerName = dto.Voucher.PartyLedgerName ?? string.Empty,
                Narration = dto.Voucher.Narration ?? string.Empty
            };

            foreach (var line in dto.Voucher.LedgerLines ?? [])
            {
                plan.Voucher.LedgerLines.Add(new VoucherLedgerLine
                {
                    LedgerName = line.LedgerName ?? string.Empty,
                    Amount = line.Amount,
                    IsDebit = line.IsDebit,
                    BillReference = line.BillReference ?? string.Empty
                });
            }
        }

        FillFields(plan);
        return plan;
    }

    private static string BuildSystemPrompt()
    {
        return """
               You convert user requests into safe TallyPrime assistant tool plans.
               Return only JSON with this shape:
               {
                 "toolKind": "CheckConnection|ListCompanies|ListLedgers|ExportReport|CreateLedger|CreateVoucher|None",
                 "title": "short title",
                 "summary": "plain preview",
                 "companyName": "",
                 "reportName": "",
                 "ledger": {
                   "name": "", "parent": "", "mailingName": "", "gstRegistrationType": "",
                   "gstin": "", "stateName": "", "countryName": "India", "openingBalance": ""
                 },
                 "voucher": {
                   "voucherType": "Sales|Purchase|Receipt|Payment|Journal|Contra|Debit Note|Credit Note",
                   "date": "yyyy-MM-dd",
                   "voucherNumber": "",
                   "partyLedgerName": "",
                   "narration": "",
                   "ledgerLines": [
                     { "ledgerName": "", "amount": 0, "isDebit": true, "billReference": "" }
                   ]
                 }
               }
               For voucher lines, debit lines use isDebit=true and credit lines use isDebit=false.
               Require enough detail for writes; otherwise return toolKind None with a clarification summary.
               """;
    }

    private static void FillFields(AssistantPlan plan)
    {
        plan.Fields.Clear();
        plan.Fields.Add(new PlanField { Name = "Action", Value = plan.ToolKind.ToString() });

        if (!string.IsNullOrWhiteSpace(plan.CompanyName))
        {
            plan.Fields.Add(new PlanField { Name = "Company", Value = plan.CompanyName });
        }

        if (!string.IsNullOrWhiteSpace(plan.ReportName))
        {
            plan.Fields.Add(new PlanField { Name = "Report", Value = plan.ReportName });
        }

        if (plan.Ledger is not null)
        {
            plan.Fields.Add(new PlanField { Name = "Ledger", Value = plan.Ledger.Name });
            plan.Fields.Add(new PlanField { Name = "Parent", Value = plan.Ledger.Parent });
        }

        if (plan.Voucher is not null)
        {
            plan.Fields.Add(new PlanField { Name = "Voucher Type", Value = plan.Voucher.VoucherType });
            plan.Fields.Add(new PlanField { Name = "Date", Value = plan.Voucher.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) });
            plan.Fields.Add(new PlanField { Name = "Party", Value = plan.Voucher.PartyLedgerName });
            plan.Fields.Add(new PlanField { Name = "Debit Total", Value = plan.Voucher.TotalDebit.ToString("0.00", CultureInfo.InvariantCulture) });
            plan.Fields.Add(new PlanField { Name = "Credit Total", Value = plan.Voucher.TotalCredit.ToString("0.00", CultureInfo.InvariantCulture) });
        }
    }

    private static string StripJsonFence(string content)
    {
        var trimmed = content.Trim();
        if (!trimmed.StartsWith("```", StringComparison.Ordinal))
        {
            return trimmed;
        }

        var firstNewLine = trimmed.IndexOf('\n');
        var lastFence = trimmed.LastIndexOf("```", StringComparison.Ordinal);
        if (firstNewLine < 0 || lastFence <= firstNewLine)
        {
            return trimmed;
        }

        return trimmed[(firstNewLine + 1)..lastFence].Trim();
    }

    private sealed class CloudPlanDto
    {
        public string? ToolKind { get; set; }
        public string? Title { get; set; }
        public string? Summary { get; set; }
        public string? CompanyName { get; set; }
        public string? ReportName { get; set; }
        public CloudLedgerDto? Ledger { get; set; }
        public CloudVoucherDto? Voucher { get; set; }
    }

    private sealed class CloudLedgerDto
    {
        public string? Name { get; set; }
        public string? Parent { get; set; }
        public string? MailingName { get; set; }
        public string? GstRegistrationType { get; set; }
        public string? Gstin { get; set; }
        public string? StateName { get; set; }
        public string? CountryName { get; set; }
        public string? OpeningBalance { get; set; }
    }

    private sealed class CloudVoucherDto
    {
        public string? VoucherType { get; set; }
        public string? Date { get; set; }
        public string? VoucherNumber { get; set; }
        public string? PartyLedgerName { get; set; }
        public string? Narration { get; set; }
        public List<CloudVoucherLineDto>? LedgerLines { get; set; }
    }

    private sealed class CloudVoucherLineDto
    {
        public string? LedgerName { get; set; }
        public decimal Amount { get; set; }
        public bool IsDebit { get; set; }
        public string? BillReference { get; set; }
    }
}
