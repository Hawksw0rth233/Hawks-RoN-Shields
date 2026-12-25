using System;
using System.Collections.Generic;

using System.Runtime.CompilerServices;
using EFT;
using EFT.Ballistics;
using HarmonyLib;
using UnityEngine;

namespace Hawks.RonShields
{
    internal static class ShieldMelee
    {
        private sealed class HookOnContact(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Player.BaseKnifeController __instance, BallisticCollider ballisticCollider, Player.KnifeRaycastHit hit)
            {
                var carry = ShieldCarry.Current;
                if (!carry || !carry.HasShield || !ballisticCollider) return true;
                var body = ballisticCollider.TryCast<BodyPartCollider>();
                if (!body || !carry.Owner || !hit.collider) return true;
                if (!Shields.SameNative(body.Player, carry.Owner)
                    && !carry.Owner.HasBodyPartCollider(hit.collider)) return true;
                var guard = carry.HeldProtection;
                if (!guard || !guard.CanReceiveMelee(__instance)) return true;
                var knife = __instance._knifeCollider;
                var source = knife ? knife.Owner : null;
                if (!source || Shields.SameNative(source, carry.Owner)) return true;
                var origin = source.IsAI ? source.WeaponRoot?.position : __instance._knifeTransform?.position;
                if (!origin.HasValue || !guard.InterceptMelee(origin.Value, hit.point, out var surface, out var point))
                    return true;
                Contact(__instance, surface, point);
                return false;
            }

            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(Player.BaseKnifeController __instance, BallisticCollider ballisticCollider, Player.KnifeRaycastHit hit) => OnContact(__instance, ballisticCollider, hit);
        }

        private sealed class HookEndSwing(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(KnifeCollider __instance) => EndSwing(__instance);
        }

        private static readonly ConditionalWeakTable<
            Player.BaseKnifeController,
            HashSet<ShieldProtection>
        > swings =
            new ConditionalWeakTable<Player.BaseKnifeController, HashSet<ShieldProtection>>();

        static readonly ConditionalWeakTable<
            Player.BaseKnifeController,
            HashSet<ShieldProtection>
        > soundSwings =
            new ConditionalWeakTable<Player.BaseKnifeController, HashSet<ShieldProtection>>();

        internal static void Install()
        {
            new HookOnContact(AccessTools.Method(typeof(Player.BaseKnifeController), "ProcessHit")).Enable();
            new HookEndSwing(AccessTools.Method(typeof(KnifeCollider), "OnFireEnd")).Enable();
        }

        static void OnContact(
            Player.BaseKnifeController __instance,
            BallisticCollider ballisticCollider,
            Player.KnifeRaycastHit hit
        )
        {
            if (ballisticCollider?.TryCast<ShieldSurface>() is ShieldSurface surface)
                Contact(__instance, surface, hit.point);
        }

        static void Contact(
            Player.BaseKnifeController attacker,
            ShieldSurface surface,
            Vector3 point
        )
        {
            var protection = surface.Protection;
            if (
                attacker?.Item == null
                || !protection
                || Shields.SameNative(protection.Wearer?.HandsController, attacker)
            )
                return;
            if (soundSwings.GetOrCreateValue(attacker).Add(protection))
                surface.Sound(point);
            if (!protection.CanReceiveMelee(attacker))
                return;
            float fraction = SwingFraction(attacker);
            if (fraction <= 0 || !swings.GetOrCreateValue(attacker).Add(protection))
                return;
            protection.DrainArms(fraction);
        }

        const float DeadBlowSeconds = 1.30f;

        internal static float Fraction(float length, float speed)
        {
            if (!(length > 0) || !(Mathf.Abs(speed) > .0001f))
                return 0;
            return Mathf.Clamp01(length / (Mathf.Abs(speed) * DeadBlowSeconds));
        }

        static float SwingFraction(Player.BaseKnifeController attacker)
        {
            if (attacker.Item.TemplateId == "6087e570b998180e9f76dc24")
                return 1f;
            var anim = attacker.FirearmsAnimator?.Animator;
            return AnimationFraction(anim);
        }

        internal static float AnimationFraction(IAnimator anim)
        {
            if (anim == null)
                return 0;
            int hands = -1;
            for (int i = 0; i < anim.layerCount; i++)
                if (anim.GetLayerName(i) == "Hands")
                {
                    hands = i;
                    break;
                }
            for (int pass = -1; pass < anim.layerCount; pass++)
            {
                int layer = pass < 0 ? hands : pass;
                if (layer < 0 || (pass >= 0 && layer == hands))
                    continue;
                var state = anim.GetCurrentAnimatorStateInfo(layer);
                if ((state.loop || state.length <= 0) && anim.IsInTransition(layer))
                    state = anim.GetNextAnimatorStateInfo(layer);
                // Both EFT animator implementations return state length with its playback multiplier applied.
                if (state.length <= 0 || (state.loop && layer != hands))
                    continue;
                return Fraction(
                    state.length,
                    anim is AnimationSystem.UnityAnimatorWrapper ? 1f : anim.speed
                );
            }
            return 0;
        }

        static void EndSwing(KnifeCollider __instance)
        {
            var attacker = __instance.Knife;
            if (attacker == null)
                return;
            swings.Remove(attacker);
            soundSwings.Remove(attacker);
        }
    }
}
