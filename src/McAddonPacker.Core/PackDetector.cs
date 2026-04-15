using McAddonPacker.Core.Models;

namespace McAddonPacker.Core;

public sealed class PackDetector
{
    private readonly ManifestReader _manifestReader;

    public PackDetector()
        : this(new ManifestReader())
    {
    }

    public PackDetector(ManifestReader manifestReader)
    {
        _manifestReader = manifestReader;
    }

    public DetectionResult Detect(IEnumerable<string> selectedPaths)
    {
        var roots = NormalizeRoots(selectedPaths);
        var detectedPacks = new Dictionary<string, PackInfo>(StringComparer.OrdinalIgnoreCase);
        var manifestErrors = new List<string>();

        foreach (var root in roots)
        {
            if (_manifestReader.TryReadPack(root, out var packInfo, out var errorMessage))
            {
                detectedPacks[packInfo!.FolderPath] = packInfo;
                continue;
            }

            if (!string.IsNullOrWhiteSpace(errorMessage))
            {
                manifestErrors.Add(errorMessage);
            }

            foreach (var nestedPack in DiscoverNestedPacks(root, manifestErrors))
            {
                detectedPacks[nestedPack.FolderPath] = nestedPack;
            }
        }

        if (detectedPacks.Count == 0)
        {
            var detail = manifestErrors.Count > 0
                ? $" {manifestErrors[0]}"
                : string.Empty;

            throw new InvalidOperationException($"No valid behavior or resource packs were found in the selected folders.{detail}");
        }

        var orderedPacks = detectedPacks.Values
            .OrderBy(pack => pack.PackType)
            .ThenBy(pack => pack.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var outputDirectory = DetermineOutputDirectory(roots, orderedPacks);
        var fileName = DetermineSuggestedBaseName(roots, orderedPacks);

        return new DetectionResult(outputDirectory, fileName, orderedPacks);
    }

    private static string[] NormalizeRoots(IEnumerable<string> selectedPaths)
    {
        var roots = selectedPaths?
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(Path.GetFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray() ?? Array.Empty<string>();

        if (roots.Length == 0)
        {
            throw new InvalidOperationException("Select at least one folder to pack.");
        }

        var missingPath = roots.FirstOrDefault(path => !Directory.Exists(path));

        if (missingPath is not null)
        {
            throw new DirectoryNotFoundException($"The selected folder does not exist: {missingPath}");
        }

        return roots;
    }

    private IEnumerable<PackInfo> DiscoverNestedPacks(string rootPath, ICollection<string> manifestErrors)
    {
        var pendingDirectories = new Stack<string>();
        pendingDirectories.Push(rootPath);

        while (pendingDirectories.Count > 0)
        {
            var currentDirectory = pendingDirectories.Pop();
            IEnumerable<string> childDirectories;

            try
            {
                childDirectories = Directory.EnumerateDirectories(currentDirectory);
            }
            catch (IOException)
            {
                continue;
            }
            catch (UnauthorizedAccessException)
            {
                continue;
            }

            foreach (var childDirectory in childDirectories)
            {
                if (IsReparsePoint(childDirectory))
                {
                    continue;
                }

                if (_manifestReader.TryReadPack(childDirectory, out var packInfo, out var errorMessage))
                {
                    yield return packInfo!;
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(errorMessage))
                {
                    manifestErrors.Add(errorMessage);
                }

                pendingDirectories.Push(childDirectory);
            }
        }
    }

    private static bool IsReparsePoint(string directoryPath)
    {
        try
        {
            var attributes = File.GetAttributes(directoryPath);
            return (attributes & FileAttributes.ReparsePoint) == FileAttributes.ReparsePoint;
        }
        catch (IOException)
        {
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return true;
        }
    }

    private static string DetermineOutputDirectory(IReadOnlyList<string> roots, IReadOnlyList<PackInfo> packs)
    {
        if (roots.Count == 1)
        {
            var selectedRoot = roots[0];
            var rootIsPack = packs.Any(pack => string.Equals(pack.FolderPath, selectedRoot, StringComparison.OrdinalIgnoreCase));

            if (rootIsPack)
            {
                return Directory.GetParent(selectedRoot)?.FullName ?? selectedRoot;
            }

            return selectedRoot;
        }

        var distinctParents = roots
            .Select(root => Directory.GetParent(root)?.FullName ?? root)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return distinctParents[0];
    }

    private static string DetermineSuggestedBaseName(IReadOnlyList<string> roots, IReadOnlyList<PackInfo> packs)
    {
        if (roots.Count == 1)
        {
            var selectedRoot = roots[0];
            var directPack = packs.FirstOrDefault(pack => string.Equals(pack.FolderPath, selectedRoot, StringComparison.OrdinalIgnoreCase));

            if (directPack is not null)
            {
                return SanitizeFileName(directPack.DisplayName);
            }

            return SanitizeFileName(Path.GetFileName(selectedRoot));
        }

        if (packs.Count == 1)
        {
            return SanitizeFileName(packs[0].DisplayName);
        }

        var distinctParents = packs
            .Select(pack => Directory.GetParent(pack.FolderPath)?.FullName ?? pack.FolderPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (distinctParents.Length == 1)
        {
            return SanitizeFileName(Path.GetFileName(distinctParents[0]));
        }

        return "addon_bundle";
    }

    internal static string SanitizeFileName(string fileName)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = new string(fileName
            .Where(character => !invalidChars.Contains(character))
            .ToArray())
            .Trim();

        return string.IsNullOrWhiteSpace(sanitized)
            ? "addon_bundle"
            : sanitized;
    }
}