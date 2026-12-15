using System.Collections.Concurrent;
using ArchitectureGuard.Core.Model;
using ArchitectureGuard.Fluent.Execution;
using Shouldly;
using Xunit;

namespace ArchitectureGuard.Tests.Fluent;

public sealed class ArchitectureModelCacheTests
{
    [Fact]
    public void Get_loads_the_same_path_once_and_returns_the_same_model()
    {
        // Arrange
        var loader = new CountingLoader();
        var cache = new ArchitectureModelCache(loader.Load);

        // Act
        var first = cache.Get("App.slnx");
        var second = cache.Get("App.slnx");

        // Assert
        loader.Calls.ShouldBe(1);
        second.ShouldBeSameAs(first);
    }

    [Fact]
    public void Get_treats_a_relative_path_and_its_full_path_as_one_input()
    {
        // Arrange
        var loader = new CountingLoader();
        var cache = new ArchitectureModelCache(loader.Load);
        var relativePath = Path.Combine("src", "App.slnx");
        var fullPath = Path.GetFullPath(relativePath);

        // Act
        var fromRelative = cache.Get(relativePath);
        var fromFull = cache.Get(fullPath);

        // Assert
        loader.Calls.ShouldBe(1);
        loader.Paths.ShouldBe([fullPath]);
        fromFull.ShouldBeSameAs(fromRelative);
    }

    [Fact]
    public void Get_loads_different_paths_separately()
    {
        // Arrange
        var loader = new CountingLoader();
        var cache = new ArchitectureModelCache(loader.Load);

        // Act
        var app = cache.Get("App.slnx");
        var other = cache.Get("Other.csproj");

        // Assert
        loader.Calls.ShouldBe(2);
        other.ShouldNotBeSameAs(app);
    }

    [Fact]
    public void Get_does_not_cache_a_failed_load()
    {
        // Arrange
        var failure = new FileNotFoundException("Solution file was not found.");
        var loader = new CountingLoader(failFirst: failure);
        var cache = new ArchitectureModelCache(loader.Load);

        // Act
        var thrown = Should.Throw<FileNotFoundException>(() => cache.Get("App.slnx"));
        var model = cache.Get("App.slnx");

        // Assert
        thrown.ShouldBeSameAs(failure);
        loader.Calls.ShouldBe(2);
        cache.Get("App.slnx").ShouldBeSameAs(model);
        loader.Calls.ShouldBe(2);
    }

    [Fact]
    public void Get_passes_a_blank_path_to_the_loader_without_caching()
    {
        // Arrange
        var loader = new CountingLoader();
        var cache = new ArchitectureModelCache(loader.Load);

        // Act
        cache.Get(" ");
        cache.Get(" ");

        // Assert
        loader.Calls.ShouldBe(2);
        loader.Paths.ShouldBe([" ", " "]);
    }

    [Fact]
    public async Task Get_shares_one_load_between_concurrent_calls()
    {
        // Arrange
        var loader = new CountingLoader(delay: TimeSpan.FromMilliseconds(200));
        var cache = new ArchitectureModelCache(loader.Load);
        var cancellationToken = TestContext.Current.CancellationToken;

        // Act
        var models = await Task.WhenAll(
            Enumerable
                .Range(0, 8)
                .Select(_ => Task.Run(() => cache.Get("App.slnx"), cancellationToken))
        );

        // Assert
        loader.Calls.ShouldBe(1);
        models.ShouldAllBe(model => ReferenceEquals(model, models[0]));
    }

    private sealed class CountingLoader(Exception? failFirst = null, TimeSpan delay = default)
    {
        private readonly ConcurrentQueue<string> paths = new();
        private int calls;

        public int Calls => Volatile.Read(ref calls);

        public IReadOnlyList<string> Paths => [.. paths];

        public ArchitectureModel Load(string inputPath)
        {
            var call = Interlocked.Increment(ref calls);
            paths.Enqueue(inputPath);
            Thread.Sleep(delay);

            if (call == 1 && failFirst is not null)
            {
                throw failFirst;
            }

            return new ArchitectureModel([], []);
        }
    }
}
