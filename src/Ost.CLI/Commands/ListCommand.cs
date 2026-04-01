using System.CommandLine;
using Ost.Core.Models;
using Ost.Service;
using Spectre.Console;

namespace Ost.CLI.Commands;

/// <summary>
/// Implements the 'ost list' command — display folder tree or folder contents.
/// </summary>
public static class ListCommand
{
    public static Command Create()
    {
        var fileArg = new Argument<string>("file", "Path to the PST/OST file");
        var folderOption = new Option<string?>(["--folder", "-f"], "List messages in a specific folder");
        var jsonOption = new Option<bool>(["--json"], "Output in JSON format");

        var command = new Command("list", "List folders or messages in a PST/OST file")
        {
            fileArg,
            folderOption,
            jsonOption,
        };

        command.SetHandler(async (context) =>
        {
            var filePath = context.ParseResult.GetValueForArgument(fileArg);
            var folderPath = context.ParseResult.GetValueForOption(folderOption);
            var asJson = context.ParseResult.GetValueForOption(jsonOption);

            await Execute(filePath, folderPath, asJson);
        });

        return command;
    }

    private static async Task Execute(string filePath, string? folderPath, bool asJson)
    {
        await Task.Run(() =>
        {
            using var pstService = new PstService();
            try
            {
                var pstFile = pstService.OpenFile(filePath);
                AnsiConsole.MarkupLine($"[bold cyan]{pstFile.FilePath}[/] ({pstFile.DisplaySize})");
                AnsiConsole.WriteLine();

                if (!string.IsNullOrEmpty(folderPath))
                {
                    // List messages in a folder
                    var messages = pstService.ListMessages(folderPath);

                    if (asJson)
                    {
                        var json = System.Text.Json.JsonSerializer.Serialize(messages, new System.Text.Json.JsonSerializerOptions
                        {
                            WriteIndented = true,
                            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                        });
                        Console.WriteLine(json);
                    }
                    else
                    {
                        RenderMessageList(folderPath, messages);
                    }
                }
                else
                {
                    // List folder tree
                    var root = pstService.GetFolderTree();

                    if (asJson)
                    {
                        var json = System.Text.Json.JsonSerializer.Serialize(root, new System.Text.Json.JsonSerializerOptions
                        {
                            WriteIndented = true,
                            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                        });
                        Console.WriteLine(json);
                    }
                    else
                    {
                        RenderFolderTree(root);
                    }
                }
            }
            catch (FileNotFoundException ex)
            {
                AnsiConsole.MarkupLine($"[red]Error:[/] File not found: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                AnsiConsole.MarkupLine($"[red]Error:[/] {ex.Message}");
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Error:[/] {ex.Message}");
            }
        });
    }

    private static void RenderFolderTree(FolderInfo root)
    {
        var tree = new Tree($"[bold]{root.Name}[/] [grey]({root.TotalMessageCount} messages)[/]");

        foreach (var sub in root.SubFolders)
        {
            AddFolderNode(tree.AddNode(""), sub);
        }

        AnsiConsole.Write(tree);
    }

    private static void AddFolderNode(IHasTreeNodes node, FolderInfo folder)
    {
        var label = folder.ContentCount > 0
            ? $"[bold]{folder.Name}[/] [grey]({folder.ContentCount})[/]"
            : $"[bold]{folder.Name}[/]";

        var child = node.AddNode(label);

        foreach (var sub in folder.SubFolders)
        {
            AddFolderNode(child, sub);
        }
    }

    private static void RenderMessageList(string folderPath, List<MessageInfo> messages)
    {
        AnsiConsole.MarkupLine($"[bold]Folder:[/] {folderPath} [grey]({messages.Count} messages)[/]");
        AnsiConsole.WriteLine();

        if (messages.Count == 0)
        {
            AnsiConsole.MarkupLine("[grey]No messages found.[/]");
            return;
        }

        var table = new Table();
        table.Border = TableBorder.Simple;
        table.AddColumn("[grey]#[/]");
        table.AddColumn("Date");
        table.AddColumn("From");
        table.AddColumn("Subject");
        table.AddColumn("[grey]Att[/]");

        for (int i = 0; i < messages.Count; i++)
        {
            var msg = messages[i];
            table.AddRow(
                $"[grey]{i + 1}[/]",
                msg.DisplayDate,
                Truncate(msg.From, 25),
                Truncate(msg.TruncatedSubject, 40),
                msg.HasAttachments ? $"[yellow]📎 {msg.AttachmentCount}[/]" : ""
            );
        }

        AnsiConsole.Write(table);
    }

    private static string Truncate(string value, int maxLen)
    {
        if (string.IsNullOrEmpty(value)) return "";
        return value.Length > maxLen ? value[..maxLen] + "…" : value;
    }
}
