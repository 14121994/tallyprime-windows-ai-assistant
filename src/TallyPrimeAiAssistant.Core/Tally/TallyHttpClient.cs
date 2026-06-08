using System.Net.Http.Headers;
using System.Text;
using TallyPrimeAiAssistant.Core.Models;
using TallyPrimeAiAssistant.Core.Phase2.Inventory;

namespace TallyPrimeAiAssistant.Core.Tally;

public sealed class TallyHttpClient : ITallyClient
{
    private readonly HttpClient _httpClient;

    public TallyHttpClient(HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? new HttpClient();
    }

    public async Task<TallyHealth> CheckHealthAsync(TallyConnectionOptions options, CancellationToken cancellationToken = default)
    {
        var endpoint = options.BuildEndpoint().ToString();

        try
        {
            var companies = await ListCompaniesAsync(options, cancellationToken);
            return new TallyHealth
            {
                IsReachable = true,
                Endpoint = endpoint,
                Companies = companies,
                Message = companies.Count == 0
                    ? "Connected to TallyPrime. No loaded companies were returned."
                    : $"Connected to TallyPrime. Found {companies.Count} company record(s)."
            };
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            return new TallyHealth
            {
                IsReachable = false,
                Endpoint = endpoint,
                Message = $"Could not reach TallyPrime at {endpoint}. {exception.Message}"
            };
        }
    }

    public async Task<IReadOnlyList<CompanyInfo>> ListCompaniesAsync(TallyConnectionOptions options, CancellationToken cancellationToken = default)
    {
        var xml = TallyXmlBuilder.BuildCompaniesRequest();
        var response = await SendXmlAsync(options, xml, cancellationToken);
        return TallyXmlParser.ParseCompanies(response);
    }

    public async Task<IReadOnlyList<LedgerInfo>> ListLedgersAsync(TallyConnectionOptions options, string companyName, CancellationToken cancellationToken = default)
    {
        var xml = TallyXmlBuilder.BuildLedgersRequest(companyName);
        var response = await SendXmlAsync(options, xml, cancellationToken);
        return TallyXmlParser.ParseLedgers(response);
    }

    public async Task<IReadOnlyList<StockItemInfo>> ListStockItemsAsync(TallyConnectionOptions options, string companyName, CancellationToken cancellationToken = default)
    {
        var xml = TallyXmlBuilder.BuildStockItemsRequest(companyName);
        var response = await SendXmlAsync(options, xml, cancellationToken);
        return TallyXmlParser.ParseStockItems(response);
    }

    public async Task<(string RequestXml, string ResponseXml)> ExportReportAsync(TallyConnectionOptions options, string companyName, string reportName, CancellationToken cancellationToken = default)
    {
        var xml = TallyXmlBuilder.BuildReportExportRequest(reportName, companyName);
        var response = await SendXmlAsync(options, xml, cancellationToken);
        return (xml, response);
    }

    public async Task<(string RequestXml, TallyImportResult Result)> CreateLedgerAsync(TallyConnectionOptions options, string companyName, LedgerDraft ledger, CancellationToken cancellationToken = default)
    {
        var xml = TallyXmlBuilder.BuildLedgerImportRequest(ledger, companyName);
        var response = await SendXmlAsync(options, xml, cancellationToken);
        return (xml, TallyXmlParser.ParseImportResult(response));
    }

    public async Task<(string RequestXml, TallyImportResult Result)> ImportVoucherAsync(TallyConnectionOptions options, string companyName, VoucherDraft voucher, CancellationToken cancellationToken = default)
    {
        var xml = TallyXmlBuilder.BuildVoucherImportRequest(voucher, companyName);
        var response = await SendXmlAsync(options, xml, cancellationToken);
        return (xml, TallyXmlParser.ParseImportResult(response));
    }

    private async Task<string> SendXmlAsync(TallyConnectionOptions options, string xml, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, options.TimeoutSeconds)));

        using var request = new HttpRequestMessage(HttpMethod.Post, options.BuildEndpoint());
        request.Content = new StringContent(xml, Encoding.UTF8, "text/xml");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/xml"));

        using var response = await _httpClient.SendAsync(request, timeout.Token);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(timeout.Token);
    }
}
