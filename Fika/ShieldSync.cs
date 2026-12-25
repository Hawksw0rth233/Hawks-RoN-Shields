using System;
using System.Collections.Generic;
using BepInEx;
using EFT;
using EFT.Ballistics;
using EFT.InventoryLogic;
using Fika.Core.Main.Players;
using Fika.Core.Modding;
using Fika.Core.Modding.Events;
using Fika.Core.Networking;
using Fika.Core.Networking.LiteNetLib;
using Hawks.RonShields;
using HarmonyLib;
using RootMotion.FinalIK;
using UnityEngine;

namespace Hawks.Shields.Fika
{
    public sealed class ShieldSync : MonoBehaviour
    {
        IFikaNetworkManager network;
        readonly Dictionary<int, ShieldStatePacket> sent = new Dictionary<int, ShieldStatePacket>();
        GameWorld world;
        readonly Dictionary<int, ShieldStatePacket> received = new Dictionary<int, ShieldStatePacket>();
        readonly Dictionary<FikaPlayer, Action> detach = new Dictionary<FikaPlayer, Action>();
        bool IsHost => network is FikaServer;

        readonly HashSet<(string, bool, ShotId)> contacts = new HashSet<(string, bool, ShotId)>();
        readonly Queue<(string, bool, ShotId)> recentContacts = new Queue<(string, bool, ShotId)>();
        static FikaPlayer AsFika(IPlayer actor) =>
            actor as FikaPlayer ?? (actor as Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase)?.TryCast<FikaPlayer>();
        static bool IsReplica(Player p) => p?.TryCast<ObservedPlayer>() != null;
        public ShieldSync(IntPtr pointer) : base(pointer) { }

        private readonly VisualPatch visualHooks = new();

        private sealed class VisualPatch : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() =>
                AccessTools.DeclaredMethod(typeof(ObservedPlayer), "ObservedVisualPass", new[] { typeof(float), typeof(int) });

            [SPTushonka.Reflection.Patching.PatchPrefix]
            private static void Prefix(ObservedPlayer __instance, out RemoteShieldPose __state)
            {
                __instance.TryGetComponent(out __state);
                if (__state) __state.RestoreGun();
            }

            [SPTushonka.Reflection.Patching.PatchPostfix]
            private static void Postfix(ObservedPlayer __instance, RemoteShieldPose __state)
            {
                if (__state) __state.Render(__instance._limbs, __instance._markers);
            }
        }

        void Awake()
        {
            if (!global::Fika.Core.Main.Utils.FikaBackendUtils.IsHeadless) visualHooks.Enable();
            FikaEventDispatcher.SubscribeEvent<FikaNetworkManagerCreatedEvent>(Created);
            FikaEventDispatcher.SubscribeEvent<FikaNetworkManagerDestroyedEvent>(Destroyed);
            FikaEventDispatcher.SubscribeEvent<GameWorldStartedEvent>(WorldStarted);
            FikaEventDispatcher.SubscribeEvent<FikaRaidStartedEvent>(RaidStarted);
            ShieldLink.PoseChanged += PoseChanged;
            ShieldLink.NetworkHit += RouteHit;
            ShieldLink.RemotePlayer += IsReplica;
        }

        void OnDestroy()
        {
            if (!global::Fika.Core.Main.Utils.FikaBackendUtils.IsHeadless) visualHooks.Disable();
            FikaEventDispatcher.UnsubscribeEvent<GameWorldStartedEvent>(WorldStarted);
            FikaEventDispatcher.UnsubscribeEvent<FikaRaidStartedEvent>(RaidStarted);
            ShieldLink.NetworkHit -= RouteHit;
            ShieldLink.RemotePlayer -= IsReplica;
            ShieldLink.PoseChanged -= PoseChanged;
            FikaEventDispatcher.UnsubscribeEvent<FikaNetworkManagerCreatedEvent>(Created);
            FikaEventDispatcher.UnsubscribeEvent<FikaNetworkManagerDestroyedEvent>(Destroyed);
            ResetSession();
        }

        void Created(FikaNetworkManagerCreatedEvent e)
        {
            if (network != null) ResetSession();
            network = e.Manager;
            if (IsHost)
            {
                network.RegisterPacket<ShieldSnapshotRequest, NetPeer>(SendSnapshot);
                network.RegisterPacket<ShieldStatePacket, NetPeer>(ReceiveOwnerState);
                network.RegisterPacket<ShieldHitPacket, NetPeer>(ReceiveShooterHit);
            }
            else
            {
                network.RegisterPacket<ShieldSnapshotRequest>(RefreshOwner);
                network.RegisterPacket<ShieldStatePacket>(ApplyRemote);
                network.RegisterPacket<ShieldHitPacket>(ApplyHit);
            }
        }

        void Destroyed(FikaNetworkManagerDestroyedEvent e)
        {
            if (ReferenceEquals(e.Manager, network)) ResetSession();
        }

        void ResetSession()
        {
            if (world) world.OnPersonAdd -= ActorAdded;
            world = null;
            foreach (var unsubscribe in detach.Values) unsubscribe();
            detach.Clear();
            received.Clear();
            network?.UnregisterPacket<ShieldSnapshotRequest>();
            network?.UnregisterPacket<ShieldStatePacket>();
            network?.UnregisterPacket<ShieldHitPacket>();
            network = null;
            sent.Clear();
            contacts.Clear();
            recentContacts.Clear();

        }

        FikaPlayer Find(int id)
        {
            var players = network?.CoopHandler?.Players;
            return players != null && players.TryGetValue(id, out var p) ? p : null;
        }

        bool Owns(FikaPlayer p) => p && !(p is ObservedPlayer) && (p.IsYourPlayer || IsHost);
        bool FromPeer(int id, NetPeer peer)
        {
            var p = Find(id) as ObservedPlayer;
            return p && !p.IsObservedAI && peer.Tag is string name && p.Profile?.Info?.MainProfileNickname == name;
        }

        void WorldStarted(GameWorldStartedEvent e)
        {
            if (world == e.GameWorld) return;
            if (world) world.OnPersonAdd -= ActorAdded;
            foreach (var unsubscribe in detach.Values) unsubscribe();
            detach.Clear();
            world = e.GameWorld;
            world.OnPersonAdd += ActorAdded;
            foreach (var player in world.RegisteredPlayers) ActorAdded(player);
        }

        void RaidStarted(FikaRaidStartedEvent e)
        {
            if (network == null) return;
            foreach (var player in detach.Keys)
                if (Owns(player)) Publish(player, true);
            if (!IsHost)
            {
                var request = new ShieldSnapshotRequest { Actor = -1 };
                network.SendData(ref request, DeliveryMethod.ReliableOrdered);
            }
        }

        void SendSnapshot(ShieldSnapshotRequest request, NetPeer peer)
        {
            foreach (var entry in sent.Values)
            {
                var state = entry;
                network.SendDataToPeer(ref state, DeliveryMethod.ReliableOrdered, peer);
            }
            foreach (var entry in received.Values)
            {
                var state = entry;
                network.SendDataToPeer(ref state, DeliveryMethod.ReliableOrdered, peer);
            }
        }

        void RefreshOwner(ShieldSnapshotRequest request)
        {
            var player = Find(request.Actor);
            if (Owns(player)) Publish(player, true);
        }

        void ActorAdded(IPlayer actor)
        {
            if (AsFika(actor) is not FikaPlayer player || detach.ContainsKey(player)) return;
            void Changed()
            {
                if (network == null) return;
                if (Owns(player)) Publish(player, false);
                else if (received.TryGetValue(player.NetId, out var state)) ApplyState(player, state);
            }
            void Hands(IHandsController _) => Changed();
            void Equipment(Item _) => Changed();
            void Removed(IPlayer _)
            {
                if (player is ObservedPlayer) ShieldLink.Sync(player, null, false, 0, 0);
                if (detach.TryGetValue(player, out var unsubscribe)) unsubscribe();
                detach.Remove(player);
                sent.Remove(player.NetId);
                received.Remove(player.NetId);
            }
            var equipment = player.Inventory?.Equipment;
            var first = equipment?.GetSlot(EquipmentSlot.FirstPrimaryWeapon);
            var second = equipment?.GetSlot(EquipmentSlot.SecondPrimaryWeapon);
            if (first != null) first.OnAddOrRemoveItem += Equipment;
            if (second != null) second.OnAddOrRemoveItem += Equipment;
            player.HandsChangedEvent += Hands;
            player.OnIPlayerDeadOrUnspawn += Removed;
            detach.Add(player, () =>
            {
                if (first != null) first.OnAddOrRemoveItem -= Equipment;
                if (second != null) second.OnAddOrRemoveItem -= Equipment;
                player.HandsChangedEvent -= Hands;
                player.OnIPlayerDeadOrUnspawn -= Removed;
            });
            Changed();
            if (IsHost && player is ObservedPlayer remote && !remote.IsObservedAI)
            {
                var request = new ShieldSnapshotRequest { Actor = player.NetId };
                network.SendData(ref request, DeliveryMethod.ReliableOrdered);
            }
        }

        void PoseChanged(Player player)
        {
            if (network != null && AsFika(player) is FikaPlayer p && Owns(p)) Publish(p, false);
        }

        void Publish(FikaPlayer p, bool refresh)
        {
            var item = ShieldLink.Equipped(p);
            bool previous = sent.TryGetValue(p.NetId, out var last);
            if (item == null && !previous) return;
            var state = new ShieldStatePacket { Actor = p.NetId, Shield = item?.Id.ToString() ?? "" };
            if (item != null)
            {
                state.Raised = p.HealthController?.IsAlive == true && ShieldLink.Raised(p, item);
                ShieldLink.Read(item, out state.Body, out state.Window);
                if (state.Raised) state.Lamp = ShieldLink.ReadLamp(p, item, out state.Phase);
                state.Cracks = ShieldLink.ReadCracks(item);
            }
            if (!refresh && previous && last.Shield == state.Shield && last.Raised == state.Raised
                && last.Lamp == state.Lamp && last.Phase == state.Phase && last.Cracks == state.Cracks
                && last.Body == state.Body && last.Window == state.Window) return;
            network.SendData(ref state, DeliveryMethod.ReliableOrdered);
            if (item == null) sent.Remove(p.NetId);
            else sent[p.NetId] = state;
        }

        static bool Amount(float n) => n >= 0 && !float.IsInfinity(n);
        void ReceiveOwnerState(ShieldStatePacket state, NetPeer peer)
        {
            if (!state.Valid || !FromPeer(state.Actor, peer) || !Amount(state.Body) || !Amount(state.Window)) return;
            ApplyRemote(state);
            network.SendData(ref state, DeliveryMethod.ReliableOrdered, peer);
        }

        void ApplyRemote(ShieldStatePacket state)
        {
            if (!state.Valid || !Amount(state.Body) || !Amount(state.Window)) return;
            var p = Find(state.Actor);
            if (p && Owns(p)) return;
            if (string.IsNullOrEmpty(state.Shield)) received.Remove(state.Actor);
            else received[state.Actor] = state;
            if (p) ApplyState(p, state);
        }

        void ApplyState(FikaPlayer p, ShieldStatePacket state)
        {
            var item = ShieldLink.Equipped(p);
            if (string.IsNullOrEmpty(state.Shield) || item == null || item.Id.ToString() != state.Shield) ShieldLink.Sync(p, null, false, 0, 0);
            else
                ShieldLink.Sync(p, item, state.Raised, state.Body, state.Window, state.Lamp, state.Phase, state.Cracks);
        }

        bool RouteHit(Player wearer, Item shield, DamageInfo info, ShotId shot, bool glass, float wear, Vector2 uv)
        {
            if (network == null || AsFika(wearer) is not FikaPlayer target) return false;
            var shooter = AsFika(info.Player?.iPlayer);
            // Non-player projectiles have no originating peer. Let the wearer's copy arbitrate.
            if (!shooter) return !Owns(target);
            if (!Owns(shooter)) return true;
            if (!shot.Equals(ShotId.EMPTY_SHOT_ID))
            {
                var key = (shield.Id.ToString(), glass, shot);
                if (!contacts.Add(key)) return true;
                recentContacts.Enqueue(key);
                if (recentContacts.Count > 2048) contacts.Remove(recentContacts.Dequeue());
            }
            if (Owns(target)) return false;
            var hit = new ShieldHitPacket
            {
                Shooter = shooter.NetId,
                Target = target.NetId,
                Shield = shield.Id.ToString(),
                Glass = glass,
                Wear = wear,
                U = uv.x,
                V = uv.y
            };
            network.SendData(ref hit, DeliveryMethod.ReliableOrdered);
            return true;
        }

        void ReceiveShooterHit(ShieldHitPacket hit, NetPeer peer)
        {
            if (!FromPeer(hit.Shooter, peer) || !Amount(hit.Wear) || !(hit.U >= 0 && hit.U <= 1 && hit.V >= 0 && hit.V <= 1)) return;
            var target = Find(hit.Target);
            if (Owns(target)) ApplyHit(hit);
            else if (target) network.SendData(ref hit, DeliveryMethod.ReliableOrdered, peer);
        }

        void ApplyHit(ShieldHitPacket hit)
        {
            var target = Find(hit.Target);
            if (!Owns(target)) return;
            var item = ShieldLink.Equipped(target);
            if (item == null || item.Id.ToString() != hit.Shield) return;
            ShieldLink.ApplyWear(target, item, hit.Glass, hit.Wear, new Vector2(hit.U, hit.V));
            Publish(target, true);
        }
    }
}
