using System.Collections.Generic;
using EFT.AssetsManager;
using EFT.Interactive;
using EFT.InventoryLogic;
using HarmonyLib;
using UnityEngine;

namespace Hawks.RonShields
{
    public sealed class GroundShield : MonoBehaviour
    {
        private sealed class HookWorldItem(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(LootItem __instance, Item item) => WorldItem(__instance, item, __instance._boundCollider);
        }

        private sealed class HookWorldColliders(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(AssetPoolObject __instance, ref Il2CppSystem.Collections.Generic.List<Collider> __result) => WorldColliders(__instance, ref __result);
        }

        private sealed class HookRelease(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static void Prefix(LootItem __instance) => Release(__instance);
        }

        public GroundShield(System.IntPtr pointer) : base(pointer) { }

        readonly List<Collider> hulls = new List<Collider>();
        readonly List<Collider> disabled = new List<Collider>();
        readonly List<Renderer> hidden = new List<Renderer>();
        bool bound;

        internal static void Install()
        {
            new HookWorldItem(AccessTools.Method(typeof(LootItem), "Init", new[] {
                typeof(Item),typeof(string),typeof(EFT.GameWorld),typeof(bool),
                typeof(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<EFT.MongoID>),
                typeof(string),typeof(bool) })).Enable();
            new HookWorldColliders(AccessTools.Method(typeof(AssetPoolObject), "GetColliders")).Enable();
            new HookRelease(AccessTools.Method(typeof(LootItem), "OnReturnToPool")).Enable();
        }

        static HarmonyMethod Hook(string name) => new HarmonyMethod(typeof(GroundShield), name);

        static void WorldItem(LootItem __instance, Item item, BoxCollider ____boundCollider)
        {
            var root = __instance.gameObject;
            var existing = root.GetComponent<GroundShield>();
            var model = Shields.Model(item);
            if (!model)
            {
                if (existing)
                    existing.Clear();
                return;
            }
            var display = root.GetComponent<ShieldDisplay>() ?? root.AddComponent<ShieldDisplay>();
            display.Bind(model, item);
            int lootLayer = LayerMask.NameToLayer("Loot");
            if (lootLayer >= 0)
                foreach (var part in display.Visual.GetComponentsInChildren<Transform>(true))
                    part.gameObject.layer = lootLayer;
            var shield = existing ? existing : root.AddComponent<GroundShield>();
            shield.Bind(display.Visual, ____boundCollider);
        }

        internal void Bind(GameObject visual, BoxCollider pickup)
        {
            Clear();
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.SetActive(true);
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform.IsChildOf(visual.transform) || r.forceRenderingOff)
                    continue;
                // EFT can re-enable a pooled receiver when its ground LOD becomes visible.
                r.forceRenderingOff = true;
                hidden.Add(r);
            }
            foreach (var col in GetComponentsInChildren<Collider>(true))
            {
                if (col == pickup || !col.enabled)
                    continue;
                col.enabled = false;
                disabled.Add(col);
            }
            foreach (var part in visual.GetComponentsInChildren<MeshFilter>())
            {
                if (!part.sharedMesh)
                    continue;
                var hull = part.gameObject.AddComponent<MeshCollider>();
                hull.convex = true;
                hull.sharedMesh = part.sharedMesh;
                hulls.Add(hull);
            }
            bound = hulls.Count > 0;
        }

        static bool WorldColliders(AssetPoolObject __instance, ref Il2CppSystem.Collections.Generic.List<Collider> __result)
        {
            if (!__instance.TryGetComponent<GroundShield>(out var shield) || !shield.bound)
                return true;
            __result = new Il2CppSystem.Collections.Generic.List<Collider>();
            foreach (var hull in shield.hulls) __result.Add(hull);
            return false;
        }

        static void Release(LootItem __instance)
        {
            if (__instance.TryGetComponent<GroundShield>(out var shield))
                shield.Clear();
        }

        internal void Clear()
        {
            bound = false;
            foreach (var hull in hulls)
                if (hull)
                {
                    hull.enabled = false;
                    Destroy(hull);
                }
            foreach (var col in disabled)
                if (col)
                    col.enabled = true;
            foreach (var r in hidden)
                if (r)
                    r.forceRenderingOff = false;
            hulls.Clear();
            disabled.Clear();
            hidden.Clear();
        }
    }
}
