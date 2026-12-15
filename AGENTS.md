# AGENTS.md

ArchitectureGuard is a Roslyn-based architecture-testing library: it evaluates rules against source, not IL, through a NetArchTest-style fluent API. Targets `net10.0`; there is no CI. `global.json` only opts `dotnet test` into Microsoft Testing Platform (MTP) mode and pins no SDK version.

## Commands

- Build: `dotnet build ArchitectureGuard.slnx`
- Test: `dotnet test --solution ArchitectureGuard.slnx` (add `--no-build` right after a build)
- One class: `dotnet test --project tests/ArchitectureGuard.Tests --filter-class "*.TypeRuleTests"`. One test: `--filter-method "*.TypeRuleTests.And_binds_tighter_than_Or"`. These are xunit's MTP options; `dotnet test --help` lists them all (`--filter-query`, `--filter-namespace`, ...). Filter kinds can't be mixed.
- List tests without running them: add `--list-tests`. Show each test's result: add `--output Detailed`.
- The run ends with `Test run summary: Passed!` (or `Failed!`) followed by `total:`, `failed:`, `succeeded:` and `skipped:` lines, and `dotnet test` exits non-zero on failure. The dotnet CLI on this machine prints pt-BR ("Aprovado", "Com falha", "Aviso"), so set `$env:DOTNET_CLI_UI_LANGUAGE='en'` before grepping that output.
- A clean build ends with about 89 `CS1591` warnings (missing XML docs; the `src/*` projects set `GenerateDocumentationFile`). They are known and are not errors.

## Commits

- Always use Conventional Commits: `type(optional-scope): summary`, for example `feat: add AreStructs type condition` or `fix(roslyn): read projects nested in slnx folders`. Common types: `feat`, `fix`, `refactor`, `test`, `docs`, `build`, `chore`. Mark breaking changes with `!` or a `BREAKING CHANGE:` footer. The first commit, `Initial Roslyn architecture testing foundation`, predates this rule.

## Formatting and packages

- `Directory.Build.props` adds `CSharpier.MsBuild` to every `.csproj`, and it runs `csharpier format` on the project folder before each build. **`dotnet build` rewrites source files in place**, so re-read a file after building before editing it again. To check without writing: `-p:CSharpier_Check=true`. To skip: `-p:CSharpier_Bypass=true`.
- Package versions are managed centrally: put the version in `Directory.Packages.props` and leave `PackageReference` without `Version`.

## Fluent API: only valid chains compile

**Hard rule: an invalid rule chain must not compile.** The fluent API exists so that the compiler, not `GetResult()`, rejects a malformed rule. After every call, IntelliSense must offer only the calls that are valid next, and nothing else.

- After `And()` or `Or()`, only a condition (before `Should()`) or an assertion (after it) may follow. `.Or().Or()`, `.Or().And()`, `.And().Or()`, `.And().And()`, `.Or().Should()` and `.Or().GetResult()` must not compile.
- `That()` must be followed by a condition and `Should()` by an assertion. `That().Or()`, `That().Should()`, `Should().Or()` and `Should().GetResult()` must not compile.
- Two conditions or two assertions in a row need `And()` between them. `.AreClasses().AreInternal()` must not compile.
- To check every entity, skip `That()`: `Types.FromSolution(path).Should()...`.

Each state of the chain is its own type. Namespaces mirror this with `NamespaceRuleStart`, `NamespaceConditionBuilder`, `NamespaceConditionList`, `NamespaceShouldBuilder` and `NamespaceAssertionList`.

| Type | Comes after | Offers only | Returns |
|---|---|---|---|
| `TypeRuleStart` | `Types.FromSolution` / `FromProject` | `That()`, `Should()` | `TypeConditionBuilder`, `TypeShouldBuilder` |
| `TypeConditionBuilder` | `That()`, `And()`, `Or()` | conditions | `TypeConditionList` |
| `TypeConditionList` | a condition | `And()`, `Or()`, `Should()` | `TypeConditionBuilder`, `TypeConditionBuilder`, `TypeShouldBuilder` |
| `TypeShouldBuilder` | `Should()`, `And()`, `Or()` | assertions | `TypeAssertionList` |
| `TypeAssertionList` | an assertion | `And()`, `Or()`, `GetResult()` | `TypeShouldBuilder`, `TypeShouldBuilder`, `RuleResult` |

When you change the API:

- A new condition goes on the `…ConditionBuilder` and returns the `…ConditionList`. A new assertion goes on the `…ShouldBuilder` and returns the `…AssertionList`. Never return `this` or the builder's own type from a condition or assertion.
- Never put `And()`, `Or()`, `Should()` or `GetResult()` on a `…ConditionBuilder` or `…ShouldBuilder`, and never put a condition or assertion on a `…ConditionList` or `…AssertionList`.
- Never check chain order at run time. If a chain is wrong, make it fail to compile. An earlier version threw `InvalidOperationException` ("Or() has no condition after it") from `GetResult()`; that was removed on purpose, so don't bring it back.
- A new entity kind gets the same five types.
- `Fluent/FluentGrammarTests` compiles chains with Roslyn against the real `ArchitectureGuard.Fluent.dll`, without running them. Every invalid chain must fail with exactly `CS1061` (no such method) and every valid chain must compile. Add an invalid case for each new way to break the order and a valid chain for each new entry point.

## Architecture

- Project references: `Core` (model, query, results) ← `Roslyn` (MSBuildWorkspace loading, model building) ← `Fluent` (public `Types` / `Namespaces` DSL). The test project references `Fluent` and `Roslyn`.
- Pipeline: `SolutionLoader` → `ArchitectureModelBuilder`. Inside it, `DeclarationIndexBuilder` walks every `TypeDeclarationSyntax` and groups by symbol display string, which merges partials. Fluent predicates run last.
- `TypeAssertionList.GetResult()` and `NamespaceAssertionList.GetResult()` both call the generic `Fluent/Execution/ArchitectureQueryExecutor`, the only place rule semantics live. An `EntityDescriptor<T>` (`EntityDescriptors.Types` / `.Namespaces`) tells it how to list one kind of entity from the model and how to fill in a `Failure`. A new entity kind gets a descriptor, not its own loop.
- `Fluent/Execution/ArchitectureModelLoader.Load` is the only model loader, and each call opens a fresh MSBuildWorkspace (sync-over-async). `GetResult()` goes through `Fluent/Execution/ArchitectureModelCache.Shared` instead of calling it directly. The cache loads each full input path (`Path.GetFullPath`, case-insensitive on Windows) once per process, shares that one load between concurrent callers and keeps only the `ArchitectureModel`. It doesn't cache failures: the original exception is rethrown and the next call loads again. A blank path skips the cache, so `SolutionLoader` still rejects it. Nothing is invalidated, so every rule in a process sees the source as it was when that input first loaded.
- `And()` / `Or()` work like NetArchTest and ordinary boolean expressions, with AND binding tighter than OR (a project decision). `EntityQuery<T>.ConditionGroups` holds the conditions as an OR of AND groups. `Or()` starts a new group, `And()` keeps adding to the current one, and `Fluent/Execution/RuleGroups` builds the groups for conditions and assertions. The executor selects an entity that satisfies every condition in at least one group, so `A.Or().B.And().C` means `A or (B and C)`. A rule without `That()` selects everything.
- Assertions after `Should()` have `And()`/`Or()` too and group the same way, in `EntityQuery<T>.AssertionGroups`: a selected entity passes when it satisfies every assertion in at least one group. A failing entity gets one `Failure` per failed assertion, across all groups; without `Or()` that is every assertion it failed.
- Because only valid chains compile, every group the executor receives holds at least one rule, except the single empty condition group of a rule without `That()`. The executor does not check for empty groups.
- `DeclarationIndexBuilder.CreateDeclaration` maps each `TypeDeclarationSyntax` straight to `Core.Model.TypeKind` (class, struct, interface, record, record struct), so a new kind touches `Core/Model/TypeKind.cs` and that switch. Its default case throws `NotSupportedException`, so a Roslyn upgrade that adds a new declaration syntax fails loudly. C# 14 extension blocks (`ExtensionBlockDeclarationSyntax`) are skipped in `BuildAsync`: they declare members of their static class, which is indexed as a class. The `Extensions/StringExtensions.cs` fixture covers this. Enums and delegates aren't `TypeDeclarationSyntax`, so they aren't indexed at all.
- The model holds only code people wrote, never source-generator output (a project decision). Before compiling, `DeclarationIndexBuilder.BuildAsync` removes the analyzer references of every project in the solution, so no generator runs and every syntax tree it walks is a project document. Generated parts of a partial type are therefore ignored, and so is any accessibility that only a generated part declares. Without this, `[GeneratedRegex]` added types in `System.Text.RegularExpressions.Generated` and made its own namespace `NamespaceForm.Mixed` (the generated part is block-scoped). Skipping generators also cut the cold first load by about 20–35%. The `Generators/RegexPatterns.cs` fixture covers this.
- Generated files that are ordinary project documents are skipped too, by `Roslyn/Model/GeneratedCode.IsGenerated`, which copies Roslyn's internal `GeneratedCodeUtilities` (the rule analyzers and the IDE use). `generated_code = true | false` in .editorconfig wins. Otherwise a file is generated when its name ends in `.designer`, `.generated`, `.g` or `.g.i` before the extension, or starts with `TemporaryGeneratedFile_`, or when a comment before its first token contains `<auto-generated` or `<autogenerated`. This drops, for example, the `obj/` files MSBuild writes for xunit and Microsoft Testing Platform (`XunitAutoGeneratedEntryPoint.cs`, `SelfRegisteredExtensions.cs`). Unlike generator output, these files are only skipped while indexing and stay in the compilation, because user code depends on some of them (`GlobalUsings.g.cs`). A partial type's accessibility therefore still counts parts declared in them. The `GeneratedFiles/` fixtures cover every rule, including a `.g.cs` file kept by `generated_code = false`.
- Because generators don't run, symbols they would add are missing from the compilation. Declared names, kinds, namespaces and accessibility don't depend on them. Future rules that bind other code (base types, dependencies, members) may need generator output in the compilation, and only then be filtered out of the index.
- Each kind condition matches exactly one `TypeKind`: `AreStructs()` selects plain structs only and record structs are `AreRecordStructs()`, just as `AreClasses()` excludes records.
- `TypeShouldBuilder` mirrors the type conditions as assertions (`AreStructs()` → `BeStructs()`, `AreNotPartial()` → `NotBePartial()`, and so on), with the same one-`TypeKind` rule. Rules whose name reads both ways have the same name, predicate and message on both sides: `ResideInNamespace()`, `HaveName()`, `HaveNameStartingWith()` and `HaveNameEndingWith()`. A new type condition usually wants its assertion too, and the other way round. `NamespaceShouldBuilder` mirrors the namespace conditions the same way (`AreFileScoped()` → `BeFileScoped()`, `AreBlockScoped()` → `BeBlockScoped()`), except that the `StartWith()` condition's assertion is named `HaveNameStartingWith()`.
- A namespace declared both file-scoped and block-scoped gets `NamespaceForm.Mixed` and matches neither `AreFileScoped()` nor `AreBlockScoped()`, and passes neither `BeFileScoped()` nor `BeBlockScoped()`.

## Loading gotchas

- `.sln` and `.slnx` both go through `MSBuildWorkspace.OpenSolutionAsync`. Roslyn 5 reads them with `Microsoft.VisualStudio.SolutionPersistence`, including projects nested in `<Folder>` elements. (Roslyn 4.14 couldn't read `.slnx`, so there used to be a hand-written parser; don't bring it back.)
- `.csproj` input uses `OpenProjectAsync`, which also opens referenced projects, so `FromProject` evaluates types from project references too.
- Roslyn 5's `MSBuildWorkspace` runs MSBuild in a separate BuildHost process, which finds its own .NET SDK. The test process only loads `Microsoft.Build.Framework`, as an ordinary dependency copied to `bin/`. There is no MSBuildLocator, so don't add `Microsoft.Build.Locator` back. Registering MSBuild in-process has no effect on the BuildHost, and Locator 1.11+ fails the build of every project downstream (error MSBL001) because `Microsoft.Build.Framework` is in `bin/`.
- Once per process, right before `MSBuildWorkspace.Create()`, `SolutionLoader` starts `Loading/RoslynWarmUp` on a background thread. It compiles a small in-memory project in its own `AdhocWorkspace`, so that the JIT work for Roslyn (its NuGet assemblies aren't ReadyToRun) overlaps the out-of-process design-time build. That cut the first load by about 16–18%. It shares nothing with the loaded solution, ignores every failure and is skipped below 4 cores, where it slowed the load. It must never change the model or the exceptions a load throws.
- Workspace diagnostics of kind `Failure` are thrown. Any exception other than `ArgumentException` or `FileNotFoundException` is wrapped in `SolutionLoadException`.

## Tests

- Tests are integration-first: they load `tests/fixtures/ArchitectureGuard.Fixtures.slnx` through real MSBuild. `ArchitectureGuard.Fixtures.Folders.slnx` holds the same project inside a `<Folder>` and covers folder parsing. The fixture project is deliberately left out of `ArchitectureGuard.slnx` and is not a ProjectReference, so the main build never compiles it.
- `Fluent/ArchitectureQueryExecutorTests` run the executor against an in-memory `ArchitectureModel`, with no MSBuild (`ArchitectureGuard.Fluent` has `InternalsVisibleTo` for the test project). Use them for evaluation semantics and fixture tests for anything that depends on Roslyn or MSBuild.
- `Fixtures/FixturePaths.cs` and `Scaffolding/ProjectGraphTests.cs` find paths by climbing a fixed number of `..` levels from `AppContext.BaseDirectory`, which assumes the default `bin/<Config>/net10.0/` layout. Changing the output layout, for example to artifacts output, breaks them.
- `SolutionLoaderTests` asserts the exact list of fixture `.cs` files, so update it when adding or removing fixtures. Other tests assert over all fixture types and namespaces (for example, every internal class starts with `Internal`; the only block-scoped namespace is `ArchitectureGuard.Fixtures.BlockScoped`; the `And_binds_tighter_than_Or` tests list exactly which types and namespaces they expect to be selected, so a new class or block-scoped namespace changes their expected list), so a new fixture can break unrelated tests.
- Tests use xunit v3 through the `xunit.v3` package, which runs them on Microsoft Testing Platform (MTP v2); the test project is an executable (`OutputType Exe`, required by v3). The `global.json` opt-in (`"test": { "runner": "Microsoft.Testing.Platform" }`) is required: without it, the .NET 10 SDK runs `dotnet test` in VSTest mode, which fails with "Testing with VSTest target is no longer supported". There is no VSTest adapter (`xunit.runner.visualstudio`) or `Microsoft.NET.Test.Sdk`; don't add them back.
- Running `ArchitectureGuard.Tests.exe` directly uses xunit's native command line (`-class`, `-method`, `-filter`), not the MTP options that `dotnet test` takes.
- Test parallelization is off for the whole test assembly: `[assembly: Parallelization(Mode = ParallelMode.None)]` in `tests/ArchitectureGuard.Tests/AssemblyInfo.cs` (v3 rejects the old `CollectionBehavior(DisableTestParallelization = true)`). Every fixture load runs a design-time build that writes to the fixture project's `obj/`, and parallel loads on a clean tree failed with `...GeneratedMSBuildEditorConfig.editorconfig ... being used by another process`. Don't turn parallelization back on, and don't move fixture-loading tests into a parallel collection. xunit's `--parallel` command-line option overrides the attribute, so don't pass it.
- Only the first fixture-based `GetResult()` for each input path in the test process loads it, which takes about a second; later rules on that path reuse the cached model. Tests that call `SolutionLoader` or `ArchitectureModelBuilder` directly still load every time. `Fluent/ArchitectureModelCacheTests` test the cache in memory with a counting fake loader. Assertions joined with `And()` are all checked, and each failure carries its `RuleId`, so one rule can check several assertions at once: `TypeRuleTests.FailureLines` lists failures as `RuleId: Message` for that.
- Test style: xunit `[Fact]` with Shouldly, names like `Method_does_thing`, and explicit `// Arrange`, `// Act`, `// Assert` comments. Pass `TestContext.Current.CancellationToken` to any method that takes a `CancellationToken`; the xunit analyzer warns otherwise (xUnit1051).
