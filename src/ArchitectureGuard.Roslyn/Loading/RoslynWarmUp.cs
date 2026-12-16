using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ArchitectureGuard.Roslyn.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace ArchitectureGuard.Roslyn.Loading;

/// <summary>
/// Runs, once per process, the in-process Roslyn code that building a model needs right after a load:
/// parsing, a workspace compilation with an analyzer config, declared symbols, and the binding of
/// member bodies that collecting dependencies needs.
/// </summary>
/// <remarks>
/// The Roslyn assemblies from NuGet aren't ReadyToRun, so the first compilation in a process spends
/// most of its time in the JIT. <see cref="SolutionLoader"/> starts this warm-up just before
/// MSBuildWorkspace starts its BuildHost, so that JIT work runs on another core while this process
/// waits for the design-time build. It compiles a small in-memory project in its own AdhocWorkspace,
/// shares nothing with the loaded solution and ignores every failure. With fewer than four cores it
/// competes with the load instead (on one core the first load got slower), so it doesn't run.
/// </remarks>
internal static class RoslynWarmUp
{
    private const int MinimumProcessorCount = 4;

    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Threading.Tasks;

        namespace WarmUp.Sample;

        [AttributeUsage(AttributeTargets.Class)]
        internal sealed class MarkerAttribute : Attribute { }

        public interface IShape
        {
            double Area { get; }
        }

        [Marker]
        public sealed partial class Circle<T>(double radius) : IShape
            where T : struct
        {
            private readonly List<int> _items = new();

            public double Area => Math.PI * radius * radius;

            public IEnumerable<string> Names(IEnumerable<int> values) =>
                values.Where(x => x > 0).Select(x => $"n{x}");

            public async Task<int> CountAsync()
            {
                await Task.Yield();
                return _items.Count;
            }

            public static string Describe(object value) =>
                value switch
                {
                    int i when i > 0 => "positive",
                    string s => s,
                    _ => "unknown",
                };
        }

        public partial class Circle<T>
        {
            private record struct Point(int X, int Y);
        }

        internal record Shape(string Name);

        public struct Size
        {
            public int Width;
        }

        public static class Extensions
        {
            extension(string value)
            {
                public bool IsBlank => string.IsNullOrWhiteSpace(value);
            }
        }
        """;

    private static int s_started;

    /// <summary>Starts the warm-up on a background thread, unless it has already started.</summary>
    public static void Start()
    {
        if (
            Environment.ProcessorCount < MinimumProcessorCount
            || Interlocked.Exchange(ref s_started, 1) != 0
        )
        {
            return;
        }

        try
        {
            // A thread of its own, so that about a second of CPU work doesn't hold a thread-pool
            // thread that the load's own continuations need.
            new Thread(Run)
            {
                IsBackground = true,
                Name = "ArchitectureGuard Roslyn warm-up",
            }.Start();
        }
        catch (Exception)
        {
            // Best effort, like Run: without the thread there is just no warm-up.
        }
    }

    private static void Run()
    {
        try
        {
            RunAsync().GetAwaiter().GetResult();
        }
        catch (Exception)
        {
            // Best effort: if the warm-up fails, the real load just JITs this code itself.
        }
    }

    private static async Task RunAsync()
    {
        // The paths only name the project and its documents: nothing is read from or written to them.
        var directory = Path.Combine(Path.GetTempPath(), "ArchitectureGuard.WarmUp");
        var projectId = ProjectId.CreateNewId();
        var references = new[] { typeof(object), typeof(Enumerable) }
            .Select(type => type.Assembly.Location)
            .Where(location => location.Length > 0)
            .Distinct()
            .Select(location => MetadataReference.CreateFromFile(location));

        using var workspace = new AdhocWorkspace();
        var solution = workspace
            .CurrentSolution.AddProject(
                ProjectInfo.Create(
                    projectId,
                    VersionStamp.Default,
                    "WarmUp",
                    "WarmUp",
                    LanguageNames.CSharp,
                    filePath: Path.Combine(directory, "WarmUp.csproj"),
                    compilationOptions: new CSharpCompilationOptions(
                        OutputKind.DynamicallyLinkedLibrary
                    ),
                    parseOptions: new CSharpParseOptions(LanguageVersion.Preview),
                    metadataReferences: references
                )
            )
            .AddDocument(
                DocumentId.CreateNewId(projectId),
                "WarmUp.cs",
                SourceText.From(Source),
                filePath: Path.Combine(directory, "WarmUp.cs")
            )
            .AddAnalyzerConfigDocument(
                DocumentId.CreateNewId(projectId),
                "WarmUp.editorconfig",
                SourceText.From("is_global = true\nbuild_property.RootNamespace = WarmUp\n"),
                filePath: Path.Combine(directory, "WarmUp.editorconfig")
            );

        var compilation = await solution
            .GetProject(projectId)!
            .GetCompilationAsync()
            .ConfigureAwait(false);
        if (compilation is null)
        {
            return;
        }

        foreach (var syntaxTree in compilation.SyntaxTrees)
        {
            var syntaxRoot = await syntaxTree.GetRootAsync().ConfigureAwait(false);
            var semanticModel = compilation.GetSemanticModel(syntaxTree);
            foreach (
                var typeDeclaration in syntaxRoot
                    .DescendantNodesAndSelf()
                    .OfType<TypeDeclarationSyntax>()
            )
            {
                var symbol = semanticModel.GetDeclaredSymbol(typeDeclaration);
                if (symbol is null)
                {
                    continue;
                }

                _ = symbol.ToDisplayString();
                _ = symbol.ContainingNamespace.ToDisplayString();
                DependencyCollector.Collect(
                    typeDeclaration,
                    symbol,
                    semanticModel,
                    CancellationToken.None
                );
            }
        }
    }
}
