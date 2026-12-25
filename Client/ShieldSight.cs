using UnityEngine;

namespace Hawks.RonShields
{
    internal static class ShieldSight
    {
        // Use the active pistol's positional ADS track. Never advance the game's process.
        internal struct Transition
        {
            bool entering;
            float start, phase, duration;
            int sampledFrame;
            AnimationCurve curve;
            float first, span;

            internal float Sample(EFT.Animations.ProceduralWeaponAnimation motion, bool aim, float current)
            {
                float end = aim ? 1f : 0f;
                if (current == end) { entering = aim; return end; }
                if (entering != aim || duration <= 0f)
                {
                    entering = aim;
                    start = current;
                    phase = 0f;
                    sampledFrame = -1;
                    curve = null;
                    var track = motion ? motion.WeaponAiming : null;
                    duration = aim ? PoseTracks.RaiseDuration : PoseTracks.LowerDuration;
                    if (track != null && track.Enable)
                    {
                        var speedFn = aim ? track.InSpeed : track.OutSpeed;
                        float speed = speedFn != null ? speedFn.Invoke() : motion.AimingLerpSpeed;
                        float seconds = speed > 0f ? track.CalculateAimingTime(speed) : 0f;
                        if (float.IsFinite(seconds) && seconds > 0f) duration = seconds;
                        var values = aim ? track.ValuesIn : track.ValuesOut;
                        if (values != null)
                            foreach (var value in values)
                            {
                                if (value == null || !value.Enable || value.Target != WeaponTarget.WeaponPosition) continue;
                                var process = value.Process;
                                var candidate = process?.TransformationCurve;
                                if (candidate == null || candidate.length < 2) continue;
                                float a = candidate.Evaluate(0f), delta = candidate.Evaluate(1f) - a;
                                // Additive sway curves have identical endpoints.
                                if (Mathf.Abs(delta) < .0001f) continue;
                                curve = candidate;
                                first = a;
                                span = delta;
                                break;
                            }
                    }
                    duration *= Mathf.Abs(end - start);
                }
                if (sampledFrame == Time.frameCount) return current;
                sampledFrame = Time.frameCount;
                phase = Mathf.Min(1f, phase + Time.deltaTime / duration);
                if (phase >= 1f) return end;
                float t = curve != null ? (curve.Evaluate(phase) - first) / span
                    : Mathf.SmoothStep(0f, 1f, phase);
                return Mathf.Lerp(start, end, t);
            }
        }

        internal static Vector3 ClearRim(Vector3 wrist, Vector3 center, Quaternion rotation,
            Quaternion facing, float blend)
        {
            // Retract behind the inside face before crossing the rotating edge.
            // A shared arc keeps partial ADS reversals continuous.
            float arc = 4f * blend * (1f - blend);
            var normal = rotation * Vector3.forward;
            wrist += facing * Vector3.right * (.045f * arc);
            float clearance = -Vector3.Dot(wrist - center, normal);
            return wrist - normal * Mathf.Max(0f, .14f - clearance) * arc;
        }

        // Support point at the high corner of each installed 115% mesh after roll.
        internal static void PlaceLm(ref Vector3 center, ref Quaternion rotation,
            ref Vector3 wrist, ref Quaternion handBasis, Quaternion facing,
            float blend, Vector3 grip, float scale, bool open)
        {
            var rim = new Vector3(-.130f, .433f, open ? .023f : .020f);
            var target = facing * Quaternion.AngleAxis(-35f, Vector3.forward);
            var contact = grip + facing * (new Vector3(-.035f, -.028f, .055f) * scale);
            var previous = rotation;
            rotation = Quaternion.Slerp(previous, target, blend);
            var delta = rotation * Quaternion.Inverse(previous);
            var newCenter = Vector3.Lerp(center, contact - target * (rim * scale), blend);
            wrist = newCenter + delta * (wrist - center);
            handBasis = delta * handBasis;
            center = newCenter;
        }
    }
}
