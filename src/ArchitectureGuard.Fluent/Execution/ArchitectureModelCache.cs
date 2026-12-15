using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using ArchitectureGuard.Core.Model;

namespace ArchitectureGuard.Fluent.Execution;

/// <summary>Loads each input path once per process and shares the model between rules.</summary>
/// <remarks>
/// The key is <see cref="Path.GetFullPath(string)"/>, compared case-insensitively on Windows and
/// ordinally elsewhere; two spellings of one file that still differ after that load twice.
/// Concurrent calls for one path share a single load. A failed load is not cached: its entry is
/// removed and the original exception rethrown, so the next call loads again. Only the
/// <see cref="ArchitectureModel"/> is kept, never the workspace or the Roslyn solution.
/// </remarks>
internal sealed class ArchitectureModelCache
{
    private static readonly StringComparer PathComparer = OperatingSystem.IsWindows()
        ? StringComparer.OrdinalIgnoreCase
        : StringComparer.Ordinal;

    private readonly Func<string, ArchitectureModel> load;
    private readonly ConcurrentDictionary<string, Lazy<ArchitectureModel>> models = new(
        PathComparer
    );

    public ArchitectureModelCache(Func<string, ArchitectureModel> load) => this.load = load;

    /// <summary>The process-wide cache that every <c>GetResult()</c> goes through.</summary>
    public static ArchitectureModelCache Shared { get; } = new(ArchitectureModelLoader.Load);

    public ArchitectureModel Get(string inputPath)
    {
        // A blank path has no full path. Let the loader reject it with its own exception.
        if (string.IsNullOrWhiteSpace(inputPath))
        {
            return load(inputPath);
        }

        var key = Path.GetFullPath(inputPath);
        var entry = models.GetOrAdd(key, fullPath => new Lazy<ArchitectureModel>(
            () => load(fullPath),
            LazyThreadSafetyMode.ExecutionAndPublication
        ));

        try
        {
            return entry.Value;
        }
        catch
        {
            // Lazy<T> would rethrow this exception forever. Remove only this entry, so a newer
            // one added by another caller survives, and let the next call load again.
            models.TryRemove(new KeyValuePair<string, Lazy<ArchitectureModel>>(key, entry));
            throw;
        }
    }
}
