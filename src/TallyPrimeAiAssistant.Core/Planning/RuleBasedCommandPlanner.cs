using System.Globalization;
using System.Text.RegularExpressions;
using TallyPrimeAiAssistant.Core.Models;

namespace TallyPrimeAiAssistant.Core.Planning;

public sealed partial class RuleBasedCommandPlanner : IAiCommandPlanner
{
    public Task<AssistantPlan> CreatePlanAsync(string userText, AssistantSettings settings, CancellationToken cancellationToken = default)
    {
        var normalized = userText.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return Task.FromResult(AssistantPlan.Unsupported(userText));
        }

        var lower = normalized.ToLowerInvariant();
        AssistantPlan plan;

        if (ContainsAny(lower, "health", "status", "connect", "connection"))
        {
            plan = new AssistantPlan
            {
                ToolKind = AssistantToolKind.CheckConnection,
                Title = "Check TallyPrime connection",
                Summary = "Verify that TallyPrime is reachable on the configured local endpoint."
            };
        }
        else if (ContainsAny(lower, "companies", "company list", "loaded company"))
        {
            plan = new AssistantPlan
            {
                ToolKind = AssistantToolKind.ListCompanies,
                Title = "List companies",
                Summary = "Fetch companies visible through the TallyPrime integration endpoint."
            };
        }
        else if (ContainsAny(lower, "list ledgers", "show ledgers", "all ledgers", "ledger list"))
        {
            plan = new AssistantPlan
            {
                ToolKind = AssistantToolKind.ListLedgers,
                Title = "List ledgers",
                CompanyName = settings.DefaultCompany,
                Summary = "Fetch ledger names, groups, and closing balances."
            };
        }
        else if (TryCreateLedgerPlan(normalized, settings, out var ledgerPlan))
        {
            plan = ledgerPlan;
        }
        else if (TryCreateReportPlan(lower, settings, out var reportPlan))
        {
            plan = reportPlan;
        }
        else if (TryCreateVoucherPlan(normalized, lower, settings, out var voucherPlan))
        {
            plan = voucherPlan;
        }
        else
        {
            plan = AssistantPlan.Unsupported(userText);
        }

        FillFields(plan);
        return Task.FromResult(plan);
    }

    private static bool TryCreateLedgerPlan(string userText, AssistantSettings settings, out AssistantPlan plan)
    {
        plan = new AssistantPlan();
        if (!userText.Contains("ledger", StringComparison.OrdinalIgnoreCase)
            || !ContainsAny(userText.ToLowerInvariant(), "create", "add", "new"))
        {
            return false;
        }

        var match = CreateLedgerRegex().Match(userText);
        var name = match.Success ? Clean(match.Groups["name"].Value) : string.Empty;
        var parent = match.Success ? Clean(match.Groups["parent"].Value) : "Sundry Debtors";

        if (string.IsNullOrWhiteSpace(name))
        {
            plan = new AssistantPlan
            {
                ToolKind = AssistantToolKind.None,
                Title = "Create ledger",
                CompanyName = settings.DefaultCompany,
                Summary = "A ledger creation request was detected, but the ledger name was not clear."
            };
            return true;
        }

        var gstin = GstinRegex().Match(userText);
        var ledger = new LedgerDraft
        {
            Name = name,
            MailingName = name,
            Parent = string.IsNullOrWhiteSpace(parent) ? "Sundry Debtors" : parent,
            Gstin = gstin.Success ? gstin.Value.ToUpperInvariant() : string.Empty,
            GstRegistrationType = gstin.Success ? "Regular" : string.Empty
        };

        plan = new AssistantPlan
        {
            ToolKind = AssistantToolKind.CreateLedger,
            Title = $"Create ledger: {ledger.Name}",
            RequiresApproval = true,
            CompanyName = settings.DefaultCompany,
            Ledger = ledger,
            Summary = $"Create ledger \"{ledger.Name}\" under \"{ledger.Parent}\"."
        };

        return true;
    }

    private static bool TryCreateReportPlan(string lower, AssistantSettings settings, out AssistantPlan plan)
    {
        var reportName = lower switch
        {
            var text when text.Contains("trial balance") => "Trial Balance",
            var text when text.Contains("balance sheet") => "Balance Sheet",
            var text when text.Contains("profit") || text.Contains("p&l") => "Profit and Loss",
            var text when text.Contains("outstanding") || text.Contains("receivable") || text.Contains("debtors") => "Bills Receivable",
            var text when text.Contains("payable") || text.Contains("creditors") => "Bills Payable",
            var text when text.Contains("sales register") || text.Contains("sales report") => "Sales Register",
            var text when text.Contains("purchase register") || text.Contains("purchase report") => "Purchase Register",
            var text when text.Contains("cash") && text.Contains("book") => "Cash Book",
            var text when text.Contains("day book") => "Day Book",
            _ => string.Empty
        };

        if (string.IsNullOrWhiteSpace(reportName))
        {
            plan = new AssistantPlan();
            return false;
        }

        plan = new AssistantPlan
        {
            ToolKind = AssistantToolKind.ExportReport,
            Title = $"Export {reportName}",
            CompanyName = settings.DefaultCompany,
            ReportName = reportName,
            Summary = $"Export the TallyPrime \"{reportName}\" report as XML."
        };
        return true;
    }

    private static bool TryCreateVoucherPlan(string userText, string lower, AssistantSettings settings, out AssistantPlan plan)
    {
        plan = new AssistantPlan();

        var voucherType = lower switch
        {
            var text when text.Contains("sales") || text.Contains("invoice") => "Sales",
            var text when text.Contains("purchase") => "Purchase",
            var text when text.Contains("receipt") || text.Contains("received") => "Receipt",
            var text when text.Contains("payment") || text.Contains("paid") => "Payment",
            var text when text.Contains("journal") => "Journal",
            _ => string.Empty
        };

        if (string.IsNullOrWhiteSpace(voucherType)
            || !ContainsAny(lower, "create", "add", "record", "post", "make"))
        {
            return false;
        }

        var party = ExtractParty(userText);
        var amount = ExtractAmount(userText);
        if (string.IsNullOrWhiteSpace(party) || amount <= 0)
        {
            plan = new AssistantPlan
            {
                ToolKind = AssistantToolKind.None,
                Title = $"Draft {voucherType} voucher",
                CompanyName = settings.DefaultCompany,
                Summary = "I detected a voucher request, but it needs a clear party name and amount before it can be posted."
            };
            return true;
        }

        var voucher = new VoucherDraft
        {
            VoucherType = voucherType,
            PartyLedgerName = party,
            Narration = userText
        };

        AddDefaultVoucherLines(voucher, party, amount);

        plan = new AssistantPlan
        {
            ToolKind = AssistantToolKind.CreateVoucher,
            Title = $"Draft {voucherType} voucher",
            RequiresApproval = true,
            CompanyName = settings.DefaultCompany,
            Voucher = voucher,
            Summary = $"Create a {voucherType} voucher for {party} totaling {amount.ToString("0.00", CultureInfo.InvariantCulture)}."
        };

        return true;
    }

    private static void AddDefaultVoucherLines(VoucherDraft voucher, string party, decimal amount)
    {
        switch (voucher.VoucherType)
        {
            case "Sales":
                voucher.LedgerLines.Add(new VoucherLedgerLine { LedgerName = party, Amount = amount, IsDebit = true });
                voucher.LedgerLines.Add(new VoucherLedgerLine { LedgerName = "Sales Accounts", Amount = amount, IsDebit = false });
                break;
            case "Purchase":
                voucher.LedgerLines.Add(new VoucherLedgerLine { LedgerName = "Purchase Accounts", Amount = amount, IsDebit = true });
                voucher.LedgerLines.Add(new VoucherLedgerLine { LedgerName = party, Amount = amount, IsDebit = false });
                break;
            case "Receipt":
                voucher.LedgerLines.Add(new VoucherLedgerLine { LedgerName = "Bank Accounts", Amount = amount, IsDebit = true });
                voucher.LedgerLines.Add(new VoucherLedgerLine { LedgerName = party, Amount = amount, IsDebit = false });
                break;
            case "Payment":
                voucher.LedgerLines.Add(new VoucherLedgerLine { LedgerName = party, Amount = amount, IsDebit = true });
                voucher.LedgerLines.Add(new VoucherLedgerLine { LedgerName = "Bank Accounts", Amount = amount, IsDebit = false });
                break;
            default:
                voucher.LedgerLines.Add(new VoucherLedgerLine { LedgerName = party, Amount = amount, IsDebit = true });
                voucher.LedgerLines.Add(new VoucherLedgerLine { LedgerName = "Suspense Account", Amount = amount, IsDebit = false });
                break;
        }
    }

    private static string ExtractParty(string userText)
    {
        var match = PartyRegex().Match(userText);
        return match.Success ? Clean(match.Groups["party"].Value) : string.Empty;
    }

    private static decimal ExtractAmount(string userText)
    {
        var quantityRate = QuantityRateRegex().Match(userText);
        if (quantityRate.Success
            && TryParseDecimal(quantityRate.Groups["qty"].Value, out var quantity)
            && TryParseDecimal(quantityRate.Groups["rate"].Value, out var rate))
        {
            return quantity * rate;
        }

        var matches = AmountRegex().Matches(userText);
        for (var index = matches.Count - 1; index >= 0; index--)
        {
            if (TryParseDecimal(matches[index].Groups["amount"].Value, out var amount))
            {
                return amount;
            }
        }

        return 0;
    }

    private static bool TryParseDecimal(string value, out decimal amount)
    {
        var clean = value.Replace(",", string.Empty);
        return decimal.TryParse(clean, NumberStyles.Number, CultureInfo.InvariantCulture, out amount);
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
            if (!string.IsNullOrWhiteSpace(plan.Ledger.Gstin))
            {
                plan.Fields.Add(new PlanField { Name = "GSTIN", Value = plan.Ledger.Gstin });
            }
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

    private static bool ContainsAny(string text, params string[] needles)
    {
        return needles.Any(needle => text.Contains(needle, StringComparison.OrdinalIgnoreCase));
    }

    private static string Clean(string value)
    {
        return value.Trim().Trim('"', '\'', '.', ',', ';', ':');
    }

    [GeneratedRegex(@"create\s+(?:a\s+|new\s+)?ledger\s+(?:named\s+|called\s+)?(?<name>.+?)(?:\s+under\s+(?<parent>.+))?$", RegexOptions.IgnoreCase)]
    private static partial Regex CreateLedgerRegex();

    [GeneratedRegex(@"\b[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z][1-9A-Z]Z[0-9A-Z]\b", RegexOptions.IgnoreCase)]
    private static partial Regex GstinRegex();

    [GeneratedRegex(@"(?:for|from|to)\s+(?<party>[A-Za-z0-9&().,\-\s]+?)(?:\s+(?:for|of|amounting|amount|rs\.?|inr|on|dated|with|total|worth|at)\b|$)", RegexOptions.IgnoreCase)]
    private static partial Regex PartyRegex();

    [GeneratedRegex(@"(?<qty>\d+(?:\.\d+)?)\s+[A-Za-z][A-Za-z0-9\s\-]*?\s+(?:at|@)\s*(?:rs\.?|inr|₹)?\s*(?<rate>\d[\d,]*(?:\.\d+)?)", RegexOptions.IgnoreCase)]
    private static partial Regex QuantityRateRegex();

    [GeneratedRegex(@"(?:rs\.?|inr|₹|amount(?:ing)?(?:\s+to)?|total(?:ing)?)\s*(?<amount>\d[\d,]*(?:\.\d+)?)", RegexOptions.IgnoreCase)]
    private static partial Regex AmountRegex();
}
