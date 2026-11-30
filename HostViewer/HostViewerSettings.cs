namespace BLogicDevTool.HostViewer;

/// <summary>Host Viewer tab settings (per SQL server, so a store login does not reuse the dev box URL).</summary>
public sealed class HostViewerSettings
{
    public Dictionary<string, string>? PaymentServiceUrlByServer { get; set; }
    public string? LastDatabase { get; set; }
}

public static class HostViewerSettingsStore
{
    public static HostViewerSettings Load() =>
        AppConfigStore.Get(c => c.HostViewer, (c, v) => c.HostViewer = v, () => new HostViewerSettings());

    public static void Save(HostViewerSettings settings) =>
        AppConfigStore.Update(c => c.HostViewer = settings);
}
