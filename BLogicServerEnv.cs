using System.ServiceProcess;

namespace BLogicDevTool;

/// <summary>The Windows machine variable BLOGIC_ENVIRONMENT that the POS Server and BLogicReportService read.</summary>
public static class BLogicServerEnv
{
    public const string VariableName = "BLOGIC_ENVIRONMENT";
    public const string Staging = "staging";
    public const string Production = "production";
    public const string ReportServiceName = "BLogicReportService";

    /// <summary>Raw machine value; null when not set (the server then runs as production).</summary>
    public static string? Read()
    {
        var value = Environment.GetEnvironmentVariable(VariableName, EnvironmentVariableTarget.Machine);
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    /// <summary>What the server code makes of the raw value: it compares "staging" case-sensitively.</summary>
    public static string Effective(string? raw) =>
        raw?.Trim() == Staging ? Staging : Production;

    /// <summary>Writes the lowercase value at machine scope and reads it back. Throws on failure.</summary>
    public static void Set(string target)
    {
        target = target.Trim().ToLowerInvariant();
        if (target != Staging && target != Production)
            throw new ArgumentException($"'{target}' is not staging or production.", nameof(target));

        Environment.SetEnvironmentVariable(VariableName, target, EnvironmentVariableTarget.Machine);
        var back = Read();
        if (back != target)
            throw new InvalidOperationException($"{VariableName} read back as '{back ?? "(not set)"}', expected '{target}'.");
    }

    /// <summary>Service name of BLogicReportService (matched by name, then display name); null if not installed.</summary>
    public static string? FindReportService()
    {
        ServiceController[] all;
        try { all = ServiceController.GetServices(); }
        catch { return null; }

        try
        {
            var svc = all.FirstOrDefault(s => s.ServiceName.Equals(ReportServiceName, StringComparison.OrdinalIgnoreCase))
                      ?? all.FirstOrDefault(s => s.DisplayName.Contains(ReportServiceName, StringComparison.OrdinalIgnoreCase));
            return svc?.ServiceName;
        }
        finally
        {
            foreach (var s in all) s.Dispose();
        }
    }
}
