namespace McAddonPacker.Core.Models;

public sealed record PackInfo(
    string FolderPath,
    string FolderName,
    string DisplayName,
    PackType PackType,
    string ManifestPath);