namespace ArchitectureGuard.Fixtures.Extensions;

public static class StringExtensions
{
    extension(string value)
    {
        public bool IsBlank => string.IsNullOrWhiteSpace(value);
    }
}
