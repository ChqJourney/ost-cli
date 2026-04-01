using System.CommandLine;
using Ost.CLI.Commands;

namespace Ost.CLI;

/// <summary>
/// ost — A CLI tool to read and search Outlook PST/OST files.
/// </summary>
public static class Program
{
    static int Main(string[] args)
    {
        var rootCommand = new RootCommand("ost — Read and search Outlook PST/OST files offline");

        rootCommand.AddCommand(ListCommand.Create());
        rootCommand.AddCommand(SearchCommand.Create());
        rootCommand.AddCommand(ReadCommand.Create());
        rootCommand.AddCommand(ExportCommand.Create());
        rootCommand.AddCommand(AttachCommand.Create());

        return rootCommand.Invoke(args);
    }
}
