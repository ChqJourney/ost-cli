using System.Text;
using Ost.Core;
using Ost.Core.Models;

namespace Ost.Service;

/// <summary>
/// Provides message export functionality (EML, Mbox, JSON).
/// </summary>
public class ExportService
{
    private readonly PstService _pstService;

    public ExportService(PstService pstService)
    {
        _pstService = pstService;
    }

    /// <summary>Exports a single message to the specified format.</summary>
    public string ExportMessage(MessageDetail message, string format, string outputDir)
    {
        Directory.CreateDirectory(outputDir);

        return format.ToLowerInvariant() switch
        {
            "eml" => ExportToEml(message, outputDir),
            "json" => ExportToJson(message, outputDir),
            _ => throw new ArgumentException($"Unsupported export format: {format}. Supported: eml, json", nameof(format)),
        };
    }

    /// <summary>Exports multiple messages to a single file.</summary>
    public string ExportMessages(List<MessageDetail> messages, string format, string outputDir, string? baseName = null)
    {
        Directory.CreateDirectory(outputDir);

        return format.ToLowerInvariant() switch
        {
            "mbox" => ExportToMbox(messages, outputDir, baseName),
            "json" => ExportMultipleToJson(messages, outputDir, baseName),
            _ => throw new ArgumentException($"Unsupported export format: {format}. Supported: mbox, json", nameof(format)),
        };
    }

    private string ExportToEml(MessageDetail message, string outputDir)
    {
        var fileName = SanitizeFileName($"{message.Date:yyyy-MM-dd_HHmm} {message.Subject}.eml");
        var outputPath = Path.Combine(outputDir, fileName);

        var sb = new StringBuilder();
        sb.AppendLine($"From: {EncodeHeader(message.From)}");
        sb.AppendLine($"To: {EncodeHeader(message.To)}");
        if (!string.IsNullOrEmpty(message.Cc))
            sb.AppendLine($"Cc: {EncodeHeader(message.Cc)}");
        sb.AppendLine($"Subject: {EncodeHeader(message.Subject)}");
        sb.AppendLine($"Date: {message.Date?.ToString("R")}");
        sb.AppendLine("MIME-Version: 1.0");

        if (!string.IsNullOrEmpty(message.BodyHtml))
        {
            var htmlBytes = Encoding.UTF8.GetBytes(message.BodyHtml);
            sb.AppendLine($"Content-Type: text/html; charset=utf-8");
            sb.AppendLine($"Content-Transfer-Encoding: base64");
            sb.AppendLine();
            sb.AppendLine(Convert.ToBase64String(htmlBytes));
        }
        else
        {
            sb.AppendLine("Content-Type: text/plain; charset=utf-8");
            sb.AppendLine("Content-Transfer-Encoding: base64");
            sb.AppendLine();
            var textBytes = Encoding.UTF8.GetBytes(message.BodyText);
            sb.AppendLine(Convert.ToBase64String(textBytes));
        }

        File.WriteAllText(outputPath, sb.ToString(), Encoding.UTF8);
        return outputPath;
    }

    private string ExportToJson(MessageDetail message, string outputDir)
    {
        var fileName = SanitizeFileName($"{message.Date:yyyy-MM-dd_HHmm} {message.Subject}.json");
        var outputPath = Path.Combine(outputDir, fileName);

        var json = System.Text.Json.JsonSerializer.Serialize(message, new System.Text.Json.JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        });

        File.WriteAllText(outputPath, json, Encoding.UTF8);
        return outputPath;
    }

    private string ExportToMbox(List<MessageDetail> messages, string outputDir, string? baseName)
    {
        var fileName = SanitizeFileName(baseName ?? "export") + ".mbox";
        var outputPath = Path.Combine(outputDir, fileName);

        using var writer = new StreamWriter(outputPath, false, Encoding.UTF8);

        foreach (var msg in messages.OrderBy(m => m.Date))
        {
            writer.WriteLine($"From {msg.From ?? "unknown"} {msg.Date?.ToString("ddd MMM dd HH:mm:ss yyyy")}");
            writer.WriteLine($"From: {msg.From}");
            writer.WriteLine($"To: {msg.To}");
            if (!string.IsNullOrEmpty(msg.Cc))
                writer.WriteLine($"Cc: {msg.Cc}");
            writer.WriteLine($"Subject: {msg.Subject}");
            writer.WriteLine($"Date: {msg.Date?.ToString("R")}");
            writer.WriteLine();
            writer.WriteLine(msg.BodyText ?? "");
            writer.WriteLine();
        }

        return outputPath;
    }

    private string ExportMultipleToJson(List<MessageDetail> messages, string outputDir, string? baseName)
    {
        var fileName = SanitizeFileName(baseName ?? "export") + ".json";
        var outputPath = Path.Combine(outputDir, fileName);

        var json = System.Text.Json.JsonSerializer.Serialize(messages, new System.Text.Json.JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        });

        File.WriteAllText(outputPath, json, Encoding.UTF8);
        return outputPath;
    }

    private static string EncodeHeader(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        // Basic folding for long header values
        return value.Replace("\r\n", "").Replace("\n", "");
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sanitized = new string(name.Where(c => !invalid.Contains(c)).ToArray());
        return string.IsNullOrWhiteSpace(sanitized) ? "unnamed" : sanitized;
    }
}
