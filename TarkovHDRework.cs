using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using System.Reflection;

namespace tarkovhdrework;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "tarkov.hd.rework";
    public string Name { get; init; } = "TarkovHDRework";
    public string Author { get; init; } = "PulledP0rk";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("0.4.4+local.spt417");
    public SemanticVersioning.Range SptVersion { get; init; } = new("=4.1.7");
    public bool HasPrepatcher { get; init; } = false;
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "CC BY-NC-ND 4.0";
}

[Injectable(TypePriority = OnLoadOrder.GameCallbacks)]
public class TarkovHDRework(
    ISptLogger<TarkovHDRework> logger,
    ModHelper modHelper,
    TemplateTable templateTable) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = Path.Combine(modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly()), "db");
        var replacements = modHelper.GetJsonDataFromFile<Dictionary<string, string>>(db, "assetReplacements.json");
        var itemMappings = modHelper.GetJsonDataFromFile<Dictionary<string, string>>(db, "items.json");
        var updatedCount = 0;

        foreach (var (itemName, newBundlePath) in replacements)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!itemMappings.TryGetValue(itemName, out var itemId))
            {
                logger.Warning($"Skipped {itemName}: no item ID mapping.");
                continue;
            }
            if (!templateTable.Items.TryGetValue(new MongoId(itemId), out var item))
            {
                logger.Warning($"Skipped {itemName} ({itemId}): item template not found.");
                continue;
            }
            if (item.Properties?.Prefab is not { Path: { } originalPath } prefab)
            {
                logger.Warning($"Skipped {itemName} ({itemId}): item has no prefab path.");
                continue;
            }

            prefab.Path = newBundlePath;
            updatedCount++;
            logger.Debug($"Updated {itemName} ({itemId}): {originalPath} -> {newBundlePath}");
        }

        logger.Success($"Asset replacement complete! Updated {updatedCount}/{replacements.Count} item bundle paths.");
        return Task.CompletedTask;
    }
}
