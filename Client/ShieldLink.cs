using System;
using EFT;
using EFT.InventoryLogic;
using EFT.Ballistics;
using RootMotion.FinalIK;
using UnityEngine;

namespace Hawks.RonShields
{
    public static class ShieldLink
    {
        public static event Action<Player> PoseChanged;
        public static event Func<Player, bool> RemotePlayer;
        internal static bool IsReplica(Player p) => RemotePlayer?.Invoke(p) == true;
        public delegate bool HitRouter(Player wearer, Item shield, DamageInfo hit, ShotId shot, bool window, float wear, Vector2 crack);
        public static event HitRouter NetworkHit;
        internal static bool NetworkActive => NetworkHit != null;
        internal static void NotifyPose(Player owner) => PoseChanged?.Invoke(owner);
        internal static bool RouteHit(Player wearer, Item item, DamageInfo hit, ShotId shot, bool window, float wear, Vector2 uv)
            => NetworkHit?.Invoke(wearer, item, hit, shot, window, wear, uv) == true;

        public static Item Equipped(Player player) => AiShieldCarry.FindShield(player);
        public static bool Raised(Player p, Item item) =>
            item != null && (p.IsYourPlayer ? ShieldCarry.Current && ShieldCarry.Current.HeldBy(p)
                && ShieldCarry.Current.Selected == item : p.GetComponent<AiShieldCarry>()?.IsRaised(item) == true);

        public static void Read(Item shield, out float body, out float window)
        {
            var condition = ShieldCondition.Load(shield);
            body = condition.Body;
            window = condition.Window;
        }

        public static void ApplyWear(Player p, Item shield, bool glass, float wear, Vector2 crack)
        {
            var condition = ShieldCondition.Load(shield);
            if (glass)
            {
                condition.Window = Mathf.Max(0, condition.Window - wear);
                condition.Cracks.Add(crack);
            }
            else condition.Body = Mathf.Max(0, condition.Body - wear);
            if (p.IsYourPlayer && Raised(p, shield))
            {
                var stamina = p.Physical.HandsStamina;
                stamina.Current = Mathf.Max(0, stamina.Current - (float)stamina.TotalCapacity * .05f);
                if (stamina.Current <= 0) ShieldCarry.Current.NoteDepletion();
            }
        }

        public static void Sync(Player p, Item shield, bool raised, float body, float window)
        {
            if (p.IsYourPlayer) return;
            var pose = p.GetComponent<RemoteShieldPose>();
            if (shield != null)
            {
                var condition = ShieldCondition.Load(shield);
                condition.Body = Mathf.Clamp(body, 0, condition.BodyMax);
                condition.Window = Mathf.Clamp(window, 0, condition.WindowMax);
            }
            if (!pose && raised) pose = p.gameObject.AddComponent<RemoteShieldPose>();
            if (pose) pose.Set(p, raised ? shield : null);
        }
    }

    public sealed class RemoteShieldPose : MonoBehaviour
    {
        Player owner;
        Item item;
        GameObject visual;
        ShieldPreview pose;
        internal bool Showing(Item equipped) => visual && visual.activeSelf && item == equipped;
        public void RestoreGun() { if (pose) pose.RestoreGun(); }

        internal void Set(Player player, Item next)
        {
            owner = player;
            if (item == next) return;
            Clear();
            if (next == null || !Shields.Model(next)) return;
            item = next;
            visual = Instantiate(Shields.Model(item), transform, false);
            visual.SetActive(false);
            ShieldProtection.Attach(visual, item, player);
            pose = gameObject.AddComponent<ShieldPreview>();
        }

        public void Render(LimbIK[] limbs, Transform[] markers)
        {
            if (!visual)
                return;

            var hands = owner.HandsController as Player.FirearmController;
            var holster = owner.Inventory?.Equipment?.GetSlot(EquipmentSlot.Holster)?.ContainedItem;
            Transform gun = null;
            var grip = markers != null && markers.Length > 1 ? markers[1] : null;
            if (hands?.Item != null && holster != null && hands.Item.Id == holster.Id && grip)
            {
                gun = hands.WeaponRoot;
                if (!gun || !grip.IsChildOf(gun))
                {
                    var controller = hands.ControllerGameObject;
                    gun = controller && grip.IsChildOf(controller.transform) ? controller.transform : null;
                }
            }
            pose.BindAi(item, visual, gun, gun ? grip : null);
            if (pose.RenderAi(owner, limbs, false, false, remote: true))
                visual.SetActive(true);
        }

        void Clear()
        {
            if (pose) { pose.Release(); Destroy(pose); }
            if (visual) { visual.SetActive(false); Destroy(visual); }
            pose = null;
            visual = null;
            item = null;
        }
        void OnDisable()
        {
            RestoreGun();
            if (visual) visual.SetActive(false);
        }

        void OnDestroy() => Clear();
    }
}
