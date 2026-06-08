using TallyPrimeAiAssistant.Core.Models;

namespace TallyPrimeAiAssistant.Core.Planning;

public sealed class HybridCommandPlanner : IAiCommandPlanner
{
    private readonly IAiCommandPlanner _localPlanner;
    private readonly IAiCommandPlanner _cloudPlanner;

    public HybridCommandPlanner(IAiCommandPlanner? localPlanner = null, IAiCommandPlanner? cloudPlanner = null)
    {
        _localPlanner = localPlanner ?? new RuleBasedCommandPlanner();
        _cloudPlanner = cloudPlanner ?? new OpenAiCompatibleCommandPlanner();
    }

    public async Task<AssistantPlan> CreatePlanAsync(string userText, AssistantSettings settings, CancellationToken cancellationToken = default)
    {
        if (settings.Ai.UseCloudPlanner && !string.IsNullOrWhiteSpace(settings.Ai.ApiKey))
        {
            try
            {
                var cloudPlan = await _cloudPlanner.CreatePlanAsync(userText, settings, cancellationToken);
                if (cloudPlan.ToolKind != AssistantToolKind.None)
                {
                    return cloudPlan;
                }
            }
            catch
            {
                // Fall back to the deterministic planner when the cloud endpoint is offline or misconfigured.
            }
        }

        return await _localPlanner.CreatePlanAsync(userText, settings, cancellationToken);
    }
}
