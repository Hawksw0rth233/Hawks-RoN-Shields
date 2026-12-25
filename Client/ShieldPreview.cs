using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using RootMotion.FinalIK;
using UnityEngine;

namespace Hawks.RonShields
{
    public sealed class ShieldPreview : MonoBehaviour
    {
        public ShieldPreview(System.IntPtr pointer) : base(pointer) { }

        PlayerBody body;
        Item held;
        GameObject visual,
            created;
        Transform gun,
            gunGrip,
            fingerRoot;
        readonly Transform[] fingers = new Transform[15];
        Vector3 gunPosition,
            placedPosition;
        Quaternion gunRotation,
            placedRotation;
        bool moved;
        readonly ShieldPose animated = new ShieldPose();
        readonly ShieldPlayback playback = new ShieldPlayback();
        ShieldSprintBasis sprintWeaponBasis;
        float draw,
            extension,
            holster;
        int lastTick = -1;
        internal bool Holstered => holster >= 1;

        internal void TickLowering() => Advance(false, true, false);

        internal void DetachSidearm()
        {
            RestoreGun();
            gun = gunGrip = null;
            gripBound = false;
        }

        internal void BindAi(Item shield, GameObject model, Transform sidearm, Transform rightGrip = null)
        {
            if (Shields.SameNative(held, shield) && visual == model && gun == sidearm && gunGrip == rightGrip)
                return;
            Release();
            held = shield;
            visual = model;
            gun = sidearm;
            gunGrip = rightGrip;
        }

        void Advance(bool aim, bool lowering, bool sprint)
        {
            if (lastTick == Time.frameCount)
                return;
            lastTick = Time.frameCount;
            if (lowering)
                holster = Mathf.MoveTowards(
                    holster,
                    1,
                    Time.deltaTime / PoseTracks.HolsterDuration
                );
            else
            {
                if (holster > 0)
                    draw = 1 - holster;
                holster = 0;
                draw = Mathf.MoveTowards(draw, 1, Time.deltaTime / PoseTracks.DrawDuration);
                if (draw >= 1)
                    extension = Mathf.MoveTowards(
                        extension,
                        aim ? 1 : 0,
                        Time.deltaTime / (aim ? PoseTracks.RaiseDuration : PoseTracks.LowerDuration)
                    );
            }
            playback.Evaluate(
                animated,
                lowering,
                draw,
                aim,
                extension,
                holster,
                ShieldMotion.For(held)
            );
        }

        internal bool RenderAi(
            Player player,
            LimbIK[] limbs,
            bool lowering,
            bool shieldOnly,
            bool remote = false
        )
        {
            if (!visual)
                return false;

            if (
                !remote
                && (limbs == null
                    || limbs.Length < 2
                    || !limbs[0]
                    || !limbs[1]
                    || !limbs[0].solver.initiated
                    || !limbs[1].solver.initiated)
            )
                return false;

            var fc = player.HandsController?.TryCast<Player.FirearmController>();
            bool sprint = player.Physical.Sprinting;
            bool aim =
                !lowering && !sprint && gun && fc != null && (fc.IsAiming || fc.IsTriggerPressed);
            Advance(aim, lowering, sprint);
            if (!BodyFrame(player.PlayerBones, out var center, out var facing, out var scale))
                return false;
            RenderPose(
                limbs,
                center,
                facing,
                scale,
                animated,
                shieldOnly,
                player.PlayerBones.Weapon_Root_Anim,
                sprint && Shields.IsVant(held),
                preserveRightArm: remote && fc != null && !gunGrip
            );
            return true;
        }

        bool lookNext = true,
            lookApplied;
        float started = -100;
        Transform neck;
        Quaternion beforeLook,
            afterLook;
        ShieldCarry.GripPlacement gripPlacement;
        ShieldCarry.ArmTranslation rightShoulder,
            leftShoulder;
        bool gripBound;
        Quaternion gripRotation,
            gunFromGrip;
        Vector3 gunOffset;

        internal static bool AllowRandomIdle(MenuPlayerPoser __instance)
        {
            var v = __instance.GetComponent<ShieldPreview>();
            if (!v || !v.visual)
                return true;
            __instance.PlayerAnimatorController.SetInteger(PlayerAnimator.UI_RANDOM_TRANSITION, 0);
            if (Time.time - v.started > 3f)
            {
                v.started = Time.time;
                v.lookNext = !v.lookNext;
            }
            return false;
        }

        internal static void ResolveHands(
            PlayerVisualRepresentation __0,
            InventoryController __1,
            ref Item __result
        )
        {
            var equipment = __0.Equipment;
            if (equipment == null)
                return;
            var first = equipment.GetSlot(EquipmentSlot.FirstPrimaryWeapon)?.ContainedItem;
            var second = equipment.GetSlot(EquipmentSlot.SecondPrimaryWeapon)?.ContainedItem;
            var carry = ShieldCarry.Current;
            if (carry && carry.HasShield)
            {
                if (first?.Id == carry.Selected.Id)
                {
                    __result = first;
                    return;
                }
                if (second?.Id == carry.Selected.Id)
                {
                    __result = second;
                    return;
                }
            }
            // Without a live controller EFT chooses the first occupied weapon slot for the portrait.
            // A pair of slung shields should leave the arms in the normal idle pose.
            if (
                __1 == null
                && Shields.Model(first)
                && Shields.Model(second)
                && Shields.Model(__result)
            )
                __result = null;
        }

        public static void Prepare(PlayerModelLoader __instance, ref Item __2, out Item __state)
        {
            __state = Shields.Model(__2) ? __2 : null;
            if (
                __state != null
                && __instance.PlayerBody?.Equipment?.GetSlot(EquipmentSlot.Holster)?.ContainedItem?.TryCast<Weapon>() is Weapon sidearm
            )
                __2 = sidearm;
        }

        public static void Bind(
            PlayerModelLoader __instance,
            Item __state,
            WeaponPrefab ____weaponPrefab
        )
        {
            var poser = __instance.ModelPlayerPoser;
            if (!poser)
                return;
            var view = poser.GetComponent<ShieldPreview>()
                ?? poser.gameObject.AddComponent<ShieldPreview>();
            view.Release();
            view.body = __instance.PlayerBody;
            view.held = __state;
            if (__state == null || !____weaponPrefab)
                return;
            var display = ____weaponPrefab.GetComponent<ShieldDisplay>();
            if (display && display.Visual)
                view.visual = display.Visual;
            else
            {
                view.gun = ____weaponPrefab.transform;
                // The model can be ready before the menu poser publishes its markers.
                foreach (var t in view.gun.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "weapon_R_IK_marker")
                    {
                        view.gunGrip = t;
                        break;
                    }
                }

                view.created = Instantiate(Shields.Model(__state), poser.transform, false);
                view.visual = view.created;
                foreach (var node in view.visual.GetComponentsInChildren<Transform>(true))
                    node.gameObject.layer = poser.gameObject.layer;
            }
        }

        internal static bool BodyFrame(
            PlayerBones b,
            out Vector3 center,
            out Quaternion facing,
            out float scale
        )
        {
            center = Vector3.zero;
            facing = Quaternion.identity;
            scale = 1;
            if (!b || !b.Neck)
                return false;
            var lower = b.Spine1;
            if (!lower)
            {
                for (var bone = b.Neck.parent; bone; bone = bone.parent)
                {
                    if (bone.name == "Base HumanSpine1")
                    {
                        lower = bone;
                        break;
                    }
                }
            }
            if (!lower)
                return false;
            var left = b.Upperarms?.Length >= 2 ? b.Upperarms[0] : null;
            var right = b.Upperarms?.Length >= 2 ? b.Upperarms[1] : null;
            if (!left || !right)
            {
                var menu = b.GetComponent<MenuPlayerPoser>();
                if (menu && menu.Limbs?.Length >= 2)
                {
                    left = menu.Limbs[0]?.solver.bone1.transform;
                    right = menu.Limbs[1]?.solver.bone1.transform;
                }
                if (!left)
                    left = b.LeftShoulder?.Original;
                if (!right)
                    right = b.RightShoulder?.Original;
            }
            if (!left || !right)
                return false;
            var up = (b.Neck.position - lower.position).normalized;
            var forward = Vector3.Cross(right.position - left.position, up).normalized;
            if (forward.sqrMagnitude < .5f)
                return false;
            center = (left.position + right.position) * .5f;
            facing = Quaternion.LookRotation(forward, up);
            scale = Mathf.Abs(b.transform.lossyScale.y);
            return true;
        }

        public static void Before(MenuPlayerPoser __instance)
        {
            var v = __instance.GetComponent<ShieldPreview>();
            if (v)
                v.RestoreGun();
        }

        public static void After(MenuPlayerPoser __instance)
        {
            var v = __instance.GetComponent<ShieldPreview>();
            if (!v || !v.body)
                return;
            v.Slot(EquipmentSlot.FirstPrimaryWeapon, __instance.PBones);
            v.Slot(EquipmentSlot.SecondPrimaryWeapon, __instance.PBones);
            if (
                !v.visual
                || !BodyFrame(__instance.PBones, out var center, out var facing, out var scale)
            )
                return;
            // Never carry an initial draw-animation gap into the idle pose.
            // Ignore stale markers from the previous weapon during a model swap.
            if (v.gun)
            {
                var markers = __instance._markers;
                var grip = markers != null && markers.Length > 1 ? markers[1] : null;
                if (grip && grip != v.gunGrip && grip.IsChildOf(v.gun))
                {
                    v.gunGrip = grip;
                    v.gripBound = false;
                }
                if (v.gunGrip && !v.gunGrip.IsChildOf(v.gun))
                {
                    v.gunGrip = null;
                    v.gripBound = false;
                }
            }
            // Use the live shoulder frame for the shield and both hand targets.
            float age = Time.time - v.started;
            float aim = 0;
            if (age < 3f)
            {
                if (v.lookNext || !v.gun)
                {
                    v.neck = __instance.PBones.Neck;
                    v.beforeLook = v.neck.localRotation;
                    float yaw =
                        18f * Mathf.Sin(age * Mathf.PI * 2f / 3f) * Mathf.Sin(age * Mathf.PI / 3f);
                    v.neck.rotation =
                        Quaternion.AngleAxis(yaw, facing * Vector3.up) * v.neck.rotation;
                    v.afterLook = v.neck.localRotation;
                    v.lookApplied = true;
                }
                else
                    aim = Mathf.SmoothStep(0, 1, Mathf.Min(age, 3f - age) / .8f);
            }
            var p = v.animated;
            v.playback.Evaluate(
                p,
                false,
                1f,
                aim > 0f && age < 1.5f,
                aim,
                0f,
                ShieldMotion.For(v.held)
            );
            if (Shields.SupportsPistolSight(v.held)) v.extension = aim;
            v.RenderPose(
                __instance.Limbs,
                center,
                facing,
                scale,
                p,
                false,
                __instance.PBones.Weapon_Root_Anim,
                preserveRightArm: v.gun && !v.gunGrip
            );
        }

        void RenderPose(
            LimbIK[] limbs,
            Vector3 center,
            Quaternion facing,
            float scale,
            ShieldPose p,
            bool shieldOnly,
            Transform weaponSpace,
            bool lockSprintArms = false,
            bool preserveRightArm = false
        )
        {
            var v = this;
            var offset = facing * (p.GroupPlacement * scale);
            var frame = new ShieldPoseFrame(p, center + offset, facing, Quaternion.identity, scale);
            var position = frame.ShieldPosition;
            var rotation = frame.Rotation;
            var leftTarget = frame.Left;
            var basis = frame.LeftBasis;
            bool flashShield = Shields.IsG52(held);
            if (flashShield)
            {
                var hand = preserveRightArm && gunGrip ? gunGrip.position : frame.Right;
                G52Pose.Place(ref position, ref rotation, facing, Mathf.SmoothStep(0f, 1f, extension), hand, scale);
                leftTarget = position + rotation * (G52Pose.Wrist * scale);
                basis = rotation * G52Pose.Grip;
            }
            else if (Shields.IsSmallVant(held) && gun && extension > 0f && !preserveRightArm)
            {
                ShieldSight.PlaceLm(ref position, ref rotation, ref leftTarget, ref basis,
                    facing, Mathf.SmoothStep(0f, 1f, extension), frame.Right, scale,
                    held.TemplateId == "692340510000000000000004");
            }
            v.visual.transform.SetPositionAndRotation(position, rotation);
            if (shieldOnly || limbs == null || limbs.Length < 2 || !limbs[0] || !limbs[1])
                return;
            var l = limbs[0].solver;
            var r = limbs[1].solver;
            if (!l.initiated || !r.initiated)
                return;
            var palm = r.bone3.transform;
            if (!v.gripBound && !preserveRightArm)
            {
                var reference = facing;
                if (v.gun)
                {
                    Transform port = null,
                        weapon = null;
                    foreach (var node in v.gun.GetComponentsInChildren<Transform>(true))
                    {
                        if (node.name == "fireport" && !port)
                            port = node;
                        if (node.name == "weapon" && !weapon)
                            weapon = node;
                    }
                    if (port && weapon)
                    {
                        var direction = -port.up;
                        var up = Vector3.ProjectOnPlane(weapon.forward, direction);
                        if (up.sqrMagnitude > .001f)
                            reference = Quaternion.LookRotation(direction, up);
                    }
                    if (!v.gunGrip)
                    {
                        v.gunFromGrip = Quaternion.Inverse(palm.rotation) * v.gun.rotation;
                        v.gunOffset =
                            Quaternion.Inverse(palm.rotation)
                            * (v.gun.position - palm.position)
                            / scale;
                    }
                }
                var initialGripRotation = v.gunGrip ? v.gunGrip.rotation : palm.rotation;
                v.gripRotation = Quaternion.Inverse(reference) * initialGripRotation;
                v.gripBound = true;
            }
            var wristRot = facing * ShieldMotion.WristDelta(p) * v.gripRotation;
            v.leftShoulder.Apply(l.bone1.transform, offset);
            if (!preserveRightArm)
                v.rightShoulder.Apply(r.bone1.transform, frame.Upper - r.bone1.transform.position);
            var origin = l.bone1.transform.position;
            var normal = Vector3.Cross(frame.LeftElbow - origin, leftTarget - origin);
            Vector3? leftNormal = normal.sqrMagnitude > 0 ? normal : (Vector3?)null;
            SolveArm(limbs[0], leftTarget, null, leftNormal);
            ShieldCarry.PoseFingers(
                limbs[0],
                flashShield ? G52Pose.Hand : p,
                basis,
                Quaternion.identity,
                false,
                ref v.fingerRoot,
                v.fingers
            );
            if (!flashShield) gripPlacement.Apply(limbs[0], p, weaponSpace ? weaponSpace.rotation : facing, scale);
            if (preserveRightArm)
                return;
            SolveArm(
                limbs[1],
                frame.Right,
                v.gun ? wristRot : (Quaternion?)null,
                Vector3.Cross(frame.Elbow - frame.Upper, frame.Right - frame.Upper)
            );
            if (v.gun)
            {
                v.gunPosition = v.gun.localPosition;
                v.gunRotation = v.gun.localRotation;
                v.moved = true;
                if (v.gunGrip)
                {
                    // The observer's native animation can leave the wrist away from the gun.
                    // Align the real grip marker to the solved wrist instead of caching that gap.
                    var alignGrip = palm.rotation * Quaternion.Inverse(v.gunGrip.rotation);
                    v.gun.rotation = alignGrip * v.gun.rotation;
                    v.gun.position += palm.position - v.gunGrip.position;
                }
                else
                {
                    v.gun.SetPositionAndRotation(
                        palm.position + wristRot * (v.gunOffset * scale),
                        wristRot * v.gunFromGrip
                    );
                }
                v.placedPosition = v.gun.localPosition;
                v.placedRotation = v.gun.localRotation;
            }
        }

        static void SolveArm(LimbIK arm, Vector3 position, Quaternion? rotation, Vector3? normal)
        {
            var s = arm.solver;
            var target = s.target;
            var p = s.IKPosition;
            var q = s.IKRotation;
            float w = s.IKPositionWeight,
                r = s.IKRotationWeight;
            var mode = s.bendModifier;
            var weight = s.bendModifierWeight;
            var bend = s.bendNormal;
            try
            {
                s.target = null;
                s.IKPosition = position;
                s.IKPositionWeight = 1;
                s.IKRotationWeight = rotation.HasValue ? 1 : 0;
                if (rotation.HasValue)
                    s.IKRotation = rotation.Value;
                if (normal.HasValue && normal.Value.sqrMagnitude > 1e-10f)
                {
                    s.bendModifier = IKSolverLimb.BendModifier.Custom;
                    s.bendModifierWeight = 0;
                    s.bendNormal = normal.Value.normalized;
                }
                s.Update();
            }
            finally
            {
                s.target = target;
                s.IKPosition = p;
                s.IKPositionWeight = w;
                s.IKRotation = q;
                s.IKRotationWeight = r;
                s.bendModifier = mode;
                s.bendModifierWeight = weight;
                s.bendNormal = bend;
            }
        }

        void Slot(EquipmentSlot slot, PlayerBones bones)
        {
            var item = body.Equipment?.GetSlot(slot)?.ContainedItem;
            if (!Shields.Model(item))
                return;
            var model = body.GetSlotViewByItem(item)?.Model;
            var display = model ? model.GetComponentInChildren<ShieldDisplay>(true) : null;
            if (!display || !display.Visual || display.Visual == visual)
                return;
            display.Visual.SetActive(held?.Id != item.Id);
            if (display.Visual.activeSelf)
                display.PlaceOnBack(bones, body);
        }

        internal void RestoreGun()
        {
            gripPlacement.Restore();
            rightShoulder.Restore();
            leftShoulder.Restore();
            if (lookApplied && neck && Quaternion.Angle(neck.localRotation, afterLook) < .01f)
                neck.localRotation = beforeLook;
            lookApplied = false;
            if (moved && gun)
            {
                if ((gun.localPosition - placedPosition).sqrMagnitude < 1e-12f)
                    gun.localPosition = gunPosition;
                if (Quaternion.Angle(gun.localRotation, placedRotation) < .01f)
                    gun.localRotation = gunRotation;
            }
            moved = false;
        }

        internal void Release()
        {
            RestoreGun();
            draw = extension = holster = 0;
            lastTick = -1;
            playback.Reset();
            sprintWeaponBasis.Reset();
            fingerRoot = null;
            gripBound = false;
            started = -100;
            lookNext = true;
            if (created)
            {
                created.SetActive(false);
                Destroy(created);
            }
            created = visual = null;
            gun = gunGrip = null;
            held = null;
        }

        void OnDestroy() => Release();
    }
}
