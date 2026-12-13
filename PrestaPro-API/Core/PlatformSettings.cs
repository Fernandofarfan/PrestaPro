namespace PrestaPro.Core;

public sealed class PlatformSettings
{
    public bool DemoMode { get; init; }
    public string? PaymentsWebhookSecret { get; init; }

    /// <summary>
    /// Días de prueba gratis para las altas self-service. 0 desactiva el trial
    /// (uso on-premise / licencia: la empresa queda Activa hasta que el SuperAdmin la modifique).
    /// </summary>
    public int TrialDays { get; init; } = 14;
}
