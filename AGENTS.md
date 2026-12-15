# AGENTS.md

ArchitectureGuard is a Roslyn-based architecture-testing library: it evaluates rules against source, not IL, through a NetArchTest-style fluent API. Targets `net10.0`; there is no CI. `global.json` only opts `dotnet test` into Microsoft Testing Platform (MTP) mode and pins no SDK version.

## Commands

- Build: `dotnet build ArchitectureGuard.slnx`
- Test: `dotnet test --solution ArchitectureGuard.slnx` (add `--no-build` right after a build)
- One class: `dotnet test --project tests/ArchitectureGuard.Tests --filter-class "*.TypeRuleTests"`. One test: `--filter-method "*.TypeRuleTests.And_binds_tighter_than_Or"`. These are xunit's MTP options; `dotnet test --help` lists them all (`--filter-query`, `--filter-namespace`, ...). Filter kinds can't be mixed.
- List tests without running them: add `--list-tests`. Show each test's result: add `--output Detailed`.
- The run ends with `Test run summary: Passed!` (or `Failed!`) followed by `total:`, `failed:`, `succeeded:` and `skipped:` lines, and `dotnet test` exits non-zero on failure. The dotnet CLI on this machine prints pt-BR ("Aprovado", "Com falha", "Aviso"), so set `$env:DOTNET_CLI_UI_LANGUAGE='en'` before grepping that output.
- A clean build ends with about 99 `CS1591` warnings (missing XML docs; the `src/*` projects set `GenerateDocumentationFile`). They are known and are not errors.

## Commits

- Always use Conventional Commits: `type(optional-scope): summary`, for example `feat: add AreStructs type condition` or `fix(roslyn): read projects nested in slnx folders`. Common types: `feat`, `fix`, `refactor`, `test`, `docs`, `build`, `chore`. Mark breaking changes with `!` or a `BREAKING CHANGE:` footer. The first commit, `Initial Roslyn architecture testing foundation`, predates this rule.

## Formatting and packages

- `Directory.Build.props` adds `CSharpier.MsBuild` to every `.csproj`, and it runs `csharpier format` on the project folder before each build. **`dotnet build` rewrites source files in place**, so re-read a file after building before editing it again. To check without writing: `-p:CSharpier_Check=true`. To skip: `-p:CSharpier_Bypass=true`.
- Package versions are managed centrally: put the version in `Directory.Packages.props` and leave `PackageReference` without `Version`.

## Architecture

- Project references: `Core` (model, query, results) ← `Roslyn` (MSBuildWorkspace loading, model building) ← `Fluent` (public `Types` / `Namespaces` DSL). The test project references `Fluent` and `Roslyn`.
- Pipeline: `SolutionLoader` → `ArchitectureModelBuilder`. Inside it, `DeclarationIndexBuilder` walks every `TypeDeclarationSyntax` and groups by symbol display string, which merges partials. Fluent predicates run last.
- `TypeShouldBuilder.GetResult()` and `NamespaceShouldBuilder.GetResult()` both call the generic `Fluent/Execution/ArchitectureQueryExecutor`, the only place rule semantics live. An `EntityDescriptor<T>` (`EntityDescriptors.Types` / `.Namespaces`) tells it how to list one kind of entity from the model and how to fill in a `Failure`. A new entity kind gets a descriptor, not its own loop.
- `Fluent/Execution/ArchitectureModelLoader.Load` is the only model loader. Every `GetResult()` calls it and opens a fresh MSBuildWorkspace (sync-over-async, no caching), so each rule is a full project load.
- `And()` / `Or()` work like NetArchTest and ordinary boolean expressions, with AND binding tighter than OR (a project decision). `EntityQuery<T>.ConditionGroups` holds the conditions as an OR of AND groups. `Or()` starts a new group, `And()` changes nothing, and `Fluent/Execution/ConditionGroups` builds the groups for both condition builders. The executor selects an entity that satisfies every condition in at least one group, so `A.Or().B.And().C` means `A or (B and C)`. No conditions selects everything.
- An empty group next to others comes from an `Or()` at the start, at the end, or twice in a row. The executor rejects it with `InvalidOperationException` before loading the model, instead of NetArchTest's silent match-everything. `Should()` has no `And()`/`Or()`: assertions are always all required.
- `DeclarationIndexBuilder.CreateDeclaration` maps each `TypeDeclarationSyntax` straight to `Core.Model.TypeKind` (class, struct, interface, record, record struct), so a new kind touches `Core/Model/TypeKind.cs` and that switch. Its default case throws `NotSupportedException`, so a Roslyn upgrade that adds a new declaration syntax fails loudly. C# 14 extension blocks (`ExtensionBlockDeclarationSyntax`) are skipped in `BuildAsync`: they declare members of their static class, which is indexed as a class. The `Extensions/StringExtensions.cs` fixture covers this. Enums and delegates aren't `TypeDeclarationSyntax`, so they aren't indexed at all.
- Each kind condition matches exactly one `TypeKind`: `AreStructs()` selects plain structs only and record structs are `AreRecordStructs()`, just as `AreClasses()` excludes records.
- `TypeShouldBuilder` mirrors the type conditions as assertions (`AreStructs()` → `BeStructs()`, `AreNotPartial()` → `NotBePartial()`, and so on), with the same one-`TypeKind` rule. A new type condition usually wants its assertion too. `NamespaceShouldBuilder` has only name assertions; there is no `BeFileScoped()` yet.
- A namespace declared both file-scoped and block-scoped gets `NamespaceForm.Mixed` and matches neither `AreFileScoped()` nor `AreBlockScoped()`.

## Loading gotchas

- `.sln` and `.slnx` both go through `MSBuildWorkspace.OpenSolutionAsync`. Roslyn 5 reads them with `Microsoft.VisualStudio.SolutionPersistence`, including projects nested in `<Folder>` elements. (Roslyn 4.14 couldn't read `.slnx`, so there used to be a hand-written parser; don't bring it back.)
- `.csproj` input uses `OpenProjectAsync`, which also opens referenced projects, so `FromProject` evaluates types from project references too.
- Roslyn 5's `MSBuildWorkspace` runs MSBuild in a separate BuildHost process, which finds its own .NET SDK. The test process only loads `Microsoft.Build.Framework`, as an ordinary dependency copied to `bin/`. There is no MSBuildLocator, so don't add `Microsoft.Build.Locator` back. Registering MSBuild in-process has no effect on the BuildHost, and Locator 1.11+ fails the build of every project downstream (error MSBL001) because `Microsoft.Build.Framework` is in `bin/`.
- Workspace diagnostics of kind `Failure` are thrown. Any exception other than `ArgumentException` or `FileNotFoundException` is wrapped in `SolutionLoadException`.

## Tests

- Tests are integration-first: they load `tests/fixtures/ArchitectureGuard.Fixtures.slnx` through real MSBuild. `ArchitectureGuard.Fixtures.Folders.slnx` holds the same project inside a `<Folder>` and covers folder parsing. The fixture project is deliberately left out of `ArchitectureGuard.slnx` and is not a ProjectReference, so the main build never compiles it.
- `Fluent/ArchitectureQueryExecutorTests` run the executor against an in-memory `ArchitectureModel`, with no MSBuild (`ArchitectureGuard.Fluent` has `InternalsVisibleTo` for the test project). Use them for evaluation semantics and fixture tests for anything that depends on Roslyn or MSBuild.
- `Fixtures/FixturePaths.cs` and `Scaffolding/ProjectGraphTests.cs` find paths by climbing a fixed number of `..` levels from `AppContext.BaseDirectory`, which assumes the default `bin/<Config>/net10.0/` layout. Changing the output layout, for example to artifacts output, breaks them.
- `SolutionLoaderTests` asserts the exact list of fixture `.cs` files, so update it when adding or removing fixtures. Other tests assert over all fixture types and namespaces (for example, every internal class starts with `Internal`; the only block-scoped namespace is `ArchitectureGuard.Fixtures.BlockScoped`; the `And_binds_tighter_than_Or` tests list exactly which types and namespaces they expect to be selected, so a new class or block-scoped namespace changes their expected list), so a new fixture can break unrelated tests.
- Tests use xunit v3 through the `xunit.v3` package, which runs them on Microsoft Testing Platform (MTP v2); the test project is an executable (`OutputType Exe`, required by v3). The `global.json` opt-in (`"test": { "runner": "Microsoft.Testing.Platform" }`) is required: without it, the .NET 10 SDK runs `dotnet test` in VSTest mode, which fails with "Testing with VSTest target is no longer supported". There is no VSTest adapter (`xunit.runner.visualstudio`) or `Microsoft.NET.Test.Sdk`; don't add them back.
- Running `ArchitectureGuard.Tests.exe` directly uses xunit's native command line (`-class`, `-method`, `-filter`), not the MTP options that `dotnet test` takes.
- Test parallelization is off for the whole test assembly: `[assembly: Parallelization(Mode = ParallelMode.None)]` in `tests/ArchitectureGuard.Tests/AssemblyInfo.cs` (v3 rejects the old `CollectionBehavior(DisableTestParallelization = true)`). Every fixture load runs a design-time build that writes to the fixture project's `obj/`, and parallel loads on a clean tree failed with `...GeneratedMSBuildEditorConfig.editorconfig ... being used by another process`. Don't turn parallelization back on, and don't move fixture-loading tests into a parallel collection. xunit's `--parallel` command-line option overrides the attribute, so don't pass it.
- Each fixture-based `GetResult()` is a full project load of about a second. Assertions after `Should()` chain, and each failure carries its `RuleId`, so one rule can check several assertions at once: `TypeRuleTests.FailureLines` lists failures as `RuleId: Message` for that.
- Test style: xunit `[Fact]` with Shouldly, names like `Method_does_thing`, and explicit `// Arrange`, `// Act`, `// Assert` comments. Pass `TestContext.Current.CancellationToken` to any method that takes a `CancellationToken`; the xunit analyzer warns otherwise (xUnit1051).
