using EFT;
using EFT.InventoryLogic;
using HarmonyLib;

namespace Hawks.RonShields
{
    internal sealed class ShieldStats
    {
        private sealed class HookTurn(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(Player __instance, ref float __result) => Turn(__instance, ref __result);
        }

        static readonly ShieldStats Patrol = new ShieldStats(3, 3, -10, -15, -5);
        static readonly ShieldStats Hrt = new ShieldStats(4.5f, 3, -7, -15, -3);
        static readonly ShieldStats VantLm = new ShieldStats(5, 0, -5, 0, 0);
        static readonly ShieldStats VantVm = new ShieldStats(5, 5, -12, -10, -5);
        internal readonly float Body,
            Window,
            Ergonomics,
            Movement,
            Turning;

        ShieldStats(float body, float window, float ergonomics, float movement, float turning)
        {
            Body = body;
            Window = window;
            Ergonomics = ergonomics;
            Movement = movement;
            Turning = turning;
        }

        internal static ShieldStats For(Item item)
        {
            if (item?.TemplateId == "692340510000000000000001")
                return Patrol;
            if (Shields.IsG52(item) || item?.TemplateId == "692340510000000000000002")
                return Hrt;
            return item?.TemplateId == "692340510000000000000005" ? VantVm : VantLm;
        }

        internal bool HasPenalties => Movement != 0 || Ergonomics != 0 || Turning != 0;

        static ShieldStats Held(Player player)
        {
            var carry = ShieldCarry.Current;
            return carry && carry.HeldBy(player) ? For(carry.Selected) : null;
        }

        internal static void Install()
        {
            ShieldSettings.Ergonomics.SettingChanged += RefreshHeld;
            ShieldSettings.Movement.SettingChanged += RefreshHeld;
            new HookPenalties(AccessTools.Method(typeof(Player), nameof(Player.RecalculateEquipmentParams))).Enable();
            new HookTurn(AccessTools.Method(typeof(Player), nameof(Player.GetRotationMultiplier))).Enable();
        }

        static void RefreshHeld(object sender, System.EventArgs args)
        {
            var carry = ShieldCarry.Current;
            if (carry && carry.Owner)
                carry.Owner.RecalculateEquipmentParams();
        }

        // Let the game recalculate armor and backpack penalties first. Only touch
        // the armor limit, leaving injury, aiming and other limits alone.
        private sealed class HookPenalties(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            private static void Postfix(Player __instance)
            {
                var stats = Held(__instance);
                if (stats == null) return;
                var movement = __instance.MovementContext;
                if (ShieldSettings.Movement.Value && stats.Movement != 0 && movement != null
                    && movement.MaxSpeed > 0 && movement._speedLimits != null)
                {
                    const Player.ESpeedLimit cause = Player.ESpeedLimit.Armor;
                    bool existing = movement._speedLimits.TryGetValue(cause, out var current);
                    float limit = UnityEngine.Mathf.Max(0f, (existing ? current : movement.MaxSpeed)
                        + movement.MaxSpeed * stats.Movement * .01f);
                    if (existing) __instance.UpdateSpeedLimit(limit, cause);
                    else __instance.AddStateSpeedLimit(limit, cause);
                }
                if (ShieldSettings.Ergonomics.Value && stats.Ergonomics != 0)
                {
                    __instance._ergonomicsPenalty += stats.Ergonomics * .01f;
                    __instance.ProceduralWeaponAnimation?.UpdateWeaponVariables();
                }
            }
        }

        static void Turn(Player __instance, ref float __result)
        {
            var stats = Held(__instance);
            if (stats != null)
                __result *= (1f + stats.Turning * .01f) / .95f;
        }

    }
}
