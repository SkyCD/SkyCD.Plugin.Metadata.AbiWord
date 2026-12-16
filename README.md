[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.Metadata.AbiWord?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.Metadata.AbiWord?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.AbiWord/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.Metadata.AbiWord/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.AbiWord/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.Metadata.AbiWord/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.AbiWord/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# AbiWord Document Metadata and Preview

[AbiWord](https://sourceforge.net/projects/abiword/) is a free, open-source word processor. Its
documents use the `.abw` extension, and a gzip-compressed variant uses `.zabw`. This plugin lets
SkyCD read the metadata stored in those documents, such as the title, author, and subject, and show
a small preview image of the document's leading text. It is read-only: SkyCD never edits or saves
the document itself.

## What this plugin supports

When a scanned folder puts AbiWord documents (`.abw` and `.zabw` files) into a SkyCD catalog, the
plugin reads their details and shows them in the properties view (**Alt+Enter**) as plain text
values:

- Container (always `abw`) and FormatVersion (the AbiWord document format version).
- Title, Author, Subject, Description, Keywords, Language, Publisher, Contributor, Rights, Type,
  Source, Relation, Identifier, Coverage, Date, LastChanged, Format, Generator.

Fields the document leaves empty are omitted. When several entries repeat a field, the last
non-empty value wins.

The preview pass renders a page-shaped thumbnail of the document's leading body paragraphs: up to
200 paragraphs and 20,000 characters, with the image capped at 768 pixels on its longest edge.
Tables, lists, headers, and footers are not part of the preview text.

### Not supported

- Saving or converting documents. The plugin is read-only: SkyCD cannot write `.abw` files back
  or export them to another format.
- Encrypted documents. They fail with a decode error instead of being misread.
- Files larger than 16 MB, or more than 32 MB once decompressed. A single metadata field is
  limited to 4,096 characters.
- Damaged documents. Corrupt gzip data or malformed XML fail with a decode error instead of
  producing partial metadata. A document whose body text cannot be recovered simply shows no
  preview.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "AbiWord Document Metadata and Preview" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.Metadata.AbiWord.<version>.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.Metadata.AbiWord/releases).
2. Extract it and copy the plugin files from `lib/` into a new folder under your SkyCD plugin
   folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.Metadata.AbiWord/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK; check out [SkyCD](https://github.com/SkyCD/SkyCD) at
  `main` under `.host/SkyCD` (or point the MSBuild property `SkyCDHostRoot` at that checkout);
  restore requires access to the SkyCD GitHub Packages feed.
- The repository has no solution file. Build and test per project:
  `dotnet build src/SkyCD.Plugin.Metadata.AbiWord -c Release` and
  `dotnet test tests/SkyCD.Plugin.Metadata.AbiWord.Tests -c Release`.
- The tests build AbiWord documents and compressed containers in memory, so no binary document
  samples are needed to run them.

## License

[MIT](LICENSE).