using EFT;
using UnityEngine;

namespace Hawks.RonShields
{
    internal static class G52Flash
    {
        static GameObject burst;
        static AudioClip a, b;

        internal static void Load(AssetBundle bank)
        {
            burst = bank.LoadAsset("G52Burst", Il2CppInterop.Runtime.Il2CppType.Of<GameObject>())?.TryCast<GameObject>();
            a = bank.LoadAsset("A", Il2CppInterop.Runtime.Il2CppType.Of<AudioClip>())?.TryCast<AudioClip>();
            b = bank.LoadAsset("B", Il2CppInterop.Runtime.Il2CppType.Of<AudioClip>())?.TryCast<AudioClip>();
            if (!burst || !a || !b) Debug.LogWarning("G52 burst resources incomplete");
        }

        internal static void Play(Transform lens)
        {
            Vector3 source = lens.position;
            if (burst)
            {
                var instance = Object.Instantiate(burst, source, lens.rotation);
                Object.Destroy(instance, 1.2f);
            }
            var clip = System.Random.Shared.Next(2) == 0 ? a : b;
            if (!clip || !BetterAudio.Instance) return;
            var options = PlayOptions.Default;
            options.volume = .55f;
            BetterAudio.Instance.PlayAtPoint(source, clip, BetterAudio.AudioSourceGroupType.Impacts,
                45, ref options, -1f);
        }
    }
}
