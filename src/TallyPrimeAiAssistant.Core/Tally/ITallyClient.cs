using TallyPrimeAiAssistant.Core.Models;
using TallyPrimeAiAssistant.Core.Phase2.Inventory;

namespace TallyPrimeAiAssistant.Core.Tally;

public interface ITallyClient
{
    Task<TallyHealth> CheckHealthAsync(TallyConnectionOptions options, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CompanyInfo>> ListCompaniesAsync(TallyConnectionOptions options, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LedgerInfo>> ListLedgersAsync(TallyConnectionOptions options, string companyName, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StockItemInfo>> ListStockItemsAsync(TallyConnectionOptions options, string companyName, CancellationToken cancellationToken = default);
    Task<(string RequestXml, string ResponseXml)> ExportReportAsync(TallyConnectionOptions options, string companyName, string reportName, CancellationToken cancellationToken = default);
    Task<(string RequestXml, TallyImportResult Result)> CreateLedgerAsync(TallyConnectionOptions options, string companyName, LedgerDraft ledger, CancellationToken cancellationToken = default);
    Task<(string RequestXml, TallyImportResult Result)> ImportVoucherAsync(TallyConnectionOptions options, string companyName, VoucherDraft voucher, CancellationToken cancellationToken = default);
}
