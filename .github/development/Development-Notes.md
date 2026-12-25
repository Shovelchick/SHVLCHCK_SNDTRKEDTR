# SHVLCHCK_SNDTRK: Development notes

## Publish

### Windows

```text
dotnet publish src/SHVLCHCK.Soundtrack.Editor -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false -p:GenerateDocumentationFile=false
  ```
