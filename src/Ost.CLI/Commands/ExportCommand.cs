using System.CommandLine;
using Ost.Core.Models;
using Ost.Service;
using Spectre.Console;

namespace Ost.CLI.Commands;

/// <summary>
/// Implements the 'ost export' command — export messages to various formats.
/// </summary>
public static class ExportCommand
{
    public static Command Create()
    {
        var fileArg = new Argument<string>("file", "Path to the PST/OST file");
        var idOption = new Option<string?>(["--id", "-i"], "Message entry ID to export");
        var indexOption = new Option<int?>(["--index", "-n"], "Message index in folder (0-based)");
        var folderOption = new Option<string?>(["--folder", "-f"], "Folder path (for --index or batch export)");
        var formatOption = new Option<string>(["--format", "-F"], () => "json", "Export format: eml, json, mbox");
        var outputOption = new Option<string>(["--output", "-o"], () => ".", "Output directory");

        var command = new Command("export", "Export messages to eml, json, or mbox format")
        {
            fileArg,
            idOption,
            indexOption,
            folderOption,
            formatOption,
            outputOption,
        };

        command.SetHandler(async (context) =>
        {
            var filePath = context.ParseResult.GetValueForArgument(fileArg);
            var id = context.ParseResult.GetValueForOption(idOption);
            var index = context.ParseResult.GetValueForOption(indexOption);
            var folder = context.ParseResult.GetValueForOption(folderOption);
            var format = context.ParseResult.GetValueForOption(formatOption);
            var outputDir = context.ParseResult.GetValueForOption(outputOption);

            if (string.IsNullOrEmpty(id) && !index.HasValue && string.IsNullOrEmpty(folder))
            {
                AnsiConsole.MarkupLine("[red]Error:[/] Specify --id for a single message, --folder for batch export.");
                return;
            }

            await Execute(filePath, id, index, folder, format, outputDir);
        });

        return command;
    }

    private static async Task Execute(string filePath, string? id, int? index, string? folder, string format, string outputDir)
    {
        await Task.Run(() =>
        {
            using var pstService = new PstService();
            try
            {
                pstService.OpenFile(filePath);
                var exportService = new ExportService(pstService);

                if (!string.IsNullOrEmpty(id))
                {
                    // Export single message by ID
                    var detail = pstService.GetMessage(id);
                    var resultPath = exportService.ExportMessage(detail, format, outputDir);
                    AnsiConsole.MarkupLine($"[green]Exported:[/] {resultPath}");
                }
                else if (index.HasValue && !string.IsNullOrEmpty(folder))
                {
                    // Export single message by index
                    var detail = pstService.GetMessageByIndex(folder, index.Value);
                    var resultPath = exportService.ExportMessage(detail, format, outputDir);
                    AnsiConsole.MarkupLine($"[green]Exported:[/] {resultPath}");
                }
                else if (!string.IsNullOrEmpty(folder))
                {
                    // Batch export all messages in a folder
                    AnsiConsole.Status()
                        .Start("[cyan]Reading messages...[/]", ctx =>
                        {
                            var messages = pstService.ListMessages(folder!);
                            var details = messages.Select(m => pstService.GetMessage(m.EntryId)).ToList();

                            ctx.Status = "[cyan]Exporting messages...[/]";
                            var resultPath = exportService.ExportMessages(details, format, outputDir, folder);
                            AnsiConsole.MarkupLine($"[green]Exported {details.Count} messages to:[/] {resultPath}");
                        });
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Error:[/] {ex.Message}");
            }
        });
    }
}
