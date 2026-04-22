using System;

namespace ArchitectureGuard.Roslyn.Loading;

public sealed class SolutionLoadException : Exception
{
    public SolutionLoadException(string message, Exception innerException)
        : base(message, innerException) { }
}
