using System.Text.Json;

namespace BLogicDevTool;

/// <summary>Targets of the Payment Gateway switch plus the production values saved before each switch.</summary>
public sealed class PaymentGatewaySettings
{
    public int ProxyPort { get; set; } = 18081;

    /// <summary>Staging license API; it serves /store/{id}/... without the "/api" the Payment Service adds.</summary>
    public string StagingLicenseUrl { get; set; } = "https://boreas.zenkiet.dev/license/staging/license-api";

    /// <summary>Used only to check a store when no production value was saved on this PC.</summary>
    public string ProductionLicenseUrl { get; set; } = "https://lic1.blogicsystems.com/BLogicLicenseApi";

    public string StagingUSAePayDomain { get; set; } = "https://stagegw.transnox.com";
    public string StagingTransITApiUrl { get; set; } = "https://stagegw.transnox.com/servlets/Transnox_API_server";

    /// <summary>Fallback for "Production" when nothing was saved; an empty value leaves that key unchanged.</summary>
    public Dictionary<string, string> ProductionDefaults { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["CheckLicenseDomain"] = "https://lic1.blogicsystems.com/BLogicLicenseApi",
        ["USAePayDomain"] = "https://gateway.transit-pass.com/servlets/TransNox_API_Server",
        ["TransITApiUrl"] = ""
    };

    /// <summary>Values found before the first switch to staging, by Web.config path.</summary>
    public Dictionary<string, Dictionary<string, string>> SavedOriginals { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public string ProxyDomain => $"http://localhost:{ProxyPort}";
}

/// <summary>Persists <see cref="PaymentGatewaySettings"/> next to the DevTool config (payment_gateway.json).</summary>
public static class PaymentGatewayStore
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };
    private static readonly object Gate = new();

    public static string Folder =>
        Path.GetDirectoryName(AppConfigStore.StorePath) ?? AppContext.BaseDirectory;

    public static string FilePath => Path.Combine(Folder, "payment_gateway.json");

    public static PaymentGatewaySettings Load()
    {
        lock (Gate)
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var loaded = JsonSerializer.Deserialize<PaymentGatewaySettings>(File.ReadAllText(FilePath), JsonOpts);
                    if (loaded != null)
                    {
                        // Deserialization drops the case-insensitive comparers.
                        loaded.ProductionDefaults = new(loaded.ProductionDefaults ?? new(), StringComparer.OrdinalIgnoreCase);
                        loaded.SavedOriginals = new(loaded.SavedOriginals ?? new(), StringComparer.OrdinalIgnoreCase);
                        return loaded;
                    }
                }
            }
            catch
            {
                // A damaged file falls back to the defaults; it is rewritten on the next save.
            }
            return new PaymentGatewaySettings();
        }
    }

    public static void Save(PaymentGatewaySettings settings)
    {
        lock (Gate)
        {
            Directory.CreateDirectory(Folder);
            var temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, JsonOpts));
            File.Move(temp, FilePath, overwrite: true);
        }
    }
}
