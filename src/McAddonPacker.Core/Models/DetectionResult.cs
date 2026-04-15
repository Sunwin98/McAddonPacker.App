namespace McAddonPacker.Core.Models;

public sealed record DetectionResult(
    string OutputDirectory,
    string SuggestedFileNameWithoutExtension,
    IReadOnlyList<PackInfo> Packs)
{
    public string SuggestedOutputPath => Path.Combine(OutputDirectory, $"{SuggestedFileNameWithoutExtension}.mcaddon");
}