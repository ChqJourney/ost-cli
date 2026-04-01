# ost — Outlook PST/OST CLI Reader

A command-line tool to read, search, and export emails from Microsoft Outlook PST/OST files on Windows.

Built with C# / .NET 8, powered by [XstReader.Api](https://github.com/Dijji/XstReader).

## Features

- 📁 **Browse folders** — Tree view of all folders in PST/OST files
- 🔍 **Search** — Find messages by keyword, sender, recipient, date range
- 📖 **Read** — View full message details (headers, body, attachments)
- 📤 **Export** — Export messages to EML, JSON, or Mbox format
- 📎 **Extract** — Save attachments to local directory
- 🖥️ **Windows native** — Best compatibility with Outlook file formats
- 📦 **Single binary** — Zero dependencies, just `ost.exe`

## Installation

### Download from GitHub Releases

Download the latest `ost.exe` from [Releases](../../releases).

### Build from source

```bash
git clone https://github.com/<your-org>/ost.git
cd ost
dotnet publish src/Ost.CLI -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
```

The output binary will be at `src/Ost.CLI/bin/Release/net8.0/win-x64/publish/ost.exe`.

## Usage

```
ost <command> [options]

Commands:
  list      List folders or messages in a PST/OST file
  search    Search messages by keyword, sender, date, etc.
  read      Read full message details
  export    Export messages to eml, json, or mbox format
  attach    Extract attachments from messages

Options:
  -h, --help    Show help
  --version     Show version
```

### Examples

```bash
# List all folders
ost list mailbox.ost

# List messages in a folder
ost list mailbox.ost -f "收件箱"

# Search by keyword
ost search mailbox.pst -q "项目报告"

# Search by sender and date
ost search mailbox.pst --from "boss@company.com" --after 2025-01-01

# Read a message
ost read mailbox.pst --id <message-id>

# Export a message to EML
ost export mailbox.pst --id <message-id> --format eml -o ./exports

# Batch export all messages in a folder to JSON
ost export mailbox.pst --folder "收件箱" --format json -o ./exports

# Extract attachments from a single message
ost attach mailbox.pst --id <message-id> -o ./attachments

# Extract all attachments from a folder
ost attach mailbox.pst --folder "收件箱" -o ./attachments
```

### JSON Output

Add `--json` to `list` and `search` commands for machine-readable output:

```bash
ost search mailbox.pst -q "contract" --json | jq '.messages[] | {subject, from, date}'
```

## Supported File Formats

| Format | Outlook Versions | Status |
|--------|-----------------|--------|
| PST (Unicode 64-bit) | 2003-2019/365 | ✅ Full support |
| PST (ANSI 32-bit) | 2000-2002 | ✅ Full support |
| OST (Unicode) | 2003-2013 | ✅ Supported |
| OST (Encrypted/Compressed) | 2013+ | ⚠️ Best effort |

> **Note:** Outlook 2013+ uses stronger encryption (Compressible Encryption) for OST files. Compatibility varies — please test with your files.

## Tech Stack

- **.NET 8** — Long-term support runtime
- **XstReader.Api** — Open-source PST/OST parser (MIT license)
- **System.CommandLine** — CLI framework by Microsoft
- **Spectre.Console** — Rich terminal output

## License

MIT
