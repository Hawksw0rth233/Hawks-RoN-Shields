using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Generators.Bot;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace Hawks.RonShields;

[Injectable(TypePriority = OnLoadOrder.Preload + 2)]
public sealed class KollontaySecurity(
    BotTable bots,
    GlobalTable globals,
    BotInventoryGenerator inventoryGenerator,
    ISptLogger<KollontaySecurity> logger
) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken token)
    {
        if (!bots.Types.TryGetValue(KollontayApbs.SecurityRole, out var guard) || guard is null)
        {
            logger.Warning("[Shields] Kollontay security template missing. Skipping guard changes.");
            return Task.CompletedTask;
        }

        var gear = guard.BotInventory.Equipment;
        var chances = guard.BotChances;
        const string police = "692340510000000000000001";
        // Give each family equal weight across its factory variants.
        var holsters = new Dictionary<MongoId, double>()
        {
            ["59f98b4986f7746f546d2cef"] = 10, // SR-1MP
            ["5b1fa9b25acfc40018633c01"] = 10, // Glock 18C
            ["5d3eb3b0a4b93615055e84d2"] = 5,  // Five-seveN
            ["5d67abc1a4b93614ec50137f"] = 5,
            ["668fe5a998b5ad715703ddd6"] = 2,  // Desert Eagles
            ["669fa39b48fc9f8db6035a0c"] = 2,
            ["669fa3d876116c89840b1217"] = 2,
            ["669fa3f88abd2662d80eee77"] = 2,
            ["669fa409933e898cce0c2166"] = 2,
        };
        var templates = holsters.Keys.Concat(new MongoId[] { police, Shields.HrtShield }).ToArray();
        var presets = templates.Select(id => globals.ItemPresets.Values.FirstOrDefault(p => p.Encyclopedia == id)).ToArray();
        if (presets.Any(p => p is null))
        {
            logger.Warning("[Shields] Missing equipment preset. Keeping the original Kollontay security loadout.");
            return Task.CompletedTask;
        }

        gear[EquipmentSlots.FirstPrimaryWeapon] = new() { [police] = 1, [Shields.HrtShield] = 1 };
        gear[EquipmentSlots.SecondPrimaryWeapon] = new();
        gear[EquipmentSlots.Holster] = holsters;
        chances.EquipmentChances["FirstPrimaryWeapon"] = 100;
        chances.EquipmentChances["SecondPrimaryWeapon"] = 0;
        chances.EquipmentChances["Holster"] = 100;
        guard.BotGeneration.Items.Magazines.Weights.Clear();
        guard.BotGeneration.Items.Magazines.Weights[4] = 1;

        // Feed the factory assemblies into SPT's normal attachment and ammunition generators.
        foreach (var preset in presets)
        {
            var parts = preset!.Items.ToDictionary(i => i.Id.ToString());
            foreach (var group in parts.Values.Where(i => i.ParentId != null).GroupBy(i => i.ParentId!))
            {
                MongoId parent = parts[group.Key].Template;
                guard.BotInventory.Mods[parent] = group.ToDictionary(
                    i => i.SlotId!, i => new HashSet<MongoId> { i.Template });
            }
        }
        chances.WeaponModsChances["mod_magazine"] = 100;
        chances.WeaponModsChances["mod_shield_body"] = 100;
        chances.WeaponModsChances["mod_shield_window"] = 100;
        KollontayApbs.Install(guard, inventoryGenerator, logger);
        return Task.CompletedTask;
    }
}
