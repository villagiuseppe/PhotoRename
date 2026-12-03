# PhotoRename Improvement Plan

This plan is based on the current implementation in `src/PhotoRename.ClassLib/PhotoMetadata.cs`, the console entry point, the xUnit tests, and the README. Completed recommendations are marked; the remaining items are proposals.

## Current state

- The class library reads the EXIF DateTime Original tag (`0x9003`) and formats a filename as `yyyyMMdd_HHmmss`.
- The tests expect `20181227_165708`, cover a two-hour fixed offset, and verify culture-independent formatting.
- EXIF dates are parsed invariantly; whitespace paths, invalid images, missing metadata, and malformed capture dates have explicit errors.
- The console app previews and applies top-level JPG/JPEG renames, preserves extensions, and skips collisions without overwriting.
- The projects target the legacy `netcoreapp2.2` framework. Tests use xUnit and are not included in the solution.
- A shared application version is defined in `Directory.Build.props`, currently `1.2.0`, and managed using Semantic Versioning.

## Recommended plan

### 1. Agree on the behavior contract [complete]

The initial contract is:

- Use the Windows-safe `yyyyMMdd_HHmmss` timestamp format.
- Treat `offset` as a fixed number of hours added to the EXIF date, not as a time-zone conversion.
- Process `.jpg` and `.jpeg` files in the selected directory only; do not process subdirectories.
- Skip and report files whose capture date is missing or invalid.
- Skip and report collisions or existing destinations; never overwrite files.
- Target Windows initially and retain `netcoreapp2.2` for this implementation phase; consider framework upgrades separately.

The existing code uses the selected format and adds the offset. A regression test covers a non-zero offset. Directory-processing rules are documented in the README.

### 2. Make EXIF date handling reliable [complete]

- Parse the EXIF value with an exact `yyyy:MM:dd HH:mm:ss` pattern and invariant culture.
- Trim EXIF null terminators and surrounding whitespace before parsing.
- Throw `InvalidDataException` for invalid/unsupported image data, a missing DateTime Original tag, or a malformed EXIF date; do not return `DateTime.MinValue`.
- Reject null, empty, and whitespace paths with `ArgumentException`; allow file-system errors to retain their specific types.
- Keep the stream and image disposed on every path and use invariant culture for filename formatting.
- Add focused tests for culture independence, whitespace paths, missing metadata, malformed dates, and invalid image data.

**Status:** the test project builds and all 8 tests pass when run with major runtime roll-forward. The installed environment does not include the target .NET Core 2.2 runtime, so execution on that exact runtime remains unverified.

### 3. Implement the actual directory-renaming workflow [complete]

- Use a simple CLI: accept a directory argument or prompt for it, with an optional fixed-hour offset.
- Enumerate only `.jpg` and `.jpeg` files in the selected directory; do not recurse into subdirectories.
- Build a preview before modifying files, showing each source path, proposed name, and any problem.
- Require confirmation before applying the preview.
- Skip and report missing or invalid capture dates. Skip and report collisions and existing destinations; never overwrite files.
- Report successes, skipped files, and failures at the end; handle per-file errors without hiding them or leaving the user unsure what changed.
- Support cancellation before changes begin, and clearly report partial completion if cancellation or an error occurs during renaming.

**Status:** the CLI, preview, confirmation, collision checks, safe renames, and cancellation reporting are implemented. The Terminal.Gui wildcard dependency was removed because the CLI does not use it.

### 4. Expand focused tests [complete]

Keep the existing expected filename as a compatibility check unless the behavior contract is intentionally changed. Coverage added:

- EXIF dates with positive and negative fixed-hour offsets across year and leap-day boundaries, plus offsets outside the supported `DateTime` range.
- Missing-file and rename-time file-system failures, including a failure followed by a successful rename and a destination created after preview.
- Command-line argument validation, accepted offset arguments, and interactive confirmation behavior.

Fixture paths now resolve from the test assembly output directory, with the sample image copied there as a test fixture. Run the test project directly because it is currently outside `PhotoRename.sln`.

**Status:** all listed cases are implemented and covered by 23 passing tests. Tests were run from outside the repository to verify fixture-path independence; execution on the target .NET Core 2.2 runtime remains unavailable in the current environment.

**Done when:** the new behavior has focused regression tests and the suite passes from a clean checkout using the documented command. The implementation and tests are complete; validation on the target .NET Core 2.2 runtime remains unavailable in the current environment.

### 5. Improve maintainability and distribution [complete]

- [x] Centralize the project version in `Directory.Build.props` and establish the SemVer policy: patch for fixes, minor for backward-compatible features, and major for breaking changes.
- [x] Update the README with actual usage, supported platform, filename format, offset semantics, missing-date behavior, and collision handling.
- [x] Remove the unused `Terminal.Gui` wildcard dependency after choosing the CLI workflow.
- [x] Audit imports and packages; all remaining imports and dependencies are used, so no additional removals were warranted.
- [x] Introduce `PhotoMetadata` as the focused metadata/filename API while retaining `Utils` as an obsolete compatibility facade.
- [x] Document the separate .NET upgrade plan without changing the agreed `netcoreapp2.2` target in this work.

The separate upgrade should evaluate `net10.0-windows` as the target, refresh the compatibility and test packages, validate EXIF reading and directory renaming on Windows, and run build/tests without runtime roll-forward. This upgrade has not been performed or validated here.

**Status:** the maintainability changes and follow-up upgrade plan are complete. The framework upgrade remains a separate task and must be validated independently from the core rename feature.

## Suggested order

1. [x] Agree on the behavior contract.
2. [x] Harden EXIF handling and add its tests.
3. [x] Implement preview-first directory processing with collision protection.
4. [x] Complete remaining failure-mode and command-line tests.
5. [x] Improve maintainability and distribution; record the framework upgrade as a separate task.
