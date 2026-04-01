using System.CommandLine;
using Ost.Core;
using Ost.Core.Models;
using Ost.Service;
using Spectre.Console;

namespace Ost.CLI.Commands;

/// <summary>
/// Implements the 'ost search' command — search messages with filters.
/// </summary>
public static class SearchCommand
{
    public static Command Create()
    {
        var fileArg = new Argument<string>("file", "Path to the PST/OST file");
        var queryOption = new Option<string?>(["--query", "-q"], "Search keyword in subject and sender");
        var fromOption = new Option<string?>(["--from"], "Filter by sender (partial match)");
        var toOption = new Option<string?>(["--to"], "Filter by recipient (partial match)");
        var folderOption = new Option<string?>(["--folder", "-f"], "Limit search to a specific folder");
        var afterOption = new Option<DateTime?>(["--after"], "Messages after this date (yyyy-MM-dd)");
        var beforeOption = new Option<DateTime?>(["--before"], "Messages before this date (yyyy-MM-dd)");
        var limitOption = new Option<int>(["--limit", "-n"], () => 50, "Max results to display");
        var jsonOption = new Option<bool>(["--json"], "Output in JSON format");

        var command = new Command("search", "Search messages in a PST/OST file")
        {
            fileArg,
            queryOption,
            fromOption,
            toOption,
            folderOption,
            afterOption,
            beforeOption,
            limitOption,
            jsonOption,
        };

        command.SetHandler(async (context) =>
        {
            var filePath = context.ParseResult.GetValueForArgument(fileArg);
            var query = context.ParseResult.GetValueForOption(queryOption);
            var from = context.ParseResult.GetValueForOption(fromOption);
            var to = context.ParseResult.GetValueForOption(toOption);
            var folder = context.ParseResult.GetValueForOption(folderOption);
            var after = context.ParseResult.GetValueForOption(afterOption);
            var before = context.ParseResult.GetValueForOption(beforeOption);
            var limit = context.ParseResult.GetValueForOption(limitOption);
            var asJson = context.ParseResult.GetValueForOption(jsonOption);

            await Execute(filePath, new SearchCriteria
            {
                Query = query,
                From = from,
                To = to,
                FolderPath = folder,
                After = after,
                Before = before,
                Limit = limit,
            }, asJson);
        });

        return command;
    }

    private static async Task Execute(string filePath, SearchCriteria criteria, bool asJson)
    {
        await Task.Run(() =>
        {
            using var pstService = new PstService();

            try
            {
                pstService.OpenFile(filePath);

                AnsiConsole.Status()
                    .Start("[cyan]Searching messages...[/]", ctx =>
                    {
                        var searchService = new SearchService(pstService);
                        var result = searchService.Search(criteria);

                        if (asJson)
                        {
                            var json = System.Text.Json.JsonSerializer.Serialize(new
                            {
                                totalCount = result.TotalCount,
                                offset = result.Offset,
                                limit = result.Limit,
                                messages = result.Messages,
                            }, new System.Text.Json.JsonSerializerOptions
                            {
                                WriteIndented = true,
                                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                            });
                            Console.WriteLine(json);
                        }
                        else
                        {
                            RenderSearchResults(criteria, result);
                        }
                    });
            }
            catch (FileNotFoundException ex)
            {
                AnsiConsole.MarkupLine($"[red]Error:[/] File not found: {ex.Message}");
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Error:[/] {ex.Message}");
            }
        });
    }

    private static void RenderSearchResults(SearchCriteria criteria, SearchResult result)
    {
        // Show search criteria summary
        var parts = new List<string>();
        if (!string.IsNullOrEmpty(criteria.Query)) parts.Add($"keyword=\"[cyan]{criteria.Query}[/]\"");
        if (!string.IsNullOrEmpty(criteria.From)) parts.Add($"from=\"[cyan]{criteria.From}[/]\"");
        if (!string.IsNullOrEmpty(criteria.To)) parts.Add($"to=\"[cyan]{criteria.To}[/]\"");
        if (!string.IsNullOrEmpty(criteria.FolderPath)) parts.Add($"folder=\"[cyan]{criteria.FolderPath}[/]\"");
        if (criteria.After.HasValue) parts.Add($"after=[cyan]{criteria.After:yyyy-MM-dd}[/]");
        if (criteria.Before.HasValue) parts.Add($"before=[cyan]{criteria.Before:yyyy-MM-dd}[/]");

        var filterDesc = parts.Count > 0 ? string.Join(", ", parts) : "[grey](no filters)[/]";
        AnsiConsole.MarkupLine($"[bold]Search:[/] {filterDesc}");
        AnsiConsole.MarkupLine($"[grey]Found {result.TotalCount} messages[/] (showing {result.Messages.Count})");
        AnsiConsole.WriteLine();

        if (result.Messages.Count == 0)
        {
            AnsiConsole.MarkupLine("[grey]No messages matched your criteria.[/]");
            return;
        }

        var table = new Table();
        table.Border = TableBorder.Simple;
        table.AddColumn("[grey]#[/]");
        table.AddColumn("Date");
        table.AddColumn("From");
        table.AddColumn("Folder");
        table.AddColumn("Subject");
        table.AddColumn("[grey]Att[/]");
        table.AddColumn("[grey]ID[/]");

        for (int i = 0; i < result.Messages.Count; i++)
        {
            var msg = result.Messages[i];
            table.AddRow(
                $"[grey]{i + 1}[/]",
                msg.DisplayDate,
                Truncate(msg.From, 20),
                Truncate(msg.FolderPath, 15),
                Truncate(msg.TruncatedSubject, 35),
                msg.HasAttachments ? $"[yellow]📎 {msg.AttachmentCount}[/]" : "",
                $"[grey]{msg.EntryId[^8..]}[/]"
            );
        }

        AnsiConsole.Write(table);

        if (result.HasMore)
        {
            AnsiConsole.MarkupLine($"[grey]Showing {result.Offset + 1}-{result.Offset + result.Messages.Count} of {result.TotalCount}. Use --offset {result.Offset + result.Messages.Count} for more.[/]");
        }
    }

    private static string Truncate(string value, int maxLen)
    {
        if (string.IsNullOrEmpty(value)) return "";
        return value.Length > maxLen ? value[..maxLen] + "…" : value;
    }
}
