using System.Collections.Generic;
using Comfort.Common;
using EFT;
using UnityEngine;

namespace Hawks.RonShields
{
    internal static class VmDazzle
    {
        // Shared by all VM lamps so alternating users cannot lock one bot in a flash loop.
        static readonly Dictionary<int, float> nextExposure = new();
        static int worldId;

        internal static float Seconds(float distance, float beamDot, float gazeDot)
        {
            // The lamp has a 54 degree cone. A bot must look within 45 degrees of the source.
            if (!(distance > .01f && distance < 8f && beamDot > .8910065f && gazeDot > .7071068f))
                return 0f;
            float weight = Mathf.Clamp01((8f - distance) / 6f)
                         * Mathf.Clamp01((beamDot - .8910065f) / .1089935f)
                         * Mathf.Clamp01((gazeDot - .7071068f) / .2928932f);
            return weight < .1f ? 0f : .10f + .25f * weight;
        }

        internal static void Pulse(Player wearer, Transform lamp, bool flash = false)
        {
            if (!Singleton<GameWorld>.Instantiated || wearer.HealthController?.IsAlive != true) return;
            var world = Singleton<GameWorld>.Instance;
            if (!world || world.AllAlivePlayersList == null) return;
            int id = world.GetInstanceID();
            if (worldId != id)
            {
                nextExposure.Clear();
                worldId = id;
            }
            var source = lamp.position;
            var forward = lamp.forward;
            var mask = LayersMaskController.HighPolyWithTerrainMaskAI;
            var head = wearer.PlayerBones?.Head;
            // Reject a lamp poking through a wall or pointing back toward its wearer.
            if (head == null || Vector3.Dot(source - head.position, forward) <= 0f ||
                Physics.Linecast(head.position, source, mask, QueryTriggerInteraction.Ignore)) return;

            float now = Time.time;
            foreach (var target in world.AllAlivePlayersList)
            {
                if (!target || target.IsYourPlayer || !target.IsAI || Shields.SameNative(target, wearer)
                    || ShieldLink.IsReplica(target) || target.HealthController?.IsAlive != true) continue;
                var bot = target.AIData?.BotOwner;
                if (!bot || bot.FlashGrenade == null || bot.FlashGrenade.IsFlashed) continue;
                int key = target.GetInstanceID();
                if (nextExposure.TryGetValue(key, out float until) && now < until) continue;
                var eyes = target.PlayerBones?.Head;
                if (eyes == null) continue;
                var point = eyes.position;
                var offset = point - source;
                if (offset.sqrMagnitude >= 64f) continue;
                var ray = offset.normalized;
                float duration = Seconds(offset.magnitude, Vector3.Dot(forward, ray),
                    Vector3.Dot(bot.LookDirection.normalized, -ray));
                if (duration <= 0f || Physics.Linecast(source, point, mask, QueryTriggerInteraction.Ignore)) continue;
                nextExposure[key] = now + 2f;
                bot.FlashGrenade.AddBlindEffect(flash ? duration * 5f : duration, source);
            }
        }
    }
}
