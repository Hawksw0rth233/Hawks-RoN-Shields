using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using UnityEngine;

namespace Hawks.RonShields
{
    internal sealed class AiShieldCarry : MonoBehaviour
    {
        public AiShieldCarry(System.IntPtr pointer) : base(pointer) { }

        Player owner;
        Item shield;
        GameObject visual;
        float nextCheck;
        Weapon lastPreferred;
        ShieldPreview rendererPose;
        bool lowering;

        internal void RestoreVisual()
        {
            if (rendererPose)
                rendererPose.RestoreGun();
        }

        internal void RenderRaisedShield(RootMotion.FinalIK.LimbIK[] limbs)
        {
            if (!rendererPose || !visual)
                return;
            var held = owner.HandsController?.Item;
            var sidearm = InSlot(owner, EquipmentSlot.Holster);
            bool ready =
                owner.HandsController?.TryCast<Player.EmptyHandsController>() is Player.EmptyHandsController
                || (sidearm != null && held == sidearm);
            if (!ready && !lowering)
            {
                if (visual.activeSelf) { visual.SetActive(false); ShieldLink.NotifyPose(owner); }
                return;
            }
            if (rendererPose.RenderAi(owner, limbs, lowering, !ready) && !visual.activeSelf)
            {
                visual.SetActive(true);
                ShieldLink.NotifyPose(owner);
            }
        }

        internal bool Switching { get; private set; }

        internal static AiShieldCarry For(Player player)
        {
            var carry = player.GetComponent<AiShieldCarry>()
                ?? player.gameObject.AddComponent<AiShieldCarry>();
            carry.owner = player;
            return carry;
        }

        static Item InSlot(Player player, EquipmentSlot slot) =>
            player.Inventory?.Equipment?.GetSlot(slot)?.ContainedItem;

        internal static Item FindShield(Player player)
        {
            var first = InSlot(player, EquipmentSlot.FirstPrimaryWeapon);
            if (Shields.Model(first))
                return first;
            var second = InSlot(player, EquipmentSlot.SecondPrimaryWeapon);
            return Shields.Model(second) ? second : null;
        }

        readonly Il2CppSystem.Collections.Generic.List<Magazine> magazines =
            new Il2CppSystem.Collections.Generic.List<Magazine>();
        readonly Il2CppSystem.Collections.Generic.List<Ammo> cartridges =
            new Il2CppSystem.Collections.Generic.List<Ammo>();
        float nextReloadAttempt;

        Magazine FindSpare(Weapon weapon)
        {
            var slot = weapon.GetMagazineSlot();
            if (slot == null)
                return null;
            magazines.Clear();
            var inventory = owner.InventoryController;
            inventory.GetReachableItemsOfTypeNonAlloc(magazines, null);
            Magazine best = null;
            foreach (var candidate in magazines)
            {
                if (candidate == slot.ContainedItem || candidate.Count <= (best?.Count ?? 0))
                    continue;
                if (
                    ItemManipulator
                        .CheckMoveIgnoringTargetItem(candidate, slot, inventory)
                        .Succeeded
                )
                    best = candidate;
            }
            return best;
        }

        bool CanSupply(Weapon weapon)
        {
            var mode = weapon.ReloadMode;
            if (mode != Weapon.EReloadMode.OnlyBarrel && FindSpare(weapon) != null)
                return true;
            if (mode == Weapon.EReloadMode.ExternalMagazine)
                return false;
            var magazine = weapon.GetCurrentMagazine();
            if (magazine == null && mode != Weapon.EReloadMode.OnlyBarrel)
                return false;
            cartridges.Clear();
            owner.InventoryController.GetAcceptableItemsNonAlloc(
                BotReload._availableEquipmentSlots,
                cartridges,
                ammo =>
                    ammo.StackObjectsCount > 0
                    && ammo.CheckAction(null).Succeeded
                    && (
                        magazine != null
                            ? magazine.CheckCompatibility(ammo)
                            : System.Array.Exists<EFT.InventoryLogic.Slot>(weapon.Chambers, slot => slot.CanAccept(ammo))
                    )
            );
            return cartridges.Count > 0;
        }

        static bool Loaded(Weapon gun) =>
            gun.ChamberAmmoCount > 0 || gun.GetCurrentMagazineCount() > 0;

        Weapon Usable(EquipmentSlot slot)
        {
            var gun = InSlot(owner, slot)?.TryCast<Weapon>();
            return gun != null && !Shields.Model(gun) && (Loaded(gun) || CanSupply(gun))
                ? gun
                : null;
        }

        static BotReload ReloadFor(BotWeaponManager manager, Weapon held)
        {
            if (manager == null || held == null || !Shields.SameNative(manager.CurrentWeapon, held))
                return null;
            if (Shields.SameNative(manager._currentWeaponInfo?.weapon, held))
                return manager._currentWeaponInfo.Reload;
            foreach (var entry in manager.info.Values)
                if (Shields.SameNative(entry?.weapon, held))
                    return entry.Reload;
            return null;
        }

        internal static Weapon PreferredWeapon(Player player)
        {
            var carry = For(player);
            var manager = player.AIData?.BotOwner?.WeaponManager;
            var held = player.HandsController?.Item?.TryCast<Weapon>();
            if (held != null && !Shields.Model(held) && ReloadFor(manager, held)?.Reloading == true)
                return held;
            return carry.Usable(EquipmentSlot.FirstPrimaryWeapon)
                ?? carry.Usable(EquipmentSlot.SecondPrimaryWeapon)
                ?? carry.Usable(EquipmentSlot.Holster);
        }

        void ReloadEmptyWeapon(Weapon gun)
        {
            if (Loaded(gun) || Time.time < nextReloadAttempt)
                return;
            nextReloadAttempt = Time.time + 1f;
            var bot = owner.AIData?.BotOwner;
            var manager = bot?.WeaponManager;
            var reload = ReloadFor(manager, gun);
            if (
                reload == null
                || reload.Reloading
                || !manager.IsWeaponReady
                || bot.Medecine?.Using == true
                || manager.Malfunctions.HaveMalfunction()
                || !manager.ShootController.CanStartReload()
            )
                return;

            if (gun.ReloadMode == Weapon.EReloadMode.ExternalMagazine)
            {
                var spare = FindSpare(gun);
                if (spare == null)
                    return;
                // The native general reload decision may switch to the shield slot before checking the magazine.
                // Use the same bot magazine exchange and completion callback after selecting a compatible spare.
                reload.Reloading = true;
                reload.ReloadMagazine(spare);
            }
            else
                reload.TryReload();
        }

        internal bool IsRaised(Item item) => visual && visual.activeSelf && Shields.SameNative(shield, item);

        internal void UseEmptyHands(Callback<IHandsController> callback = null)
        {
            if (owner.HandsController?.TryCast<Player.EmptyHandsController>() is Player.EmptyHandsController empty)
            {
                callback?.Invoke(new Result<IHandsController>(empty));
                return;
            }
            Switching = true;
            owner.SetEmptyHands(result =>
            {
                Switching = false;
                Player.Call(result, callback);
            });
        }

        void LateUpdate()
        {
            if (!owner || owner.HealthController?.IsAlive != true)
            {
                Lower();
                return;
            }
            var selected = FindShield(owner);
            if (selected == null)
            {
                Lower();
                return;
            }
            var preferred = lastPreferred;
            var held = owner.HandsController?.Item;
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + .35f;
                if (!Switching)
                {
                    preferred = lastPreferred = PreferredWeapon(owner);
                    if (preferred == null && !(owner.HandsController?.TryCast<Player.EmptyHandsController>() is Player.EmptyHandsController))
                        UseEmptyHands();
                    else if (preferred != null && held != preferred)
                    {
                        Switching = true;
                        owner.TryProceed(preferred, _ => Switching = false, false);
                    }
                    else if (preferred != null)
                        ReloadEmptyWeapon(preferred);
                }
            }
            bool usingPrimary =
                preferred != null && preferred != InSlot(owner, EquipmentSlot.Holster);
            bool ready =
                preferred == null
                    ? owner.HandsController?.TryCast<Player.EmptyHandsController>() is Player.EmptyHandsController
                    : Shields.SameNative(held, preferred);
            if (usingPrimary || !ready || owner.IsInPronePose)
            {
                if (rendererPose && visual && !rendererPose.Holstered)
                {
                    lowering = true;
                    if (owner.HandsController?.Item != InSlot(owner, EquipmentSlot.Holster))
                        rendererPose.DetachSidearm();
                    rendererPose.TickLowering();
                }
                else
                    Lower();
                return;
            }
            lowering = false;
            if (!visual || !Shields.SameNative(shield, selected))
            {
                Lower();
                shield = selected;
                visual = Instantiate(Shields.Model(shield), transform, false);
                visual.SetActive(false);
                ShieldProtection.Attach(visual, shield, owner);
            }
            if (!rendererPose)
                rendererPose = gameObject.AddComponent<ShieldPreview>();
            var fc = owner.HandsController?.TryCast<Player.FirearmController>();
            var weaponModel = fc?.ControllerGameObject;
            rendererPose.BindAi(shield, visual, weaponModel ? weaponModel.transform : null);
        }

        void OnDisable() => Lower();

        void Lower()
        {
            if (rendererPose)
                rendererPose.Release();
            lowering = false;
            if (!visual)
                return;
            visual.SetActive(false);
            Destroy(visual);
            visual = null;
            ShieldLink.NotifyPose(owner);
        }
    }
}
