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
                && Shields.SameNative(ShieldCarry.Current.Selected, item) : p.GetComponent<AiShieldCarry>()?.IsRaised(item) == true);

        public static byte ReadLamp(Player p, Item shield, out ushort phase)
        {
            phase = 0;
            var carry = ShieldCarry.Current;
            if (!p.IsYourPlayer || !carry || !carry.HeldBy(p) || !Shields.SameNative(carry.Selected, shield)) return 0;
            phase = carry.LampPhase;
            return carry.LampMode;
        }

        // Bounded snapshot of visible damage. Only the owner's copy persists full precision.
        public static string ReadCracks(Item shield)
        {
            var cracks = ShieldCondition.Load(shield).Cracks;
            int count = Math.Min(128, cracks.Count);
            if (count == 0) return "";
            var data = new byte[2 * count];
            for (int i = 0; i < count; i++)
            {
                data[i * 2] = (byte)Mathf.RoundToInt(Mathf.Clamp01(cracks[i].x) * 255);
                data[i * 2 + 1] = (byte)Mathf.RoundToInt(Mathf.Clamp01(cracks[i].y) * 255);
            }
            return Convert.ToBase64String(data);
        }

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

        public static void Sync(Player p, Item shield, bool raised, float body, float window, byte mode = 0, ushort phase = 0, string cracks = null)
        {
            if (p.IsYourPlayer) return;
            var pose = p.GetComponent<RemoteShieldPose>();
            if (shield != null)
            {
                var condition = ShieldCondition.Load(shield);
                condition.Body = Mathf.Clamp(body, 0, condition.BodyMax);
                condition.Window = Mathf.Clamp(window, 0, condition.WindowMax);
                if (cracks != null && cracks.Length <= 344)
                {
                    Span<byte> data = stackalloc byte[256];
                    if (Convert.TryFromBase64String(cracks, data, out int size) && size % 2 == 0)
                    {
                        condition.Cracks.Clear();
                        for (int i = 0; i < size; i += 2)
                            condition.Cracks.Add(new Vector2(data[i] / 255f, data[i + 1] / 255f));
                    }
                }
            }
            if (!pose && raised) pose = p.gameObject.AddComponent<RemoteShieldPose>();
            if (pose)
            {
                pose.Set(p, raised ? shield : null);
                pose.SetLamp(mode, phase);
            }
        }
    }

    public sealed class RemoteShieldPose : MonoBehaviour
    {
        public RemoteShieldPose(System.IntPtr pointer) : base(pointer) { }

        Player owner;
        Item item;
        GameObject visual;
        ShieldPreview pose;
        ShieldLamp lamp;

        internal void SetLamp(byte mode, ushort phase)
        {
            if (!visual) return;
            if (lamp == null && mode != 0)
            {
                var model = Shields.Model(item);
                if (model != Shields.Hrt && model != Shields.VantVM && model != Shields.G52) return;
                lamp = new ShieldLamp(visual, model == Shields.VantVM, model == Shields.G52);
            }
            lamp?.Set(mode, phase);
        }
        internal bool Showing(Item equipped) => visual && visual.activeSelf && Shields.SameNative(item, equipped);
        public void RestoreGun() { if (pose) pose.RestoreGun(); }

        internal void Set(Player player, Item next)
        {
            owner = player;
            if (Shields.SameNative(item, next)) return;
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

            var hands = owner.HandsController?.TryCast<Player.FirearmController>();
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
            {
                visual.SetActive(true);
                lamp?.TickPulse(owner);
            }
        }

        void Clear()
        {
            lamp?.Release();
            lamp = null;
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
