namespace PrestaPro.Core;

public sealed class PlatformSettings
{
    public bool DemoMode { get; init; }
    public string? PaymentsWebhookSecret { get; init; }
}
