# Repository Guidelines

## Project overview

PhotoRename is a small C# application for deriving photo names from image metadata.

- `src/PhotoRename.ClassLib` contains shared utilities, including EXIF date extraction and filename formatting.
- `src/PhotoRename.ConsoleApp` contains the preview-first command-line application.
- `test/PhotoRename.Tests` contains xUnit tests for the class library and CLI. The test project is not included in `PhotoRename.sln`, so run it directly.

## Project-specific guidance

- Check the implementation and tests before changing filename formats or EXIF date handling; preserve the tested output and offset behavior.
- Dispose image and file-stream resources on every path. Keep image metadata handling compatible with the existing `System.Drawing` and `Microsoft.Windows.Compatibility` setup.
- Follow the existing namespaces and keep changes focused. Avoid broad architecture changes, dependency-injection frameworks, or target-framework/package upgrades unless the task calls for them.
- Add XML documentation for public APIs introduced or substantially changed; avoid unrelated documentation rewrites.
- Document every implemented change in `README.md`; after implementation, update `plan.md` to mark the corresponding recommendation complete or revise the plan. Keep both files consistent with the actual code.
- For every implemented code or behavior change, update the shared version in the root `Directory.Build.props` using SemVer: patch for fixes, minor for backward-compatible features, and major for breaking changes. Keep the version in `README.md` in sync; documentation-only edits do not trigger a version bump.
- The project targets `netcoreapp2.2`. Consider this legacy target when selecting APIs and interpreting build or restore failures.

## Build and test

- Build the console application: `dotnet build src/PhotoRename.ConsoleApp/PhotoRename.ConsoleApp.csproj`
- Run the unit tests: `dotnet test test/PhotoRename.Tests/PhotoRename.Tests.csproj`

Run the test project directly rather than relying on the solution to discover it.
