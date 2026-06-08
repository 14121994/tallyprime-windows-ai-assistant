using TallyPrimeAiAssistant.Core.Models;

namespace TallyPrimeAiAssistant.Core.Services;

public interface IAuditLogService
{
    Task AppendAsync(AuditRecord record, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuditRecord>> ReadRecentAsync(int count, CancellationToken cancellationToken = default);
}
