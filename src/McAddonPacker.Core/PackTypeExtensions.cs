using McAddonPacker.Core.Models;

namespace McAddonPacker.Core;

public static class PackTypeExtensions
{
    public static string ToDisplayString(this PackType packType) => packType switch
    {
        PackType.Behavior => "Behavior Pack",
        PackType.Resource => "Resource Pack",
        _ => packType.ToString(),
    };
}