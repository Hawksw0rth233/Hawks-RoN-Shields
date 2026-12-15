using HarmonyLib;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Generators.Bot;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Bots;

namespace Hawks.RonShields;

internal static class KollontayApbs
{
    internal const string SecurityRole = "followerkolontaysecurity";

    private static BotType guard = null!;
    private static BotInventoryGenerator inventoryGenerator = null!;

    internal static void Install(
        BotType guardTemplate,
        BotInventoryGenerator nativeGenerator,
        ISptLogger<KollontaySecurity> logger
    )
    {
        var apbs = AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(assembly => assembly.GetName().Name == "acidphantasm-progressivebotsystem");
        if (apbs == null)
            return;

        var generator = apbs.GetType("ProgressiveBotSystem.Generators.CustomBotInventoryGenerator");
        var chances = apbs.GetType("ProgressiveBotSystem.Models.ApbsChances");
        var weighting = apbs.GetType("ProgressiveBotSystem.Models.ApbsGeneration");
        var quest = apbs.GetType("ProgressiveBotSystem.Models.QuestData");
        var target = generator != null && chances != null && weighting != null && quest != null
            ? AccessTools.DeclaredMethod(generator, "GenerateAndAddWeaponsToBot",
                [typeof(MongoId), typeof(BotTypeInventory), chances, typeof(MongoId),
                 typeof(BotBaseInventory), typeof(BotGenerationDetails), weighting, typeof(int), quest])
            : null;
        if (target == null || target.ReturnType != typeof(void))
        {
            logger.Warning("[Shields] APBS weapon generator signature changed. Kollontay security compatibility is inactive.");
            return;
        }

        guard = guardTemplate;
        inventoryGenerator = nativeGenerator;
        var harmony = new Harmony("com.hawks.ronshields.apbs-security");
        try
        {
            harmony.Patch(target, prefix: new HarmonyMethod(typeof(KollontayApbs), nameof(GenerateSecurityWeapons)));
            logger.Info("[Shields] APBS Kollontay security weapon compatibility active.");
        }
        catch (Exception error)
        {
            logger.Warning("[Shields] Could not enable APBS Kollontay security weapon compatibility.", error);
        }
    }

    // APBS already built this guard's equipment and will still generate its loot.
    private static bool GenerateSecurityWeapons(
        MongoId __0,
        MongoId __3,
        BotBaseInventory __4,
        BotGenerationDetails __5
    )
    {
        if (__5.RoleLowercase != SecurityRole)
            return true;

        inventoryGenerator.GenerateAndAddWeaponsToBot(
            __0, guard.BotInventory, guard.BotChances, __3, __4, __5, guard.BotGeneration
        );
        return false;
    }
}
