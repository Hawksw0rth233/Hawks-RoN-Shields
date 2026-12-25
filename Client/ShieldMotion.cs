using System;
using System.IO;
using EFT.InventoryLogic;
using UnityEngine;

namespace Hawks.RonShields
{
    internal sealed class ShieldPose
    {
        internal Vector3 Shield,
            Left,
            Right,
            RightShoulder,
            RightElbow;
        internal Vector3 GripArmPosition,
            GripPalmPosition;
        internal Quaternion GripPalmRotation = Quaternion.identity;
        internal float AimWeight,
            LeftWristYaw;
        internal Vector3 ShieldTrack,
            LeftElbow,
            RightArmTrack,
            WeaponTrack;
        internal Vector3 GroupPlacement,
            ShieldPlacement,
            RightPlacement;
        internal Quaternion ShieldRotation,
            RightWristRotation;
        internal readonly Vector3[] Fingers = new Vector3[15];

        internal void Blend(ShieldPose a, ShieldPose b, float t)
        {
            GripArmPosition = Vector3.Lerp(a.GripArmPosition, b.GripArmPosition, t);
            GripPalmPosition = Vector3.Lerp(a.GripPalmPosition, b.GripPalmPosition, t);
            GripPalmRotation = Quaternion.Slerp(a.GripPalmRotation, b.GripPalmRotation, t);
            AimWeight = Mathf.Lerp(a.AimWeight, b.AimWeight, t);
            GroupPlacement = Vector3.Lerp(a.GroupPlacement, b.GroupPlacement, t);
            ShieldPlacement = Vector3.Lerp(a.ShieldPlacement, b.ShieldPlacement, t);
            RightPlacement = Vector3.Lerp(a.RightPlacement, b.RightPlacement, t);
            ShieldTrack = Vector3.Lerp(a.ShieldTrack, b.ShieldTrack, t);
            LeftElbow = Vector3.Lerp(a.LeftElbow, b.LeftElbow, t);
            RightArmTrack = Vector3.Lerp(a.RightArmTrack, b.RightArmTrack, t);
            WeaponTrack = Vector3.Lerp(a.WeaponTrack, b.WeaponTrack, t);
            LeftWristYaw = Mathf.LerpAngle(a.LeftWristYaw, b.LeftWristYaw, t);
            Shield = Vector3.Lerp(a.Shield, b.Shield, t);
            Left = Vector3.Lerp(a.Left, b.Left, t);
            Right = Vector3.Lerp(a.Right, b.Right, t);
            RightShoulder = Vector3.Lerp(a.RightShoulder, b.RightShoulder, t);
            RightElbow = Vector3.Lerp(a.RightElbow, b.RightElbow, t);
            ShieldRotation = Quaternion.Slerp(a.ShieldRotation, b.ShieldRotation, t);
            RightWristRotation = Quaternion.Slerp(a.RightWristRotation, b.RightWristRotation, t);
            for (int i = 0; i < Fingers.Length; i++)
                Fingers[i] = Vector3.Lerp(a.Fingers[i], b.Fingers[i], t);
        }
    }

    internal sealed class ShieldPlayback
    {
        readonly ShieldPose sampled = new ShieldPose(),
            blendStart = new ShieldPose();
        int phaseId = -1;

        float switchedAt;

        bool settled;
        internal void Reset()
        {
            phaseId = -1;
            settled = false;
        }

        internal void Evaluate(
            ShieldPose pose,
            bool stowing,
            float draw,
            bool extending,
            float extension,
            float holster,
            ShieldPose[] frames,
            CarryAnimator rig = null,
            float sprint = 0f
        )
        {
            int id =
                stowing ? 3
                : draw < 1 ? 0
                : extending ? 1
                : 2;
            float phase = id == 0 ? draw : id == 3 ? holster : id == 1 ? extension : 1f - extension;
            if (rig != null && rig.Read(sampled, id, phase, sprint, frames[179], out bool unchanged))
            {

                if (unchanged && settled && phaseId == id) return;
            }
            else
            {

                if (id == 0)
                    ShieldMotion.Sample(1, 49, draw, sampled, frames);
                else if (id == 3)
                    ShieldMotion.Sample(142, 179, holster, sampled, frames);
                else if (id == 1)
                    ShieldMotion.Sample(80, 100, extension, sampled, frames);
                else
                    ShieldMotion.Sample(121, 141, 1 - extension, sampled, frames);
                if (sprint > 0f) sampled.Blend(sampled, frames[179], Mathf.SmoothStep(0f, 1f, sprint));
            }
            // The donor reaches forward before returning to the holster at
            // frame 13. Start at the previous stow endpoint and join that key.
            // Keep the support arm, shield, timing and subsequent draw untouched.
            if (id == 0 && phase < 13f / 48f)
            {
                var from = frames[178];
                var to = frames[13];
                float t = Mathf.SmoothStep(0f, 1f, phase * (48f / 13f));
                sampled.Right = Vector3.Lerp(from.Right, to.Right, t);
                sampled.RightElbow = Vector3.Lerp(from.RightElbow, to.RightElbow, t);
                sampled.RightWristRotation = Quaternion.Slerp(from.RightWristRotation, to.RightWristRotation, t);
            }
            if (phaseId != id)
            {
                if (phaseId < 0)
                {
                    pose.Blend(sampled, sampled, 0);
                    phaseId = id;
                    settled = true;
                    switchedAt = Time.time - 1;
                    blendStart.Blend(sampled, sampled, 0);
                    return;
                }
                switchedAt = Time.time;
                blendStart.Blend(pose, pose, 0);
                phaseId = id;
            }
            float mix = Mathf.SmoothStep(0, 1, (Time.time - switchedAt) / .10f);
            pose.Blend(blendStart, sampled, mix);
            settled = mix >= 1f;
        }
    }

    internal readonly struct ShieldPoseFrame
    {
        internal readonly Vector3 Left, Right, Upper, Elbow, LeftElbow, ShieldPosition;
        internal readonly Quaternion LeftBasis, Rotation;

        internal ShieldPoseFrame(ShieldPose p, Vector3 origin, Quaternion facing, Quaternion fatigue, float scale)
        {
            LeftBasis = facing * fatigue;
            Rotation = LeftBasis * p.ShieldRotation;
            ShieldPosition = origin + facing * (p.Shield * scale);
            Left = ShieldPosition + LeftBasis * ((p.Left - p.Shield) * scale);
            LeftElbow = origin + facing * (p.LeftElbow * scale);
            Right = origin + facing * (p.Right * scale);
            Upper = origin + facing * (p.RightShoulder * scale);
            Elbow = origin + facing * (p.RightElbow * scale);
        }
    }

    internal struct ShieldSprintBasis
    {
        const float ReleaseDuration = 0.24f;
        bool hasReference,
            wasSprinting;
        Quaternion relative;
        float stoppedAt;
        internal float NativeWeight { get; private set; }

        internal void Reset() => this = default;

        internal Quaternion Resolve(Quaternion facing, Quaternion weapon, bool sprinting, float blend = -1f)
        {
            if (!hasReference)
            {
                relative = Quaternion.Inverse(facing) * weapon;
                stoppedAt = Time.time - ReleaseDuration;
                hasReference = true;
            }

            if (wasSprinting && !sprinting)
                stoppedAt = Time.time;

            wasSprinting = sprinting;
            NativeWeight = blend >= 0f
                ? 1f - Mathf.SmoothStep(0f, 1f, blend)
                : sprinting ? 0f
                : Mathf.SmoothStep(0f, 1f, (Time.time - stoppedAt) / ReleaseDuration);
            if (NativeWeight >= 1f)
                relative = Quaternion.Inverse(facing) * weapon;
            return Quaternion.Slerp(facing * relative, weapon, NativeWeight);
        }
    }

    internal static class ShieldMotion
    {
        internal static ShieldPose HoldPose => Frames[140];

        internal static Quaternion FatigueRotation(float fatigue)
        {
            float t = Time.time;
            return Quaternion.Euler(
                fatigue * 4f * Mathf.Sin(t * 3.8f),
                fatigue * 2.8f * Mathf.Sin(t * 2.7f),
                fatigue * 3f * Mathf.Sin(t * 3.1f)
            );
        }

        internal static Quaternion WristDelta(ShieldPose pose) =>
            pose.RightWristRotation * Quaternion.Inverse(Frames[100].RightWristRotation);

        internal static readonly ShieldPose[] Frames = Read("RoN.ShieldMotion", true, true);
        static readonly ShieldPose[] Patrol = Read("RoN.PatrolMotion", true, true);
        static readonly ShieldPose[] Vm = Read("RoN.VantVmMotion", true, true);
        static readonly ShieldPose[] Closed = Read("RoN.VantLmMotion", true, true);
        static readonly ShieldPose[] Open = Read("RoN.VantOpenMotion", true, true);

        internal static string RigName(ShieldPose[] frames) =>
            frames == Vm ? "VantVmMotion" : frames == Closed ? "VantLmMotion" :
            frames == Open ? "VantOpenMotion" : frames == Patrol ? "PatrolMotion" : "ShieldMotion";

        internal static ShieldPose[] For(Item shield)
        {
            // The HRT rig is named ShieldMotion in the SDK and in the bundle.
            if (shield.TemplateId == "692340510000000000000001") return Patrol;
            if (!Shields.IsVant(shield)) return Frames;
            if (shield.TemplateId == "692340510000000000000005") return Vm;
            return shield.TemplateId == "692340510000000000000004" ? Open : Closed;
        }

        static Vector3 V(BinaryReader b) =>
            new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle());

        static Quaternion Q(BinaryReader b) =>
            new Quaternion(b.ReadSingle(), b.ReadSingle(), b.ReadSingle(), b.ReadSingle());

        static ShieldPose[] Read(string resource, bool hasTracks, bool hasGrip = false)
        {
            using (var stream = typeof(ShieldMotion).Assembly.GetManifestResourceStream(resource))
            using (var b = new BinaryReader(stream))
            {
                if (
                    stream.Length
                    != 180 * ((hasTracks ? 90 : 77) + (hasGrip ? 10 : 0)) * sizeof(float)
                )
                    throw new InvalidDataException("Invalid shield motion track");
                var frames = new ShieldPose[180];
                for (int i = 0; i < frames.Length; i++)
                {
                    var p = new ShieldPose
                    {
                        Shield = V(b),
                        ShieldRotation = Q(b),
                        Left = V(b),
                        Right = V(b),
                        RightWristRotation = Q(b),
                        RightShoulder = V(b),
                        RightElbow = V(b),
                    };
                    for (int j = 0; j < p.Fingers.Length; j++)
                        p.Fingers[j] = V(b);
                    if (hasTracks)
                    {
                        p.ShieldTrack = V(b);
                        p.LeftElbow = V(b);
                        p.RightArmTrack = V(b);
                        p.WeaponTrack = V(b);
                        p.LeftWristYaw = b.ReadSingle();
                    }
                    p.GroupPlacement = V(b);
                    p.ShieldPlacement = V(b);
                    p.RightPlacement = V(b);
                    if (hasGrip)
                    {
                        p.GripArmPosition = V(b);
                        p.GripPalmPosition = V(b);
                        p.GripPalmRotation = Q(b);
                    }
                    int frame = i + 1;
                    float extension = Mathf.Min(
                        Mathf.InverseLerp(80, 100, frame),
                        Mathf.InverseLerp(141, 121, frame)
                    );
                    p.AimWeight = Mathf.SmoothStep(0f, 1f, extension);
                    frames[i] = p;
                }
                return frames;
            }
        }

        internal static void Sample(
            int first,
            int last,
            float phase,
            ShieldPose output,
            ShieldPose[] frames
        )
        {
            float frame = first - 1 + (last - first) * Mathf.Clamp01(phase);
            int i = (int)frame;
            output.Blend(frames[i], frames[Math.Min(i + 1, last - 1)], frame - i);
        }
    }
}
