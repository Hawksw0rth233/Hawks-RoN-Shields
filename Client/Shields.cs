using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using BepInEx;
using BepInEx.Configuration;
using Comfort.Common;
using EFT;
using EFT.Ballistics;
using EFT.InventoryLogic;
using EFT.InventoryLogic.Operations;
using HarmonyLib;
using RootMotion.FinalIK;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hawks.RonShields
{
    [BepInDependency("com.fika.core", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin("com.hawks.ronshields", "Hawks's Ballistic Shield", "1.0.0")]
    public sealed class Bootstrap : BepInEx.Unity.IL2CPP.BasePlugin
    {
        internal static Bootstrap Instance;
        public override void Load()
        {
            Instance = this;
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<AiShieldCarry>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<GroundShield>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<ShieldImpactMarks>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<ShieldItemPreview>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<RemoteShieldPose>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<ShieldOwnerContacts>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<ShieldPreview>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<ShieldSurface>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<ShieldProtection>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<ShieldDisplay>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<HeldShieldTranslation>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<ShieldCarry>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<WindowCracks>();
            AddComponent<Shields>();
        }
    }

    public sealed class Shields : UnityEngine.MonoBehaviour
    {
        private sealed class HookCreated(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(Item item, GameObject __result) => Created(item, __result);
        }

        private sealed class HookCreatedAsync(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(Item item, ref Il2CppSystem.Threading.Tasks.Task<GameObject> __result) => CreatedAsync(item, ref __result);
        }

        private sealed class HookShieldWorldAction(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Player __instance) => AllowWorldAction(__instance);
        }

        private sealed class HookClientInspect(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(ClientFirearmController __instance, ref bool __result) => CanReload(__instance, ref __result);
        }

        private sealed class HookClientMagazine(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(ClientFirearmController __instance, Magazine __0, ItemAddress __1, Callback __2)
            {
                var carry = ShieldCarry.Current;
                if (!carry || !carry.HasSidearm || !carry.Owner || !carry.Owner.IsYourPlayer
                    || !ShieldCarry.Controls(__instance) || carry.ReplayingMagazineReload)
                    return true;
                return ReloadShieldMagazine(__instance, __0, __1, __2);
            }
        }

        private sealed class HookClientQuick(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(ClientFirearmController __instance, Magazine __0, Callback __1) => QuickReloadShieldMagazine(__instance, __0, __1);
        }

        private sealed class HookWorldInteractionInput(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(GamePlayerOwner __instance, EFT.InputSystem.ECommand __0, ref EFT.InputSystem.InputNode.ETranslateResult __result) => WorldInteractionInput(__instance, __0, ref __result);
        }

        private sealed class HookExcludeShieldFromBotWeapons(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(BotOwner __0, ref Weapon __result) => ExcludeShieldFromBotWeapons(__0, ref __result);
        }

        private sealed class HookAllowRandomIdle(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(MenuPlayerPoser __instance) => ShieldPreview.AllowRandomIdle(__instance);
        }

        private sealed class HookSelect(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Player __instance, ref Item item, Callback<IHandsController> completeCallback, bool scheduled) => Select(__instance, ref item, completeCallback, scheduled);
        }

        private sealed class HookEmptyHands(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Player __instance, Callback<IEmptyHandsController> callback) => EmptyHands(__instance, callback);
        }

        private sealed class HookLeaveEmptyShield(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Player __instance, Weapon __0, Callback<IFirearmHandsController> __1, bool __2) => LeaveEmptyShield(__instance, __0, __1, __2);
        }

        private sealed class HookSelectAiWeapon(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Player __instance, ref Weapon __0, Callback<IFirearmHandsController> __1) => SelectAiWeapon(__instance, ref __0, __1);
        }

        private sealed class HookResolveHands(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(PlayerVisualRepresentation __0, InventoryController __1, ref Item __result) => ShieldPreview.ResolveHands(__0, __1, ref __result);
        }

        private sealed class HookBind(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static void Prefix(EFT.UI.PlayerModelLoader __instance, ref Item __2, out Item __state) => ShieldPreview.Prepare(__instance, ref __2, out __state);
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(EFT.UI.PlayerModelLoader __instance, Item __state) => ShieldPreview.Bind(__instance, __state, __instance._weaponPrefab);
        }

        private sealed class HookAfter(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static void Prefix(MenuPlayerPoser __instance) => ShieldPreview.Before(__instance);
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(MenuPlayerPoser __instance) => ShieldPreview.After(__instance);
        }

        private sealed class HookAllowProne(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Player __instance) => AllowProne(__instance);
        }

        private sealed class HookCanProne(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(MovementContext __instance, ref bool __result) => CanProne(__instance, ref __result);
        }

        private sealed class HookSprintChanged(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(Physical __instance) => SprintChanged(__instance);
        }

        private sealed class HookAfterStamina(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static void Prefix(Stamina __instance, out float __state) => BeforeStamina(__instance, out __state);
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(Stamina __instance, float __0, float __state) => AfterStamina(__instance, __0, __state);
        }

        private sealed class HookAfterWeaponMotion(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static void Prefix(EFT.Animations.ProceduralWeaponAnimation __instance, out WeaponMotionSample __state) => BeforeWeaponMotion(__instance, out __state);
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(WeaponMotionSample __state) => AfterWeaponMotion(__state);
        }

        private sealed class HookSkipNativeShieldReloadAnimation(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(FirearmsAnimator __instance) => SkipNativeShieldReloadAnimation(__instance);
        }

        private sealed class HookSkipShieldTacticalReload(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(EFT.Animations.ProceduralWeaponAnimation __instance) => SkipShieldTacticalReload(__instance);
        }

        private sealed class HookResetShieldBodyReload(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(Player.FirearmController.ReloadExternalMagOperation __instance) => ResetShieldBodyReload(__instance);
        }

        private sealed class HookCanReload(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Player.FirearmController __instance, ref bool __result) => CanReload(__instance, ref __result);
        }

        private sealed class HookDropEmpty(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Player.EmptyHandsController __instance, float __0, Il2CppSystem.Action __1, bool __2, Item __3) => DropEmpty(__instance, __0, __1, __2, __3);
        }

        private sealed class HookEmptyInspect(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Player.EmptyHandsController __instance) => EmptyInspect(__instance);
        }

        private sealed class HookFinishDrop(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(Player.FirearmController __instance) => FinishDrop(__instance);
        }

        private sealed class HookTrigger(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Player.FirearmController __instance, bool pressed) => Trigger(__instance, pressed);
        }

        private sealed class HookUseShieldFireport(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static void Prefix(Player.FirearmController __instance, ref Vector3 position, out Vector3? __state) => RememberShieldFireport(__instance, ref position, out __state);
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(ref Vector3 position, Vector3? __state) => UseShieldFireport(ref position, __state);
        }

        private sealed class HookFired(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(Player.FirearmController __instance, Weapon weapon) => Fired(__instance, weapon);
        }

        private sealed class HookCanStartShieldReload(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Player.FirearmController __instance, ref bool __result) => CanStartShieldReload(__instance, ref __result);
        }

        private sealed class HookReloadShieldMagazine(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Player.FirearmController __instance, Magazine __0, ItemAddress __1, Callback __2) => ReloadShieldMagazine(__instance, __0, __1, __2);
        }

        private sealed class HookQuickReloadShieldMagazine(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Player.FirearmController __instance, Magazine __0, Callback __1) => QuickReloadShieldMagazine(__instance, __0, __1);
        }

        private sealed class HookReload(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Player.FirearmController __instance, Callback callback) => Reload(__instance, callback);
        }

        private sealed class HookCanMove(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Player.FirearmController __instance, IInventoryOperation __0, ref bool __result) => CanMove(__instance, __0, ref __result);
        }

        private sealed class HookMove(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Player.FirearmController __instance, IInventoryOperation __0, Callback __1) => Move(__instance, __0, __1);
        }

        private sealed class HookMenuReload(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Weapon __0) => MenuReload(__0);
        }

        private sealed class HookBlockShieldMagazineUnloadMenu(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(ItemContext __0, ref Il2CppSystem.Threading.Tasks.Task __result) => BlockShieldMagazineUnloadMenu(__0, ref __result);
        }

        private sealed class HookBlockShieldMagazineUnload(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Magazine __0, ref Il2CppSystem.Threading.Tasks.Task<IResult> __result) => BlockShieldMagazineUnload(__0, ref __result);
        }

        private sealed class HookMenuLoad(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Weapon __0, ref Il2CppSystem.Threading.Tasks.Task __result) => MenuLoad(__0, ref __result);
        }

        private sealed class HookAim(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Player.FirearmController __instance, bool value) => Aim(__instance, value);
        }

        private sealed class HookToggleAim(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Player.FirearmController __instance) => ToggleAim(__instance);
        }

        private sealed class HookThirdPerson(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static void Prefix(Player __instance) => BeforeVisuals(__instance);
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(Player __instance)
            {
                // Queue one complete pose after native first-person animation.
                if (__instance.IsYourPlayer && __instance.FirstPersonPointOfView)
                {
                    QueueLocalArms(__instance);
                    return;
                }
                ThirdPerson(__instance, __instance._limbs, __instance._markers);
            }
        }

        public Shields(System.IntPtr pointer) : base(pointer) { }

        internal BepInEx.Configuration.ConfigFile Config => Bootstrap.Instance.Config;
        private BepInEx.Logging.ManualLogSource Logger => Bootstrap.Instance.Log;
        internal static GameObject Patrol,
            Hrt,
            VantLMC,
            VantLMO,
            VantVM, G52;

        internal static bool IsG52(Item item) => item != null && item.TemplateId == "692340510000000000000006";

        internal static bool IsSmallVant(Item item) => item != null &&
            (item.TemplateId == "692340510000000000000003" || item.TemplateId == "692340510000000000000004");

        internal static bool SupportsPistolSight(Item item) => IsG52(item) || IsSmallVant(item);

        internal static bool IsVant(Item item) =>
            item != null
            && (
                item.TemplateId == "692340510000000000000003"
                || item.TemplateId == "692340510000000000000004"
                || item.TemplateId == "692340510000000000000005"
            );

        internal static GameObject Model(Item i)
        {
            if (i == null)
                return null;
            if (i.TemplateId == "692340510000000000000001")
                return Patrol;
            if (IsG52(i)) return G52;
            if (i.TemplateId == "692340510000000000000002")
                return Hrt;
            if (i.TemplateId == "692340510000000000000003")
                return VantLMC;
            if (i.TemplateId == "692340510000000000000004")
                return VantLMO;
            if (i.TemplateId == "692340510000000000000005")
                return VantVM;
            return null;
        }

        AssetBundle viewportBank;
        Material cleanGlass;

        void LoadViewport()
        {
            viewportBank = AssetBundle.LoadFromFile(
                Path.Combine(Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location), "hawks.ron.viewport.bundle")
            );
            var shader = viewportBank ? viewportBank.LoadAsset("ClearViewport", Il2CppInterop.Runtime.Il2CppType.Of<Shader>())?.TryCast<Shader>() : null;
            if (!shader || !shader.isSupported)
                throw new InvalidDataException("Shield viewport shader unavailable");
            cleanGlass = new Material(shader) { name = "RoN clean sight glass" };
            foreach (var model in new[] { Patrol, Hrt, VantVM, G52 })
                foreach (var part in model.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!ShieldProtection.IsViewport(part))
                        continue;
                    var pane = part.GetComponent<MeshRenderer>();
                    pane.sharedMaterial = cleanGlass;
                    pane.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    pane.receiveShadows = false;
                }
        }

        void OnDestroy()
        {
            if (cleanGlass)
                Destroy(cleanGlass);
            if (viewportBank)
                viewportBank.Unload(false);
        }

        void Start()
        {
            var installed = BepInEx.Unity.IL2CPP.IL2CPPChainloader.Instance.Plugins;
            if (installed.TryGetValue("com.fika.core", out var fika)
                && fika.Metadata.Version.Major >= 3
                && !installed.ContainsKey("team.aminus.ballisticshieldsfika"))
            {
                try
                {
                    var path = Path.Combine(Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location), "Hawks.Shields.Fika.module");
                    var adapter = Assembly.LoadFrom(path).GetType("Hawks.Shields.Fika.ShieldSync", true);
                    var adapterType = adapter;
                    if (!typeof(UnityEngine.MonoBehaviour).IsAssignableFrom(adapterType) || adapterType.GetConstructor(new[] { typeof(System.IntPtr) }) == null)
                        throw new System.NotSupportedException("Fika adapter requires a 5.0 IL2CPP component.");
                    Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp(adapterType);
                    gameObject.AddComponent(Il2CppInterop.Runtime.Il2CppType.From(adapterType));
                }
                catch (Exception error)
                {
                    Logger.LogWarning("Shields: Fika adapter unavailable. " + error);
                }
            }
            AssCompatibility.Install(Config);
            if (
                BepInEx.Unity.IL2CPP.IL2CPPChainloader.Instance.Plugins.TryGetValue(
                    "com.tyfon.uifixes",
                    out var uiFixes
                ) && uiFixes.Instance != null
            )
                ShieldItemPreview.InstallQuickRepair(uiFixes.Instance.GetType().Assembly);

            Logger.LogInfo("Ballistic Shields loaded.");
        }

        void Awake()
        {
            ShieldSettings.Bind(Config);
            var bank = AssetBundle.LoadFromFile(
                Path.Combine(Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location), "hawks.ron.shields.bundle")
            );
            if (!bank)
                throw new InvalidDataException("Missing shield bundle");
            Patrol = bank.LoadAsset("Patrol", Il2CppInterop.Runtime.Il2CppType.Of<GameObject>())?.TryCast<GameObject>();
            Hrt = bank.LoadAsset("HRT", Il2CppInterop.Runtime.Il2CppType.Of<GameObject>())?.TryCast<GameObject>();
            if (!Patrol || !Hrt)
                throw new InvalidDataException("Missing shield prefabs");
            var vant = AssetBundle.LoadFromFile(
                Path.Combine(Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location), "hawks.ron.vant.bundle")
            );
            if (!vant)
                throw new InvalidDataException("Missing Vant shield bundle");
            VantLMC = vant.LoadAsset("VantLMC", Il2CppInterop.Runtime.Il2CppType.Of<GameObject>())?.TryCast<GameObject>();
            VantLMO = vant.LoadAsset("VantLMO", Il2CppInterop.Runtime.Il2CppType.Of<GameObject>())?.TryCast<GameObject>();
            VantVM = vant.LoadAsset("VantVM", Il2CppInterop.Runtime.Il2CppType.Of<GameObject>())?.TryCast<GameObject>();
            if (!VantLMC || !VantLMO || !VantVM)
                throw new InvalidDataException("Incomplete Vant shield bundle");
            var flashBank = AssetBundle.LoadFromFile(Path.Combine(
                Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location), "hawks.ron.g52.bundle"));
            G52 = flashBank?.LoadAsset("G52", Il2CppInterop.Runtime.Il2CppType.Of<GameObject>())?.TryCast<GameObject>();
            if (!G52) throw new InvalidDataException("Missing G52 prefab");
            G52Flash.Load(flashBank);
            LoadViewport();
            G52.transform.Find("FlashLens").GetComponent<MeshRenderer>().sharedMaterial = cleanGlass;
            foreach (
                var m in typeof(ObjectsFactory)
                    .GetMethods(
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
                    )
                    .Where(x =>
                        new[]
                        {
                            "CreateItem",
                            "CreateItemAsync",
                            "CreateCleanLootPrefab",
                            "CreateCleanLootPrefabAsync",
                            "CreateLootPrefab",
                        }.Contains(x.Name)
                        // The short overload forwards to the four-argument factory in 5.0.
                        && !(x.Name == "CreateItem" && x.GetParameters().Length == 2)
                        && x.GetParameters()
                            .Any(y => y.ParameterType == typeof(Item) && y.Name == "item")
                    )
            )
            {
                var hook =
                    m.ReturnType == typeof(GameObject) ? nameof(Created)
                    : m.ReturnType == typeof(Il2CppSystem.Threading.Tasks.Task<GameObject>) ? nameof(CreatedAsync)
                    : null;
                if (hook == nameof(Created)) new HookCreated(m).Enable();
                else if (hook == nameof(CreatedAsync)) new HookCreatedAsync(m).Enable();
            }
            ShieldItemPreview.Install();

            ShieldMelee.Install();
            ShieldImpactAudio.Install();
            ShieldImpactMarks.Install();
            ShieldStats.Install();

            new HookWorldInteractionInput(AccessTools.Method(typeof(GamePlayerOwner), "TranslateCommand")).Enable();
            new HookShieldWorldAction(AccessTools.Method(typeof(Player), "InteractionRaycast")).Enable();
            new HookShieldWorldAction(AccessTools.Method(typeof(Player), "ExternalInteraction")).Enable();
            ShieldOwnerContacts.Install();
            var followerCombat = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic && a.GetName().Name.Contains("BigBrain", StringComparison.OrdinalIgnoreCase))
                .Select(a => a.GetType("pitTeam.BigBrain.FollowerCombatCommon", false))
                .FirstOrDefault(t => t != null);
            if (followerCombat != null)
            {
                foreach (var name in new[] { "GetFirstPrimaryWeapon", "GetSecondPrimaryWeapon" })
                {
                    var method = AccessTools.Method(
                        followerCombat,
                        name,
                        new[] { typeof(BotOwner) }
                    );
                    if (method != null)
                        new HookExcludeShieldFromBotWeapons(method).Enable();
                }
            }
            GroundShield.Install();
            ShieldCondition.Install();
            new HookAllowRandomIdle(AccessTools.Method(typeof(MenuPlayerPoser), "OnRandomizeAnimation")).Enable();
            new HookSelect(AccessTools.Method(typeof(Player), "TryProceed", new[] { typeof(Item), typeof(Callback<IHandsController>), typeof(bool) })).Enable();
            new HookEmptyHands(AccessTools.Method(typeof(Player), "SetEmptyHands", new[] { typeof(Callback<IEmptyHandsController>) })).Enable();
            new HookLeaveEmptyShield(AccessTools.Method(typeof(Player), "Proceed", new[] { typeof(Weapon), typeof(Callback<IFirearmHandsController>), typeof(bool), })).Enable();
            new HookSelectAiWeapon(AccessTools.Method(typeof(Player), "Proceed", new[] { typeof(Weapon), typeof(Callback<IFirearmHandsController>), typeof(bool), })).Enable();
            new HookResolveHands(AccessTools.Method(typeof(EFT.UI.PlayerModelLoader), "GetItemInHands")).Enable();
            new HookBind(AccessTools.Method(typeof(EFT.UI.PlayerModelLoader), "CreateWeapon")).Enable();
            new HookAfter(AccessTools.Method(typeof(MenuPlayerPoser), "LateUpdate")).Enable();
            new HookAllowProne(AccessTools.Method(typeof(Player), "ToggleProne")).Enable();
            new HookCanProne(AccessTools.PropertyGetter(typeof(MovementContext), "CanProne")).Enable();
            new HookSprintChanged(AccessTools.Method(typeof(Physical), "Sprint")).Enable();
            new HookAfterStamina(AccessTools.Method(typeof(Stamina), "Process")).Enable();
            foreach (var name in new[] { "ApplyComplexRotation", "ApplySimpleRotation" })
                new HookAfterWeaponMotion(AccessTools.Method(typeof(EFT.Animations.ProceduralWeaponAnimation), name)).Enable();
            new HookSkipNativeShieldReloadAnimation(AccessTools.Method(typeof(FirearmsAnimator), "Reload", new[] { typeof(int), typeof(int), typeof(bool) })).Enable();
            new HookSkipShieldTacticalReload(AccessTools.Method(typeof(EFT.Animations.ProceduralWeaponAnimation), "UpdateTacticalReload")).Enable();
            new HookResetShieldBodyReload(AccessTools.Method(typeof(Player.FirearmController.ReloadExternalMagOperation), "Start", new[] { typeof(Player.FirearmController.ReloadExternalMagResult), typeof(Callback), })).Enable();
            new HookClientMagazine(AccessTools.DeclaredMethod(typeof(ClientFirearmController), "ReloadMag",
                new[] { typeof(Magazine), typeof(ItemAddress), typeof(Callback) })).Enable();
            new HookClientQuick(AccessTools.Method(typeof(ClientFirearmController), "QuickReloadMag", new[] { typeof(Magazine), typeof(Callback) })).Enable();
            new HookClientInspect(AccessTools.Method(typeof(ClientFirearmController), "CheckChamber")).Enable();
            new HookClientInspect(AccessTools.Method(typeof(ClientFirearmController), "CheckFireMode")).Enable();
            var gun = typeof(Player.FirearmController);
            foreach (
                var name in new[] { "CheckAmmo", "CheckChamber", "CheckFireMode", "ExamineWeapon" }
            )
                new HookCanReload(AccessTools.Method(gun, name)).Enable();
            new HookDropEmpty(AccessTools.Method(typeof(Player.EmptyHandsController), "Drop")).Enable();
            new HookEmptyInspect(AccessTools.Method(typeof(Player.EmptyHandsController), "ExamineWeapon")).Enable();
            new HookFinishDrop(AccessTools.Method(gun, "Drop")).Enable();
            new HookTrigger(AccessTools.Method(gun, "SetTriggerPressed", new[] { typeof(bool) })).Enable();
            // Shot passes the adjusted position to both EFT and Fika's outgoing shot packet.
            new HookUseShieldFireport(AccessTools.Method(gun, "AdjustShotVectors")).Enable();
            new HookFired(AccessTools.Method(gun, "Shot")).Enable();
            new HookCanStartShieldReload(AccessTools.Method(gun, "CanStartReload")).Enable();
            new HookReloadShieldMagazine(AccessTools.Method(gun, "ReloadMag", new[] { typeof(Magazine), typeof(ItemAddress), typeof(Callback) })).Enable();
            new HookQuickReloadShieldMagazine(AccessTools.Method(gun, "QuickReloadMag", new[] { typeof(Magazine), typeof(Callback) })).Enable();
            foreach (
                var method in new[]
                {
                    "ReloadWithAmmo",
                    "ReloadBarrels",
                    "ReloadCylinderMagazine",
                    "ReloadGrenadeLauncher",
                }
            )
                new HookReload(AccessTools.Method(gun, method)).Enable();
            new HookCanMove(AccessTools.Method(gun, "CanExecute")).Enable();
            new HookMove(AccessTools.Method(gun, "Execute")).Enable();
            var ui = typeof(EFT.UI.ItemUiContext);
            new HookMenuReload(AccessTools.Method(ui, "ReloadWeapon")).Enable();
            new HookBlockShieldMagazineUnloadMenu(AccessTools.Method(ui, "UnloadAmmo", new[] { typeof(ItemContext) })).Enable();
            new HookBlockShieldMagazineUnload(AccessTools.Method(typeof(InventoryController), "UnloadMagazine", new[] { typeof(Magazine), typeof(bool) })).Enable();
            foreach (var method in new[] { "LoadWeapon", "UnloadWeapon" })
                new HookMenuLoad(AccessTools.Method(ui, method)).Enable();
            new HookAim(AccessTools.Method(gun, "SetAim", new[] { typeof(bool) })).Enable();
            new HookToggleAim(AccessTools.Method(gun, "ToggleAim")).Enable();
            new HookThirdPerson(AccessTools.Method(typeof(Player), "VisualPass")).Enable();
        }

        struct WeaponMotionSample
        {
            internal ShieldCarry Carry;
            internal Transform Root;
            internal Vector3 Position;
            internal Quaternion Rotation;
        }

        static void BeforeWeaponMotion(
            EFT.Animations.ProceduralWeaponAnimation __instance,
            out WeaponMotionSample __state
        )
        {
            __state = default;
            var c = ShieldCarry.Current;
            if (!c || !c.Active || !c.HasSidearm || !SameNative(c.Owner.ProceduralWeaponAnimation, __instance))
                return;
            var root = __instance.HandsContainer?.WeaponRootAnim;
            if (root)
                __state = new WeaponMotionSample
                {
                    Carry = c,
                    Root = root,
                    Position = root.position,
                    Rotation = root.rotation,
                };
        }

        static void AfterWeaponMotion(WeaponMotionSample __state)
        {
            if (__state.Carry && __state.Root)
                __state.Carry.CaptureWeaponMotion(__state.Position, __state.Rotation, __state.Root);
        }

        static bool WorldActionsAllowed(bool native, Player player) =>
            native && (!ShieldCarry.Current || !ShieldCarry.Current.HeldBy(player));

        static bool AllowWorldAction(Player player)
        {
            if (WorldActionsAllowed(true, player))
                return true;

            bool notify = player.InteractableObject || player.InteractablePlayer
                || player.InteractableObjectIsProxy || player._nextCastHasForceEvent;
            if (player._cachedInteractable)
            {
                player._cachedInteractable = null;
                player._cachedInteractableHit = default;
                player._cachedInteractableFrame = -1;
            }
            if (notify)
            {
                player.InteractableObject = null;
                player.InteractableObjectIsProxy = false;
                player.InteractablePlayer = null;
                player._nextCastHasForceEvent = false;
                player.PossibleInteractionsChangedField?.Invoke();
            }
            return false;
        }

        static bool WorldInteractionInput(
            GamePlayerOwner __instance,
            EFT.InputSystem.ECommand __0,
            ref EFT.InputSystem.InputNode.ETranslateResult __result
        )
        {
            // A repeated primary-slot command, as used by underbarrel launchers.
            if (__0 == EFT.InputSystem.ECommand.SelectFirstPrimaryWeapon ||
                __0 == EFT.InputSystem.ECommand.SelectSecondPrimaryWeapon)
            {
                var carry = ShieldCarry.Current;
                var slot = __0 == EFT.InputSystem.ECommand.SelectFirstPrimaryWeapon
                    ? EquipmentSlot.FirstPrimaryWeapon : EquipmentSlot.SecondPrimaryWeapon;
                if (!carry || !carry.TryToggleLamp(__instance.Player, slot)) return true;
                __result = EFT.InputSystem.InputNode.ETranslateResult.BlockAll;
                return false;
            }
            if (
                __0 != EFT.InputSystem.ECommand.BeginInteracting
                && __0 != EFT.InputSystem.ECommand.BeginSpecialInteracting
            )
                return true;
            if (WorldActionsAllowed(true, __instance.Player))
                return true;
            __result = EFT.InputSystem.InputNode.ETranslateResult.BlockAll;
            return false;
        }

        static bool AllowProne(Player __instance) =>
            !ShieldCarry.Current
            || !ShieldCarry.Current.HeldBy(__instance)
            || __instance.IsInPronePose;

        static void CanProne(MovementContext __instance, ref bool __result)
        {
            var held = ShieldCarry.Current;
            if (
                held
                && held.HasShield
                && held.Owner.MovementContext == __instance
                && !held.Owner.IsInPronePose
            )
                __result = false;
        }

        static void SprintChanged(Physical __instance)
        {
            var carry = ShieldCarry.Current;
            if (carry && Shields.SameNative(carry.Owner.Physical, __instance) && __instance.Sprinting)
                carry.CancelForSprint();
        }

        static void BeforeStamina(Stamina __instance, out float __state)
        {
            var held = ShieldCarry.Current;
            __state =
                held && held.Active && Shields.SameNative(held.Owner.Physical.HandsStamina, __instance)
                    ? __instance.Current
                    : float.NaN;
        }

        static void AfterStamina(Stamina __instance, float __0, float __state)
        {
            if (float.IsNaN(__state) || __0 <= 0)
                return;
            if (__instance.Current <= .001f || __state <= .001f)
                ShieldCarry.Current?.NoteDepletion();
            float capacity = (float)__instance.TotalCapacity;
            if (ShieldCarry.Current && ShieldCarry.Current.InAim)
            {
                var gun = (Player.FirearmController)ShieldCarry.Current.Owner.HandsController;
                float aimed = Mathf.Max(
                    0,
                    __state - capacity * ShieldCarry.AimCost(gun.TotalErgonomics) * __0
                );
                __instance.Current = Mathf.Min(__instance.Current, aimed);
                if (__instance.Current <= .001f)
                    ShieldCarry.Current.NoteDepletion();
                return;
            }
            float gain = Mathf.Max((__instance.Current - __state) * .5f, capacity * .005f * __0);
            __instance.Current = Mathf.Clamp(__state + gain, 0, capacity);
        }

        internal static bool SameNative(object a, object b) =>
            ReferenceEquals(a, b) || a is Il2CppInterop.Runtime.InteropTypes.IIl2CppObjectBase left && b is Il2CppInterop.Runtime.InteropTypes.IIl2CppObjectBase right && left.Pointer == right.Pointer;

        static void Created(Item item, GameObject __result) => Configure(item, __result);

        static void CreatedAsync(Item item, ref Il2CppSystem.Threading.Tasks.Task<GameObject> __result)
        {
            // Pooled ordinary weapons can acquire a visual from a previous shield.
            __result = ShieldItemPreview.Bridge(Finish(__result, item));
        }

        static async Task<GameObject> Finish(Il2CppSystem.Threading.Tasks.Task<GameObject> result, Item item)
        {
            var go = await result;
            Configure(item, go);
            return go;
        }

        static void Configure(Item item, GameObject go)
        {
            if (!go)
                return;
            var model = Model(item);
            var display = go.GetComponent<ShieldDisplay>();
            if (model)
                (display ? display : go.AddComponent<ShieldDisplay>()).Bind(model, item);
            else if (display)
                display.Clear();
        }

        static bool SkipNativeShieldReloadAnimation(FirearmsAnimator __instance)
        {
            var carry = ShieldCarry.Current;
            return !carry || !carry.OwnsReloadAnimator(__instance);
        }

        static bool SkipShieldTacticalReload(EFT.Animations.ProceduralWeaponAnimation __instance)
        {
            var carry = ShieldCarry.Current;
            return !carry
                || !carry.NativeShieldExchange
                || !Shields.SameNative(carry.Owner.ProceduralWeaponAnimation, __instance);
        }

        static void ResetShieldBodyReload(
            Player.FirearmController.ReloadExternalMagOperation __instance
        )
        {
            var carry = ShieldCarry.Current;
            if (!carry || !carry.NativeShieldExchange || !ShieldCarry.Controls(__instance.Controller))
                return;
            // An inlined animator trigger may bypass the Reload prefix. Clear
            // only this pistol's visual triggers before animator evaluation.
            var animator = __instance.Controller.FirearmsAnimator;
            if (animator != null && carry.OwnsReloadAnimator(animator))
                animator.ResetReload();
            carry.Owner.BodyAnimatorCommon.SetFloat(PlayerAnimator.RELOAD_FLOAT_PARAM_HASH, 0f);
        }

        static bool Trigger(Player.FirearmController __instance, bool pressed) =>
            !ShieldCarry.Controls(__instance) || ShieldCarry.Current.Trigger(__instance, pressed);

        static void RememberShieldFireport(
            Player.FirearmController __instance, ref Vector3 position, out Vector3? __state)
        {
            __state = ShieldCarry.FiresRaisedSidearm(__instance) ? position : (Vector3?)null;
        }

        static void UseShieldFireport(ref Vector3 position, Vector3? __state)
        {
            if (__state.HasValue)
                position = __state.Value;
        }

        static void Fired(Player.FirearmController __instance, Weapon weapon)
        {
            if (ShieldCarry.Controls(__instance))
                ShieldCarry.Current.RecordShot(weapon);
        }

        static bool EmptyInspect(Player.EmptyHandsController __instance) =>
            !ShieldCarry.Current || !ShieldCarry.Current.OwnsHands(__instance);

        static void FinishDrop(Player.FirearmController __instance)
        {
            if (ShieldCarry.FullyLowered == __instance)
            {
                ShieldCarry.FullyLowered = null;
                if (__instance.IsInRemoveOperation())
                    __instance.FastForwardCurrentState();
            }
        }

        static bool CanReload(Player.FirearmController __instance, ref bool __result)
        {
            if (!ShieldCarry.Controls(__instance))
                return true;
            __result = false;
            return false;
        }

        static bool CanStartShieldReload(Player.FirearmController __instance, ref bool __result)
        {
            if (!ShieldCarry.Controls(__instance) || ShieldCarry.Current.CanReloadMagazine)
                return true;
            __result = false;
            return false;
        }

        static bool ReloadShieldMagazine(
            Player.FirearmController __instance,
            Magazine __0,
            ItemAddress __1,
            Callback __2
        ) =>
            ScheduleShieldReload(__instance, __0, __2, false, done =>
                __instance.ReloadMag(__0, __1, done)
            );

        static bool QuickReloadShieldMagazine(
            Player.FirearmController __instance,
            Magazine __0,
            Callback __1
        ) =>
            ScheduleShieldReload(__instance, __0, __1, true, done =>
                __instance.QuickReloadMag(__0, done)
            );

        static bool ScheduleShieldReload(
            Player.FirearmController gun,
            Magazine magazine,
            Callback callback,
            bool quick,
            Action<Callback> replay
        )
        {
            if (!ShieldCarry.Controls(gun) || ShieldCarry.Current.ReplayingMagazineReload)
                return true;
            if (magazine != null && ShieldCarry.Current.TryMagazineReload(replay, callback, magazine, quick))
                return false;
            callback?.Fail("Shield reload is only available for detachable-magazine pistols.");
            return false;
        }

        static bool Reload(Player.FirearmController __instance, Callback callback)
        {
            if (!ShieldCarry.Controls(__instance))
                return true;
            callback?.Invoke(
                new Result<IHandsController>(null, "Stow shield and weapon before reloading")
            );
            return false;
        }

        static bool ChangesFeed(Item item, ItemAddress from, ItemAddress to)
        {
            if (!(item?.TryCast<Magazine>() is Magazine) && !(item?.TryCast<Ammo>() is Ammo))
                return false;
            return InsideSidearm(from) || InsideSidearm(to) || InsideSidearm(item.Parent);
        }

        static bool InsideSidearm(ItemAddress address)
        {
            var visited = new HashSet<Item>();
            for (
                var parent = address?.Container?.ParentItem;
                parent != null && visited.Add(parent);
                parent = parent.Parent?.Container?.ParentItem
            )
                if (parent?.TryCast<Weapon>() is Weapon w && ShieldCarry.Using(w))
                    return true;
            return false;
        }

        static bool BlockMove(Player.FirearmController controller, IInventoryOperation op)
        {
            if (!ShieldCarry.Controls(controller))
                return false;
            if (op is LoadMagOperation load)
                op = load.InternalOperation;
            else if (op is UnloadMagOperation unload)
                op = unload.InternalOperation;
            return (op is IOneItemOperation one && ChangesFeed(one.Item1, one.From1, one.To1))
                || (op is ITwoItemOperation two && ChangesFeed(two.Item2, two.From2, two.To2));
        }

        static bool CanMove(
            Player.FirearmController __instance,
            IInventoryOperation __0,
            ref bool __result
        )
        {
            if (!BlockMove(__instance, __0))
                return true;
            __result = false;
            return false;
        }

        static bool Move(Player.FirearmController __instance, IInventoryOperation __0, Callback __1)
        {
            if (!BlockMove(__instance, __0))
                return true;
            __1?.Invoke(
                new Result<IHandsController>(null, "Stow shield and weapon before reloading")
            );
            return false;
        }

        const string ShieldAmmoUnloadMessage =
            "Stow the shield or remove the magazine before unloading its ammunition.";

        static bool BlockShieldMagazineUnloadMenu(ItemContext __0, ref Il2CppSystem.Threading.Tasks.Task __result)
        {
            var item = __0?.Item;
            var magazine = item?.TryCast<Magazine>() ?? (item?.TryCast<Weapon>())?.GetCurrentMagazine();
            if (!ShieldCarry.UsingMagazine(magazine))
                return true;
            EFT.Communications.NotificationManager.DisplayWarningNotification(
                ShieldAmmoUnloadMessage
            );
            __result = Il2CppSystem.Threading.Tasks.Task.CompletedTask;
            return false;
        }

        static bool BlockShieldMagazineUnload(Magazine __0, ref Il2CppSystem.Threading.Tasks.Task<IResult> __result)
        {
            if (!ShieldCarry.UsingMagazine(__0))
                return true;
            __result = Il2CppSystem.Threading.Tasks.Task.FromResult<IResult>(new FailedResult(ShieldAmmoUnloadMessage, 0));
            return false;
        }

        static bool MenuReload(Weapon __0) => !ShieldCarry.Using(__0);

        static bool MenuLoad(Weapon __0, ref Il2CppSystem.Threading.Tasks.Task __result)
        {
            if (!ShieldCarry.Using(__0))
                return true;
            __result = Il2CppSystem.Threading.Tasks.Task.CompletedTask;
            return false;
        }

        static bool Aim(Player.FirearmController __instance, bool value)
        {
            if (!ShieldCarry.Controls(__instance))
                return true;
            if (SupportsPistolSight(ShieldCarry.Current.Selected)) return true;
            ShieldCarry.Current.SetShieldAim(value);
            return false;
        }

        static bool ToggleAim(Player.FirearmController __instance)
        {
            if (!ShieldCarry.Controls(__instance))
                return true;
            if (SupportsPistolSight(ShieldCarry.Current.Selected)) return true;
            ShieldCarry.Current.SetShieldAim(!ShieldCarry.Current.Aiming);
            return false;
        }

        static bool DropEmpty(
            Player.EmptyHandsController __instance,
            float __0,
            Il2CppSystem.Action __1,
            bool __2,
            Item __3
        )
        {
            var carry = ShieldCarry.Current;
            if (!carry || carry.HasSidearm || !carry.OwnsHands(__instance))
                return true;
            carry.BeginStow(() => __instance.Drop(__0, __1, __2, __3), () => { });
            return false;
        }

        static bool LeaveEmptyShield(
            Player __instance,
            Weapon __0,
            Callback<IFirearmHandsController> __1,
            bool __2
        )
        {
            var carry = ShieldCarry.Current;
            if (!carry || !carry.HeldBy(__instance) || carry.HasSidearm)
                return true;
            carry.BeginStow(
                () => __instance.Proceed(__0, __1, __2),
                () =>
                    __1?.Invoke(
                        new Result<IFirearmHandsController>(null, "Shield switch interrupted")
                    )
            );
            return false;
        }

        static bool EmptyHands(Player __instance, Callback<IEmptyHandsController> callback)
        {
            var carry = ShieldCarry.Current;
            if (!__instance.IsYourPlayer || !carry || !carry.HasShield)
                return true;
            carry.BeginStow(
                () => __instance.SetEmptyHands(callback),
                () =>
                    callback?.Invoke(
                        new Result<IEmptyHandsController>(null, "Shield switch interrupted")
                    )
            );
            return false;
        }

        static void ExcludeShieldFromBotWeapons(BotOwner __0, ref Weapon __result)
        {
            var player = __0?.GetPlayer;
            if (!player || ShieldLink.IsReplica(player) || AiShieldCarry.FindShield(player) == null)
                return;
            AiShieldCarry.For(player);
            if (Model(__result))
                __result = null;
        }

        static bool SelectAiWeapon(
            Player __instance,
            ref Weapon __0,
            Callback<IFirearmHandsController> __1
        )
        {
            if (!__instance.IsAI || ShieldLink.IsReplica(__instance) || AiShieldCarry.FindShield(__instance) == null)
                return true;
            var carry = AiShieldCarry.For(__instance);
            if (carry.Switching)
                return true;
            var preferred = AiShieldCarry.PreferredWeapon(__instance);
            if (preferred == null)
            {
                carry.UseEmptyHands();
                __1?.Invoke(
                    new Result<IFirearmHandsController>(null, "Shield-only defensive stance")
                );
                return false;
            }
            __0 = preferred;
            if (__instance.HandsController?.TryCast<Player.FirearmController>() is Player.FirearmController gun && Shields.SameNative(gun.Item, preferred))
            {
                __1?.Invoke(new Result<IFirearmHandsController>(gun));
                return false;
            }
            return true;
        }

        static bool Select(
            Player __instance,
            ref Item item,
            Callback<IHandsController> completeCallback,
            bool scheduled
        )
        {
            if (!__instance.IsYourPlayer)
            {
                if (
                    !__instance.IsAI || ShieldLink.IsReplica(__instance)
                    || AiShieldCarry.FindShield(__instance) == null
                    || !(item?.TryCast<Weapon>() is Weapon)
                )
                    return true;
                var ai = AiShieldCarry.For(__instance);
                if (ai.Switching)
                    return true;
                var preferred = AiShieldCarry.PreferredWeapon(__instance);
                if (preferred == null)
                {
                    ai.UseEmptyHands(completeCallback);
                    return false;
                }
                if (
                    __instance.HandsController?.TryCast<Player.FirearmController>() is Player.FirearmController gun
                    && Shields.SameNative(gun.Item, preferred)
                )
                {
                    completeCallback?.Invoke(new Result<IHandsController>(gun));
                    return false;
                }
                item = preferred;
                return true;
            }
            var carry = __instance.GetComponent<ShieldCarry>();
            if (carry && carry.HasShield)
            {
                if (Shields.SameNative(carry.Selected, item))
                {
                    completeCallback?.Invoke(
                        new Result<IHandsController>(__instance.HandsController)
                    );
                    return false;
                }
                var next = item;
                bool keepGun = next != null && Shields.SameNative(__instance.HandsController?.Item, next);
                carry.BeginStow(
                    () =>
                    {
                        if (keepGun && Shields.SameNative(__instance.HandsController?.Item, next))
                        {
                            __instance.SetEmptyHands(result =>
                            {
                                if (result.Failed)
                                    Player.Call(result, completeCallback);
                                else
                                    __instance.TryProceed(next, completeCallback, scheduled);
                            });
                        }
                        else
                            __instance.TryProceed(next, completeCallback, scheduled);
                    },
                    () =>
                        completeCallback?.Invoke(
                            new Result<IHandsController>(null, "Shield switch interrupted")
                        )
                );
                return false;
            }
            if (!Model(item))
                return true;
            if (__instance.IsInPronePose)
            {
                completeCallback?.Invoke(
                    new Result<IHandsController>(null, "Stand up before raising the shield")
                );
                return false;
            }
            var equipment = __instance.Inventory.Equipment;
            if (!IsInPrimarySlot(__instance, item))
            {
                completeCallback?.Invoke(
                    new Result<IHandsController>(null, "Equip the shield in a primary slot")
                );
                return false;
            }
            var pistol = equipment.GetSlot(EquipmentSlot.Holster).ContainedItem?.TryCast<Weapon>();
            carry = carry ? carry : __instance.gameObject.AddComponent<ShieldCarry>();
            if (
                __instance.HandsController?.TryCast<Player.FirearmController>() is Player.FirearmController currentGun
                && currentGun.IsAiming
            )
                currentGun.SetAim(false);
            if (pistol != null && Shields.SameNative(__instance.HandsController?.Item, pistol))
            {
                var selected = item;
                __instance.SetEmptyHands(result =>
                {
                    if (result.Failed)
                        Player.Call(result, completeCallback);
                    else
                        __instance.TryProceed(selected, completeCallback, scheduled);
                });
                return false;
            }
            if (pistol == null)
            {
                DrawWithoutSidearm(__instance, carry, item, completeCallback);
                return false;
            }
            carry.Select(__instance, item, pistol);
            item = pistol;
            return true;
        }

        static void DrawWithoutSidearm(
            Player player,
            ShieldCarry carry,
            Item selected,
            Callback<IHandsController> complete
        )
        {
            if (player.HandsController?.TryCast<Player.EmptyHandsController>() is Player.EmptyHandsController empty)
            {
                carry.Select(player, selected, null);
                complete?.Invoke(new Result<IHandsController>(empty));
                return;
            }
            // EFT may drop the outgoing controller on a later frame.
            // Publish the shield only after the empty controller has taken over.
            player.SetEmptyHands(result =>
            {
                if (result.Failed)
                {
                    Player.Call(result, complete);
                    return;
                }
                if (
                    !carry
                    || !player
                    || player.HandsController?.TryCast<Player.EmptyHandsController>() == null
                    || !Shields.SameNative(player.HandsController, result.Value)
                    || carry.HasShield
                    || !IsInPrimarySlot(player, selected)
                )
                {
                    complete?.Invoke(
                        new Result<IHandsController>(null, "Shield switch interrupted")
                    );
                    return;
                }
                carry.Select(player, selected, null);
                Player.Call(result, complete);
            });
        }

        internal static bool IsInPrimarySlot(Player player, Item item)
        {
            var equipment = player.Inventory?.Equipment;
            return equipment != null
                && (
                    Shields.SameNative(equipment.GetSlot(EquipmentSlot.FirstPrimaryWeapon).ContainedItem, item)
                    || Shields.SameNative(equipment.GetSlot(EquipmentSlot.SecondPrimaryWeapon).ContainedItem, item)
                );
        }

        static void BeforeVisuals(Player __instance)
        {
            if (ShieldLink.IsReplica(__instance))
            {
                __instance.GetComponent<RemoteShieldPose>()?.RestoreGun();
                return;
            }
            if (__instance.IsYourPlayer && ShieldCarry.Current && !ShieldCarry.Current.SolvedThisFrame)
            {
                var carry = ShieldCarry.Current;
                carry.RestoreArmOffsets();
                carry.RestoreRoot();
                carry.FinishStowBeforeVisuals();
            }
            if (__instance.IsAI)
                __instance.GetComponent<AiShieldCarry>()?.RestoreVisual();
        }

        static void ThirdPerson(Player __instance, LimbIK[] ____limbs, Transform[] ____markers)
        {
            if (ShieldLink.IsReplica(__instance))
            {
                __instance.GetComponent<RemoteShieldPose>()?.Render(____limbs, ____markers);
                return;
            }
            if (__instance.IsAI)
            {
                var ai = __instance.GetComponent<AiShieldCarry>();
                if (!ai && AiShieldCarry.FindShield(__instance) != null)
                    ai = AiShieldCarry.For(__instance);
                if (ai)
                    ai.RenderRaisedShield(____limbs);
                return;
            }
            var carry = ShieldCarry.Current;
            if (
                !__instance.IsYourPlayer
                || __instance.FirstPersonPointOfView
                || !carry
                || !carry.Active
                || ____limbs == null
                || ____limbs.Length < 2
                || !____limbs[0]
                || !____limbs[1]
            )
                return;
            var state = new Arms { Left = Save(____limbs[0]), Right = Save(____limbs[1]) };
            try
            {
                carry.Solve(
                    ____limbs[0],
                    ____limbs[1],
                    ____markers != null && ____markers.Length > 1 ? ____markers[1] : null
                );
                ____limbs[0].solver.Update();
                ____limbs[1].solver.Update();
                carry.PoseLeftHand(____limbs[0]);
            }
            finally
            {
                Restore(state.Left);
                Restore(state.Right);
            }
        }

        internal struct ArmState
        {
            internal LimbIK Limb;
            internal Transform Target;
            internal Vector3 Position;
            internal float Weight,
                RotationWeight,
                BendWeight;
            internal Vector3 BendNormal;
            internal IKSolverLimb.BendModifier BendMode;
            internal Quaternion Rotation;
        }

        internal struct Arms
        {
            internal ArmState Left,
                Right;
        }

        static ArmState Snapshot(LimbIK limb)
        {
            return new ArmState
            {
                Limb = limb,
                Target = limb.solver.target,
                Position = limb.solver.IKPosition,
                Weight = limb.solver.IKPositionWeight,
                RotationWeight = limb.solver.IKRotationWeight,
                Rotation = limb.solver.IKRotation,
                BendWeight = limb.solver.bendModifierWeight,
                BendNormal = limb.solver.bendNormal,
                BendMode = limb.solver.bendModifier,
            };
        }

        static ArmState Save(LimbIK limb)
        {
            var state = Snapshot(limb);
            limb.solver.target = null;
            return state;
        }

        static void QueueLocalArms(Player player)
        {
            var carry = ShieldCarry.Current;
            if (carry && carry.HeldBy(player)) carry.QueueLocalPose();
        }

        // All targets are sampled in the same late camera frame. Native IK has
        // completed, so no early pose or incremental camera correction is needed.
        internal static void SolveLocalArms(Player player)
        {
            var carry = ShieldCarry.Current;
            if (!carry || !carry.HeldBy(player) || !player.IsYourPlayer ||
                !player.FirstPersonPointOfView || !carry.Active || carry.SolvedThisFrame) return;
            var limbs = player._limbs;
            if (limbs == null || limbs.Length < 2) return;
            var left = limbs[0];
            var right = limbs[1];
            if (!left || !right || left.solver == null || right.solver == null ||
                !left.solver.initiated || !right.solver.initiated) return;
            int index = carry.RightIndex(left, right);
            if (index < 0) return;
            if (index == 0) (left, right) = (right, left);
            var markers = player._markers;
            var savedLeft = Save(left);
            ArmState savedRight = default;
            try
            {
                savedRight = Save(right);
                carry.Solve(left, right, markers != null && markers.Length > index ? markers[index] : null);
                if (!carry.SolvedThisFrame) return;
                if (!carry.NativeRightHand)
                {
                    right.solver.Update();
                    carry.FinishPistolGrip(right);
                }
                left.solver.Update();
                carry.PoseLeftHand(left);
                carry.RefreshPistolBeam();
            }
            finally
            {
                try { Restore(savedLeft); }
                finally { Restore(savedRight); }
            }
        }

        static void Restore(ArmState state)
        {
            if (!state.Limb)
                return;
            var solver = state.Limb.solver;
            solver.target = state.Target;
            solver.IKPosition = state.Position;
            solver.IKPositionWeight = state.Weight;
            solver.IKRotation = state.Rotation;
            solver.IKRotationWeight = state.RotationWeight;
            solver.bendModifier = state.BendMode;
            solver.bendModifierWeight = state.BendWeight;
            solver.bendNormal = state.BendNormal;
        }

    }

    public sealed class ShieldDisplay : MonoBehaviour
    {
        public ShieldDisplay(System.IntPtr pointer) : base(pointer) { }

        internal GameObject Visual;
        GameObject source;
        Renderer[] original;
        bool[] enabledBefore, forcedBefore;
        PreviewPivot donorPivot;
        Vector3 oldCenter, oldScale, shieldCenter;
        bool ownsPivot;
        Quaternion savedIconRotation, frontRotation, savedVisualRotation;
        Vector3 savedVisualPosition;
        bool inspecting;
        readonly List<(Renderer renderer, bool enabled, bool forced)> hiddenInPreview = new();
        Item equippedItem;
        PlayerBody body;
        bool onBack;
        ShieldProtection protection;
        Transform lastHost;

        internal void AfterSlotParented(PlayerBody slotBody)
        {
            if (!slotBody || !Visual || equippedItem == null)
                return;
            measuredPack = null;
            body = slotBody;
            lastHost = transform.root;
            // EFT assigns its body layer recursively on backpack changes. Only our ballistic
            // surfaces opt out.
            if (!protection)
                protection = Visual.GetComponent<ShieldProtection>();
            if (protection)
                protection.RestoreProjectileLayers();
            var contacts = Visual.GetComponent<ShieldOwnerContacts>();
            if (contacts)
                contacts.RefreshAfterReparent();
        }

        void OnTransformParentChanged()
        {
            body = GetComponentInParent<PlayerBody>();
            RefreshInspection();
        }

        void RefreshInspection()
        {
            var pivot = transform.parent;
            if (!Visual || !pivot || pivot.name != "Preview Pivot")
            {
                EndInspection();
                return;
            }

            var shield = Visual.transform;
            if (!inspecting)
            {
                savedVisualRotation = shield.localRotation;
                savedVisualPosition = shield.localPosition;
                inspecting = true;
            }

            // The native camera looks along +Z. Compensate an explicit initial
            // rotation once, leaving all subsequent mouse rotation to the parent.
            shield.localRotation = Quaternion.Inverse(pivot.localRotation * transform.localRotation)
                * Quaternion.Euler(0f, 180f, 0f);
            shield.localPosition = transform.InverseTransformPoint(pivot.position)
                - shield.localRotation * Vector3.Scale(DepthBounds(source).center, shield.localScale);

            // The assembled receiver can include renderers added after Bind.
            // Keep the pooled meshes intact even if the preview enables their LOD.
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (!r || r.transform.IsChildOf(shield)) continue;
                // HotObject still writes material slot 0 on hidden and pooled weapons.
                if (r.forceRenderingOff) continue;
                hiddenInPreview.Add((r, r.enabled, r.forceRenderingOff));
                r.forceRenderingOff = true;
                r.enabled = false;
            }
        }

        void EndInspection()
        {
            if (!inspecting) return;
            inspecting = false;
            if (Visual)
            {
                Visual.transform.localPosition = savedVisualPosition;
                Visual.transform.localRotation = savedVisualRotation;
            }
            foreach (var (renderer, enabled, forced) in hiddenInPreview)
            {
                if (!renderer || !renderer.forceRenderingOff) continue;
                renderer.forceRenderingOff = forced;
                if (!renderer.enabled) renderer.enabled = enabled;
            }
            hiddenInPreview.Clear();
        }

        void LateUpdate()
        {
            if (!Visual || equippedItem == null)
                return;
            if (lastHost != transform.root)
            {
                lastHost = transform.root;
                body = GetComponentInParent<PlayerBody>();
            }
            bool worn =
                body
                && body.Equipment != null
                && (
                    Shields.SameNative(body.Equipment.GetSlot(EquipmentSlot.FirstPrimaryWeapon).ContainedItem, equippedItem)
                    || Shields.SameNative(body.Equipment.GetSlot(EquipmentSlot.SecondPrimaryWeapon).ContainedItem, equippedItem)
                )
                && body.GetSlotViewByItem(equippedItem)?.Model == gameObject;
            if (worn && body.PlayerBones)
            {
                var aiWearer = body.GetComponentInParent<Player>();
                if (
                    aiWearer
                    && ((aiWearer.GetComponent<AiShieldCarry>() is AiShieldCarry ai && ai.IsRaised(equippedItem))
                        || (ShieldLink.IsReplica(aiWearer) && aiWearer.GetComponent<RemoteShieldPose>() is RemoteShieldPose remote && remote.Showing(equippedItem)))
                )
                {
                    if (protection)
                        protection.SetWorn(false);
                    Visual.SetActive(false);
                    return;
                }
                if (!Visual.activeSelf && aiWearer && (aiWearer.IsAI || ShieldLink.IsReplica(aiWearer)))
                    Visual.SetActive(true);
                if (PlaceOnBack(body.PlayerBones, body))
                {
                    var wearer = body.GetComponentInParent<Player>();
                    if (wearer)
                    {
                        if (!protection)
                            protection = ShieldProtection.Attach(Visual, equippedItem, null);
                        protection.SetWearer(wearer);
                        protection.SetWorn(true);
                    }
                    onBack = true;
                }
                else if (protection)
                    protection.SetWorn(false);
            }
            else if (onBack)
            {
                if (protection)
                    protection.SetWorn(false);
                Visual.transform.localPosition = Vector3.zero;
                Visual.transform.localRotation = Quaternion.identity;
                onBack = false;
            }
        }

        GameObject measuredPack;
        float packDepth;

        float BackDepth(PlayerBody wearer, Vector3 origin, Quaternion facing, float scale)
        {
            const float standard = .21f;
            var pack = wearer.Equipment.GetSlot(EquipmentSlot.Backpack)?.ContainedItem;
            var model = pack == null ? null : wearer.GetSlotViewByItem(pack)?.Model;
            if (!model || scale < .0001f)
            {
                measuredPack = null;
                return standard;
            }
            if (measuredPack != model)
            {
                // Project local mesh bounds onto the wearer's back axis. World AABBs
                // would change the clearance as the character turns.
                var back = facing * Vector3.back;
                float depth = 0f;
                foreach (var part in model.GetComponentsInChildren<Renderer>(true))
                {
                    if (!part || (!part.TryCast<MeshRenderer>() && !part.TryCast<SkinnedMeshRenderer>()))
                        continue;
                    var box = part.localBounds;
                    var m = part.localToWorldMatrix;
                    var e = box.extents;
                    float far = (Vector3.Dot(m.MultiplyPoint3x4(box.center) - origin, back)
                        + e.x * Mathf.Abs(Vector3.Dot(m.MultiplyVector(Vector3.right), back))
                        + e.y * Mathf.Abs(Vector3.Dot(m.MultiplyVector(Vector3.up), back))
                        + e.z * Mathf.Abs(Vector3.Dot(m.MultiplyVector(Vector3.forward), back))) / scale;
                    if (far > depth && far < 1f) depth = far;
                }
                measuredPack = model;
                packDepth = depth;
            }
            // The shield is rotated 180 degrees around X, so min.z faces the pack.
            if (packDepth <= 0f) return standard;
            return Mathf.Max(standard, packDepth - DepthBounds(source).min.z + .012f);
        }

        internal bool PlaceOnBack(PlayerBones bones, PlayerBody wearer)
        {
            if (!Visual || !source || !wearer || wearer.Equipment == null
                || !ShieldPreview.BodyFrame(bones, out var origin, out var facing, out var scale))
                return false;
            var offset = new Vector3(0, -.25f, -BackDepth(wearer, origin, facing, scale));
            Visual.transform.SetPositionAndRotation(
                origin + facing * (offset * scale),
                facing * Quaternion.Euler(180, 0, 0)
            );
            return true;
        }

        static readonly System.Collections.Generic.Dictionary<GameObject, Bounds> boundsByModel =
            new System.Collections.Generic.Dictionary<GameObject, Bounds>();

        internal static Bounds DepthBounds(GameObject prefab)
        {
            if (boundsByModel.TryGetValue(prefab, out var result))
                return result;
            bool first = true;
            foreach (var part in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                var b = part.sharedMesh.bounds;
                var local = prefab.transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var point = local.MultiplyPoint3x4(
                        new Vector3(
                            (i & 1) == 0 ? b.min.x : b.max.x,
                            (i & 2) == 0 ? b.min.y : b.max.y,
                            (i & 4) == 0 ? b.min.z : b.max.z
                        )
                    );
                    if (first)
                    {
                        result = new Bounds(point, Vector3.zero);
                        first = false;
                    }
                    else
                        result.Encapsulate(point);
                }
            }
            boundsByModel[prefab] = result;
            return result;
        }

        internal void Bind(GameObject model, Item item)
        {
            if (source == model && Visual && Shields.SameNative(equippedItem, item))
                return;
            // Unity defers component destruction. Reuse a pivot we created when
            // the same pooled object is rebound to another shield in this frame.
            bool reusePivot = ownsPivot && donorPivot;
            if (reusePivot) ownsPivot = false;
            Clear();
            equippedItem = item;
            source = model;
            measuredPack = null;
            original = GetComponentsInChildren<Renderer>(true);
            enabledBefore = original.Select(x => x.enabled).ToArray();
            forcedBefore = original.Select(x => x.forceRenderingOff).ToArray();
            foreach (var r in original)
            {
                r.enabled = false;
                r.forceRenderingOff = true;
            }
            Visual = Instantiate(model, transform, false);
            // Supply the native inspection pivot in donor-root space, just as
            // the standalone inventory model uses its own local bounds.
            donorPivot = GetComponent<PreviewPivot>();
            ownsPivot = reusePivot || !donorPivot;
            if (!donorPivot) donorPivot = gameObject.AddComponent<PreviewPivot>();
            oldCenter = donorPivot.pivotPosition;
            oldScale = donorPivot.scale;
            shieldCenter = transform.InverseTransformPoint(
                Visual.transform.TransformPoint(DepthBounds(model).center));
            donorPivot.pivotPosition = shieldCenter;
            donorPivot.scale = Vector3.one;
            if (donorPivot.Icon == null) donorPivot.Icon = new PreviewPivot.IconSettings();
            savedIconRotation = donorPivot.Icon.rotation;
            frontRotation = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Inverse(Visual.transform.localRotation);
            donorPivot.Icon.rotation = frontRotation;
            RefreshInspection();
            ShieldImpactMarks.Bind(Visual, item);
            foreach (var t in Visual.GetComponentsInChildren<Transform>())
                t.gameObject.layer = gameObject.layer;
        }

        internal void Clear()
        {
            EndInspection();
            if (Visual)
            {
                Visual.SetActive(false);
                Destroy(Visual);
            }
            if (original != null)
                for (int i = 0; i < original.Length; i++)
                    if (original[i])
                    {
                        original[i].enabled = enabledBefore[i];
                        original[i].forceRenderingOff = forcedBefore[i];
                    }
            if (donorPivot)
            {
                if (ownsPivot)
                    Destroy(donorPivot);
                else
                {
                    if (donorPivot.Icon != null && donorPivot.Icon.rotation == frontRotation)
                        donorPivot.Icon.rotation = savedIconRotation;
                    if (donorPivot.pivotPosition == shieldCenter) donorPivot.pivotPosition = oldCenter;
                    if (donorPivot.scale == Vector3.one) donorPivot.scale = oldScale;
                }
            }
            donorPivot = null;
            ownsPivot = false;
            enabledBefore = forcedBefore = null;
            protection = null;
            equippedItem = null;
            body = null;
            lastHost = null;
            onBack = false;
            source = null;
            Visual = null;
            original = null;
        }
    }

    // Sample after the offset editor (30000), when the left hand has its final position.
    [DefaultExecutionOrder(31000)]
    internal sealed class HeldShieldTranslation : MonoBehaviour
    {
        public HeldShieldTranslation(System.IntPtr pointer) : base(pointer) { }

        ShieldCarry pending;
        int requestedFrame = -1, completedFrame = -1;

        [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
        internal void Queue(ShieldCarry carry)
        {
            if (!gameObject.activeInHierarchy || completedFrame == Time.frameCount)
            {
                Shields.SolveLocalArms(carry.Owner);
                return;
            }
            pending = carry;
            requestedFrame = Time.frameCount;
        }

        void LateUpdate()
        {
            completedFrame = Time.frameCount;
            var carry = pending;
            pending = null;
            if (requestedFrame != completedFrame || !carry || carry != ShieldCarry.Current || !carry.Owner)
                return;
            Shields.SolveLocalArms(carry.Owner);
        }
    }

    public sealed class ShieldCarry : MonoBehaviour
    {
        public ShieldCarry(System.IntPtr pointer) : base(pointer) { }

        Player owner;
        Item shield;
        Weapon pistol;
        GameObject prop;
        ShieldDisplay slung;
        HeldShieldTranslation handTranslation;

        internal bool NativeRightHand => brace >= 1f;
        internal void QueueLocalPose()
        {
            if (SolvedThisFrame) return;
            if (handTranslation) handTranslation.Queue(this);
            else Shields.SolveLocalArms(owner);
        }

        Transform firstPalm, secondPalm;
        int rightIndex = -1;

        internal int RightIndex(LimbIK first, LimbIK second)
        {
            var a = first.solver.bone3.transform;
            var b = second.solver.bone3.transform;
            if (!a || !b || a == b) return -1;
            if (firstPalm == a && secondPalm == b) return rightIndex;
            firstPalm = a;
            secondPalm = b;
            // Resolve the actual rig once per binding. Markers follow the limb order.
            var an = a.name;
            var bn = b.name;
            rightIndex = an.Contains("HumanR") || bn.Contains("HumanL") ? 0 : 1;
            return rightIndex;
        }
        ShieldLamp shieldLamp;
        internal byte LampMode => shieldLamp?.Mode ?? 0;
        internal void RefreshStrobe()
        {
            shieldLamp.Retime();
            ShieldLink.NotifyPose(owner);
        }
        internal ushort LampPhase => shieldLamp?.Phase ?? 0;

        internal bool TryToggleLamp(Player player, EquipmentSlot slot)
        {
            if (shieldLamp == null || !HeldBy(player) || !player.IsYourPlayer || stowing)
                return false;
            var equipped = player.Inventory?.Equipment?.GetSlot(slot)?.ContainedItem;
            if (!Shields.SameNative(equipped, shield)) return false;
            if (Ready() && (!Shields.IsG52(shield) || draw >= 1f))
            {
                byte previous = shieldLamp.Mode;
                shieldLamp.Toggle();
                if (previous != shieldLamp.Mode) ShieldLink.NotifyPose(owner);
            }
            return true;
        }
        internal static ShieldCarry Current;
        internal Player Owner => owner;

        internal bool HeldBy(Player player) => HasShield && Shields.SameNative(owner, player);
        internal ShieldProtection HeldProtection => prop && prop.activeInHierarchy
            ? prop.GetComponent<ShieldProtection>() : null;

        internal bool HasShield => prop;
        internal Item Selected => shield;
        internal bool Aiming { get; private set; }
        float brace;
        ShieldSight.Transition sightTransition;
        bool NativeSight => Shields.SupportsPistolSight(shield) && owner.FirstPersonPointOfView && HasSidearm;

        internal void SetShieldAim(bool value) =>
            Aiming =
                value
                && HasSidearm
                && !stowing
                && !MagazineReloadActive
                && !owner.Physical.Sprinting;

        internal bool InAim =>
            Aiming
            && !owner.Physical.Sprinting
            && owner.HandsController?.TryCast<Player.FirearmController>() is Player.FirearmController;

        internal static float AimCost(float ergonomics) =>
            Mathf.Lerp(.03f, .01f, Mathf.Clamp01(ergonomics * .01f));

        internal void CancelForSprint()
        {
            Aiming = held = pending = false;
            if (delivered && owner.HandsController?.TryCast<Player.FirearmController>() is Player.FirearmController gun)
                gun.SetTriggerPressed(false);
        }

        float reloadDuration, reloadStart, exchangeStart, raiseStart, raiseDuration;
        float ReloadProgress => Mathf.Clamp01((Time.time - reloadStart) / reloadDuration);

        void BeginRaise(float start, float duration)
        {
            raiseStart = start;
            raiseDuration = duration;
            magazineReload = MagazineReloadPhase.Raise;
        }

        enum MagazineReloadPhase
        {
            None,
            Retract,
            Lower,
            StartExchange,
            Exchange,
            Raise,
        }

        MagazineReloadPhase magazineReload;
        float magazineTime,
            magazinePose;
        Action startMagazineExchange;
        int magazineExchangeToken;
        bool nativeMagazineCompleted;
        Callback cancelMagazineExchange;
        Player.FirearmController.ReloadExternalMagOperation nativeMagazineExchange;
        int nativeSoundStep;
        bool magazineWasPresent,
            magazineWasLocked,
            magazineChamberEmpty;
        internal bool NativeShieldExchange => magazineReload == MagazineReloadPhase.Exchange;

        internal bool OwnsReloadAnimator(FirearmsAnimator animator) =>
            NativeShieldExchange
            && owner.HandsController?.TryCast<Player.FirearmController>() is Player.FirearmController gun
            && Shields.SameNative(gun.FirearmsAnimator, animator);

        void PlayMagazineSound(Player.FirearmController gun, params string[] keys)
        {
            var sound = gun.WeaponSoundPlayer;
            if (!sound)
                return;
            foreach (var key in keys)
            {
                var entry = sound.AdditionalSounds.FirstOrDefault(clip =>
                    clip.EventName == key && clip.SoundClips?.Length > 0
                );
                if (entry == null)
                    continue;
                sound.SoundEventHandler(key);
                break;
            }
        }

        void RunNativeMagazineEvents(
            Player.FirearmController gun,
            Player.FirearmController.ReloadExternalMagOperation operation
        )
        {
            switch (nativeSoundStep)
            {
                case 0:
                    if (magazineWasPresent)
                        PlayMagazineSound(gun, "SndMagButton", "SndMagSbrosnik");
                    nativeSoundStep++;
                    break;
                case 1:
                    if (magazineTime < .13f)
                        return;
                    if (magazineWasPresent)
                        PlayMagazineSound(gun, "SndMagOut", "SndMagOutAll", "SndMagPullOut");
                    nativeSoundStep++;
                    break;
                case 2:
                    if (magazineTime < .40f)
                        return;
                    operation.RemoveAmmoFromChamber();
                    operation.OnMagPulledOutFromWeapon();
                    operation.OnMagPuttedToRig();
                    operation.OnMagAppeared();
                    PlayMagazineSound(gun, "SndMagIn", "SndMagPullIn");
                    operation.OnMagInsertedToWeapon();
                    nativeSoundStep++;
                    break;
                case 3:
                    if (magazineTime < .63f)
                        return;
                    if (magazineChamberEmpty && !magazineWasLocked)
                        PlayMagazineSound(gun, "SndSlideOut", "SndSlideGrab");
                    nativeSoundStep++;
                    break;
                case 4:
                    if (magazineTime < .76f)
                        return;
                    if (magazineChamberEmpty)
                    {
                        if (magazineWasLocked)
                            PlayMagazineSound(
                                gun,
                                "SndCatchButton",
                                "SndCatchSlider",
                                "SndSlideIn"
                            );
                        else
                            PlayMagazineSound(gun, "SndSlideIn", "SndCatchSlider");
                    }
                    operation.OnAddAmmoInChamber();
                    if (Shields.SameNative(gun.CurrentOperation, operation))
                    {
                        operation.OnOnOffBoltCatchEvent(false);
                        operation.OnIdleStartEvent();
                    }
                    nativeSoundStep++;
                    break;
            }
        }

        internal bool ReplayingMagazineReload { get; private set; }
        bool MagazineReloadActive => magazineReload != MagazineReloadPhase.None;
        internal bool CanReloadMagazine =>
            pistol != null
            && owner.IsYourPlayer
            && draw >= 1f
            && !stowing
            && !owner.Physical.Sprinting
            && !(pistol is Revolver)
            && string.Equals(pistol.WeapClass, "pistol", StringComparison.OrdinalIgnoreCase)
            && pistol.ReloadMode == Weapon.EReloadMode.ExternalMagazine
            && (!MagazineReloadActive || ReplayingMagazineReload);

        internal bool TryMagazineReload(Action<Callback> replay, Callback cancel, Magazine incoming, bool quick)
        {
            if (!CanReloadMagazine)
                return false;
            if (delivered && owner.HandsController?.TryCast<Player.FirearmController>() is Player.FirearmController gun)
                gun.SetTriggerPressed(false);
            held = pending = delivered = Aiming = false;
            var controller = owner.HandsController?.TryCast<Player.FirearmController>();
            if (controller == null) return false;
            var timing = PistolTiming.For(pistol);
            float speed = controller.GetWeaponReloadAnimationSpeed();
            if (!float.IsFinite(speed) || speed <= 0f) speed = 1f;
            float before = pistol.GetCurrentMagazine() == null ? timing.NoMag
                : quick ? timing.Quick : timing.Normal;
            float after = pistol.ChamberAmmoCount > 0 || incoming.Count == 0 ? timing.Chambered
                : controller.FirearmsAnimator?.GetBoltCatch() == true ? timing.Catch : timing.Charge;
            reloadDuration = (before + after) * 1.25f / speed;
            reloadStart = Time.time;
            int token = ++magazineExchangeToken;
            nativeMagazineCompleted = false;
            startMagazineExchange = () =>
                replay((System.Action<Comfort.Common.IResult>)(result =>
                {
                    if (token == magazineExchangeToken)
                        nativeMagazineCompleted = true;
                    cancel?.Invoke(result);
                }));
            cancelMagazineExchange = cancel;
            magazineReload = MagazineReloadPhase.Retract;
            return true;
        }

        void CancelQueuedMagazine()
        {
            var cancel = cancelMagazineExchange;
            cancelMagazineExchange = null;
            startMagazineExchange = null;
            cancel?.Fail("Shield reload interrupted before the exchange.");
        }

        void StepMagazineReload()
        {
            if (!MagazineReloadActive)
                return;
            if (owner.Physical.Sprinting && startMagazineExchange != null)
            {
                CancelQueuedMagazine();
                float recovery = reloadDuration * .16f;
                BeginRaise(Time.time - recovery * (1f - magazinePose), recovery);
            }
            switch (magazineReload)
            {
                case MagazineReloadPhase.Retract:
                    if (displayedExtension <= .001f)
                    {
                        exchangeStart = Time.time;
                        magazineReload = MagazineReloadPhase.Lower;
                        goto case MagazineReloadPhase.Lower;
                    }
                    break;
                case MagazineReloadPhase.Lower:
                    magazinePose = Mathf.InverseLerp(exchangeStart,
                        Mathf.Max(exchangeStart + .11f * reloadDuration, reloadStart + .16f * reloadDuration), Time.time);
                    if (magazinePose < 1f) break;
                    goto case MagazineReloadPhase.StartExchange;
                case MagazineReloadPhase.StartExchange:
                    magazineTime = 0;
                    magazineReload = MagazineReloadPhase.Exchange;
                    var exchange = startMagazineExchange;
                    startMagazineExchange = null;
                    cancelMagazineExchange = null;
                    var gun = owner.HandsController?.TryCast<Player.FirearmController>();
                    var previousOperation = gun?.CurrentOperation;
                    magazineWasPresent = pistol.GetCurrentMagazine() != null;
                    magazineWasLocked = gun?.FirearmsAnimator?.GetBoltCatch() == true;
                    magazineChamberEmpty = pistol.ChamberAmmoCount == 0;
                    nativeSoundStep = 0;
                    exchangeStart = Time.time;
                    ReplayingMagazineReload = true;
                    try
                    {
                        exchange?.Invoke();
                    }
                    finally
                    {
                        ReplayingMagazineReload = false;
                    }
                    if (!Shields.SameNative(gun?.CurrentOperation, previousOperation))
                        nativeMagazineExchange =
                            gun?.CurrentOperation?.TryCast<Player.FirearmController.ReloadExternalMagOperation>();
                    break;
                case MagazineReloadPhase.Exchange:
                    if (owner.HandsController?.TryCast<Player.FirearmController>() is Player.FirearmController controller)
                    {
                        if (
                            controller.CurrentOperation?.TryCast<Player.FirearmController.ReloadExternalMagOperation>() is Player.FirearmController.ReloadExternalMagOperation active
                        )
                        {
                            if (nativeMagazineExchange == null)
                            {
                                nativeMagazineExchange = active;
                                exchangeStart = Time.time;
                            }
                            // Keep the event ordering of the concealed exchange on one clock.
                            magazineTime = Mathf.InverseLerp(exchangeStart,
                                Mathf.Max(exchangeStart + .25f, reloadStart + .84f * reloadDuration), Time.time);
                            RunNativeMagazineEvents(controller, active);
                            break;
                        }
                        // The concealed exchange does not play the idle-entry animation event.
                        // Run the native idle handler even when insertion ended the reload early.
                        if (
                            nativeMagazineExchange != null
                            && controller.CurrentOperation?.TryCast<Player.FirearmController.Idling>() is Player.FirearmController.Idling idle
                        )
                        {
                            idle.OnIdleStartEvent();
                            nativeMagazineExchange = null;
                        }
                        // Completion can arrive at insertion. Keep the shield pose
                        // until the reserved raise phase, independent of sound clip tails.
                        if (!nativeMagazineCompleted && nativeSoundStep == 0
                            && Time.time - exchangeStart < 1f) break;
                        if (nativeSoundStep > 0 && ReloadProgress < .84f) break;
                    }
                    nativeMagazineExchange = null;
                    float rise = reloadDuration * .16f;
                    BeginRaise(nativeSoundStep == 0 ? Time.time : reloadStart + reloadDuration - rise, rise);
                    goto case MagazineReloadPhase.Raise;
                case MagazineReloadPhase.Raise:
                    magazinePose = 1f - Mathf.Clamp01((Time.time - raiseStart) / raiseDuration);
                    if (magazinePose <= 0f)
                        magazineReload = MagazineReloadPhase.None;
                    break;
            }
        }

        internal static float EaseMagazinePose(float t) => t * t * t * (t * (6f * t - 15f) + 10f);

        float draw,
            extension,
            holster,
            displayedExtension;
        bool held,
            pending,
            delivered,
            replaying,
            stowing,
            extending;
        Action afterStow,
            cancelSwitch;
        Transform movedRoot;
        Vector3 originalLocal,
            writtenLocal;
        Quaternion originalRot,
            writtenRot,
            poseFacing;
        readonly ShieldPose pose = new ShieldPose();
        readonly ShieldPlayback playback = new ShieldPlayback();
        readonly CarryAnimator carryRig = new CarryAnimator();
        Transform fingerRoot;
        readonly Transform[] digits = new Transform[15];
        bool positioned;
        int lastSolved = -1;
        internal bool SolvedThisFrame => positioned && lastSolved == Time.frameCount;
        int stowEndFrame = -1;
        float sprintBlend;
        Vector3 modelCenter;
        bool smallVant;
        Vector3 paneCenter;
        Quaternion lastFacing;

        internal static bool Controls(Player.FirearmController gun) =>
            Current && Current.Active && Shields.SameNative(Current.owner.HandsController, gun);

        internal static bool FiresRaisedSidearm(Player.FirearmController gun)
        {
            var carry = Current;
            return carry && carry.prop && carry.owner && carry.owner.IsYourPlayer
                && !carry.stowing && carry.draw >= 1f && carry.pistol != null
                && Shields.SameNative(carry.owner.HandsController, gun) && Shields.SameNative(carry.pistol, gun.Item);
        }

        internal bool HasSidearm => pistol != null;

        internal static bool Using(Weapon item) =>
            item != null && Current && Current.HasShield && Shields.SameNative(Current.pistol, item);

        internal static bool UsingMagazine(Magazine magazine) =>
            magazine != null
            && Current
            && Current.HasShield
            && Shields.SameNative(Current.pistol?.GetCurrentMagazine(), magazine);

        bool manualSpent;

        static bool NeedsManualCycle(Weapon w) =>
            w.BoltAction
            || w.ReloadMode == Weapon.EReloadMode.OnlyBarrel
            || (
                w.Template.ItemSound == "weap_pump"
                && w.SelectedFireMode != Weapon.EFireMode.semiauto
                && w.SelectedFireMode != Weapon.EFireMode.fullauto
            );

        internal void RecordShot(Weapon fired)
        {
            if (!Shields.SameNative(fired, pistol))
                return;
            if (NeedsManualCycle(fired))
                manualSpent = true;
        }

        internal bool Trigger(Player.FirearmController gun, bool pressed)
        {
            if (pressed && (manualSpent || owner.Physical.Sprinting || MagazineReloadActive))
                return false;
            if (
                pressed
                && pistol.SelectedFireMode == Weapon.EFireMode.doublet
                && NeedsManualCycle(pistol)
            )
            {
                gun.ChangeFireMode(Weapon.EFireMode.single);
                if (pistol.SelectedFireMode != Weapon.EFireMode.single)
                    return false;
            }
            if (replaying)
                return true;
            if (stowing)
                return !pressed;
            if (pressed && !held)
            {
                held = true;
                pending = true;
            }
            if (!pressed)
            {
                held = false;
                if (delivered)
                {
                    delivered = false;
                    return true;
                }
            }
            return false;
        }

        internal static Player.FirearmController FullyLowered;
        float fatigue;
        bool depleted;

        internal void NoteDepletion()
        {
            depleted = true;
        }

        internal bool OwnsHands(IHandsController controller) =>
            HasShield && Shields.SameNative(owner.HandsController, controller);

        internal void BeginStow(Action resume, Action cancel)
        {
            if (stowing)
            {
                if (afterStow == null)
                {
                    afterStow = resume;
                    cancelSwitch = cancel;
                }
                else
                    cancel?.Invoke();
                return;
            }
            if (!positioned && !Ready())
            {
                Stow();
                resume?.Invoke();
                return;
            }
            if (delivered && owner.HandsController?.TryCast<Player.FirearmController>() is Player.FirearmController gun)
                gun.SetTriggerPressed(false);
            CancelQueuedMagazine();
            magazineReload = MagazineReloadPhase.None;
            magazinePose = 0;
            held = pending = Aiming = false;
            if (LampMode != 0)
            {
                shieldLamp.Off();
                ShieldLink.NotifyPose(owner);
            }
            stowEndFrame = -1;
            stowing = true;
            holster = 0;

            afterStow = resume;
            cancelSwitch = cancel;
        }

        ShieldPose[] tracks;

        internal void Select(Player player, Item selected, Weapon sidearm)
        {
            Stow();
            FullyLowered = null;
            nativeMotionFrame = -1;
            fatigue = 0;
            depleted = false;
            carryFrame = -1;
            anchorEye = null;
            calibratedRoot = calibratedMarker = null;
            gripSearchRoot = namedGrip = null;
            pendingPistol = null;

            manualSpent = false;
            owner = player;
            shield = selected;
            tracks = ShieldMotion.For(shield);
            smallVant = Shields.IsSmallVant(shield);
            // Local centres of the transparent viewing panes, in installed model scale.
            paneCenter = shield.TemplateId.ToString() switch
            {
                "692340510000000000000001" => new Vector3(.001217902f, .253458381f, .051389579f),
                "692340510000000000000002" => new Vector3(-.001f, .255393207f, .052634075f),
                "692340510000000000000006" => new Vector3(0f, .297f, .0445f),
                "692340510000000000000005" => new Vector3(-.003629796f, .254839063f, .07209745f) * 1.15f,
                _ => Vector3.zero
            };
            carryRig.Bind(tracks, transform);
            pistol = sidearm;
            var model = Shields.Model(shield);
            prop = Instantiate(model, transform, false);
            modelCenter = ShieldDisplay.DepthBounds(model).center;
            prop.SetActive(false);
            handTranslation = prop.AddComponent<HeldShieldTranslation>();
            ShieldProtection.Attach(prop, selected, player);
            // Add decorative lens geometry only after the ballistic meshes have been registered.
            if (player.IsYourPlayer && (model == Shields.Hrt || model == Shields.VantVM || model == Shields.G52))
                shieldLamp = new ShieldLamp(prop, model == Shields.VantVM, model == Shields.G52);
            lightCheck = LightCheck.Draw;
            reportedAim = false;
            lastSolved = stowEndFrame = -1;
            positioned = false;

            sprintWeaponBasis.Reset();
            sprintBlend = 0f;

            brace = 0f;
            sightTransition = default;
            draw = extension = holster = displayedExtension = 0f;
            playback.Reset();
            held = pending = delivered = replaying = stowing = Aiming = false;
            Current = this;
            ShieldLink.NotifyPose(owner);
            if (ShieldStats.For(shield).HasPenalties)
                owner.RecalculateEquipmentParams();
        }

        internal void Stow()
        {
            shieldLamp?.Release();
            shieldLamp = null;
            ReleaseViewDepth();
            carryRig.Release();
            pistolBeams = null;
            beamMount = null;
            gaitFrame = -1;
            anchorEye = null;
            CancelQueuedMagazine();
            magazineReload = MagazineReloadPhase.None;
            magazineTime = magazinePose = 0;
            magazineExchangeToken++;
            nativeMagazineExchange = null;
            nativeMagazineCompleted = false;
            RestoreRoot();
            RestoreArmOffsets();
            if (Current == this)
            {
                Current = null;
                ShieldLink.NotifyPose(owner);
                if (
                    owner
                    && owner.HealthController?.IsAlive == true
                    && ShieldStats.For(shield).HasPenalties
                )
                    owner.RecalculateEquipmentParams();
            }
            var cancel = cancelSwitch;
            afterStow = cancelSwitch = null;
            if (slung && slung.Visual)
                slung.Visual.SetActive(true);
            if (prop)
            {
                prop.SetActive(false);
                Destroy(prop);
            }
            slung = null;
            sidearmFingers.Reset();
            prop = null;
            shield = null;
            pistol = null;
            cancel?.Invoke();
        }

        void OnDisable() => Stow();

        void LateUpdate()
        {
            if (!prop)
                return;
            if (depthHands != null && (!owner.FirstPersonPointOfView || !Ready()))
                ReleaseViewDepth();
            var eq = owner.Inventory?.Equipment;
            if (eq == null || owner.HealthController?.IsAlive != true)
            {
                Stow();
                return;
            }
            bool equipped =
                Shields.SameNative(eq.GetSlot(EquipmentSlot.FirstPrimaryWeapon).ContainedItem, shield)
                || Shields.SameNative(eq.GetSlot(EquipmentSlot.SecondPrimaryWeapon).ContainedItem, shield);
            bool sidearmPresent =
                pistol == null || Shields.SameNative(eq.GetSlot(EquipmentSlot.Holster).ContainedItem, pistol);
            if (!stowing && (!equipped || !sidearmPresent || !Ready()))
            {
                if (positioned)
                    BeginStow(null, null);
                else if (!equipped || !sidearmPresent)
                    Stow();
                return;
            }
            if (positioned && draw >= 1f) shieldLamp?.TickPulse(owner);
            if (owner.Physical.Sprinting)
                CancelForSprint();
            var arms = owner.Physical.HandsStamina;
            if (arms.Current <= .001f)
                depleted = true;
            else if (!arms.Exhausted)
                depleted = false;
            fatigue = Mathf.MoveTowards(fatigue, depleted ? 1 : 0, Time.deltaTime * 4);
            if (stowing)
            {
                if (!Ready())
                {
                    CompleteStow();
                    return;
                }
                if (stowEndFrame >= 0)
                {
                    // VisualPass can be skipped for a culled player.
                    if (Time.frameCount - stowEndFrame > 1) CompleteStow();
                    return;
                }
                holster = Mathf.Min(1, holster + Time.deltaTime / PoseTracks.HolsterDuration);
                if (holster >= 1f) stowEndFrame = Time.frameCount;
                if (owner.FirstPersonPointOfView) QueueLocalPose();
                return;
            }
            // Do not advance a newly equipped shield before its first visible pose.
            if (owner.FirstPersonPointOfView && !positioned)
            {
                Shields.SolveLocalArms(owner);
                if (!positioned) return;
            }
            draw = Mathf.Min(1, draw + Time.deltaTime / PoseTracks.DrawDuration);
            if (NativeSight)
                Aiming = owner.HandsController?.TryCast<Player.FirearmController>()?.IsAiming == true;
            // Native pistol sights have their own native target. The exposed fire track
            // is only needed for unaimed fire, not as a second ADS animation.
            extending = pistol != null && (Aiming || held || pending) && !(Aiming && NativeSight);
            if (draw >= 1)
                extension = Mathf.MoveTowards(
                    extension,
                    extending ? 1 : 0,
                    Time.deltaTime
                        / (extending ? PoseTracks.RaiseDuration : PoseTracks.LowerDuration)
                );
            StepMagazineReload();
            if (
                displayedExtension >= 1
                && pending
                && positioned
                && owner.HandsController?.TryCast<Player.FirearmController>() is Player.FirearmController gun
            )
            {
                pending = false;
                replaying = true;
                try
                {
                    gun.SetTriggerPressed(true);
                    delivered = true;
                }
                finally
                {
                    replaying = false;
                }
            }
            else if (
                delivered
                && !held
                && owner.HandsController?.TryCast<Player.FirearmController>() is Player.FirearmController released
            )
            {
                released.SetTriggerPressed(false);
            }
        }

        internal bool Active => prop && Ready();

        bool Ready() =>
            pistol == null
                ? owner.HandsController?.TryCast<Player.EmptyHandsController>() is Player.EmptyHandsController
                : Shields.SameNative(owner.HandsController?.Item, pistol);

        void Evaluate()
        {
            playback.Evaluate(
                pose,
                stowing,
                draw,
                extending,
                extension,
                holster,
                tracks,
                carryRig,
                owner.FirstPersonPointOfView && draw >= 1f && !stowing
                    && !MagazineReloadActive ? sprintBlend : 0f
            );
        }

        Transform calibratedMarker,
            calibratedRoot;
        Vector3 localGrip;

        Quaternion rootFromAim,
            wristFromRoot;
        int nativeMotionFrame = -1;
        ShieldSprintBasis sprintWeaponBasis;
        bool LockSprintArms => (owner.FirstPersonPointOfView || Shields.IsVant(shield)) && owner.Physical.Sprinting;
        Vector3 pivotAfter,
            pivotTravel;
        Quaternion nativeTurn;

        internal void CaptureWeaponMotion(Vector3 before, Quaternion rotation, Transform root)
        {
            nativeMotionFrame = Time.frameCount;
            pivotAfter = root.position;
            pivotTravel = root.position - before;
            nativeTurn = root.rotation * Quaternion.Inverse(rotation);
        }

        enum LightCheck { None, Draw, Aim }
        LightCheck lightCheck;
        bool reportedAim;

        // Use the equipped pistol's visual controllers. Never write to the item's
        // switch, selected mode, beam materials or emitter transforms.
        void CheckSidearmLights(Transform mount, LightCheck pass)
        {
            try
            {
                var devices = mount.GetComponentsInChildren<TacticalComboVisualController>(true);
                if (devices.Length == 0)
                    Debug.LogWarning("[ShieldLights] No controller below " + mount.name);
                foreach (var device in devices)
                {
                    if (!device || device.LightMod == null || !device.gameObject.activeInHierarchy)
                    {
                        Debug.LogWarning("[ShieldLights] Inactive or unbound device");
                        continue;
                    }
                    var mod = device.LightMod;
                    string State()
                    {
                        var status = "";
                        foreach (var beam in device.GetComponentsInChildren<LaserBeam>(true))
                            if (beam && beam.isActiveAndEnabled)
                                status += $" laser={beam.transform.parent.name} local={beam._isYourPlayer} forward={beam.transform.forward}";
                        foreach (var light in device.GetComponentsInChildren<Light>(true))
                            if (light && light.type == LightType.Spot && light.isActiveAndEnabled)
                                status += $" spot={light.transform.parent.name} intensity={light.intensity} forward={light.transform.forward}";
                        return status.Length == 0 ? " none" : status;
                    }
                    string before = State();
                    if (pass == LightCheck.Draw || (mod.IsActive && before == " none"))
                    {
                        device.SetPointOfView(EPointOfView.FirstPerson);
                        device.UpdateBeams(true);
                    }
                }
            }
            catch (Exception error)
            {
                Debug.LogWarning("[ShieldLights] " + error.Message);
            }
        }

        Transform pendingPistol;
        Quaternion placedGunRotation;
        internal void FinishPistolGrip(LimbIK right)
        {
            var root = pendingPistol;
            pendingPistol = null;
            var wrist = right.solver.bone3.transform;
            if (!root || !wrist || !calibratedMarker || wrist.IsChildOf(root)
                || !calibratedMarker.IsChildOf(root)) return;
            PlacePistol(root, wrist.position, root.InverseTransformPoint(calibratedMarker.position));
            if (UsesLocalGripPass)
            {
                if (beamMount != root)
                {
                    beamMount = root;
                    pistolBeams = root.GetComponentsInChildren<LaserBeam>(true).ToArray();
                }
            }
            if (lightCheck != LightCheck.None && draw >= 1f && owner.IsYourPlayer)
            {
                var pass = lightCheck;
                lightCheck = LightCheck.None;
                CheckSidearmLights(root, pass);
            }
        }

        void PlacePistol(Transform root, Vector3 wrist, Vector3 gripInWeapon)
        {
            var parent = root.parent;
            if (!parent) return;
            movedRoot = root;
            originalLocal = root.localPosition;
            originalRot = root.localRotation;
            // Viewmodel depth scaling is nonuniform. Rotate the grip in parent space
            // before applying that scale, otherwise the old weapon pose leaks into the offset.
            var turn = Quaternion.Inverse(parent.rotation) * placedGunRotation;
            var offset = turn * Vector3.Scale(root.localScale, gripInWeapon);
            root.SetLocalPositionAndRotation(parent.InverseTransformPoint(wrist) - offset, turn);
            writtenLocal = root.localPosition;
            writtenRot = root.localRotation;
        }

        readonly SidearmFingers sidearmFingers = new SidearmFingers();
        Transform gripSearchRoot, namedGrip;
        Transform ResolveRightMarker(Player.FirearmController gun, Transform candidate)
        {
            var root = gun.WeaponRoot;
            if (!root) return candidate;
            if (candidate && candidate.name == "weapon_R_IK_marker" && candidate.IsChildOf(root))
                return candidate;
            if (gripSearchRoot != root || (namedGrip && !namedGrip.IsChildOf(root)))
            {
                gripSearchRoot = root;
                namedGrip = null;
                foreach (var part in root.GetComponentsInChildren<Transform>(true))
                    if (part.name == "weapon_R_IK_marker") { namedGrip = part; break; }
            }
            return namedGrip ? namedGrip : candidate;
        }

        void TargetRightHand(
            Player.FirearmController gun,
            Transform marker,
            LimbIK right,
            Quaternion facing,
            ref Vector3 wrist
        )
        {
            if (!marker)
                return;
            if (calibratedMarker != marker || !calibratedRoot || !marker.IsChildOf(calibratedRoot))
            {
                var links = marker.GetComponentInParent<TransformLinks>();
                var model = links
                    ? links.GetTransformOutOfRangeSafe(ECharacterWeaponBones.weapon)
                    : null;
                var mount = model && marker.IsChildOf(model) ? model : gun.WeaponRoot;
                if (!mount || !model || !marker.IsChildOf(mount))
                    return;
                var forward = gun.WeaponDirection;
                var up = Vector3.ProjectOnPlane(model.forward, forward);
                if (forward.sqrMagnitude < .001f || up.sqrMagnitude < .001f)
                    return;
                rootFromAim =
                    Quaternion.Inverse(Quaternion.LookRotation(forward, up)) * mount.rotation;
                wristFromRoot = Quaternion.Inverse(mount.rotation) * marker.rotation;
                localGrip = mount.InverseTransformPoint(marker.position);
                calibratedRoot = mount;
                calibratedMarker = marker;
            }
            var root = calibratedRoot;
            var motion = ShieldMotion.WristDelta(pose);
            float tuck = EaseMagazinePose(magazinePose);
            if (tuck > 0f)
            {
                // Absolute muzzle basis: the carry track already points steeply upward.
                var lowered = Quaternion.Euler(48f, 13f, -22f);
                motion = Quaternion.Slerp(motion, lowered, EaseMagazinePose(Mathf.Min(1f, magazinePose * 1.32f)));
            }
            if (pistolStride != Vector3.zero)
                motion = Quaternion.Euler(-pistolStride.y * 95f, pistolStride.x * 85f,
                    -pistolStride.x * 120f) * motion;
            var nativeGrip = marker.position;
            var turn = Quaternion.identity;
            float nativeWeight = owner.FirstPersonPointOfView || Shields.IsVant(shield) ? sprintWeaponBasis.NativeWeight : 1f;
            if (owner.FirstPersonPointOfView && (stowing || draw < 1f))
                nativeWeight *= stowing ? 1f - Mathf.SmoothStep(0f, 1f, holster * 6f) : Mathf.SmoothStep(0f, 1f, draw);
            if (
                nativeWeight > 0f
                && !MagazineReloadActive
                && (owner.FirstPersonPointOfView ? nativeMotionFrame == Time.frameCount
                    : nativeMotionFrame >= 0 && Time.frameCount - nativeMotionFrame <= 1)
            )
            {
                turn = Quaternion.Slerp(Quaternion.identity, nativeTurn, nativeWeight);
                var radius = nativeGrip - pivotAfter;
                wrist += pivotTravel * nativeWeight + radius - Quaternion.Inverse(turn) * radius;
            }
            placedGunRotation = turn * facing * motion * rootFromAim;
            // Draw and idle share the solved wrist, including frames outside IK reach.
            if (owner.FirstPersonPointOfView)
                pendingPistol = root;
            else
                PlacePistol(root, wrist, localGrip);
            right.solver.SetIKRotation(placedGunRotation * wristFromRoot);
            right.solver.IKRotationWeight = 1;
        }

        Quaternion carryFacing;
        int carryFrame = -1;

        Quaternion UpdateCarryFacing()
        {
            var target = owner.HandsRotation;
            if (
                carryFrame < 0
                || Time.frameCount - carryFrame > 2
                || Quaternion.Angle(carryFacing, target) > 75f
            )
                carryFacing = target;
            else if (carryFrame != Time.frameCount)
                carryFacing = Quaternion.Slerp(
                    carryFacing,
                    target,
                    1f - Mathf.Exp(-14f * Time.deltaTime)
                );
            carryFrame = Time.frameCount;
            return carryFacing;
        }

        internal struct ArmTranslation
        {
            Transform bone;
            Vector3 before,
                after;

            internal void Apply(Transform target, Vector3 worldOffset)
            {
                bone = target;
                before = bone.localPosition;
                bone.position += worldOffset;
                after = bone.localPosition;
            }

            internal void Restore()
            {
                if (bone && (bone.localPosition - after).sqrMagnitude < 1e-12f)
                    bone.localPosition = before;
                bone = null;
            }
        }

        internal struct GripPlacement
        {
            ArmTranslation arm,
                palm;
            Transform rotated;
            Quaternion before,
                after;

            internal void Restore()
            {
                if (rotated && Quaternion.Angle(rotated.localRotation, after) < .01f)
                    rotated.localRotation = before;
                rotated = null;
                palm.Restore();
                arm.Restore();
            }

            internal void AlignWrist(Transform wrist, Quaternion target)
            {
                rotated = wrist;
                before = wrist.localRotation;
                wrist.rotation = target;
                after = wrist.localRotation;
            }

            internal void Apply(LimbIK limb, ShieldPose sample, Quaternion basis, float scale)
            {
                if (
                    sample.GripArmPosition == Vector3.zero
                    && sample.GripPalmPosition == Vector3.zero
                    && sample.GripPalmRotation == Quaternion.identity
                )
                    return;
                var wrist = limb.solver.bone3.transform;
                arm.Apply(limb.solver.bone1.transform, basis * (sample.GripArmPosition * scale));
                palm.Apply(wrist, basis * (sample.GripPalmPosition * scale));
                rotated = wrist;
                before = wrist.localRotation;
                wrist.rotation =
                    basis * sample.GripPalmRotation * Quaternion.Inverse(basis) * wrist.rotation;
                after = wrist.localRotation;
            }
        }

        ArmTranslation leftTranslation,
            rightTranslation;

        internal void RestoreArmOffsets()
        {

            leftTranslation.Restore();
            rightTranslation.Restore();
        }

        internal void RestoreRoot()
        {
            if (movedRoot)
            {
                if ((movedRoot.localPosition - writtenLocal).sqrMagnitude < 1e-10f)
                    movedRoot.localPosition = originalLocal;
                if (Quaternion.Angle(movedRoot.localRotation, writtenRot) < .01f)
                    movedRoot.localRotation = originalRot;
            }
            movedRoot = null;
        }

        bool UseSprintGrip => owner.FirstPersonPointOfView && sprintBlend > 0f &&
            draw >= 1f && !stowing && !MagazineReloadActive;
        ShieldPose SupportPose => Shields.IsG52(shield) ? G52Pose.Hand : UseSprintGrip ? tracks[48] : pose;

        internal void PoseLeftHand(LimbIK limb)
        {
            if (!positioned || !prop || lastSolved != Time.frameCount)
                return;
            PoseFingers(limb, SupportPose, poseFacing, Quaternion.identity, false, ref fingerRoot, digits);
            if (brace < 1f && HasSidearm && owner.FirstPersonPointOfView && !owner.IsInventoryOpened)
                sidearmFingers.Apply();
        }

        static void FindDigits(Transform wrist, ref Transform fingerRoot, Transform[] digits)
        {
            if (fingerRoot != wrist)
            {
                fingerRoot = wrist;
                Array.Clear(digits, 0, digits.Length);
                foreach (var t in wrist.GetComponentsInChildren<Transform>(true))
                {
                    for (int i = 0; i < digits.Length; i++)
                        if (t.name == "Base HumanLDigit" + (i / 3 + 1) + (i % 3 + 1))
                            digits[i] = t;
                }
            }
        }

        static void CurlGrip(Transform[] digits)
        {
            for (int i = 0; i < digits.Length; i++)
                if (digits[i])
                    digits[i].localRotation = Rk2CommonGrip[i];
        }

        internal static void PoseFingers(
            LimbIK limb,
            ShieldPose pose,
            Quaternion poseFacing,
            Quaternion leftWristTurn,
            bool useVerticalGrip,
            ref Transform fingerRoot,
            Transform[] digits
        )
        {
            var wrist = limb.solver.bone3.transform;
            if (!wrist)
                return;
            FindDigits(wrist, ref fingerRoot, digits);
            if (!digits[3] || !digits[6] || !digits[12])
                return;
            var src = Quaternion.LookRotation(
                digits[6].position - wrist.position,
                digits[3].position - digits[12].position
            );
            var dst = Quaternion.LookRotation(
                pose.Fingers[6] - pose.Left,
                pose.Fingers[3] - pose.Fingers[12]
            );
            wrist.rotation =
                leftWristTurn * poseFacing * dst * Quaternion.Inverse(src) * wrist.rotation;
            if (useVerticalGrip)
            {
                CurlGrip(digits);
                return;
            }

            for (int i = 0; i < digits.Length; i++)
            {
                if (i % 3 == 2 || !digits[i] || !digits[i + 1])
                    continue;
                var axis = digits[i + 1].position - digits[i].position;
                var target = poseFacing * (pose.Fingers[i + 1] - pose.Fingers[i]);
                if (target.sqrMagnitude > 1e-8f)
                    digits[i].rotation =
                        Quaternion.FromToRotation(axis, target) * digits[i].rotation;
            }
        }

        // Left-hand Common GripPose from the stock Zenit RK-2 prefab, in named digit order.
        static readonly Quaternion[] Rk2CommonGrip =
        {
            new Quaternion(0.776869655f, 0.272414804f, 0.220196530f, 0.523237228f),
            new Quaternion(0.125688434f, -0.010160738f, 0.089953892f, 0.987930954f),
            new Quaternion(-0.040235329f, -0.020030439f, 0.375247002f, 0.925834596f),
            new Quaternion(0.013230244f, -0.146810323f, 0.201949969f, 0.968239605f),
            new Quaternion(-0.003551278f, -0.025733517f, 0.634210229f, 0.772724152f),
            new Quaternion(0.000172512f, -0.000559060f, 0.418806553f, 0.908075333f),
            new Quaternion(-0.024295481f, -0.119804770f, 0.407696366f, 0.904897928f),
            new Quaternion(0.007272294f, -0.006157482f, 0.621790648f, 0.783125579f),
            new Quaternion(0.000049967f, -0.000578258f, 0.444746792f, 0.895656168f),
            new Quaternion(-0.022346625f, -0.123003371f, 0.454016417f, 0.882179081f),
            new Quaternion(-0.023056494f, 0.014732227f, 0.575415313f, 0.817403555f),
            new Quaternion(-0.059286632f, -0.011091916f, 0.443422765f, 0.894280910f),
            new Quaternion(-0.033152774f, -0.121300846f, 0.455924869f, 0.881089985f),
            new Quaternion(-0.119458824f, -0.046463005f, 0.608341098f, 0.783257306f),
            new Quaternion(-0.000295921f, -0.000058905f, 0.397774220f, 0.917483330f),
        };

        static bool editorChecked;
        static Action<string, string, string, Transform, Quaternion> editShieldPose;

        void UpdateShieldEditor(Quaternion basis)
        {
            if (!owner || !owner.IsYourPlayer || shield == null)
                return;

            if (editShieldPose == null)
            {
                if (editorChecked) return;
                editorChecked = true;
                const string editorGuid = "team.aminus.animation-offsets.client";
                if (
                    !BepInEx.Unity.IL2CPP.IL2CPPChainloader.Instance.Plugins.TryGetValue(
                        editorGuid,
                        out var editor
                    ) || editor.Instance == null
                )
                    return;

                var signature = new[]
                {
                    typeof(string),
                    typeof(string),
                    typeof(string),
                    typeof(Transform),
                    typeof(Quaternion),
                };
                var method = editor
                    .Instance.GetType()
                    .GetMethod(
                        "ApplyItemPose",
                        BindingFlags.Public | BindingFlags.Static,
                        null,
                        signature,
                        null
                    );
                if (method == null)
                    return;

                editShieldPose =
                    (Action<string, string, string, Transform, Quaternion>)
                        Delegate.CreateDelegate(
                            typeof(Action<string, string, string, Transform, Quaternion>),
                            method
                        );
            }

            string phase =
                stowing ? "Holster"
                : draw < 1f ? "Draw"
                : MagazineReloadActive ? "Reload"
                : owner.Physical.Sprinting ? "Sprint"
                : extending ? "Aim"
                : "Hold";
            editShieldPose(shield.TemplateId.ToString(), phase, "Shield", prop.transform, basis);
        }

        Player.AbstractHandsController depthHands;

        // Use the uncompressed first-person rig while this shield owns the hands.
        // The player's camera and the saved FOV compensation remain untouched.
        void UpdateViewDepth()
        {
            if (!owner.IsYourPlayer || !owner.FirstPersonPointOfView || !Ready())
            {
                ReleaseViewDepth();
                return;
            }
            var hands = owner.HandsController;
            var bones = owner.PlayerBones;
            var motion = owner.ProceduralWeaponAnimation;
            if (hands == null || !bones || !motion || !hands.HandsHierarchy?.Self) return;
            if (!Shields.SameNative(depthHands, hands) ||
                !Mathf.Approximately(owner.RibcageScaleCurrent, 1f) ||
                !Mathf.Approximately(owner.RibcageScaleCurrentTarget, 1f))
            {
                depthHands = hands;
                owner.RestoreRibcageScale();
                owner.RibcageScaleCurrent = 1f;
                motion.SetFovParams(1f);
            }
            // Native animation can rewrite the transforms without changing the cached scale.
            NeutralDepth(bones.Ribcage.Original);
            NeutralDepth(hands.HandsHierarchy.Self);
            NeutralDepth(bones.Weapon_Root_Third);
        }

        static void NeutralDepth(Transform root)
        {
            if (!root) return;
            var scale = root.localScale;
            if (!Mathf.Approximately(scale.z, 1f))
                root.localScale = new Vector3(scale.x, scale.y, 1f);
        }

        void ReleaseViewDepth()
        {
            if (depthHands == null) return;
            depthHands = null;
            if (owner && owner.ProceduralWeaponAnimation &&
                Mathf.Approximately(owner.RibcageScaleCurrentTarget, 1f))
                owner.SetCompensationScale(owner.FirstPersonPointOfView &&
                    owner.HandsController?.HandsHierarchy?.Self != null);
        }

        // Neutral shoulder midpoint expressed in the native PMC skeleton's torso coordinates.
        static readonly Vector3 ChestShoulderCenter = new Vector3(-.1374988f, .0218492f, .0007616f);
        static readonly Vector3 SpineShoulderCenter = new Vector3(-.470874f, .059452f, -.000630f);

        Transform beamMount;
        LaserBeam[] pistolBeams;
        int gaitFrame = -1;
        Vector3 gaitRoot, gaitNeutral, gaitOffset, pistolStride;
        float stridePhase;
        Vector3 lastGaitSway;

        // Sample the native eye excursion relative to the moving player once the
        // camera has settled. Only the gait contribution is band limited.
        Vector3 StepSway(Vector3 eye)
        {
            if (gaitFrame == Time.frameCount)
                return lastGaitSway;
            var origin = owner.transform.position;
            var lateral = Vector3.Cross(Vector3.up, lastFacing * Vector3.forward).normalized;
            var relative = eye - origin;
            var sample = new Vector3(Vector3.Dot(lateral, relative), relative.y, 0f);
            var travel = origin - gaitRoot;
            travel.y = 0;
            float dt = Time.deltaTime;
            if (gaitFrame != Time.frameCount - 1 || dt <= 0f || dt > .1f || travel.sqrMagnitude > .64f)
            {
                gaitNeutral = sample;
                stridePhase = 0f;
                gaitOffset = Vector3.zero;
            }
            else
            {
                gaitNeutral = Vector3.Lerp(gaitNeutral, sample, 1f - Mathf.Exp(-5f * dt));
                var stride = Mathf.Clamp01(travel.magnitude / (dt * 1.6f));
                stridePhase = (stridePhase + travel.magnitude * (2f * Mathf.PI / 3.2f)) % (2f * Mathf.PI);
                var excursion = Vector3.ClampMagnitude(gaitNeutral - sample, .036f);
                var gain = Mathf.Lerp(.35f, .55f, sprintBlend) * (1f - .55f * extension);
                gaitOffset = Vector3.Lerp(gaitOffset, excursion * (gain * stride), 1f - Mathf.Exp(-24f * dt));
            }
            gaitRoot = origin;
            gaitFrame = Time.frameCount;
            return lastGaitSway = lateral * gaitOffset.x + Vector3.up * gaitOffset.y;
        }

        internal void RefreshPistolBeam()
        {
            if (pistolBeams == null || !beamMount || movedRoot != beamMount) return;
            foreach (var beam in pistolBeams)
            {
                if (!beam || !beam.isActiveAndEnabled || !beam.transform.IsChildOf(beamMount)) continue;
                var info = beam._beamInfo;
                if (info == null) continue;
                var matrix = info.BeamTransform;
                var start = new Vector3(matrix.m03, matrix.m13, matrix.m23);
                // If native LateUpdate ran before the final grip, recompute the
                // emitter and the hit point together with the game's own code.
                if ((start - beam.transform.position).sqrMagnitude > 1e-8f)
                    beam.LateUpdate();
            }
        }

        Transform anchorEye;
        internal bool UsesLocalGripPass => anchorEye && owner && owner.IsYourPlayer && owner.FirstPersonPointOfView;

        Vector3 PanePoint(ShieldPose frame) =>
            frame.GroupPlacement + frame.Shield + frame.ShieldRotation * paneCenter;

        Vector3 WindowViewOrigin(Quaternion facing)
        {
            var point = PanePoint(tracks[48]);
            if (!stowing && draw >= 1f)
            {
                // Keep the pane level during sprint and both transitions.
                // Pitch, depth and the separate gait sway still follow the animation.
                var sprint = MagazineReloadActive ? 0f : Mathf.SmoothStep(0f, 1f, sprintBlend);
                var travel = (PanePoint(tracks[179]) - point) * sprint;
                travel.y = 0f;
                point = PanePoint(pose) - travel;
            }
            const float eyeDepth = .04f;
            var depth = point.z - eyeDepth;
            var forward = facing * Vector3.forward;
            // Only accommodate small view / weapon differences. Free look must
            // not drag the entire arm rig around the player.
            var sight = Vector3.ClampMagnitude((anchorEye.forward - forward) * depth, .035f);
            return facing * new Vector3(-point.x, -point.y, -eyeDepth) + sight;
        }

        Vector3 ShieldAnchor(Vector3 animatedCenter, Quaternion facing)
        {
            anchorEye = null;
            if (owner.IsYourPlayer && owner.FirstPersonPointOfView)
            {
                var camera = Camera.main;
                anchorEye = camera ? camera.transform : owner.CameraPosition;
                if (anchorEye)
                {
                    var sampledAnchor = anchorEye.position;
                    return sampledAnchor + (smallVant
                        ? facing * new Vector3(0f, -.16f, -.04f)
                        : WindowViewOrigin(facing));
                }
            }
            if (!HasSidearm) return animatedCenter;
            var bones = owner.PlayerBones;
            var chest = bones && bones.Neck ? bones.Neck.parent : null;
            bool useChest = chest && chest.name == "Base HumanSpine3";
            var anchorChest = useChest ? chest : (bones ? bones.Spine1 : null);
            var chestCenter = useChest ? ChestShoulderCenter : SpineShoulderCenter;
            return anchorChest ? anchorChest.TransformPoint(chestCenter) : animatedCenter;
        }

        // Hand back the controller before the next native pose, never between
        // VisualPass and the late arms pass in the frame that lowers the shield.
        internal void FinishStowBeforeVisuals()
        {
            if (stowing && stowEndFrame >= 0 && Time.frameCount > stowEndFrame)
                CompleteStow();
        }

        void CompleteStow()
        {
            if (pistol != null && Ready())
                FullyLowered = owner.HandsController?.TryCast<Player.FirearmController>();
            var next = afterStow;
            afterStow = cancelSwitch = null;
            Stow();
            next?.Invoke();
        }

        static void SetBend(LimbIK limb, Vector3 shoulder, Vector3 elbow, Vector3 wrist)
        {
            var normal = Vector3.Cross(elbow - shoulder, wrist - shoulder);
            if (normal.sqrMagnitude < 1e-10f) return;
            limb.solver.bendModifier = IKSolverLimb.BendModifier.Custom;
            limb.solver.bendModifierWeight = 0f;
            limb.solver.bendNormal = normal.normalized;
        }

        internal void Solve(LimbIK left, LimbIK right, Transform marker)
        {
            if (!Active || !left.solver.bone1.transform || !right.solver.bone1.transform)
                return;
            RestoreRoot();
            RestoreArmOffsets();
            var view = owner.PlayerBody?.GetSlotViewByItem(shield)?.Model;
            if (view)
            {
                slung = view.GetComponent<ShieldDisplay>();
                if (slung && slung.Visual)
                    slung.Visual.SetActive(false);
            }
            UpdateViewDepth();
            var facing = UpdateCarryFacing();
            if (owner.FirstPersonPointOfView && !stowing && draw >= 1f)
            {
                bool running = owner.Physical.Sprinting;
                sprintBlend = Mathf.MoveTowards(sprintBlend, running ? 1f : 0f,
                    Time.deltaTime / (running ? .19f : .24f));
            }
            var nativeGun = NativeSight ? owner.HandsController?.TryCast<Player.FirearmController>() : null;
            if (nativeGun != null) marker = ResolveRightMarker(nativeGun, marker);
            bool sight = nativeGun != null && marker && nativeGun.IsAiming && !MagazineReloadActive
                && !stowing && draw >= 1f && !owner.Physical.Sprinting;
            if (nativeGun != null && marker)
                brace = sightTransition.Sample(owner.ProceduralWeaponAnimation, sight, brace);
            else if (brace != 0f)
            {
                brace = 0f;
                sightTransition = default;
            }
            float blend = brace;
            Evaluate();
            var leftRoot = left.solver.bone1.transform;
            var rightRoot = right.solver.bone1.transform;
            var shoulder = ShieldAnchor((leftRoot.position + rightRoot.position) * .5f, facing)
                + facing * pose.GroupPlacement;
            var sharedSway = anchorEye ? StepSway(anchorEye.position) * (1f - brace) : Vector3.zero;
            shoulder += sharedSway;
            float run = anchorEye && !MagazineReloadActive && !stowing && draw >= 1f
                ? sprintBlend * (1f - brace) : 0f;
            // Distance, not wall time, drives the free hand. The shield retains its eye-relative gait.
            pistolStride = run * new Vector3(.014f * Mathf.Sin(stridePhase),
                .019f * Mathf.Sin(2f * stridePhase - .6f), .012f * Mathf.Cos(stridePhase));
            var rightSway = facing * pistolStride - sharedSway * run;
            // The native holster and draw offsets belong to the unshielded pistol.
            var weaponRig = owner.ProceduralWeaponAnimation?.HandsContainer?.WeaponRootAnim;
            sprintWeaponBasis.Resolve(facing, weaponRig ? weaponRig.rotation : facing, LockSprintArms,
                owner.FirstPersonPointOfView && draw >= 1f && !stowing ? sprintBlend : -1f);
            var frame = new ShieldPoseFrame(pose, shoulder, facing, ShieldMotion.FatigueRotation(fatigue), 1f);

            // Both shoulder roots use the same chest reference as the authored tracks.
            var upper = frame.Upper + rightSway * .2f;
            var support = shoulder - (upper - shoulder);
            leftTranslation.Apply(leftRoot, support - leftRoot.position);
            upper = Vector3.Lerp(upper, rightRoot.position, blend);
            if (brace < 1f) rightTranslation.Apply(rightRoot, upper - rightRoot.position);
            Vector3 l = frame.Left;
            Vector3 elbow = frame.Elbow + rightSway * .65f;
            Vector3 r = frame.Right + rightSway;
            poseFacing = frame.LeftBasis;
            // Rotate about the body centre when fatigued, keeping the hand and shield together.
            var offset = (facing * pose.ShieldRotation) * modelCenter - frame.Rotation * modelCenter;
            l += offset;
            var position = frame.ShieldPosition + offset;
            var rotation = frame.Rotation;
            // Blend the shield rigidly around each model's own grip. Interpolating
            // two world points independently cuts across the arc during sprint.
            if (UseSprintGrip && !Shields.IsG52(shield))
            {
                var hold = tracks[48];
                var inverse = Quaternion.Inverse(hold.ShieldRotation);
                l = position + rotation * (inverse * (hold.Left - hold.Shield));
                poseFacing = rotation * inverse;
            }
            if (Shields.IsG52(shield))
            {
                G52Pose.Place(ref position, ref rotation, facing, blend,
                    blend > 0f ? marker.position : Vector3.zero, 1f);
                l = position + rotation * G52Pose.Wrist;
                poseFacing = rotation * G52Pose.Grip;
            }
            else if (smallVant && blend > 0f)
            {
                ShieldSight.PlaceLm(ref position, ref rotation, ref l, ref poseFacing,
                    facing, blend, marker.position, 1f, shield.TemplateId == "692340510000000000000004");
            }
            if (magazinePose > 0f && !stowing)
            {
                // Rotate the whole support assembly around the handle, including G52.
                float phase = ReloadProgress * Mathf.PI * 2f;
                float weight = EaseMagazinePose(magazinePose);
                float rock = Mathf.Sin(2f * phase);
                float dip = Mathf.Sin(3f * phase);
                var pivot = l;
                var tilt = facing * Quaternion.Euler(.85f * dip * weight, .45f * rock * weight,
                    1.15f * rock * weight) * Quaternion.Inverse(facing);
                l += facing * new Vector3(.006f * rock, .005f * dip - .004f, .004f * rock) * weight;
                position = l + tilt * (position - pivot);
                rotation = tilt * rotation;
                poseFacing = tilt * poseFacing;
            }
            prop.transform.SetPositionAndRotation(position, rotation);
            if (!prop.activeSelf) prop.SetActive(true);
            UpdateShieldEditor(facing);
            var supportElbow = Shields.IsG52(shield)
                ? support + facing * new Vector3(-.115f, -.24f, .13f) : frame.LeftElbow;
            SetBend(left, support, supportElbow, l);
            if (magazinePose > 0f && !stowing)
            {
                float tuck = EaseMagazinePose(magazinePose);
                float arc = 4f * tuck * (1f - tuck);
                r +=
                    facing
                    * (
                        new Vector3(.048f, -.32f, -.115f) * tuck
                        + new Vector3(.054f, .015f, -.066f) * arc
                    );
                elbow += facing * (new Vector3(.09f, -.13f, -.095f) * tuck);
            }
            pendingPistol = null;
            if (pistol != null && owner.HandsController?.TryCast<Player.FirearmController>() is Player.FirearmController gun)
            {
                if (owner.FirstPersonPointOfView)
                    marker = ResolveRightMarker(gun, marker);
                if (owner.FirstPersonPointOfView)
                    sidearmFingers.Bind(marker, right.solver.bone3.transform);
                if (brace < 1f)
                {
                    TargetRightHand(gun, marker, right, facing, ref r);
                    if (blend > 0f && pendingPistol)
                    {
                        r = Vector3.Lerp(r, marker.position, blend);
                        r = ShieldSight.ClearRim(r, position, rotation, facing, blend);
                        placedGunRotation = Quaternion.Slerp(placedGunRotation, pendingPistol.rotation, blend);
                        right.solver.SetIKRotation(placedGunRotation * wristFromRoot);
                    }
                }
            }
            if (brace < 1f)
            {
                SetBend(right, upper, elbow, r);
                right.solver.IKPositionWeight = 1;
                right.solver.SetIKPosition(r);
            }
            left.solver.IKPositionWeight = 1;
            if (owner.FirstPersonPointOfView)
                left.solver.IKRotationWeight = 0f;
            left.solver.SetIKPosition(l);
            lastSolved = Time.frameCount;
            lastFacing = facing;
            positioned = true;
            if (!reportedAim && extension >= 1f && HasSidearm)
            {
                reportedAim = true;
                lightCheck = LightCheck.Aim;
            }
            displayedExtension = Mathf.Max(extension, brace);
        }
    }
}
