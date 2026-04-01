using System.CommandLine;
using Ost.Service;
using Spectre.Console;

namespace Ost.CLI.Commands;

/// <summary>
/// Implements the 'ost attach' command — extract attachments.
/// </summary>
public static class AttachCommand
{
    public static Command Create()
    {
        var fileArg = new Argument<string>("file", "Path to the PST/OST file");
        var idOption = new Option<string?>(["--id", "-i"], "Message entry ID");
        var indexOption = new Option<int?>(["--index", "-n"], "Message index in folder (0-based)");
        var folderOption = new Option<string?>(["--folder", "-f"], "Folder path (for --index or batch extraction)");
        var outputOption = new Option<string>(["--output", "-o"], () => ".", "Output directory");

        var command = new Command("attach", "Extract attachments from messages")
        {
            fileArg,
            idOption,
            indexOption,
            folderOption,
            outputOption,
        };

        command.SetHandler(async (context) =>
        {
            var filePath = context.ParseResult.GetValueForArgument(fileArg);
            var id = context.ParseResult.GetValueForOption(idOption);
            var index = context.ParseResult.GetValueForOption(indexOption);
            var folder = context.ParseResult.GetValueForOption(folderOption);
            var outputDir = context.ParseResult.GetValueForOption(outputOption);

            if (string.IsNullOrEmpty(id) && !index.HasValue && string.IsNullOrEmpty(folder))
            {
                AnsiConsole.MarkupLine("[red]Error:[/] Specify --id for a single message, --folder for batch extraction.");
                return;
            }
            if (index.HasValue && string.IsNullOrEmpty(folder))
            {
                AnsiConsole.MarkupLine("[red]Error:[/] --folder is required when using --index.");
                return;
            }

            await Execute(filePath, id, index, folder, outputDir);
        });

        return command;
    }

    private static async Task Execute(string filePath, string? id, int? index, string? folder, string outputDir)
    {
        await Task.Run(() =>
        {
            using var pstService = new PstService();
            try
            {
                pstService.OpenFile(filePath);
                var attachService = new AttachService(pstService);

                if (!string.IsNullOrEmpty(id))
                {
                    // Extract attachments from single message
                    var detail = pstService.GetMessage(id);
                    var paths = attachService.ExtractAttachments(detail, outputDir);

                    if (paths.Count == 0)
                    {
                        AnsiConsole.MarkupLine("[yellow]No file attachments found.[/]");
                    }
                    else
                    {
                        foreach (var path in paths)
                            AnsiConsole.MarkupLine($"[green]Saved:[/] {path}");
                    }
                }
                else if (!string.IsNullOrEmpty(folder))
                {
                    // Batch extract from folder
                    AnsiConsole.Status()
                        .Start("[cyan]Extracting attachments...[/]", ctx =>
                        {
                            var result = attachService.ExtractAllAttachments(folder!, outputDir);
                            AnsiConsole.MarkupLine($"[green]Extracted {result.TotalExtracted} attachments[/] to {result.OutputDirectory}");
                            if (result.TotalSkipped > 0)
                                AnsiConsole.MarkupLine($"[yellow]Skipped {result.TotalSkipped} items[/]");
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
