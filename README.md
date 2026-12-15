# ArchitectureGuard

**ArchitectureGuard** is a Roslyn-powered architecture testing library for .NET.

It is built for teams who want a fluent, test-friendly way to enforce architectural rules directly from source code, not just from compiled assemblies.

If your rules depend on concepts like `record`, `record struct`, `partial`, or file-scoped namespaces, ArchitectureGuard is aimed at that space.

## Why This Exists

Most .NET architecture test libraries work by inspecting compiled output through reflection or IL readers such as Mono.Cecil.

That approach is useful, but it also has a hard limit: some architectural facts are source-level facts. Once code is compiled, important distinctions either become awkward to recover or disappear entirely.

Examples:

- `record` versus `record struct`
- whether a type is declared as `partial`
- whether a namespace is file-scoped or block-scoped
- declaration shape that matters to source-oriented architecture rules

ArchitectureGuard exists to make those rules first-class by using Roslyn as the source of truth.

## Project Goal

The goal is to offer a **NetArchTest-style developer experience** backed by a **Roslyn-first internal model**.

That means two things are equally important:

- the public API should feel natural in tests
- the internals should preserve syntax and semantic information well enough to support richer rules over time

This project is not trying to mimic another library method-for-method. It is trying to solve the same category of problem with a source-aware architecture.

## What Roslyn Changes

ArchitectureGuard loads `.sln`, `.slnx`, and `.csproj` inputs, builds a model of the codebase from Roslyn, and evaluates rules against that model.

The model holds only the source people wrote. Source generators don't run, so their output (generated types, and generated parts of partial types) never reaches a rule.

That model is designed to preserve:

- logical type identity
- namespace identity
- accessibility
- declaration-level facts
- source-specific distinctions that do not map cleanly to reflection or emitted IL

The result is a library that can grow into rules that are difficult or impossible to express accurately in assembly-based tools.

## Example

### Type Rules

```csharp
var result = Types
    .FromSolution("path/to/solution.slnx")
    .That()
    .AreClasses()
    .And()
    .AreInternal()
    .Or()
    .AreInterfaces()
    .And()
    .AreInternal()
    .Should()
    .HaveNameStartingWith("Internal")
    .GetResult();
```

This requires internal classes and internal interfaces to start with `Internal`.

`And()` binds tighter than `Or()`, as in ordinary boolean expressions: each `Or()` starts a new group of conditions, the conditions in a group are combined with AND, and an entity is selected when it matches any group. `A.Or().B.And().C` means `A or (B and C)`. To check every type, skip `That()`: `Types.FromSolution(path).Should()...`.

Assertions after `Should()` combine the same way: `Should().BeClasses().Or().BeInterfaces().And().BePublic()` passes classes and public interfaces. A type that fails gets one failure for each assertion it did not satisfy.

Only valid chains compile. After `That()`, `And()` or `Or()` the next call must be a condition, after `Should()`, `And()` or `Or()` it must be an assertion, and two conditions or assertions in a row need `And()` between them. So `.Or().Or()`, `.Or().Should()`, `That().Should()` and `Should().GetResult()` are compile errors, not run-time ones.

### Namespace Rules

```csharp
var result = Namespaces
    .FromProject("path/to/project.csproj")
    .That()
    .AreFileScoped()
    .Should()
    .HaveNameStartingWith("MyCompany")
    .GetResult();
```

## Current Scope

ArchitectureGuard is still early, but the first end-to-end slice is already implemented.

### Supported Inputs

- `.sln`
- `.slnx`
- `.csproj`

### Current Type Capabilities

- classes
- structs (kept apart from classes)
- interfaces
- records
- record structs
- public/internal accessibility
- namespace membership
- partial declarations
- type name checks (exact name, prefix, suffix)

### Current Namespace Capabilities

- file-scoped namespaces
- block-scoped namespaces
- namespace name checks

### Current Result Model

Rule execution returns structured results instead of only a boolean.

Current result data includes:

- `IsSuccessful`
- `EvaluatedCount`
- `FailureCount`
- `Failures`

Each failure is intended to carry enough context to be useful in test output, including entity identity, project context, and the failed rule.

## What ArchitectureGuard Is Not

At the current stage, ArchitectureGuard is intentionally **not**:

- a full NetArchTest clone
- an analyzer-first product
- an assembly-only architecture checker
- a member-level rule engine yet

That scope control is deliberate. The first milestone is focused on getting the source model, fluent API, and diagnostic shape right before broadening the rule surface.

## Technical Overview

The repository is organized into a small set of focused projects:

### `src/ArchitectureGuard.Core`

Contains the neutral model and query concepts:

- immutable architecture model types
- query abstractions
- result and failure types

### `src/ArchitectureGuard.Roslyn`

Contains Roslyn and MSBuild integration:

- workspace loading
- solution/project opening
- syntax and symbol traversal
- model construction from Roslyn artifacts

### `src/ArchitectureGuard.Fluent`

Contains the user-facing DSL:

- `Types.FromSolution(...)`
- `Types.FromProject(...)`
- `Namespaces.FromSolution(...)`
- `Namespaces.FromProject(...)`
- fluent composition with `That()`, `And()`, `Or()`, `Should()`

### `tests/ArchitectureGuard.Tests`

Contains integration-first tests backed by fixture projects and solutions.

## Roadmap

The roadmap is intentionally incremental.

### Near Term

- expand the type and namespace rule surface
- improve failure messages and diagnostics
- add more fixture coverage for source-shape scenarios
- strengthen public API documentation

### Next Major Feature Areas

- member-level rules for methods, properties, fields, and events
- attribute-based rules
- inheritance and hierarchy rules
- cross-project dependency rules
- faster first loads (each input is already loaded only once per process)

### Longer Term Possibilities

- analyzer-oriented integrations
- broader architectural dependency modeling
- richer reporting output

## Project Status

ArchitectureGuard should currently be read as an **emerging library with a working foundation**, not as a finished framework.

What is stable enough to rely on today:

- source loading through Roslyn
- the first fluent rule slice for types and namespaces
- structured results
- integration-backed verification of the current feature set

What is still evolving:

- API breadth
- diagnostic polish
- documentation depth
- rule coverage beyond the initial type and namespace slice

## Testing Stack

The current test suite uses:

- `xUnit` v3, running on Microsoft Testing Platform (`global.json` opts `dotnet test` into it)
- `Shouldly`

Run them with `dotnet test --solution ArchitectureGuard.slnx`.

The tests are intentionally integration-heavy because the core value of the project depends on real Roslyn and MSBuild behavior, not just pure in-memory unit logic.
