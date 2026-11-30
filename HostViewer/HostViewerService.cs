using System.Data;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Xml;
using Microsoft.Data.SqlClient;

namespace BLogicDevTool.HostViewer;

/// <summary>One field compared across the three sources; null = the source has no value for it.</summary>
public sealed record CompareField(string Name, string? Merchant, string? Terminal, string? Host);

/// <summary>What one terminal / host lookup returned, already reduced to the compared fields.</summary>
public sealed class SourceResult
{
    public string Source { get; init; } = "";
    public bool Found { get; init; }
    public string Message { get; init; } = "";
    public Dictionary<string, string> Fields { get; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>Read-only lookups: Merchant DB row, PAX terminal memory (CHECKSTATUS), Sunmi host (Sunbay). Never writes or refunds.
/// No TSYS host: USAePayAggregate/GetReport writes TransactionPending and GetReportAndAutoRefund refunds.</summary>
public sealed class HostViewerService
{
    public const string DefaultPaymentServicePath = "/BLogicPaymentService/PaymentService.asmx";
    public static readonly string[] CompareFieldNames =
        { "Status", "Type", "Amount", "Tip", "Total", "Auth code", "Host txn ID", "Batch", "Card", "Entry mode", "Settlement", "Date" };

    // Columns the search may show, in grid order; only those present in the database are selected.
    private static readonly string[] GridColumns =
    {
        "Date", "TranType", "TranStatus", "Result", "Amount", "Gratuity", "SVCFee", "Total", "RefNo", "InvoiceNo", "TicketNumber",
        "BankTransactionID", "OrderID", "AuthCode", "CardType", "CardNumberMasked", "CCEntry", "RegisterID", "TerminalIpAddress",
        "BatchID", "BatchStatus", "WorkstationName", "ID"
    };
    private static readonly string[] KeyColumns = { "RefNo", "InvoiceNo", "TicketNumber", "BankTransactionID", "OrderID", "ID" };

    private static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };
    private readonly SqlConnectionProfile _profile;

    public HostViewerService(SqlConnectionProfile profile) => _profile = profile;

    private string ConnectionString(string database)
    {
        var b = new SqlConnectionStringBuilder
        {
            DataSource = _profile.Server,
            InitialCatalog = database,
            TrustServerCertificate = true,
            ConnectTimeout = 10,
            ApplicationIntent = ApplicationIntent.ReadOnly
        };
        if (_profile.WindowsAuth)
            b.IntegratedSecurity = true;
        else
        {
            b.UserID = _profile.Username;
            b.Password = _profile.Password;
        }
        return b.ConnectionString;
    }

    /// <summary>Default Payment Service URL for the SQL server of the login (local server = localhost).</summary>
    public static string DefaultPaymentServiceUrl(string sqlServer)
    {
        string host = (sqlServer ?? "").Split('\\', ',')[0].Trim();
        if (host.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase)) host = host[4..];
        if (host is "" or "." or "(local)" or "localhost" || host.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase))
            host = "localhost";
        return "http://" + host + DefaultPaymentServicePath;
    }

    /// <summary>Online databases that hold dbo.TransactionDetail, Merchant* first.</summary>
    public async Task<List<string>> GetMerchantDatabasesAsync(CancellationToken ct)
    {
        var all = new List<string>();
        using (var conn = new SqlConnection(ConnectionString("master")))
        {
            await conn.OpenAsync(ct);
            using var cmd = new SqlCommand("SELECT name FROM sys.databases WITH (NOLOCK) WHERE state_desc = 'ONLINE' AND database_id > 4 ORDER BY name", conn);
            using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct)) all.Add(r.GetString(0));
        }
        var result = new List<string>();
        foreach (string db in all)
        {
            try
            {
                using var conn = new SqlConnection(ConnectionString(db));
                await conn.OpenAsync(ct);
                using var cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID('dbo.TransactionDetail', 'U') IS NULL THEN 0 ELSE 1 END", conn);
                if (Convert.ToInt32(await cmd.ExecuteScalarAsync(ct)) == 1) result.Add(db);
            }
            catch (SqlException)
            {
                // No access to that database: skip it.
            }
        }
        return result.OrderBy(d => d.Contains("Merchant", StringComparison.OrdinalIgnoreCase) ? 0 : 1).ThenBy(d => d, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Merchant DB rows whose RefNo / invoice / ticket / host id / order id equals the key (TOP 50, newest first).</summary>
    public async Task<DataTable> SearchAsync(string database, string key, CancellationToken ct)
    {
        using var conn = new SqlConnection(ConnectionString(database));
        await conn.OpenAsync(ct);
        var present = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var probe = new SqlCommand("SELECT name FROM sys.columns WITH (NOLOCK) WHERE object_id = OBJECT_ID('dbo.TransactionDetail')", conn))
        using (var r = await probe.ExecuteReaderAsync(ct))
            while (await r.ReadAsync(ct)) present.Add(r.GetString(0));
        if (present.Count == 0)
            throw new InvalidOperationException("dbo.TransactionDetail not found in " + database);

        var select = GridColumns.Where(present.Contains).Select(c => "[" + c + "]").ToList();
        var where = KeyColumns.Where(present.Contains).Select(c => "CAST([" + c + "] AS nvarchar(100)) = @k").ToList();
        // Sunmi journal rows are not transactions (TranType 'SunmiOperation').
        string sql = "SELECT TOP 50 " + string.Join(", ", select) + " FROM dbo.TransactionDetail WITH (NOLOCK) WHERE ("
            + string.Join(" OR ", where) + ")" + (present.Contains("TranType") ? " AND ISNULL(TranType, '') <> 'SunmiOperation'" : "")
            + (present.Contains("Date") ? " ORDER BY [Date] DESC" : "");
        using var cmd = new SqlCommand(sql, conn) { CommandTimeout = 30 };
        cmd.Parameters.Add("@k", SqlDbType.NVarChar, 100).Value = key.Trim();
        var table = new DataTable("TransactionDetail");
        using (var r = await cmd.ExecuteReaderAsync(ct))
            table.Load(r);
        return table;
    }

    /// <summary>Sunmi serials carry letters; PAX serials are digits (same rule as SunmiTerminalLink.IsCandidate).</summary>
    public static bool IsSunmiSerial(string? serial) => (serial ?? "").Any(char.IsLetter);

    public static string Text(DataRow row, string column) =>
        row.Table.Columns.Contains(column) && row[column] != DBNull.Value ? Convert.ToString(row[column], CultureInfo.InvariantCulture)?.Trim() ?? "" : "";

    /// <summary>The Merchant DB side of the compare.</summary>
    public static SourceResult FromMerchantRow(DataRow row)
    {
        var s = new SourceResult { Source = "Merchant DB", Found = true };
        string status = Text(row, "TranStatus");
        s.Fields["Status"] = status.Length > 0 ? status + (Text(row, "Result").Length > 0 ? " / " + Text(row, "Result") : "") : Text(row, "Result");
        s.Fields["Type"] = Text(row, "TranType");
        s.Fields["Amount"] = Money(Text(row, "Amount"));
        s.Fields["Tip"] = Money(Text(row, "Gratuity"));
        s.Fields["Total"] = Money(Text(row, "Total"));
        s.Fields["Auth code"] = Text(row, "AuthCode");
        s.Fields["Host txn ID"] = Text(row, "BankTransactionID");
        s.Fields["Batch"] = Text(row, "BatchID");
        s.Fields["Card"] = Card(Text(row, "CardNumberMasked"));
        s.Fields["Entry mode"] = Text(row, "CCEntry");
        s.Fields["Settlement"] = Text(row, "BatchStatus");
        s.Fields["Date"] = row.Table.Columns.Contains("Date") && row["Date"] is DateTime d ? d.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) : "";
        return s;
    }

    // ---------------- PAX: terminal memory through the Payment Service ----------------

    /// <summary>PAX CHECKSTATUS (POSLink LOCALDETAILREPORT): what the terminal stored when it got the host answer.</summary>
    public async Task<SourceResult> CheckPaxAsync(string paymentServiceUrl, string refNo, string terminalIp, string orderId, CancellationToken ct)
    {
        var p = new DataSet("NewDataSet");
        var t = p.Tables.Add("TranRequest");
        foreach (string c in new[] { "RefNo", "IpAddress", "OrigRefNum" }) t.Columns.Add(c);
        t.Rows.Add(refNo, terminalIp, orderId);
        DataSet result = await ProcessRequestAsync(paymentServiceUrl, "PAX", "CHECKSTATUS", p, TimeSpan.FromSeconds(70), ct);
        var s = new SourceResult { Source = "PAX terminal" };
        DataRow? row = result.Tables.Contains("TransactionDetail") && result.Tables["TransactionDetail"]!.Rows.Count > 0 ? result.Tables["TransactionDetail"]!.Rows[0] : null;
        if (row == null)
            return new SourceResult { Source = "PAX terminal", Message = "No answer / not found on the terminal (" + string.Join(", ", result.Tables.Cast<DataTable>().Select(x => x.TableName)) + ")" };
        bool found = Text(row, "Result").Length > 0 || Text(row, "AuthCode").Length > 0;
        var r = new SourceResult { Source = "PAX terminal", Found = found, Message = (Text(row, "Result") + " " + Text(row, "Description") + " " + Text(row, "ReturnCode")).Trim() };
        r.Fields["Status"] = Text(row, "Result");
        r.Fields["Type"] = Text(row, "TranType");
        r.Fields["Amount"] = Money(Text(row, "Amount"));
        r.Fields["Tip"] = Money(Text(row, "Gratuity"));
        r.Fields["Total"] = Money(Text(row, "Total"));
        r.Fields["Auth code"] = Text(row, "AuthCode");
        r.Fields["Host txn ID"] = Text(row, "BankTransactionID");
        r.Fields["Batch"] = Text(row, "BatchID");
        r.Fields["Card"] = Card(Text(row, "CardNumberMasked"));
        r.Fields["Entry mode"] = Text(row, "CCEntry");
        return r;
    }

    /// <summary>SOAP 1.1 call of PaymentService.asmx ProcessRequest(string, string, DataSet).</summary>
    public static async Task<DataSet> ProcessRequestAsync(string url, string facade, string action, DataSet parameters, TimeSpan timeout, CancellationToken ct)
    {
        string schema, data;
        using (var sw = new StringWriter())
        {
            parameters.WriteXmlSchema(sw);
            schema = StripDeclaration(sw.ToString());
        }
        using (var sw = new StringWriter())
        {
            parameters.WriteXml(sw, XmlWriteMode.DiffGram);
            // The data root must leave the tempuri namespace of the SOAP element, or the service reads an empty DataSet.
            data = sw.ToString().Replace("<" + parameters.DataSetName + ">", "<" + parameters.DataSetName + " xmlns=\"\">");
        }
        string envelope = "<?xml version=\"1.0\" encoding=\"utf-8\"?><soap:Envelope xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" "
            + "xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\" xmlns:soap=\"http://schemas.xmlsoap.org/soap/envelope/\"><soap:Body>"
            + "<ProcessRequest xmlns=\"http://tempuri.org/\"><sTargetFacade>" + System.Security.SecurityElement.Escape(facade) + "</sTargetFacade><sTargetAction>"
            + System.Security.SecurityElement.Escape(action) + "</sTargetAction><dsParams>" + schema + data + "</dsParams></ProcessRequest></soap:Body></soap:Envelope>";

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(timeout);
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = new StringContent(envelope, Encoding.UTF8, "text/xml") };
        request.Headers.Add("SOAPAction", "\"http://tempuri.org/ProcessRequest\"");
        using var response = await Http.SendAsync(request, cts.Token);
        string body = await response.Content.ReadAsStringAsync(cts.Token);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException("Payment Service HTTP " + (int)response.StatusCode + ": " + FaultText(body));

        var xml = new XmlDocument();
        xml.LoadXml(body);
        var ns = new XmlNamespaceManager(xml.NameTable);
        ns.AddNamespace("t", "http://tempuri.org/");
        XmlNode? resultNode = xml.SelectSingleNode("//t:ProcessRequestResult", ns);
        var output = new DataSet();
        if (resultNode == null) return output;
        XmlNode? schemaNode = resultNode.ChildNodes.Cast<XmlNode>().FirstOrDefault(n => n.LocalName == "schema");
        XmlNode? diffNode = resultNode.ChildNodes.Cast<XmlNode>().FirstOrDefault(n => n.LocalName == "diffgram");
        if (schemaNode != null) output.ReadXmlSchema(new XmlNodeReader(schemaNode));
        if (diffNode != null) output.ReadXml(new XmlNodeReader(diffNode), XmlReadMode.DiffGram);
        return output;
    }

    private static string StripDeclaration(string xml)
    {
        int i = xml.IndexOf("?>", StringComparison.Ordinal);
        return xml.StartsWith("<?xml", StringComparison.Ordinal) && i > 0 ? xml[(i + 2)..] : xml;
    }

    private static string FaultText(string body)
    {
        int a = body.IndexOf("<faultstring>", StringComparison.Ordinal), b = body.IndexOf("</faultstring>", StringComparison.Ordinal);
        return a >= 0 && b > a ? body[(a + 13)..b] : (body.Length > 200 ? body[..200] : body);
    }

    // ---------------- Sunmi: host (Sunbay) through BlogicConnect ----------------

    /// <summary>BlogicConnect transaction query: by ECR (POS RefNo) first, then by host transaction id when not found (89).</summary>
    public async Task<SourceResult> CheckSunmiAsync(string terminalIp, string ecr, string hostTransactionId, CancellationToken ct)
    {
        SourceResult r = await SunmiQueryAsync(terminalIp, "ecrRefNum", ecr, ct);
        if (!r.Found && hostTransactionId.Length > 0 && r.Message.StartsWith("89", StringComparison.Ordinal))
            r = await SunmiQueryAsync(terminalIp, "transactionId", hostTransactionId, ct);
        return r;
    }

    private static async Task<SourceResult> SunmiQueryAsync(string ip, string keyName, string keyValue, CancellationToken ct)
    {
        string body = JsonSerializer.Serialize(new Dictionary<string, string> { ["requestId"] = Guid.NewGuid().ToString(), [keyName] = keyValue });
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(20));
        using var response = await Http.PostAsync("http://" + ip + ":38082/api/transaction/query", new StringContent(body, Encoding.UTF8, "application/json"), cts.Token);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cts.Token));
        JsonElement root = doc.RootElement;
        int status = root.TryGetProperty("statusCode", out var sc) && sc.ValueKind == JsonValueKind.Number ? sc.GetInt32() : -1;
        string message = Str(root, "message");
        var r = new SourceResult { Source = "Sunmi host (Sunbay)", Found = status == 0, Message = status + " " + message + " (by " + keyName + ")" };
        if (status != 0 || !root.TryGetProperty("data", out JsonElement data) || data.ValueKind != JsonValueKind.Object)
            return r;
        r.Fields["Status"] = message;
        r.Fields["Type"] = Str(data, "transactionType");
        decimal total = Num(data, "approvedAmount"), tip = Num(data, "tipAmount");
        r.Fields["Total"] = total.ToString("0.00", CultureInfo.InvariantCulture);
        r.Fields["Tip"] = tip.ToString("0.00", CultureInfo.InvariantCulture);
        r.Fields["Amount"] = (total - tip).ToString("0.00", CultureInfo.InvariantCulture);
        r.Fields["Auth code"] = Str(data, "authCode");
        r.Fields["Host txn ID"] = Str(data, "transactionId");
        r.Fields["Batch"] = Str(data, "batchNum");
        if (data.TryGetProperty("cardInfo", out JsonElement card) && card.ValueKind == JsonValueKind.Object)
        {
            r.Fields["Card"] = Card(Str(card, "cardNumber"));
            r.Fields["Entry mode"] = Str(card, "entryMode");
        }
        // createdDate is the query time; settlement + completion time live in the raw SDK answer (terminal clock).
        string raw = Str(data, "rawSdkResponse");
        if (raw.StartsWith('{'))
        {
            try
            {
                using var rawDoc = JsonDocument.Parse(raw);
                string batchStatus = Str(rawDoc.RootElement, "transactionBatchStatus");
                r.Fields["Settlement"] = batchStatus == "U" ? "Opened (U)" : batchStatus == "S" ? "Settled (S)" : batchStatus;
                string completed = Str(rawDoc.RootElement, "completeTime");
                if (completed.Length > 0) r.Fields["Date"] = completed + " (terminal clock)";
            }
            catch (JsonException)
            {
                // Not JSON: no settlement field.
            }
        }
        return r;
    }

    private static string Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out JsonElement v) ? (v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : v.ValueKind is JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False ? v.ToString() : "") : "";

    private static decimal Num(JsonElement e, string name) =>
        e.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.Number ? v.GetDecimal()
        : decimal.TryParse(Str(e, name), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal d) ? d : 0;

    // ---------------- Compare ----------------

    public static string Money(string value) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal d) ? d.ToString("0.00", CultureInfo.InvariantCulture) : value;

    /// <summary>Card shown as BIN + last 4 only ("426021xxxx8000", "601190******5677" -> "601190...5677").</summary>
    public static string Card(string masked)
    {
        string digits = new(masked.Where(char.IsDigit).ToArray());
        if (digits.Length >= 10) return digits[..6] + "..." + digits[^4..];
        if (digits.Length >= 4) return "..." + digits[^4..];
        return "";
    }

    /// <summary>True when every non-empty value of a field matches (case-insensitive; amounts by value; Merchant Return negative = host positive).</summary>
    public static bool Matches(CompareField f)
    {
        var values = new[] { f.Merchant, f.Terminal, f.Host }.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => Normalize(f.Name, v!)).ToList();
        return values.Distinct(StringComparer.OrdinalIgnoreCase).Count() <= 1;
    }

    private static string Normalize(string field, string value)
    {
        if (field is "Amount" or "Tip" or "Total" && decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal d))
            return Math.Abs(d).ToString("0.00", CultureInfo.InvariantCulture);
        if (field == "Type")
        {
            string v = value.Replace("_", "").Replace(" ", "").ToUpperInvariant();
            return v switch { "SALE" => "SALE", "PREAUTH" or "AUTH" => "AUTH", "PREAUTHCAPTURE" or "POSTAUTH" or "CAPTURE" => "CAPTURE", "RETURN" or "REFUND" => "RETURN", "VOIDSALE" or "VOID" => "VOID", _ => v };
        }
        return value.Trim();
    }

    /// <summary>Fields compared: Status / Date / Settlement are shown, not compared (each source words them differently).</summary>
    public static bool IsCompared(string field) => field is not ("Status" or "Date" or "Settlement");
}
