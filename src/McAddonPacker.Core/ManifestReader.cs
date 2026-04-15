using System.Text.Json;
using McAddonPacker.Core.Models;

namespace McAddonPacker.Core;

public sealed class ManifestReader
{
    public bool TryReadPack(string folderPath, out PackInfo? packInfo, out string? errorMessage)
    {
        var fullPath = Path.GetFullPath(folderPath);
        var manifestPath = Path.Combine(fullPath, "manifest.json");

        packInfo = null;
        errorMessage = null;

        if (!File.Exists(manifestPath))
        {
            return false;
        }

        try
        {
            using var stream = File.OpenRead(manifestPath);
            using var document = JsonDocument.Parse(stream);
            var root = document.RootElement;

            if (!root.TryGetProperty("modules", out var modules) || modules.ValueKind != JsonValueKind.Array)
            {
                errorMessage = $"{manifestPath} is missing a modules array.";
                return false;
            }

            PackType? packType = null;

            foreach (var module in modules.EnumerateArray())
            {
                if (!module.TryGetProperty("type", out var typeElement) || typeElement.ValueKind != JsonValueKind.String)
                {
                    continue;
                }

                var moduleType = typeElement.GetString();

                if (string.Equals(moduleType, "data", StringComparison.OrdinalIgnoreCase))
                {
                    packType = PackType.Behavior;
                    break;
                }

                if (string.Equals(moduleType, "resources", StringComparison.OrdinalIgnoreCase))
                {
                    packType = PackType.Resource;
                    break;
                }
            }

            if (packType is null)
            {
                errorMessage = $"{manifestPath} does not contain a behavior or resource module.";
                return false;
            }

            var folderName = Path.GetFileName(fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            var displayName = folderName;

            if (root.TryGetProperty("header", out var header)
                && header.TryGetProperty("name", out var nameElement)
                && nameElement.ValueKind == JsonValueKind.String)
            {
                displayName = nameElement.GetString() ?? folderName;
            }

            packInfo = new PackInfo(fullPath, folderName, displayName, packType.Value, manifestPath);
            return true;
        }
        catch (JsonException ex)
        {
            errorMessage = $"Could not parse {manifestPath}: {ex.Message}";
            return false;
        }
        catch (IOException ex)
        {
            errorMessage = $"Could not read {manifestPath}: {ex.Message}";
            return false;
        }
        catch (UnauthorizedAccessException ex)
        {
            errorMessage = $"Access denied while reading {manifestPath}: {ex.Message}";
            return false;
        }
    }
}