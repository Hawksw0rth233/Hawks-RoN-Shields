using UnityEngine;

namespace Hawks.RonShields
{
    // Local landmarks of the clean G52 mesh, wearer-facing coordinates in metres.
    internal static class G52Pose
    {
        // Centres of the two end rings of the inner diagonal bar, in shield space.
        static readonly Vector3 Lower = new Vector3(.055f, .018f, -.037f);
        static readonly Vector3 Upper = new Vector3(-.060f, .133f, -.037f);
        internal static ShieldPose Hand => ShieldMotion.Frames[48];
        // Index-to-little knuckle span follows the bar, index at the upper switch.
        internal static readonly Quaternion Grip = Quaternion.FromToRotation(
            Hand.Fingers[3] - Hand.Fingers[12], Upper - Lower);
        // Circle fit across the four curled fingers of the authored grip.
        internal static readonly Vector3 Wrist = (Upper + Lower) * .5f
            - Grip * new Vector3(.07737f, .00601f, .01156f);
        static readonly Vector3 Rim = new Vector3(-.289f, .147f, .012f);
        static readonly Vector3 Contact = new Vector3(-.035f, -.028f, .055f);

        internal static void Place(ref Vector3 position, ref Quaternion rotation,
            Quaternion facing, float blend, Vector3 grip, float scale)
        {
            if (blend <= 0f) return;
            var roll = facing * Quaternion.AngleAxis(-65f, Vector3.forward);
            var rest = grip + facing * (Contact * scale);
            position = Vector3.Lerp(position, rest - roll * (Rim * scale), blend);
            rotation = Quaternion.Slerp(rotation, roll, blend);
        }
    }
}
