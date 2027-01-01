# ExceptionErrorCodeInjector

C# utility that recursively scans *.cs files from a given root folder and prepends a unique error code to each thrown exception message.

## What It Does

- Walks through all subdirectories starting from a specified root folder.
- Processes every `*.cs` source file it finds.
- Locates `throw new ...Exception(...)` statements and throw expressions (such as `x ?? throw new ...`).
- Injects a unique error code at the beginning of each exception message so runtime errors can be traced directly back to their exact source location.

## Examples

### Before

```csharp
1. throw new("Message");
2. throw new Exception("Message");
3. throw new Exception("Message", ex);
4. throw new ArgumentNullException(nameof(user), "User cannot be null.");
5. string name = user.Name ?? throw new InvalidOperationException("Missing user name.");
6. throw new Exception( FunctionX() , ex);
```

### After

```csharp
1. throw new("[ERR-A1B2C] Message");
2. throw new Exception("[ERR-X5D2A] Message");
3. throw new Exception("[ERR-C5P2X] Message", ex);
4. throw new ArgumentNullException(nameof(user), "[ERR-E7J7Y] User cannot be null.");
5. string name = user.Name ?? throw new InvalidOperationException("[ERR-H9X1A] Missing user name.");
6. throw new Exception("[ERR-S2U9K] " + FunctionX() , ex);
```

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

## Project Structure

- Solution: ExceptionErrorCodeInjector.sln
- Project: ExceptionErrorCodeInjector.csproj
- Root namespace: ExceptionErrorCodeInjector
- Tests: ExceptionErrorCodeInjector.Tests.csproj

## Dependencies

- Microsoft.CodeAnalysis.CSharp (Roslyn syntax parsing and rewriting)


## Notes About `IsMatch` in Regex (System.Text.RegularExpressions)

<details>
<summary><strong>Regex Anchors (<code>^</code> and <code>$</code>) — <code>ErrorCodeRegexProvider</code></strong></summary>

<br>

Used in `ErrorCodeRegexProvider`, anchors control **where** in the string a pattern must match rather than matching characters themselves.

| Anchors | Pattern | Behavior | `"[ERR-P7S5O]"` | `"[ERR-P7S5O] error"` | `"Log: [ERR-P7S5O]"` |
| :--- | :--- | :--- | :---: | :---: | :---: |
| `^` and `$` | `^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\]$` | Exact match (entire string) | ✅ | ❌ | ❌ |
| None | `\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\]` | Contains (anywhere in string) | ✅ | ✅ | ✅ |
| `^` only | `^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\]` | Starts with pattern | ✅ | ✅ | ❌ |
| `$` only | `\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\]$` | Ends with pattern | ✅ | ❌ | ✅ |

> **Tip:** Both `[` and `]` have special meaning in regex (character classes), so escape them with a backslash (`\[` and `\]`) when matching literal brackets.

</details>


## My programming conditions

Paradigm and Coding Conventions

I refuse to write code following the functional paradigm simply because it is fashionable. It is an approach that offers no real advantage and, in my opinion, results in terrible code. I do not follow modern trends merely for the sake of appearances, nor without a solid, well-founded justification.
This codebase reflects my specific choices (the Object-Oriented paradigm) and is not the result of a lack of knowledge or an inability to keep up with new features.

As I often say:
- If you want functional programming, use F# and stop turning C# into a complete mess of "spaghetti code".

Operation: "Eliminate the functional paradigm and the bad ideas of Mads Torgersen" (and the group that likes it).

* `var` — I have no interest in it. (or very rarely)
* `record` types — I have no interest in them. (or very rarely)
* Returning `Tuple` — it’s a crime!!!
* Expression-bodied properties / methods (`=>`) — I have no interest in them.
* LINQ — I have no interest in it (or very rarely).
* Lambda functions — I have no interest in them (or very rarely).
* Anonymous methods — I have no interest in them (or very rarely).
* A class is an object, not merely a model.
* I use private fields, avoiding the paranoia of methods overloaded with parameters, a practice often driven by the "pure functions" narrative.
* An object validates itself, rather than relying on third parties to perform validation.
* Primitive Constructor -  I have no interest in them (or very rarely).


