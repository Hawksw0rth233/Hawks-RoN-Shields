using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hawks.RonShields
{
    // An independent Animator supplies the baked local targets. Neither the pistol's
    // controller nor the empty-hands controller is replaced or rebound.
    internal sealed class CarryAnimator
    {
        static AssetBundle bank;
        static readonly string[] States = { "Base Layer.Draw", "Base Layer.Raise", "Base Layer.Lower", "Base Layer.Stow" };
        readonly Transform[] nodes = new Transform[30];
        GameObject root;
        Animator animator;
        int lastState = -1;
        float lastPhase, lastSprint;


        internal void Bind(ShieldPose[] tracks, Transform parent)
        {
            try
            {
                if (!bank)
                    bank = AssetBundle.LoadFromFile(Path.Combine(Path.GetDirectoryName(
                        typeof(CarryAnimator).Assembly.Location), "hawks.ron.motion.bundle"));
                var prefab = bank ? bank.LoadAsset(ShieldMotion.RigName(tracks),
                    Il2CppInterop.Runtime.Il2CppType.Of<GameObject>())?.TryCast<GameObject>() : null;
                if (!prefab) throw new InvalidDataException("Missing shield motion prefab");
                root = Object.Instantiate(prefab, parent, false);
                animator = root.GetComponent<Animator>();
                animator.enabled = false;
                animator.Rebind();
                for (int i = 0; i < nodes.Length; i++)
                {
                    nodes[i] = root.transform.Find("T" + i);
                    if (!nodes[i]) throw new InvalidDataException("Missing shield track T" + i);
                }
                lastState = -1;
            }
            catch (Exception ex) { Fallback(ex); }
        }

        internal void Release()
        {
            if (root) Object.Destroy(root);
            root = null;
            animator = null;
            Array.Clear(nodes, 0, nodes.Length);
        }

        void Fallback(Exception ex)
        {
            Release();
            Debug.LogWarning("Shield motion fallback: " + ex.Message);
        }

        internal bool Read(ShieldPose p, int state, float phase, float sprint, ShieldPose sprintPose, out bool unchanged)
        {
            unchanged = false;
            if (!animator) return false;
            if (lastState == state && lastPhase == phase && lastSprint == sprint)
            {
                unchanged = true;
                return true;
            }
            try
            {
                animator.Play(States[state], 0, phase);

                animator.Update(0f);
                p.Shield = nodes[0].localPosition;
                p.ShieldRotation = nodes[0].localRotation;
                p.Left = nodes[1].localPosition;
                p.Right = nodes[2].localPosition;
                p.RightWristRotation = nodes[2].localRotation;
                p.RightShoulder = nodes[3].localPosition;
                p.RightElbow = nodes[4].localPosition;
                for (int i = 0; i < 15; i++) p.Fingers[i] = nodes[i + 5].localPosition;
                p.ShieldTrack = nodes[20].localPosition;
                p.LeftElbow = nodes[21].localPosition;
                p.RightArmTrack = nodes[22].localPosition;
                p.WeaponTrack = nodes[23].localPosition;
                p.GroupPlacement = nodes[24].localPosition;
                p.ShieldPlacement = nodes[25].localPosition;
                p.RightPlacement = nodes[26].localPosition;
                p.GripArmPosition = nodes[27].localPosition;
                p.GripPalmPosition = nodes[28].localPosition;
                p.GripPalmRotation = nodes[28].localRotation;
                var weights = nodes[29].localPosition;
                p.LeftWristYaw = weights.x;
                p.AimWeight = weights.y;
                if (sprint > 0f) p.Blend(p, sprintPose, Mathf.SmoothStep(0f, 1f, sprint));
                lastState = state;
                lastPhase = phase;
                lastSprint = sprint;
                return true;
            }
            catch (Exception ex) { Fallback(ex); return false; }
        }
    }
}
