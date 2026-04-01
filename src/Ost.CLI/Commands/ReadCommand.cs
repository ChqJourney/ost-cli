using System.CommandLine;
using System.Text;
using Ost.Core;
using Ost.Core.Models;
using Ost.Service;
using Spectre.Console;

namespace Ost.CLI.Commands;

/// <summary>
/// Implements the 'ost read' command — display full message details.
/// </summary>
public static class ReadCommand
{
    public static Command Create()
    {
        var fileArg = new Argument<string>("file", "Path to the PST/OST file");
        var idOption = new Option<string>(["--id", "-i"], "Message entry ID (obtained from list/search)");
        var indexOption = new Option<int?>(["--index", "-n"], "Message index in folder (0-based)");
        var folderOption = new Option<string?>(["--folder", "-f"], "Folder path (required when using --index)");
        var jsonOption = new Option<bool>(["--json"], "Output in JSON format");

        var command = new Command("read", "Read full message details")
        {
            fileArg,
            idOption,
            indexOption,
            folderOption,
            jsonOption,
        };

        command.SetHandler(async (context) =>
        {
            var filePath = context.ParseResult.GetValueForArgument(fileArg);
            var id = context.ParseResult.GetValueForOption(idOption);
            var index = context.ParseResult.GetValueForOption(indexOption);
            var folder = context.ParseResult.GetValueForOption(folderOption);
            var asJson = context.ParseResult.GetValueForOption(jsonOption);

            if (string.IsNullOrEmpty(id) && !index.HasValue)
            {
                AnsiConsole.MarkupLine("[red]Error:[/] Either --id or --index must be specified.");
                return;
            }
            if (index.HasValue && string.IsNullOrEmpty(folder))
            {
                AnsiConsole.MarkupLine("[red]Error:[/] --folder is required when using --index.");
                return;
            }

            await Execute(filePath, id, index, folder, asJson);
        });

        return command;
    }

    private static async Task Execute(string filePath, string? id, int? index, string? folder, bool asJson)
    {
        await Task.Run(() =>
        {
            using var pstService = new PstService();
            try
            {
                pstService.OpenFile(filePath);

                MessageDetail detail;
                if (!string.IsNullOrEmpty(id))
                {
                    detail = pstService.GetMessage(id);
                }
                else
                {
                    detail = pstService.GetMessageByIndex(folder!, index!.Value);
                }

                if (asJson)
                {
                    var json = System.Text.Json.JsonSerializer.Serialize(detail, new System.Text.Json.JsonSerializerOptions
                    {
                        WriteIndented = true,
                        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                    });
                    Console.WriteLine(json);
                }
                else
                {
                    RenderMessage(detail);
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Error:[/] {ex.Message}");
            }
        });
    }

    private static void RenderMessage(MessageDetail msg)
    {
        // Header panel
        var panel = new Panel(new Markup(GetHeaderMarkup(msg)))
        {
            Border = BoxBorder.Rounded,
            Padding = new Padding(1, 0, 1, 0),
        };
        AnsiConsole.Write(panel);
        AnsiConsole.WriteLine();

        // Body
        if (!string.IsNullOrEmpty(msg.BodyHtml))
        {
            AnsiConsole.MarkupLine("[bold]Body (HTML):[/]");
            AnsiConsole.MarkupLine($"[grey]({msg.BodyHtml.Length} characters, use --json for full content)[/]");
            // Show a text preview
            var textPreview = StripHtml(msg.BodyHtml);
            if (textPreview.Length > 2000)
                textPreview = textPreview[..2000] + "...";
            AnsiConsole.MarkupLine($"[dim]{EscapeMarkup(textPreview)}[/]");
        }
        else if (!string.IsNullOrEmpty(msg.BodyText))
        {
            AnsiConsole.MarkupLine("[bold]Body:[/]");
            var body = msg.BodyText.Length > 5000 ? msg.BodyText[..5000] + "..." : msg.BodyText;
            AnsiConsole.MarkupLine($"[dim]{EscapeMarkup(body)}[/]");
        }
        else
        {
            AnsiConsole.MarkupLine("[grey]No body content available.[/]");
        }

        // Attachments
        if (msg.Attachments.Count > 0)
        {
            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine($"[bold]Attachments ({msg.Attachments.Count}):[/]");
            var attTable = new Table();
            attTable.Border = TableBorder.Simple;
            attTable.AddColumn("File");
            attTable.AddColumn("Size");
            attTable.AddColumn("Type");

            foreach (var att in msg.Attachments)
            {
                attTable.AddRow(
                    att.FileName,
                    att.DisplaySize,
                    att.ContentType
                );
            }
            AnsiConsole.Write(attTable);
        }
    }

    private static string GetHeaderMarkup(MessageDetail msg)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"[bold underline]{EscapeMarkup(msg.Subject)}[/]");
        sb.AppendLine();
        sb.AppendLine($"[bold]From:[/]    {EscapeMarkup(msg.From)}");
        sb.AppendLine($"[bold]To:[/]      {EscapeMarkup(msg.To)}");
        if (!string.IsNullOrEmpty(msg.Cc))
            sb.AppendLine($"[bold]Cc:[/]      {EscapeMarkup(msg.Cc)}");
        sb.AppendLine($"[bold]Date:[/]    {msg.DisplayDate}");
        sb.AppendLine($"[bold]Folder:[/]  {EscapeMarkup(msg.FolderPath)}");
        sb.AppendLine($"[bold]ID:[/]      [grey]{msg.EntryId}[/]");
        sb.AppendLine($"[bold]Type:[/]    {msg.BodyType}");

        if (msg.Recipients.Count > 0)
        {
            sb.AppendLine($"[bold]Recipients:[/]");
            foreach (var r in msg.Recipients)
            {
                sb.AppendLine($"  [grey]{r.RecipientType}[/] {EscapeMarkup(r.DisplayName)} <{EscapeMarkup(r.EmailAddress)}>");
            }
        }

        return sb.ToString();
    }

    private static string StripHtml(string html)
    {
        // Simple HTML tag stripping
        var result = System.Text.RegularExpressions.Regex.Replace(html, @"<[^>]+>", "");
        result = System.Text.RegularExpressions.Regex.Replace(result, @"&nbsp;", " ");
        result = System.Text.RegularExpressions.Regex.Replace(result, @"&amp;", "&");
        result = System.Text.RegularExpressions.Regex.Replace(result, @"&lt;", "<");
        result = System.Text.RegularExpressions.Regex.Replace(result, @"&gt;", ">");
        result = System.Text.RegularExpressions.Regex.Replace(result, @"&quot;", "\"");
        result = System.Text.RegularExpressions.Regex.Replace(result, @"\s+", " ").Trim();
        return result;
    }

    private static string EscapeMarkup(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        return text.Replace("[", "[[").Replace("]", "]]");
    }
}
