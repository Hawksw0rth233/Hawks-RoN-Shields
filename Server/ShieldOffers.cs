using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace Hawks.RonShields;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration - 1)]
public sealed class ShieldOffers(TradersTable traders, HandbookHelper handbook) : IOnLoad
{
    const string Prapor = "54cb50c76803fa8b248b4571";
    const string Peacekeeper = "5935c25fb3acc3127c3d8cd9";
    const string Dollars = "5696686a4bdc2da3298b456a";
    const string Roubles = "5449016a4bdc2d6f028b456f";

    public Task OnLoadAsync(CancellationToken token)
    {
        for (int model = 1; model <= 6; model++)
        {
            string shield = $"69234051000000000000000{model}";
            bool vant = model is >= 3 and <= 5;
            var assort = traders.GetTrader(vant ? Prapor : Peacekeeper)!.Assort;
            var set = Shields.CreateSet(shield, shield[..21] + "c" + model + "0", model is not (3 or 4));
            var root = set[0];
            if (assort.LoyalLevelItems.ContainsKey(root.Id))
                continue;
            root.ParentId = "hideout";
            root.SlotId = "hideout";
            root.Upd = new() { UnlimitedCount = true, StackObjectsCount = 999999 };
            double price = vant ? 65000 : Math.Max(1, Math.Round(handbook.FromRoubles(65000, Dollars)));
            assort.Items.AddRange(set);
            assort.BarterScheme[root.Id] = [[new() { Template = vant ? Roubles : Dollars, Count = price }]];
            assort.LoyalLevelItems[root.Id] = 3;
        }
        return Task.CompletedTask;
    }
}
