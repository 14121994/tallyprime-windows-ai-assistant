using TallyPrimeAiAssistant.Core.Models;

namespace TallyPrimeAiAssistant.Core.Phase2.Invoices;

public interface IInvoiceOcrEngine
{
    Task<OcrExtractionResult> ExtractAsync(string sourcePath, AssistantSettings settings, CancellationToken cancellationToken = default);
}
