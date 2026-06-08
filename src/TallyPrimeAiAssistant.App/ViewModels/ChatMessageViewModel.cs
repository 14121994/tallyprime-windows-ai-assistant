namespace TallyPrimeAiAssistant.App.ViewModels;

public sealed class ChatMessageViewModel
{
    public string Sender { get; init; } = string.Empty;
    public string Text { get; init; } = string.Empty;
    public bool IsUser { get; init; }
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.Now;
}
