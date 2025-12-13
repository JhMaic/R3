#nullable enable
using System;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace R3;

public static class R3Tracker
{
    public static IDisposable Tag(Func<IDisposable> subscriber,
        string tag,
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
    {
#if TOOLS
        var fileKey = GenerateKey(file);
        // Depending on code formatting, the actual call line might deviate by up to two lines
        TentativeSourceLocationToName[$"{fileKey}:{line}"] = tag;
        TentativeSourceLocationToName[$"{fileKey}:{line + 1}"] = tag;
        TentativeSourceLocationToName[$"{fileKey}:{line + 2}"] = tag;
#endif

        return subscriber();
    }
#if TOOLS
    private static readonly ConcurrentDictionary<string, string> TentativeSourceLocationToName = new();
    private static readonly ConcurrentDictionary<string, string> VerifiedSourceLocationToName = new();

    private static string GenerateKey(string filePath)
    {
        var normalizedPath = filePath.Replace('\\', '/');
        var parts = normalizedPath.Split('/');
        var keyPath = normalizedPath;

        if (parts.Length >= 2)
            keyPath = $"{parts[^2]}/{parts[^1]}";
        else if (parts.Length == 1)
            keyPath = parts[0];

        return keyPath;
    }

    public static string? GetTag(string sourceLocation)
    {
        VerifiedSourceLocationToName.TryGetValue(sourceLocation, out var tagName);
        if (tagName == null)
        {
            TentativeSourceLocationToName.TryGetValue(sourceLocation, out tagName);
            if (tagName != null)
                VerifiedSourceLocationToName[sourceLocation] = tagName;
        }

        return tagName;
    }

#endif
}