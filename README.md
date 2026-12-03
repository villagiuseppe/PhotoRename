# PhotoRename

PhotoRename is a small C# project for reading photo capture dates from EXIF metadata and deriving filename timestamps.

The console application provides a command-line workflow for previewing and renaming eligible photos.

## Current functionality

`PhotoRename.ClassLib.PhotoMetadata` provides:

- `GetDateTakenFromImage(path, offset)`, which reads the EXIF DateTime Original tag (`0x9003`) and adds `offset` hours to the date.
- `GetFileNameTakenFromImage(path, offset)`, which formats the resulting timestamp as `yyyyMMdd_HHmmss` (for example, `20181227_165708`). It returns the timestamp only; it does not append a file extension.

Example:

```csharp
string timestamp = PhotoMetadata.GetFileNameTakenFromImage(imagePath, offset: 0);
```

The offset is a fixed number of hours added to the EXIF value; it is not a time-zone conversion. Date parsing and filename formatting use invariant culture. A blank path throws `ArgumentException`; invalid or unsupported image data, missing capture-date metadata, or a malformed EXIF date throws `InvalidDataException`. File-system errors such as a missing file or insufficient permissions propagate to the caller.

The former `Utils` class remains as an obsolete compatibility facade; new code should use `PhotoMetadata`.

## Directory-renaming workflow

Pass a directory as the first argument, or run the application without a directory to enter its path interactively:

```powershell
dotnet run --project src/PhotoRename.ConsoleApp/PhotoRename.ConsoleApp.csproj -- "C:\Photos"
dotnet run --project src/PhotoRename.ConsoleApp/PhotoRename.ConsoleApp.csproj -- "C:\Photos" --offset 2
```

The application previews proposed changes and asks for confirmation before renaming. It processes only `.jpg` and `.jpeg` files directly inside the selected directory, preserves each file's extension, and does not recurse into subdirectories. The offset is an optional fixed number of hours added to each EXIF capture date; it defaults to zero.

Files with missing or invalid capture-date metadata and files with duplicate or existing target names are skipped and reported. Existing files are never overwritten. Press `Ctrl+C` during processing to stop between files; the final summary reports any partial completion.

The initial supported platform is Windows. The projects currently target **.NET Core 2.2**; upgrading the framework remains a separate planned change. The plan proposes `net10.0-windows` with a separate compatibility and dependency validation.

## Requirements

The class library uses `System.Drawing` through `Microsoft.Windows.Compatibility`. .NET Core 2.2 is a legacy target; compatibility with newer runtimes and non-Windows platforms has not been established.

## Versioning

The current version is **1.2.0**, defined centrally in `Directory.Build.props` and shared by the projects. The project follows Semantic Versioning: increment the patch number for fixes, the minor number for backward-compatible features, and the major number for breaking changes.

## Build and test

Build the console application:

```powershell
dotnet build src/PhotoRename.ConsoleApp/PhotoRename.ConsoleApp.csproj
```

Run the unit tests:

```powershell
dotnet test test/PhotoRename.Tests/PhotoRename.Tests.csproj
```

The xUnit test project is not included in `PhotoRename.sln`, so run it directly. If the .NET Core 2.2 runtime is unavailable but a newer runtime is installed, PowerShell can roll the test host forward:

```powershell
$env:DOTNET_ROLL_FORWARD = 'Major'
dotnet test test/PhotoRename.Tests/PhotoRename.Tests.csproj
Remove-Item Env:\DOTNET_ROLL_FORWARD
```

Roll-forward allows local validation but does not replace testing on the target runtime. The tests cover date offsets across year and leap-day boundaries, file-system failures during processing, partial rename results, CLI argument validation, and confirmation behavior. The EXIF fixture is copied to the test output directory, so tests do not depend on the runner's current working directory.

## Planned improvements

See [plan.md](./plan.md) for remaining recommendations, including a future framework upgrade.
