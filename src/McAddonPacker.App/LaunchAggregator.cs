using System.IO;

namespace McAddonPacker.App;

internal sealed record LaunchAggregationResult(bool ContinueCurrentProcess, IReadOnlyList<string> Paths);

internal static class LaunchAggregator
{
    private const string QueueMutexName = "Local\\McAddonPacker.Queue";
    private const string LeaderMutexName = "Local\\McAddonPacker.Leader";
    private static readonly string QueueDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "McAddonPacker");
    private static readonly string QueueFilePath = Path.Combine(QueueDirectory, "launch-queue.txt");

    public static async Task<LaunchAggregationResult> AggregateAsync(IEnumerable<string> startupPaths, CancellationToken cancellationToken)
    {
        var normalizedPaths = startupPaths
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(Path.GetFullPath)
            .Where(Directory.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (normalizedPaths.Length == 0)
        {
            return new LaunchAggregationResult(true, Array.Empty<string>());
        }

        using var leaderMutex = new Mutex(false, LeaderMutexName, out var isLeader);
        AppendQueuedPaths(normalizedPaths);

        if (!isLeader)
        {
            return new LaunchAggregationResult(false, Array.Empty<string>());
        }

        await Task.Delay(TimeSpan.FromMilliseconds(750), cancellationToken);
        var aggregatedPaths = DrainQueuedPaths();

        return new LaunchAggregationResult(true, aggregatedPaths);
    }

    private static void AppendQueuedPaths(IEnumerable<string> paths)
    {
        using var mutex = new Mutex(false, QueueMutexName);
        var lockTaken = false;

        try
        {
            lockTaken = mutex.WaitOne(TimeSpan.FromSeconds(5));

            if (!lockTaken)
            {
                return;
            }

            Directory.CreateDirectory(QueueDirectory);
            File.AppendAllLines(QueueFilePath, paths);
        }
        finally
        {
            if (lockTaken)
            {
                mutex.ReleaseMutex();
            }
        }
    }

    private static IReadOnlyList<string> DrainQueuedPaths()
    {
        using var mutex = new Mutex(false, QueueMutexName);
        var lockTaken = false;

        try
        {
            lockTaken = mutex.WaitOne(TimeSpan.FromSeconds(5));

            if (!lockTaken || !File.Exists(QueueFilePath))
            {
                return Array.Empty<string>();
            }

            var paths = File.ReadAllLines(QueueFilePath)
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Select(Path.GetFullPath)
                .Where(Directory.Exists)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            File.Delete(QueueFilePath);
            return paths;
        }
        finally
        {
            if (lockTaken)
            {
                mutex.ReleaseMutex();
            }
        }
    }
}