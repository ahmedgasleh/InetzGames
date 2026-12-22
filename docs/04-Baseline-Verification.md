# Baseline Verification

## Verification record

Fresh commands were run on Windows on 2026-12-22 from the repository root.
The previous results supplied for this step are shown alongside fresh results.

| Check | Previously observed | Fresh result |
| --- | --- | --- |
| Source/test project count | 8 source, 4 test, 12 total | 8 source, 4 test, 12 total (`dotnet sln ... list`) |
| Debug solution build | Succeeded; Android, iOS, Mac Catalyst, and Windows targets built; no warnings or errors | Succeeded; all four MAUI target frameworks built; 0 warnings, 0 errors |
| Automated tests | 4 passed; 0 failed or skipped | 4 passed; 0 failed or skipped (one empty template test in each test project) |
| NuGet vulnerability audit | No vulnerable packages across all 12 projects after updating `Microsoft.AspNetCore.OpenApi` to address the previously reported `Microsoft.OpenApi` vulnerability | No vulnerable packages reported across all 12 projects, including transitive dependencies |

The previous and fresh build/test/audit outcomes match. Build and compile
success are not evidence of deployment or runtime behavior: no device
deployment, emulator launch, or runtime gameplay test was performed.

## SDK and target frameworks

Fresh SDK inspection:

```text
dotnet --version
11.0.101

dotnet --list-sdks
6.0.428
8.0.415
9.0.313
10.0.203
11.0.101
```

There is no repository `global.json`. Consequently, the SDK selected depends
on the installed SDKs and SDK resolution rules; this machine selected the
highest installed SDK, 11.0.101. This does not change the project target
frameworks: the eight source and four test projects target .NET 10, and MAUI
targets `net10.0-android`, `net10.0-ios`, `net10.0-maccatalyst`, and
`net10.0-windows10.0.19041.0` as configured.

**Recommendation:** agree on and document a .NET 10 SDK baseline for
contributors and CI. Consider a repository `global.json` pinned to an approved
.NET 10 SDK version with an intentional roll-forward policy. Do not add or
change `global.json` as part of this step; no SDK pin is currently present.

## NuGet dependency audit

Command run:

```powershell
dotnet list INetz.Games.sln package --vulnerable --include-transitive
```

The command completed successfully and reported no vulnerable packages for
each of the eight source projects and four test projects using the configured
NuGet sources. The API project references `Microsoft.AspNetCore.OpenApi`
10.0.12 in the working tree; the previous committed project-file version was
10.0.7. That project-file change was already present when this documentation
step began and is preserved, not attributed to this step.

## Source-control and sensitive-file checks

`.gitignore` excludes generated `bin/`, `obj/`, build output, test results,
environment files, local appsettings overrides, and common mobile signing
files. Checks confirmed generated API `bin` and `obj` files are ignored. The
tracked API appsettings files were inspected and contain only logging/host
configuration; no tracked environment, local appsettings, or common signing
candidate files were found. This is a repository inspection, not a general
secret-scanning guarantee.

## Git status at inspection

Before documentation edits, `git status --short` showed:

```text
 M src/INetz.Games.Api/INetz.Games.Api.csproj
```

This pre-existing change updates `Microsoft.AspNetCore.OpenApi` from 10.0.7
to 10.0.12. It is unrelated to the documentation edits and must be preserved.
The final status after this step should additionally include the requested
documentation files as untracked or modified; no commit or push is performed.

## Limitations

- The four tests are empty scaffold tests, despite their successful test-run
  status.
- No gameplay, device deployment, or runtime behavior was validated.
- Sha rules are not confirmed; no Sha implementation should be inferred.
- Current project boundaries are not wired with project references.
