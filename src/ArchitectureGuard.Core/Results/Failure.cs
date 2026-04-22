namespace ArchitectureGuard.Core.Results;

public sealed record Failure(
    string EntityKind,
    string EntityName,
    string ProjectName,
    string? DocumentPath,
    string RuleId,
    string Message
);
