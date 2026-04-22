using System;
using ArchitectureGuard.Core.Model;

namespace ArchitectureGuard.Fluent.Execution;

internal sealed record ArchitectureContext(
    string InputPath,
    Func<string, ArchitectureModel> LoadModel
);
