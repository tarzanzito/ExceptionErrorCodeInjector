# ExceptionErrorCodeInjector

C# utility that recursively scans *.cs files from a given root folder and prepends a unique error code to each thrown exception message.

## What It Does

- Walks through all subdirectories starting from a specified root folder.
- Processes every *.cs source file it finds.
- Locates throw new ...Exception(...) statements and throw expressions (such as x ?? throw new ...).
- Injects a unique error code at the beginning of each exception message so runtime errors can be traced directly back to their exact source location.

## Core

1. **ErrorCodeSyntaxRewriter**
   - Takes the full C# source file (*.cs) and processes it using Roslyn (VisitThrowStatement and VisitThrowExpression over BaseObjectCreationExpressionSyntax).
   - Receives an IErrorCodeProvider instance via constructor injection.
   - Called via Process(fullFileName, sourceCodeContent) or Process(fullFileName, rootDir, sourceCodeContent).

2. **ErrorCodeRegexProvider**
   - Implements IErrorCodeProvider and generates error codes from a given regex pattern.
   - Instantiated in Program.Main(...) and injected into ErrorCodeSyntaxRewriter.
   - DefaultErrorCodePattern = @"^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\] $";
   - Once instantiated, it can be tested directly with:

         string errCode = errorCodeRegexHelper.Generate();

## Supported String Forms

- Regular string literals ("...")
- Interpolated strings ($"...")
- Verbatim strings (@"...", $@"...", @$"...")
- Non-literal expressions without quotes or starting with code before the first quote (for example, Function() or Function() + "=Alfa")
- Parameterless throws such as throw new Exception() are also updated.
- Parameterless throws such as throw new() are also updated.

## Idempotency

- Messages that already match IErrorCodeProvider.IsMatch(...) are skipped and recorded in statistics, so running the tool multiple times before test or production does not stack duplicate prefixes.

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
    "C:\path\to\ExceptionErrorCodeInjector.exe" "$(SolutionDir)" > "$(SolutionDir)log.txt" 2>&1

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


