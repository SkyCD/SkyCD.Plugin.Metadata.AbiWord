# AbiWord Document Metadata and Preview for SkyCD

Read document metadata and show a preview of the leading text.

## Install and use

In SkyCD 3, open **Options → Plugins → Browse**, search for **AbiWord Document Metadata and Preview**, and install it. Restart SkyCD to load the plugin.

## Supported formats

[AbiWord XML and gzip-compressed AbiWord documents](https://en.wikipedia.org/wiki/AbiWord).

## Run the tests

Run the test suite with the .NET 10 SDK and read access to the SkyCD GitHub Packages NuGet source.

    dotnet test tests/SkyCD.Plugin.Metadata.AbiWord.Tests/SkyCD.Plugin.Metadata.AbiWord.Tests.csproj -c Release

## License

[MIT](LICENSE). The [original SkyCD notice](NOTICE-SkyCD-BSD-2-Clause.txt) accompanies the extracted code.
