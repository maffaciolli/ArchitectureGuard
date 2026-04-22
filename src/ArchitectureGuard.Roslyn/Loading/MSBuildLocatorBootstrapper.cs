using System;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Build.Locator;

namespace ArchitectureGuard.Roslyn.Loading;

internal static class MSBuildLocatorBootstrapper
{
    private static bool initialized;
    private static readonly object Sync = new();

    public static void EnsureRegistered()
    {
        lock (Sync)
        {
            if (initialized)
            {
                return;
            }

            if (!MSBuildLocator.IsRegistered)
            {
                var instance = MSBuildLocator
                    .QueryVisualStudioInstances()
                    .OrderByDescending(x => x.Version)
                    .FirstOrDefault();

                if (instance is not null)
                {
                    MSBuildLocator.RegisterInstance(instance);
                }
                else
                {
                    var sdkPath = TryGetSdkBasePathFromDotNetInfo();

                    if (sdkPath is null)
                    {
                        throw new InvalidOperationException(
                            "No MSBuild instance could be detected."
                        );
                    }

                    MSBuildLocator.RegisterMSBuildPath(sdkPath);
                }
            }

            initialized = true;
        }
    }

    private static string? TryGetSdkBasePathFromDotNetInfo()
    {
        var startInfo = new ProcessStartInfo("dotnet", "--info")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        using var process = Process.Start(startInfo);
        if (process is null)
        {
            return null;
        }

        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        var match = Regex.Match(output, @"(?m)^\s*Base Path:\s*(.+)$");
        return match.Success ? match.Groups[1].Value.Trim() : null;
    }
}
