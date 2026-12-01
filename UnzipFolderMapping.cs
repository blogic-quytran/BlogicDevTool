namespace BLogicDevTool;

/// <summary>Mapping from a top-level folder name inside the zip to its destination directory.</summary>
public class UnzipFolderMapping
{
    public string FolderName { get; set; } = "";
    public string DestinationPath { get; set; } = "";

    /// <summary>Patterns (relative path or file name, '*' / '?' allowed) that Deploy never overwrites
    /// once present at the destination — e.g. a per-store *.exe.config. Null = overwrite everything.</summary>
    public List<string>? KeepExistingFiles { get; set; }

    public bool KeepsExisting(string relativePath)
    {
        if (KeepExistingFiles is not { Count: > 0 }) return false;
        var rel = relativePath.Replace('/', '\\');
        var name = Path.GetFileName(rel);
        return KeepExistingFiles.Any(p =>
        {
            var pat = p.Replace('/', '\\');
            return System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(pat, pat.Contains('\\') ? rel : name);
        });
    }
}

/// <summary>Release defaults (read-only, always read from the running exe so an update refreshes
/// them) + the user's own rows in <see cref="AppConfig.UnzipCustomMappings"/>, which updates never touch.</summary>
public static class UnzipConfigStore
{
    /// <summary>Fallback when the embedded default_config.json is missing — keep in sync with it.</summary>
    private static List<UnzipFolderMapping> BuiltInDefaults() => new()
    {
        new() { FolderName = "POS",                      DestinationPath = @"C:\Program Files (x86)\BLogic Systems\BLogic PointOfSale" },
        new() { FolderName = "BO",                       DestinationPath = @"C:\Program Files (x86)\BLogic Systems\BLogic POSDashboard" },
        new() { FolderName = "BLogicConnector",          DestinationPath = @"C:\Program Files (x86)\BLogic Systems\BLogicConnector\bin" },
        new() { FolderName = "Server",                   DestinationPath = @"C:\inetpub\wwwroot\BLogicService" },
        new() { FolderName = "BLogicReportService",      DestinationPath = @"C:\Program Files (x86)\BLogic Systems\BLogic Service\BLogicReportService" },
        // Holds BLogic Payment Service / Merchant Manager / Merchant Service as the build lays them out.
        new() { FolderName = "BLogic Merchant",          DestinationPath = @"C:\Program Files (x86)\BLogic Systems\BLogic Merchant" },
        new() { FolderName = "BLogicAutoGenerateReport", DestinationPath = @"C:\Program Files (x86)\BLogic Systems\BLogicAutoGenerateReport\" },
        // Store config stays, as Deploy-BLogicMessageHost.ps1 does on update.
        new() { FolderName = "BLogicMessageHost",        DestinationPath = @"C:\Program Files (x86)\BLogic Systems\BLogic Message Host",
                KeepExistingFiles = new() { "*.exe.config" } },
    };

    /// <summary>Folder names earlier releases shipped as defaults but no longer do. Rows with these
    /// names in an old config were defaults, not user rows, so the one-time migration drops them.</summary>
    private static readonly string[] RetiredDefaultFolders =
    {
        "BLogic Start Kiosk",
        "BLogic Merchant Service",
        "BLogic Payment Service",
        "Merchant",
        "PaymentService",
    };

    /// <summary>Release defaults of the running build (always a fresh copy).</summary>
    public static List<UnzipFolderMapping> Defaults()
    {
        var shipped = AppConfigStore.ShippedUnzipMappings();
        return shipped is { Count: > 0 } ? shipped : BuiltInDefaults();
    }

    /// <summary>Rows the user added, migrating an old full list on first call.</summary>
    public static List<UnzipFolderMapping> LoadCustom()
    {
        var defaults = Defaults();
        var custom = AppConfigStore.Upgrade(
            cfg =>
            {
                if (cfg.UnzipCustomMappings != null) return false;
                var known = new HashSet<string>(
                    defaults.Select(d => Key(d.FolderName)).Concat(RetiredDefaultFolders.Select(Key)),
                    StringComparer.OrdinalIgnoreCase);
                cfg.UnzipCustomMappings = (cfg.UnzipMappings ?? new())
                    .Where(m => !string.IsNullOrWhiteSpace(m.FolderName) && !known.Contains(Key(m.FolderName)))
                    .ToList();
                cfg.UnzipMappings = null; // superseded; defaults now come from the exe
                return true;
            },
            cfg => cfg.UnzipCustomMappings ?? new List<UnzipFolderMapping>());

        // A row named like a (newly added) default never overrides it.
        var defaultKeys = new HashSet<string>(defaults.Select(d => Key(d.FolderName)), StringComparer.OrdinalIgnoreCase);
        return custom.Where(m => !defaultKeys.Contains(Key(m.FolderName))).ToList();
    }

    /// <summary>Effective mappings used by deploy / rollback: defaults first, then user rows.</summary>
    public static List<UnzipFolderMapping> Load() => Defaults().Concat(LoadCustom()).ToList();

    /// <summary>Stores the user's rows only; defaults are never persisted.</summary>
    public static void SaveCustom(List<UnzipFolderMapping> custom) =>
        AppConfigStore.Update(c =>
        {
            c.UnzipCustomMappings = custom;
            c.UnzipMappings = null;
        });

    public static bool IsDefaultFolder(string folderName) =>
        Defaults().Any(d => string.Equals(Key(d.FolderName), Key(folderName), StringComparison.OrdinalIgnoreCase));

    /// <summary>Comparison key for a ZIP folder name: '/' separators, no surrounding slashes or spaces.</summary>
    public static string Key(string folderName) =>
        (folderName ?? "").Trim().Replace('\\', '/').Trim('/');
}
