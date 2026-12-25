using System;
using System.IO;
using EFT.InventoryLogic;

namespace Hawks.RonShields
{
    // Seconds at SpeedReload=1. SPT 5.0 clip lengths times controller exit fractions,
    // minus destination offsets, grouped by shared controller. Excludes inventory branches.
    internal readonly record struct PistolTiming(float Normal, float Quick, float NoMag,
        float Chambered, float Charge, float Catch)
    {
        internal static PistolTiming For(Weapon pistol)
        {
            var key = Path.GetFileName(pistol.Prefab?.path ?? string.Empty).ToLowerInvariant();
            if (pistol.TemplateId == "686a04000000000000000602") key = "weapon_beretta_m9a3_9x19_container.bundle";
            return key switch
            {
                "weapon_molot_aps_9x18pm_container.bundle" or
                "weapon_toz_apb_9x18pm_container.bundle" => new(1.68333f, 1.29334f, 0.60000f, 1.74000f, 2.35533f, 2.20000f),
                "weapon_magnum_research_desert_eagle_l5_127x33_container.bundle" or
                "weapon_magnum_research_desert_eagle_l5_9x33r_container.bundle" or
                "weapon_magnum_research_desert_eagle_l6_127x33_container.bundle" or
                "weapon_magnum_research_desert_eagle_l6_tiger_127x33_container.bundle" or
                "weapon_magnum_research_desert_eagle_mk19_127x33_container.bundle" => new(1.27606f, 0.79500f, 0.54497f, 2.01886f, 3.01537f, 2.78763f),
                "weapon_fn_five_seven_57x28_container.bundle" or
                "weapon_fn_five_seven_57x28_fde_container.bundle" => new(1.40000f, 0.82000f, 0.50000f, 1.99333f, 2.90633f, 2.49500f),
                "weapon_glock_glock_17_gen3_9x19_container.bundle" or
                "weapon_glock_glock_19x_9x19_container.bundle" => new(1.30471f, 0.89127f, 0.53518f, 1.77139f, 2.65681f, 2.34667f),
                "weapon_glock_glock_18c_gen3_9x19_container.bundle" => new(1.61667f, 0.97158f, 0.60000f, 1.99306f, 2.82732f, 2.21666f),
                "weapon_colt_m1911a1_1143x23_container.bundle" or
                "weapon_colt_m45a1_1143x23_container.bundle" => new(1.31500f, 0.85500f, 0.54545f, 1.56667f, 2.22000f, 2.07963f),
                "weapon_beretta_m9a3_9x19_container.bundle" => new(1.61667f, 0.95000f, 0.60000f, 2.01306f, 2.77306f, 2.21666f),
                "weapon_izhmeh_mp443_9x19_container.bundle" => new(1.58666f, 0.67667f, 0.17273f, 2.01333f, 2.95000f, 2.46333f),
                "weapon_sig_p226r_9x19_container.bundle" => new(1.48557f, 0.98635f, 0.20000f, 1.88109f, 2.60180f, 2.06020f),
                "weapon_izhmash_pl15_9x19_container.bundle" => new(1.53333f, 0.76667f, 0.26667f, 1.60000f, 2.56667f, 2.23333f),
                "weapon_tochmash_pb_9x18pm_container.bundle" or
                "weapon_izhmeh_pm_9x18pm_container.bundle" or
                "weapon_izhmeh_pm_threaded_9x18pm_container.bundle" => new(1.86667f, 1.33333f, 0.56667f, 2.08333f, 2.70650f, 2.65183f),
                "weapon_tochmash_sr1mp_9x21_container.bundle" => new(1.46667f, 0.87000f, 0.44333f, 1.96000f, 2.43167f, 1.96000f),
                "weapon_toz_tt_762x25tt_container.bundle" or
                "weapon_toz_tt_gold_762x25tt_container.bundle" => new(1.76333f, 0.72000f, 0.54545f, 1.76667f, 2.63833f, 2.26667f),
                "weapon_hk_usp_45_container.bundle" => new(1.80579f, 0.90000f, 0.24242f, 2.08116f, 3.19333f, 3.00000f),
                // Unrecognized custom controllers use the median pistol timing.
                _ => new(1.56000f, 0.88063f, 0.54007f, 1.97653f, 2.68165f, 2.25000f)
            };
        }
    }
}
