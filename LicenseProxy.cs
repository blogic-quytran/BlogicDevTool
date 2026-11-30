using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace BLogicDevTool;

/// <summary>Local shim to the staging license API, run as a hidden copy of this exe.</summary>
/// <remarks>The Payment Service calls {CheckLicenseDomain}/api/store/{id}/...; staging serves the same path
/// without "/api". Bodies carry encrypted TSYS credentials, so they are never logged.</remarks>
public static class LicenseProxy
{
    public const string Argument = "--license-proxy";
    private const long MaxLogBytes = 200 * 1024;
    private static readonly object LogGate = new();

    private static string PidFile => Path.Combine(PaymentGatewayStore.Folder, "license_proxy.pid");
    public static string LogFile => Path.Combine(PaymentGatewayStore.Folder, "license_proxy.log");

    // ── Control (DevTool UI side) ─────────────────────────────────────────────

    /// <summary>The running proxy process, or null.</summary>
    public static Process? GetRunning()
    {
        try
        {
            if (!File.Exists(PidFile) || !int.TryParse(File.ReadAllText(PidFile).Trim(), out var pid)) return null;
            var p = Process.GetProcessById(pid);
            using var self = Process.GetCurrentProcess();
            return !p.HasExited && p.ProcessName.Equals(self.ProcessName, StringComparison.OrdinalIgnoreCase) ? p : null;
        }
        catch
        {
            return null;
        }
    }

    public static bool IsListening(int port)
    {
        using var client = new TcpClient();
        try
        {
            return client.ConnectAsync(IPAddress.Loopback, port).Wait(1000) && client.Connected;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Starts the proxy unless it already runs; throws when the port is taken or it does not come up.</summary>
    public static void Start(int port, string target)
    {
        if (GetRunning() != null && IsListening(port)) return;

        if (IsListening(port))
            throw new InvalidOperationException(
                $"Port {port} is used by another program (an old LicenseProxy.exe or BPOS37_TsysStaging.cmd?). Close it first.");

        var exe = Environment.ProcessPath ?? throw new InvalidOperationException("Cannot resolve the DevTool exe path.");
        var psi = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true };
        psi.ArgumentList.Add(Argument);
        psi.ArgumentList.Add(port.ToString());
        psi.ArgumentList.Add(target);
        Process.Start(psi);

        var until = DateTime.Now.AddSeconds(15);
        while (DateTime.Now < until)
        {
            Thread.Sleep(250);
            if (GetRunning() != null && IsListening(port)) return;
        }
        throw new InvalidOperationException($"The license proxy did not start. See {LogFile}");
    }

    public static bool Stop()
    {
        var p = GetRunning();
        try { File.Delete(PidFile); } catch { }
        if (p == null) return false;
        try
        {
            p.Kill();
            p.WaitForExit(5000);
        }
        catch
        {
            // Already gone.
        }
        return true;
    }

    // ── Proxy process (hidden, started with --license-proxy <port> <target>) ──

    public static int Run(string[] args)
    {
        if (args.Length < 3 || !int.TryParse(args[1], out var port))
        {
            Log("bad arguments: " + string.Join(" ", args));
            return 2;
        }
        var target = args[2].TrimEnd('/');

        HttpListener listener;
        try
        {
            Directory.CreateDirectory(PaymentGatewayStore.Folder);
            listener = new HttpListener();
            listener.Prefixes.Add($"http://localhost:{port}/");
            listener.Start();
            File.WriteAllText(PidFile, Environment.ProcessId.ToString());
        }
        catch (Exception ex)
        {
            Log($"cannot listen on {port}: {ex.Message}");
            return 1;
        }

        Log($"started pid {Environment.ProcessId} on {port} -> {target}");
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        while (listener.IsListening)
        {
            HttpListenerContext ctx;
            try { ctx = listener.GetContext(); }
            catch (Exception ex)
            {
                Log("listener stopped: " + ex.Message);
                break;
            }
            ThreadPool.QueueUserWorkItem(_ => Forward(ctx, http, target));
        }
        return 0;
    }

    private static void Forward(HttpListenerContext ctx, HttpClient http, string target)
    {
        var status = 0;
        long length = 0;
        try
        {
            var path = ctx.Request.Url!.PathAndQuery;
            if (path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase)) path = path.Substring(4);

            using var req = new HttpRequestMessage(new HttpMethod(ctx.Request.HttpMethod), target + path);
            foreach (var name in ctx.Request.Headers.AllKeys)
            {
                if (name == null) continue;
                if (name.Equals("Authorization", StringComparison.OrdinalIgnoreCase) || name.StartsWith("X-", StringComparison.OrdinalIgnoreCase))
                    req.Headers.TryAddWithoutValidation(name, ctx.Request.Headers[name]);
            }
            if (ctx.Request.HasEntityBody)
            {
                using var ms = new MemoryStream();
                ctx.Request.InputStream.CopyTo(ms);
                req.Content = new ByteArrayContent(ms.ToArray());
                if (!string.IsNullOrEmpty(ctx.Request.ContentType))
                    req.Content.Headers.TryAddWithoutValidation("Content-Type", ctx.Request.ContentType);
            }

            using var resp = http.Send(req);
            var bytes = resp.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
            status = (int)resp.StatusCode;
            length = bytes.Length;
            ctx.Response.StatusCode = status;
            var contentType = resp.Content.Headers.ContentType?.ToString();
            if (contentType != null) ctx.Response.ContentType = contentType;
            ctx.Response.ContentLength64 = bytes.Length;
            ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
        }
        catch (Exception ex)
        {
            status = 502;
            try { ctx.Response.StatusCode = 502; } catch { }
            Log("ERROR " + ex.GetType().Name + ": " + ex.Message);
        }
        finally
        {
            try { ctx.Response.OutputStream.Close(); } catch { }
        }

        var masked = Regex.Replace(ctx.Request.Url?.AbsolutePath ?? "", @"/store/\d+", "/store/{id}");
        Log($"{ctx.Request.HttpMethod} {masked} -> {status} ({length} bytes)");
    }

    private static void Log(string line)
    {
        lock (LogGate)
        {
            try
            {
                var file = new FileInfo(LogFile);
                if (file.Exists && file.Length > MaxLogBytes)
                    File.Move(LogFile, LogFile + ".old", overwrite: true);
                File.AppendAllText(LogFile, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {line}{Environment.NewLine}");
            }
            catch
            {
                // Logging must never stop the proxy.
            }
        }
    }
}
