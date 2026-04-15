using System.IO.Compression;
using McAddonPacker.Core.Models;

namespace McAddonPacker.Core;

public sealed class AddonPacker
{
    private readonly PackDetector _packDetector;

    public AddonPacker()
        : this(new PackDetector())
    {
    }

    public AddonPacker(PackDetector packDetector)
    {
        _packDetector = packDetector;
    }

    public PackingResult Pack(IEnumerable<string> selectedPaths)
    {
        var detection = _packDetector.Detect(selectedPaths);
        var outputPath = BuildUniqueOutputPath(detection.OutputDirectory, detection.SuggestedFileNameWithoutExtension);

        using (var archiveStream = File.Create(outputPath))
        using (var archive = new ZipArchive(archiveStream, ZipArchiveMode.Create))
        {
            foreach (var pack in detection.Packs)
            {
                AddDirectoryToArchive(archive, pack.FolderPath, pack.FolderName, outputPath);
            }
        }

        return new PackingResult(outputPath, detection.Packs);
    }

    private static string BuildUniqueOutputPath(string outputDirectory, string suggestedFileNameWithoutExtension)
    {
        Directory.CreateDirectory(outputDirectory);

        var baseFileName = PackDetector.SanitizeFileName(suggestedFileNameWithoutExtension);
        var outputPath = Path.Combine(outputDirectory, $"{baseFileName}.mcaddon");

        if (!File.Exists(outputPath))
        {
            return outputPath;
        }

        var suffix = 1;

        while (true)
        {
            var candidatePath = Path.Combine(outputDirectory, $"{baseFileName} ({suffix}).mcaddon");

            if (!File.Exists(candidatePath))
            {
                return candidatePath;
            }

            suffix++;
        }
    }

    private static void AddDirectoryToArchive(ZipArchive archive, string sourceDirectory, string rootEntryName, string outputPath)
    {
        var files = Directory.EnumerateFiles(sourceDirectory, "*", SearchOption.AllDirectories).ToArray();

        if (files.Length == 0)
        {
            archive.CreateEntry($"{rootEntryName}/");
            return;
        }

        foreach (var file in files)
        {
            if (string.Equals(Path.GetFullPath(file), outputPath, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var relativePath = Path.GetRelativePath(sourceDirectory, file).Replace('\\', '/');
            archive.CreateEntryFromFile(file, $"{rootEntryName}/{relativePath}", CompressionLevel.Optimal);
        }
    }
}