# Backend .editorconfig rules enforced by the build (rule 0.16)

Moved out of `SKILL.md` of the `backend-api-standards` skill on 2026-11-17 so that `SKILL.md` stays short. The text and the section numbers are unchanged, so every document that cites a section number still points to the right text. The `SKILL.md` stub of each section says when to read this file.

### 0.16 `Source/Backend/.editorconfig` is enforced by the build
`Source/Backend/.editorconfig` applies to every `.cs` file and `Directory.Build.props` turns the analyzers on (`EnableNETAnalyzers`, `AnalysisLevel=latest`, `EnforceCodeStyleInBuild=true`, `GenerateDocumentationFile=true`, `TreatWarningsAsErrors=true`). This rule is the readable summary; if it and the file differ, the file wins.

**Zero warnings and zero errors, always (MUST).** The solution builds with **0 errors and 0 warnings**, including every test project, and stays that way after every change, not only before a release. This is enforced, not a wish:
1. Every rule in `.editorconfig` is `error`, `silent` or `none`. There is no `warning` or `suggestion` severity, so a problem is red in the editor as you type and fails the build; it is never a green or blue squiggle you can scroll past. A new rule is added as `error` or not at all.
2. `TreatWarningsAsErrors` is `true`, so a compiler, nullable, async, NuGet or analyzer warning also fails the build. Fix the cause (the code, the package version), never the symptom.
3. Do not silence a problem: no `#pragma warning disable`, `[SuppressMessage]`, `<NoWarn>`, `<WarningsNotAsErrors>`, `!` (null-forgiving) to hide a real null, or lowering a severity in `.editorconfig` to make the build pass. The one standing exception is `CS1591` (missing XML text on a public member), set to `none` once in `.editorconfig` and `Directory.Build.props`. If a rule truly cannot apply to this solution, change it in `.editorconfig` in its own change and say why in the final answer.
4. When a build or an editor shows a warning or error in a file you did not touch (a package advisory, a new analyzer), fix it or tell the user; do not carry it forward.
5. Do not auto-apply `dotnet format` to the whole solution without reading the diff: it rewrites `Program.cs` top-level statements into a `Main` method if the `csharp_style_prefer_top_level_statements` rule disagrees with the code (it is `true:error` here).

Check before declaring done (from `Source/Backend`):
```powershell
dotnet build CatholicConnect.slnx --no-incremental          # 0 errors, 0 warnings; --no-incremental because analyzer results are cached otherwise
dotnet format CatholicConnect.slnx --verify-no-changes --severity info --no-restore   # 0 findings: line endings, final newline, using order (what the IDE shows and the build does not)
dotnet test CatholicConnect.slnx
```
If `dotnet format --verify-no-changes` reports `ENDOFLINE`, `FINALNEWLINE` or `IMPORTS`, fix them with `dotnet format whitespace CatholicConnect.slnx --no-restore` (whitespace only, safe). Never run plain `dotnet format` or `dotnet format style` over the solution (it rewrites code, rule 0.16.5). A file written by a tool or restored with `git checkout` can come back LF because `.gitattributes` says `eol=lf` while `.editorconfig` wants CRLF: run the whitespace command again.

**Files and layout** (IDE0055 is an error): UTF-8, **CRLF**, final newline, no trailing whitespace, 4 spaces (json/yml: 2), never two blank lines in a row (IDE2000); braces on their own line and always present (`else` / `catch` / `finally` start a new line); one statement per line; base lists without a space before the colon (`public class A: B`); wrapped expressions break before the operator and mixed operators are parenthesised; **block-scoped namespaces** (file-scoped is an error) and the namespace equals the folder path (IDE0130 error); modifier order `public static async`, `private static readonly`; every non-interface member has an explicit accessibility modifier (error).

**Names** (error): types, methods, properties, events PascalCase; interfaces start with `I`; parameters and locals camelCase; private and internal fields `_camelCase` (including `private static readonly`); private and internal `const` stay PascalCase and never hold a paging, search, sort or length limit (rule 0.17).

**Types and bodies:** never `var` for a built-in type (`int`, `long`, `string`, `bool`, `object`, `double`, ...), even when the right side is generic: `int id = await ...;` (IDE0008 error); `var` stays for every other type. Methods, constructors, operators, indexers and local functions have block bodies; properties and accessors are expression-bodied (error); auto-properties where there is no logic (error). Idioms that are errors: `??`, `??=`, `?.`, `is null` / `is not`, `throw` expressions, switch expressions, index and range operators, target-typed `new()`, `default` not `default(T)`, inline `out var`, `using var`, compound assignment. Never initialise to the default (`= 0`, `= null`: CA1805). Never-reassigned fields are `readonly` (error). An internal class nothing derives from is `sealed` (CA1852).

**Null safety and arguments:** nullable references are on and CS8600 to CS8604, CS8618, CS8625, CS8629 are errors: a DTO reference property has a default (`= string.Empty`, `= []`) or is `string?`. **CA1062 (error):** a public method that dereferences a reference-type parameter starts with `ArgumentNullException.ThrowIfNull(parameter);`, one line per parameter in signature order, before anything else (before `var result = new ResultArgs();` in a service). It is not needed when the method only hands the parameter on.
```csharp
public async Task<int> AddDeaneryAsync(DeaneryDTO input)
{
    ArgumentNullException.ThrowIfNull(input);
    var parameters = new DynamicParameters();
    parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
    parameters.Add(Params.Deanery.Name, input.Name, DbType.String);
    int id = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.DeaneryManage, parameters, CommandType.StoredProcedure);
    return id;
}
```

**Async and exceptions:** no `async` method without `await` (CS1998), no un-awaited task (CS4014), the async overload inside an async method (CA1849), a `CancellationToken` is forwarded (CA2016). Never `throw new Exception(...)` (CA2201); rethrow with `throw;` (CA2200); `nameof(...)` for a parameter name (CA2208).

**Unused code** (errors): unused parameters (IDE0060), private members (IDE0051, IDE0052), locals (CS0168, CS0219), suppressions (IDE0079). **Security category analyzers are errors** (SQL built from strings, weak crypto, ...), which is why every query is parameterised (rule 0.4).

**Generated code** is exempt: `*.Designer.cs`, `AssemblyInfo.cs`, `*.G.cs`. There is no scaffolded code in this solution.

**StyleCop:** the `SA*` lines do nothing until `StyleCop.Analyzers` is referenced (it is not). Write new code the way they ask anyway: XML text ends with a period (SA1629), a comment on every element and parameter (SA1600, SA1611), `//` followed by a space (SA1005).

