using EFT;
using EFT.Ballistics;
using HarmonyLib;
using Il2CppSystems.Effects;
using UnityEngine;

namespace Hawks.RonShields
{
    internal static class ShieldImpactAudio
    {
        private sealed class HookFilterDuplicate(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static void Prefix(BallisticCollider hitCollider, Vector3 position, ref bool withDecal, ref float volume, bool isKnife, bool isGrenade) => FilterDuplicate(hitCollider, position, ref withDecal, ref volume, isKnife, isGrenade);
        }

        static Effects effects;

        internal static void Install()
        {
            new HookFilterDuplicate(AccessTools.Method(typeof(Effects.Effect), nameof(Effects.Effect.Emit))).Enable();
        }

        internal static bool Play(MaterialType material, Vector3 point)
        {
            if (!effects)
                effects = Object.FindObjectOfType<Effects>();
            if (!effects || !BetterAudio.Instance)
                return false;
            var effect = effects.Get(material);
            var bank = effect?.Sound;
            if (!bank && material == MaterialType.GlassVisor)
                bank = effects.Get(MaterialType.Glass)?.Sound;
            if (!bank || bank.Environments == null || bank.Environments.Length == 0)
                return false;
            var variants = bank.Environments[0]?.Clips;
            if (
                variants == null
                || variants.Length == 0
                || variants[0]?.Clips == null
                || variants[0].Clips.Length == 0
            )
                return false;
            var clip = bank.PickSingleClip(0);
            if (!clip) return false;
            var options = PlayOptions.Default;
            options.volume = bank.RandomVolume;
            options.occlusionTest = EOcclusionTest.None;
            return BetterAudio.Instance.PlayAtPoint(point, clip, BetterAudio.AudioSourceGroupType.Impacts,
                Mathf.CeilToInt(bank.Rolloff), ref options, -1f) != null;
        }

        // EFT may queue a stock visual effect for the very same contact.
        static void FilterDuplicate(
            BallisticCollider hitCollider,
            Vector3 position,
            ref bool withDecal,
            ref float volume,
            bool isKnife,
            bool isGrenade
        )
        {
            if (!(hitCollider?.TryCast<ShieldSurface>() is ShieldSurface surface))
                return;
            if (surface.ConsumePlayedContact(position))
                volume = 0f;
            if (!withDecal || isKnife || isGrenade)
                return;
            withDecal = false;
        }
    }
}
