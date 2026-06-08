using TallyPrimeAiAssistant.Core.Models;

namespace TallyPrimeAiAssistant.Core.Phase2.Invoices;

public sealed class InvoiceOcrWorkflow
{
    private readonly IInvoiceOcrEngine _ocrEngine;
    private readonly InvoiceParser _parser;
    private readonly GstValidationService _gstValidation;
    private readonly DuplicateInvoiceService _duplicates;
    private readonly LedgerItemMappingService _mappings;

    public InvoiceOcrWorkflow(
        IInvoiceOcrEngine ocrEngine,
        InvoiceParser parser,
        GstValidationService gstValidation,
        DuplicateInvoiceService duplicates,
        LedgerItemMappingService mappings)
    {
        _ocrEngine = ocrEngine;
        _parser = parser;
        _gstValidation = gstValidation;
        _duplicates = duplicates;
        _mappings = mappings;
    }

    public async Task<InvoiceOcrResult> ExtractAsync(string sourcePath, AssistantSettings settings, CancellationToken cancellationToken = default)
    {
        var extraction = await _ocrEngine.ExtractAsync(sourcePath, settings, cancellationToken);
        if (!extraction.Success)
        {
            var failed = new InvoiceOcrResult
            {
                SourcePath = sourcePath,
                RawText = extraction.Error,
                MeanOcrConfidence = 0,
                ParseConfidence = 0,
                DuplicateMessage = extraction.Error
            };
            failed.GstChecks.Add(new GstCheckMessage { Severity = GstCheckSeverity.Error, Message = extraction.Error });
            return failed;
        }

        var invoice = _parser.Parse(extraction);
        await _mappings.ApplyMappingsAsync(invoice, settings, cancellationToken);
        await _duplicates.MarkDuplicateAsync(invoice, cancellationToken);

        invoice.GstChecks.Clear();
        foreach (var check in _gstValidation.Validate(invoice))
        {
            invoice.GstChecks.Add(check);
        }

        if (invoice.IsDuplicate)
        {
            invoice.GstChecks.Add(new GstCheckMessage { Severity = GstCheckSeverity.Error, Message = invoice.DuplicateMessage });
        }

        return invoice;
    }

    public Task RegisterDuplicateKeyAsync(InvoiceOcrResult invoice, CancellationToken cancellationToken = default)
    {
        return _duplicates.RegisterAsync(invoice, cancellationToken);
    }
}
