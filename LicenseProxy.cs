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

    /// <summary>Starts the proxy unless it already runs; throws <see cref="PortBusyException"/> when another program
    /// holds the port, InvalidOperationException when the proxy does not come up.</summary>
    public static void Start(int port, string target)
    {
        if (GetRunning() != null && IsListening(port)) return;

        if (IsListening(port))
            throw new PortBusyException(port, FindPortOwner(port));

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

    /// <summary>The program listening on the port, or null when it cannot be told (not elevated, localized netsh).</summary>
    /// <remarks>An HttpListener listens through http.sys, so netstat shows PID 4 for it: the real owner is the
    /// process attached to the http.sys request queue that registered the port.</remarks>
    public static PortOwner? FindPortOwner(int port)
    {
        var pid = FindHttpSysOwner(port) ?? FindTcpOwner(port);
        if (pid == null) return null;
        try
        {
            using var p = Process.GetProcessById(pid.Value);
            return new PortOwner(pid.Value, p.ProcessName, ReadCommandLine(pid.Value));
        }
        catch
        {
            return null;   // exited in between
        }
    }

    /// <summary>Kills the program holding the port and waits until the port is free.</summary>
    public static void StopOwner(PortOwner owner, int port)
    {
        if (owner.Pid <= 4 || owner.Pid == Environment.ProcessId)
            throw new InvalidOperationException($"PID {owner.Pid} ({owner.Name}) cannot be stopped from here.");
        using (var p = Process.GetProcessById(owner.Pid))
        {
            p.Kill(entireProcessTree: true);
            p.WaitForExit(5000);
        }
        var until = DateTime.Now.AddSeconds(10);
        while (IsListening(port))
        {
            if (DateTime.Now > until) throw new InvalidOperationException($"Port {port} is still in use after stopping PID {owner.Pid}.");
            Thread.Sleep(250);
        }
    }

    private static int? FindHttpSysOwner(int port)
    {
        var text = RunTool("netsh", "http show servicestate view=requestq verbose=no");
        if (text == null) return null;

        // One block per request queue (an unindented "Request queue name:" line); PIDs follow "Process IDs:".
        var portPattern = new Regex($@":{port}[:/]");
        var pids = new List<int>();
        bool inPids = false, matched = false;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (line.StartsWith("Request queue name:", StringComparison.OrdinalIgnoreCase))
            {
                if (matched && pids.Count > 0) return pids[0];
                pids.Clear(); inPids = false; matched = false;
                continue;
            }
            var t = line.Trim();
            if (t.Equals("Process IDs:", StringComparison.OrdinalIgnoreCase)) { inPids = true; continue; }
            if (inPids && int.TryParse(t, out var pid)) { pids.Add(pid); continue; }
            inPids = false;
            if (t.StartsWith("HTTP", StringComparison.OrdinalIgnoreCase) && portPattern.IsMatch(t)) matched = true;
        }
        return matched && pids.Count > 0 ? pids[0] : null;
    }

    private static int? FindTcpOwner(int port)
    {
        var text = RunTool("netstat", "-ano -p TCP");
        if (text == null) return null;
        var row = new Regex($@"^\s*TCP\s+\S+:{port}\s+\S+\s+LISTENING\s+(\d+)", RegexOptions.Multiline);
        foreach (Match m in row.Matches(text))
            if (int.TryParse(m.Groups[1].Value, out var pid) && pid > 4) return pid;
        return null;
    }

    private static string? ReadCommandLine(int pid)
    {
        var text = RunTool("powershell", $"-NoProfile -NonInteractive -Command \"(Get-CimInstance Win32_Process -Filter 'ProcessId={pid}').CommandLine\"");
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    private static string? RunTool(string file, string args)
    {
        try
        {
            var psi = new ProcessStartInfo(file, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
            using var p = Process.Start(psi);
            if (p == null) return null;
            var output = p.StandardOutput.ReadToEndAsync();
            if (!p.WaitForExit(15000)) { try { p.Kill(); } catch { } return null; }
            return output.Result;
        }
        catch
        {
            return null;
        }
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

/// <summary>A program listening on the proxy port; CommandLine is null when it cannot be read.</summary>
public sealed record PortOwner(int Pid, string Name, string? CommandLine)
{
    public override string ToString() => $"{Name} (PID {Pid})";
}

/// <summary>The proxy port is held by a program that is not this DevTool's proxy.</summary>
public sealed class PortBusyException : InvalidOperationException
{
    public int Port { get; }
    public PortOwner? Owner { get; }

    public PortBusyException(int port, PortOwner? owner)
        : base(owner == null
            ? $"Port {port} is used by another program (an old LicenseProxy.exe or BPOS37_TsysStaging.cmd?). Close it first."
            : $"Port {port} is used by {owner}. Close it first.")
    {
        Port = port;
        Owner = owner;
    }
}
