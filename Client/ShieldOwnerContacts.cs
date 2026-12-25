using System.Collections.Generic;
using EFT;
using HarmonyLib;
using UnityEngine;

namespace Hawks.RonShields
{
    public sealed class ShieldOwnerContacts : MonoBehaviour
    {
        private sealed class HookMovement(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(SimpleCharacterController __instance, Collider __0, ref bool __result) => Movement(__instance, __0, ref __result);
        }

        private sealed class HookMuzzle(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(Player.FirearmController __instance, RaycastHit __0, ref bool __result) => Muzzle(__instance._player, __0, ref __result);
        }

        private sealed class HookAfterSlotParented(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(PlayerBody __0, GameObject __1) => AfterSlotParented(__0, __1);
        }

        public ShieldOwnerContacts(System.IntPtr pointer) : base(pointer) { }

        static readonly HashSet<ShieldOwnerContacts> bound = new();
        bool dirty = true;
        Collider capsule;
        Player owner;
        Collider[] shield;
        readonly List<Collider> shieldParts = new List<Collider>();
        readonly HashSet<Collider> registered = new HashSet<Collider>();
        static readonly Dictionary<Collider, ShieldOwnerContacts> hostParts =
            new Dictionary<Collider, ShieldOwnerContacts>();

        struct Prior
        {
            internal bool unity,
                eft;
        }

        readonly List<Collider> found = new List<Collider>();
        readonly HashSet<Collider> active = new HashSet<Collider>();
        readonly Dictionary<Collider, Dictionary<Collider, Prior>> ignored =
            new Dictionary<Collider, Dictionary<Collider, Prior>>();
        readonly List<Collider> expired = new List<Collider>();

        internal static void Install()
        {
            new HookMovement(AccessTools.Method(typeof(SimpleCharacterController), "IsColliderIgnored")).Enable();
            new HookMuzzle(AccessTools.Method(typeof(Player.FirearmController), "IsOverlapHitIgnored")).Enable();
            new HookAfterSlotParented(AccessTools.DeclaredMethod(typeof(PlayerBody.SlotView), "CreateAndParent", new[] { typeof(PlayerBody), typeof(GameObject) })).Enable();
        }

        static void AfterSlotParented(PlayerBody __0, GameObject __1)
        {
            // A different slot, such as a backpack, can add wearer colliders.
            if (__0)
                foreach (var link in bound)
                    if (link && link.owner && link.owner.PlayerBody == __0)
                        link.dirty = true;
            if (!__1)
                return;
            var display = __1.GetComponentInChildren<ShieldDisplay>(true);
            if (!display || !display.Visual)
                return;
            display.AfterSlotParented(__0);
        }

        internal void RefreshAfterReparent()
        {
            dirty = true;
            if (isActiveAndEnabled)
                Refresh();
        }

        internal static Player WearerOf(Collider col)
        {
            if (col && col.TryGetComponent<ShieldSurface>(out var surface) && surface.Protection)
                return surface.Protection.Wearer;
            return col && hostParts.TryGetValue(col, out var contacts) && contacts
                ? contacts.owner
                : null;
        }

        static void Movement(SimpleCharacterController __instance, Collider __0, ref bool __result)
        {
            if (__result)
                return;
            var wearer = WearerOf(__0);
            if (wearer && MatchesController(wearer, __instance))
                __result = true;
        }

        internal static bool MatchesController(
            Player wearer,
            SimpleCharacterController controller
        ) =>
            Shields.SameNative(wearer.CharacterController, controller)
            || controller.transform.IsChildOf(wearer.gameObject.transform);

        static void Muzzle(Player ____player, RaycastHit __0, ref bool __result)
        {
            if (!__result && ____player && Shields.SameNative(WearerOf(__0.collider), ____player))
                __result = true;
        }

        internal void Bind(Player wearer, Collider[] surfaces)
        {
            ResetPairs();
            ClearRegistration();
            owner = wearer;
            shield = surfaces;
            dirty = true;
            if (isActiveAndEnabled)
                Refresh();
        }

        void FixedUpdate() => Refresh();

        void OnEnable()
        {
            bound.Add(this);
            dirty = true;
            Refresh();
        }

        void OnDisable()
        {
            bound.Remove(this);
            found.Clear();
            shieldParts.Clear();
            active.Clear();
            capsule = null;
            ResetPairs();
            ClearRegistration();
        }

        void ClearRegistration()
        {
            foreach (var c in registered)
                if (hostParts.TryGetValue(c, out var previous) && previous == this)
                    hostParts.Remove(c);
            registered.Clear();
            shieldParts.Clear();
        }

        void CollectParts()
        {
            var display = GetComponentInParent<ShieldDisplay>();
            if (display && display.Visual == gameObject)
            {
                shieldParts.Clear();
                shieldParts.AddRange(display.GetComponentsInChildren<Collider>(true));
            }
            else
            {
                shieldParts.Clear();
                shieldParts.AddRange(shield);
            }
            foreach (var part in shieldParts)
                if (part && registered.Add(part))
                    hostParts[part] = this;
            expired.Clear();
            foreach (var part in registered)
                if (!part || !shieldParts.Contains(part))
                    expired.Add(part);
            foreach (var part in expired)
            {
                if (hostParts.TryGetValue(part, out var previous) && previous == this)
                    hostParts.Remove(part);
                registered.Remove(part);
            }
        }

        void Refresh()
        {
            if (!owner || shield == null)
                return;
            var current = owner.CharacterController?.GetCollider();
            if (dirty || capsule != current)
            {
                CollectParts();
                found.Clear();
                // Include inactive parts so enabling a cached collider needs no rescan.
                found.AddRange(owner.GetComponentsInChildren<Collider>(true));
                capsule = current;
                if (capsule && !found.Contains(capsule))
                    found.Add(capsule);
                dirty = false;
            }
            active.Clear();
            foreach (var body in found)
            {
                if (!body || (body != capsule && !body.transform.IsChildOf(owner.transform)))
                {
                    dirty = true;
                    continue;
                }
                if (!body.enabled || !body.gameObject.activeInHierarchy || body.isTrigger || registered.Contains(body))
                    continue;
                active.Add(body);
                if (!ignored.TryGetValue(body, out var changed))
                {
                    changed = new Dictionary<Collider, Prior>();
                    ignored.Add(body, changed);
                }

                expired.Clear();
                foreach (var part in changed.Keys)
                    if (!registered.Contains(part))
                        expired.Add(part);
                foreach (var part in expired)
                {
                    RestorePair(body, part, changed[part]);
                    changed.Remove(part);
                }
                foreach (var part in shieldParts)
                {
                    if (
                        !part
                        || part == body
                        || !part.enabled
                        || !part.gameObject.activeInHierarchy
                    )
                        continue;
                    bool unity = Physics.GetIgnoreCollision(part, body),
                        eft = PhysicsExtensions.GetIgnoreCollision(part, body);
                    if (unity && eft)
                        continue;
                    if (!changed.ContainsKey(part))
                        changed.Add(part, new Prior { unity = unity, eft = eft });
                    if (!eft) PhysicsExtensions.IgnoreCollision(part, body, true);
                    if (!Physics.GetIgnoreCollision(part, body))
                        Physics.IgnoreCollision(part, body, true);
                }
            }
            expired.Clear();
            foreach (var entry in ignored)
                if (!active.Contains(entry.Key))
                    expired.Add(entry.Key);
            foreach (var body in expired)
            {
                Restore(body, ignored[body]);
                ignored.Remove(body);
            }
        }

        internal void ResetPairs()
        {
            foreach (var entry in ignored)
                Restore(entry.Key, entry.Value);
            ignored.Clear();
        }

        static void Restore(Collider body, Dictionary<Collider, Prior> parts)
        {
            foreach (var entry in parts)
                RestorePair(body, entry.Key, entry.Value);
        }

        static void RestorePair(Collider body, Collider part, Prior prior)
        {
            if (!body || !part)
                return;
            PhysicsExtensions.IgnoreCollision(part, body, prior.eft);
            if (Physics.GetIgnoreCollision(part, body) != prior.unity)
                Physics.IgnoreCollision(part, body, prior.unity);
        }
    }
}
