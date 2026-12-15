using System;
using System.Collections.Generic;
using ArchitectureGuard.Core.Model;

namespace ArchitectureGuard.Fluent.Execution;

/// <summary>
/// Tells <see cref="ArchitectureQueryExecutor"/> how to read one kind of entity from the model
/// and how to describe it in a <see cref="Core.Results.Failure"/>.
/// </summary>
internal sealed record EntityDescriptor<T>(
    string Kind,
    Func<ArchitectureModel, IReadOnlyList<T>> SelectAll,
    Func<T, string> Key,
    Func<T, string> Name,
    Func<T, string> ProjectName,
    Func<T, string?> DocumentPath
);
