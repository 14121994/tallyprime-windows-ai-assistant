namespace TallyPrimeAiAssistant.Core.Models;

public sealed class AssistantSettings
{
    public TallyConnectionOptions Tally { get; set; } = new();
    public AiProviderOptions Ai { get; set; } = new();
    public OcrOptions Ocr { get; set; } = new();
    public LedgerMappingOptions Ledgers { get; set; } = new();
    public string DefaultCompany { get; set; } = string.Empty;
    public bool RequireApprovalForWrites { get; set; } = true;
    public int CommandPreviewMaxCharacters { get; set; } = 6_000;
}

public sealed class TallyConnectionOptions
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 9000;
    public string Scheme { get; set; } = "http";
    public int TimeoutSeconds { get; set; } = 20;

    public Uri BuildEndpoint()
    {
        var builder = new UriBuilder(Scheme, Host, Port);
        return builder.Uri;
    }
}

public sealed class AiProviderOptions
{
    public bool UseCloudPlanner { get; set; }
    public string Endpoint { get; set; } = "https://api.openai.com/v1/chat/completions";
    public string Model { get; set; } = "gpt-4.1-mini";
    public string ApiKey { get; set; } = string.Empty;
}

public sealed class OcrOptions
{
    public string TesseractPath { get; set; } = "tesseract";
    public string PopplerPdftoppmPath { get; set; } = "pdftoppm";
    public string Language { get; set; } = "eng";
    public int PdfRenderDpi { get; set; } = 300;
    public decimal MinimumReviewConfidence { get; set; } = 0.70m;
}

public sealed class LedgerMappingOptions
{
    public string DefaultBankLedger { get; set; } = "Bank Accounts";
    public string DefaultCashLedger { get; set; } = "Cash";
    public string DefaultSalesLedger { get; set; } = "Sales Accounts";
    public string DefaultPurchaseLedger { get; set; } = "Purchase Accounts";
    public string DefaultInputCgstLedger { get; set; } = "Input CGST";
    public string DefaultInputSgstLedger { get; set; } = "Input SGST";
    public string DefaultInputIgstLedger { get; set; } = "Input IGST";
    public string DefaultOutputCgstLedger { get; set; } = "Output CGST";
    public string DefaultOutputSgstLedger { get; set; } = "Output SGST";
    public string DefaultOutputIgstLedger { get; set; } = "Output IGST";
    public string DefaultInventoryPurchaseLedger { get; set; } = "Purchase Accounts";
    public string DefaultInventorySalesLedger { get; set; } = "Sales Accounts";
}
