# SHVLCHCK_SNDTRK: Development notes

## Publish

### Windows

```text
dotnet publish src/SHVLCHCK.Soundtrack.Editor -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false -p:GenerateDocumentationFile=false
  ```


Let's also start a new thread to update the following documentation (if it needs to be updated):

* repo README.md
* `docs/`

  - `CHANGELOG.md`
  - `FAQ.md`
  - `KNOWN-ISSUES.md`
  - `NOTICES.md`
  - `ROADMAP.md`
  - `TROUBLESHOOTING.md`

* Release notes (`docs/rn/rn0.0.md`)
* docs/dev/*
* docs/man/*`


- Quick code review
- version update
- Update documentation CHANGELOG.md and Release notes, if needed
- Update `docs/FAQ.md`, `docs/KNOWN-ISSUES.md`, `docs/NOTIFICATIONS.md`, `docs/ROADMAP.md`,`docs/TROUBLESHOOTING.md`
- Update manual, and include screenshots
- Update
  - 

- Modifications to the soundtrack editor is complete, and it's all "our" code now, so you can pull whatever you need into SHVLCHCK.
