namespace McAddonPacker.Core.Models;

public sealed record PackingResult(
    string OutputPath,
    IReadOnlyList<PackInfo> Packs);