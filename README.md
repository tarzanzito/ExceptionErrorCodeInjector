# ExceptionErrorCodeInjector

C# utility that recursively scans *.cs files from a given root folder and prepends a unique error code to each thrown exception message.

## What It Does

- Walks through all subdirectories starting from a specified root folder.
- Processes every *.cs source file it finds.
- Locates throw new ...Exception(...) statements.
- Injects a unique error code at the beginning of each exception message so runtime errors can be traced directly back to their exact source location.

## Core

1. **ExceptionErrorCodeRewriter**
   - Takes a string containing the full C# source file (*.cs) and processes it using Roslyn.
   - Called in: Program.ProcessFile(...)

2. **ErrorCodeRegexProvider**
   - Generates error codes from a given regex pattern.
   - Instantiated in Program.Main(...) and injected into ExceptionErrorCodeRewriter.
   - DefaultErrorCodePattern = @"^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\] $";
   - Once instantiated, it can be tested directly with:

         string errCode = errorCodeRegexHelper.Generate();

## Supported String Forms

- Regular string literals ("...")
- Interpolated strings ($"...")
- Verbatim strings (@"...")
- Raw string literals ("""...""")
- Parameterless throws such as throw new Exception() are also updated.
- Parameterless throws such as throw new() are also updated.

## Idempotency

- Messages that already match the configured error code pattern are skipped (or updated, depending on your configuration), so running the tool multiple times before test or production does not stack duplicate prefixes.

## Uniqueness Across Runs

- Existing error codes found across *.cs files under the root folder are registered before generating new ones.
- Newly generated codes are checked against that set to avoid collisions with codes added in earlier runs.

## Ignored Folders

- Build and tooling directories such as bin, obj, .git, and .vs should be excluded when scanning the root folder.

## Comment

The idea is to run this process before deploying to test or production, so every thrown exception message gets a unique error code.

## Visual Studio

You can configure this utility under **Build -> Events -> Pre-build event** in the project properties so it runs automatically before each build:

    "C:\path\to\ExceptionErrorCodeInjector.exe" "$(SolutionDir)"

## Dry-Run Mode (Planned)

- Optional flag (for example, --dry-run) to inspect which files and exception messages would change without modifying any *.cs files, writing only a final summary file with statistics.

## Example

**Before:**

    throw new InvalidOperationException("Order cannot be processed.");

**After:**

    throw new InvalidOperationException("[ERR-A1B2C] Order cannot be processed.");

## Project Structure

- Solution: ExceptionErrorCodeInjector.sln
- Project: ExceptionErrorCodeInjector.csproj
- Root namespace: ExceptionErrorCodeInjector

## Dependencies

- Microsoft.CodeAnalysis.CSharp (Roslyn syntax parsing and rewriting)

## Getting Started

    git clone git@github.com:eu/ExceptionErrorCodeInjector.git
    cd ExceptionErrorCodeInjector
    dotnet build ExceptionErrorCodeInjector.sln
