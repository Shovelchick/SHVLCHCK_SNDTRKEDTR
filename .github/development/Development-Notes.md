<div align="center">

  <img src="../logo/RepositoryTemplate-336x220.png" alt="Repository Template">

  <h1>Development Notes</h1>

</div>


## Publish

### Windows

```text
dotnet publish src/SHVLCHCK.Soundtrack.Editor -c Release -r win-x64 --self-contained `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=None -p:DebugSymbols=false -p:GenerateDocumentationFile=false
  ```
  