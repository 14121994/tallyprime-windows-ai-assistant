using TallyPrimeAiAssistant.Core.Models;

namespace TallyPrimeAiAssistant.Core.Planning;

public interface IAiCommandPlanner
{
    Task<AssistantPlan> CreatePlanAsync(string userText, AssistantSettings settings, CancellationToken cancellationToken = default);
}
