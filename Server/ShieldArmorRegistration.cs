using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Items;

namespace Hawks.RonShields;

// GameCallbacks rebuilds the base-class cache, so register armor support after it.
[Injectable(TypePriority = OnLoadOrder.GameCallbacks + 1)]
public sealed class ShieldArmorRegistration(
    TemplateTable templates,
    ItemBaseClassService itemBaseClasses
) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var softInsertSlots = ItemHelper.GetSoftInsertSlotIds();
        softInsertSlots.Add("mod_shield_body");
        softInsertSlots.Add("mod_shield_window");

        foreach (var shieldId in templates.Items.Keys.Where(ShieldFleaCondition.IsShield))
        {
            // Keep the weapon template and add the server's native armor-carrier classification.
            itemBaseClasses.GetItemBaseClasses(shieldId).Add(BaseClasses.ARMOR);
        }

        return Task.CompletedTask;
    }
}
