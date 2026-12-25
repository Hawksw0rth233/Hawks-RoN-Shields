using System;
using System.Collections.Generic;

using System.Threading.Tasks;
using EFT;
using EFT.CameraControl;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using EFT.UI.WeaponModding;
using HarmonyLib;
using UnityEngine;

namespace Hawks.RonShields
{
    public sealed class ShieldItemPreview : MonoBehaviour
    {
        private sealed class HookShieldRepairAction(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(Weapon __instance, ref Il2CppSystem.Collections.Generic.IEnumerable<EItemInfoButton> __result) => ShieldRepairAction(__instance, ref __result);
        }

        private sealed class HookUseShieldPartIcon(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static void Prefix(ref Item __0) => UseShieldPartIcon(ref __0);
        }

        private sealed class HookGridCondition(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(GridItemView __instance) => GridCondition(__instance);
        }

        private sealed class PanelRows
        {
            internal Item Item;
            internal Il2CppSystem.Collections.Generic.List<ItemAttribute> Original, Temporary;
        }

        private sealed class HookPanelRows(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [SPTushonka.Reflection.Patching.PatchPrefix]
            static void Prefix(EFT.UI.ItemSpecificationPanel __instance, out PanelRows __state)
            {
                __state = null;
                var item = __instance._item;
                if (!IsShield(item)) return;
                var rows = PageAttributes(item);
                if (rows == null || Shields.SameNative(rows, item.Attributes)) return;
                __state = new PanelRows { Item = item, Original = item.Attributes, Temporary = rows };
                item.Attributes = rows;
            }

            [SPTushonka.Reflection.Patching.PatchFinalizer]
            static void Restore(PanelRows __state)
            {
                if (__state != null && Shields.SameNative(__state.Item.Attributes, __state.Temporary))
                    __state.Item.Attributes = __state.Original;
            }
        }

        private sealed class HookPanelButtons(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;

            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(EFT.UI.ItemSpecificationPanel __instance, EFT.UI.ContextInteractions<EItemInfoButton> __0)
            {
                var item = __instance._item;
                if (!IsShield(item)) return true;
                var container = __instance._interactionButtonsContainer;
                if (!container) return true;
                var excluded = new Il2CppSystem.Collections.Generic.List<EItemInfoButton>();
                excluded.Add(EItemInfoButton.Inspect);
                ShieldButtons(item, ref excluded);
                container.SubMenuContainer = __instance.transform;
                container.Show(__0, null, excluded, item, null, false);
                return false;
            }
        }

        // Supply only this mod's two missing slot backgrounds. Actual part icons
        // continue to come from UseShieldPartIcon.
        static void RegisterShieldSlots()
        {
            var cache = EFT.Utilities.ResourcesCache._storage;
            if (cache == null) return;
            const string body = "Slots/mod_shield_body", window = "Slots/mod_shield_window";
            var needBody = !cache.ContainsKey(body) || cache[body] == null;
            var needWindow = !cache.ContainsKey(window) || cache[window] == null;
            if (!needBody && !needWindow) return;
            var plate = EFT.Utilities.ResourcesCache.Pop<Sprite>("Slots/armor_plate");
            if (!plate) return;
            if (needBody) cache[body] = plate;
            if (needWindow) cache[window] = plate;
        }

        private sealed class HookHideGunCondition(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static void Prefix(EFT.UI.ItemSpecificationPanel __instance)
            {
                if (IsShield(__instance._item)) RegisterShieldSlots();
            }
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(EFT.UI.ItemSpecificationPanel __instance) => HideGunCondition(__instance._item, __instance._charDurability, __instance._masteringPanel, __instance._charMastering, __instance._itemLabels);
        }


        private sealed class HookOneShield(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static bool Prefix(Slot __instance, Item __0, ref Diz.LanguageExtensions.Option<bool> __result) => OneShield(__instance, __0, ref __result);
        }

        private sealed class HookSlotBar(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(SlotItemView __instance) => SlotBar(__instance, __instance._durabilitySlider);
        }

        private sealed class HookOfferBar(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(RagfairOfferItemView __instance) => OfferBar(__instance);
        }

        private sealed class HookShieldOfferCondition(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static void Prefix(EFT.UI.Ragfair.OfferItemDescription __instance, ref EItemAttributeId iconType, ref float value, ref float maxValue, ref string textColor) => ShieldOfferCondition(__instance._offer, ref iconType, ref value, ref maxValue, ref textColor);
        }

        private sealed class HookUseShieldSpriteModel(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static void Prefix(Item item, ref ItemIconCreator.SpriteFactory spriteFactory) => UseShieldSpriteModel(item, ref spriteFactory);
        }

        private sealed class HookCaption(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static void Prefix(GridItemView __instance, ref string __0) => Caption(__instance, ref __0);
        }

        private sealed class HookIconHash(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(Item __0, ref int __result) => IconHash(__0, ref __result);
        }

        private sealed class HookFaceCamera(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPrefix]
            static void Prefix(GameObject __0, Camera __1, PreviewPivot.IconSettings __3) => FaceCamera(__0, __1, __3);
        }

        private sealed class HookIncludeRepairableShield(System.Reflection.MethodBase target) : SPTushonka.Reflection.Patching.ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() => target;
            [SPTushonka.Reflection.Patching.PatchPostfix]
            static void Postfix(Item __0, ref bool __result) => IncludeRepairableShield(__0, ref __result);
        }

        public ShieldItemPreview(System.IntPtr pointer) : base(pointer) { }

        internal static void Install()
        {
            new HookShieldRepairAction(AccessTools.PropertyGetter(typeof(Weapon), nameof(Weapon.ItemInteractionButtons))).Enable();
            new HookUseShieldPartIcon(AccessTools.Method(typeof(ItemViewFactory), nameof(ItemViewFactory.LoadItemIcon))).Enable();
            new HookGridCondition(AccessTools.Method(typeof(GridItemView), "SetItemValue")).Enable();
            new HookPanelRows(AccessTools.Method(typeof(EFT.UI.ItemSpecificationPanel), "RecreateAttributeBars")).Enable();
            new HookPanelButtons(AccessTools.Method(typeof(EFT.UI.ItemSpecificationPanel), "InitInteractionButtonsPanel")).Enable();
            new HookHideGunCondition(AccessTools.Method(typeof(EFT.UI.ItemSpecificationPanel), "UpdateInfoWindowParameters")).Enable();
            new HookOneShield(AccessTools.Method(typeof(Slot), "CheckConflictingItems")).Enable();
            new HookSlotBar(AccessTools.Method(typeof(SlotItemView), "ValidateDurability")).Enable();
            new HookOfferBar(AccessTools.Method(typeof(RagfairOfferItemView), "OnBeingExaminedChanged")).Enable();
            new HookShieldOfferCondition(AccessTools.Method(typeof(EFT.UI.Ragfair.OfferItemDescription), "AddCounter")).Enable();


            new HookUseShieldSpriteModel(AccessTools.Method(typeof(ItemIconCreator), nameof(ItemIconCreator.RenderModel))).Enable();
            new HookCaption(AccessTools.Method(typeof(GridItemView), "SetInscription")).Enable();
            new HookIconHash(AccessTools.Method(typeof(IconsHash), "GetItemHash", new[] { typeof(Item) })).Enable();
            new HookFaceCamera(AccessTools.Method(typeof(ItemIconCreator), "PoseModelByPivot")).Enable();
        }

        internal static Il2CppSystem.Threading.Tasks.Task<T> Bridge<T>(System.Threading.Tasks.Task<T> pending)
        {
            var result = new Il2CppSystem.Threading.Tasks.TaskCompletionSource<T>();
            _ = FinishTask();
            return result.Task;
            async System.Threading.Tasks.Task FinishTask()
            {
                try { result.TrySetResult(await pending); }
                catch (System.OperationCanceledException) { result.TrySetCanceled(); }
                catch (System.Exception e) { result.TrySetException(new Il2CppSystem.Exception(e.ToString())); }
            }
        }
        static void UseShieldSpriteModel(Item item, ref ItemIconCreator.SpriteFactory spriteFactory)
        {
            var shield = Shields.Model(item);
            if (!shield)
                return;

            // The original renderer owns the task, donor model, and bundle lifetime.
            var render = spriteFactory;
            spriteFactory = (System.Func<GameObject, PreviewPivot, Il2CppSystem.Threading.Tasks.Task<Sprite>>)((model, pivot) => Bridge(RenderShield(model, pivot)));
            async System.Threading.Tasks.Task<Sprite> RenderShield(GameObject donor, PreviewPivot donorPivot)
            {
                if (!shield)
                    return await render.Invoke(donor, donorPivot);

                var visual = Create(shield);
                try
                {
                    foreach (var part in visual.GetComponentsInChildren<Transform>(true))
                        part.gameObject.layer = donor.layer;

                    return await render.Invoke(visual, visual.GetComponent<PreviewPivot>());
                }
                finally
                {
                    Destroy(visual);
                }
            }
            ;
        }

        static GameObject Create(GameObject model)
        {
            var go = Instantiate(model);
            go.AddComponent<ShieldItemPreview>();
            var pivot = go.AddComponent<PreviewPivot>();
            pivot.pivotPosition = ShieldDisplay.DepthBounds(model).center;
            pivot.scale = Vector3.one;
            pivot.Icon.rotation = Quaternion.Euler(0, 180, 0);
            return go;
        }

        static void FaceCamera(GameObject __0, Camera __1, PreviewPivot.IconSettings __3)
        {
            if (!__0.GetComponent<ShieldItemPreview>())
                return;
            __3.rotation = Quaternion.LookRotation(-__1.transform.forward, __1.transform.up);
            __3.boundsScale = .88f;
        }

        static string Points(float current, float capacity) =>
            $"{Mathf.CeilToInt(current)}/{capacity}";

        static void GridCondition(GridItemView __instance)
        {
            if (!IsShield(__instance.Item))
                return;
            var hp = ShieldCondition.Load(__instance.Item);
            var item = __instance.Item;
            var label = __instance.ItemValue;
            if (!label) return;
            __instance.CurrentItemValue =
                hp.BodyMax + hp.WindowMax > 0
                    ? Points(
                        ShieldSettings.Total(item, hp.Body, hp.Window),
                        ShieldSettings.Total(item, hp.BodyMax, hp.WindowMax)
                    )
                    : "";
        }

        internal static bool IsShield(Item item) => item != null && Shields.Model(item);

        static void SlotBar(SlotItemView __instance, DurabilitySlider ____durabilitySlider)
        {
            if (IsShield(__instance.Item))
                ____durabilitySlider.ShowDurability = false;
        }

        static void ShieldOfferCondition(
            EFT.UI.Ragfair.Offer ____offer,
            ref EItemAttributeId iconType,
            ref float value,
            ref float maxValue,
            ref string textColor
        )
        {
            if (iconType != EItemAttributeId.Durability || !IsShield(____offer?.Item))
                return;
            iconType = EItemAttributeId.ArmorPoints;
        }

        static void OfferBar(RagfairOfferItemView view)
        {
            if (IsShield(view.Item) && view._durabilitySlider)
                view._durabilitySlider.ShowDurability = false;
        }

        static bool ShieldTemplate(Item item) => item != null &&
            (item.TemplateId == "692340510000000000000001"
             || item.TemplateId == "692340510000000000000002" || Shields.IsG52(item) || Shields.IsVant(item));

        static bool OneShield(
            Slot __instance,
            Item __0,
            ref Diz.LanguageExtensions.Option<bool> __result
        )
        {
            if (!(__instance.ParentItem?.TryCast<InventoryEquipment>() is InventoryEquipment equipment))
                return true;
            if (__0 != null && ShieldSettings.Backpack.Value)
            {
                var backpack = equipment.GetSlot(EquipmentSlot.Backpack);
                if (
                    (
                        Shields.SameNative(__instance, equipment.GetSlot(EquipmentSlot.FirstPrimaryWeapon))
                        || Shields.SameNative(__instance, equipment.GetSlot(EquipmentSlot.SecondPrimaryWeapon))
                    )
                    && ShieldTemplate(__0)
                    && backpack?.ContainedItem is Item pack
                )
                {
                    __result = new Slot.ConflictingItemError(__0, equipment, pack);
                    return false;
                }
                if (Shields.SameNative(__instance, backpack))
                {
                    var first = equipment.GetSlot(EquipmentSlot.FirstPrimaryWeapon)?.ContainedItem;
                    var second = equipment
                        .GetSlot(EquipmentSlot.SecondPrimaryWeapon)
                        ?.ContainedItem;
                    var shield =
                        ShieldTemplate(first) ? first
                        : ShieldTemplate(second) ? second
                        : null;
                    if (shield != null)
                    {
                        __result = new Slot.ConflictingItemError(__0, equipment, shield);
                        return false;
                    }
                }
            }
            if (!ShieldTemplate(__0))
                return true;
            foreach (var slot in equipment.Slots)
            {
                var other = slot.ContainedItem;
                if (Shields.SameNative(slot, __instance) || !ShieldTemplate(other) || other.Id == __0.Id)
                    continue;
                __result = new Slot.ConflictingItemError(__0, equipment, other);
                return false;
            }
            return true;
        }

        static void ShieldRepairAction(Weapon __instance, ref Il2CppSystem.Collections.Generic.IEnumerable<EItemInfoButton> __result)
        {
            if (HasRepairableShieldPart(__instance))
                __result = WithRepair(__result);
        }

        internal static void InstallQuickRepair(
            System.Reflection.Assembly assembly
        )
        {
            var type = assembly.GetType("UIFixes.RepairInteractions");
            var filter = type?.GetMethod(
                "IsRepairable",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic,
                null,
                new[] { typeof(Item) },
                null
            );
            if (filter?.ReturnType != typeof(bool))
                return;
            new HookIncludeRepairableShield(filter).Enable();
        }

        static void IncludeRepairableShield(Item __0, ref bool __result)
        {
            if (!__result && __0?.TryCast<Weapon>() is Weapon weapon)
                __result = HasRepairableShieldPart(weapon);
        }

        static bool HasRepairableShieldPart(Weapon item)
        {
            if (!IsShield(item) || item.GetItemComponent<ArmorHolderComponent>() == null)
                return false;
            foreach (var slot in item.Slots)
            {
                if (
                    (slot.ID == "mod_shield_body" || slot.ID == "mod_shield_window")
                    && slot.ContainedItem?.GetItemComponent<RepairableComponent>() != null
                )
                    return true;
            }
            return false;
        }

        static Il2CppSystem.Collections.Generic.IEnumerable<EItemInfoButton> WithRepair(
            Il2CppSystem.Collections.Generic.IEnumerable<EItemInfoButton> buttons)
        {
            var list = new Il2CppSystem.Collections.Generic.List<EItemInfoButton>();
            foreach (var button in buttons) list.Add(button);
            if (!list.Contains(EItemInfoButton.Repair)) list.Add(EItemInfoButton.Repair);
            return list.Cast<Il2CppSystem.Collections.Generic.IEnumerable<EItemInfoButton>>();
        }

        static void ShieldButtons(Item __3, ref Il2CppSystem.Collections.Generic.List<EItemInfoButton> __2)
        {
            if (!IsShield(__3))
                return;
            var exclusions =
                __2 == null ? new List<EItemInfoButton>() : new List<EItemInfoButton>(__2);
            exclusions.AddRange(
                new[]
                {
                    EItemInfoButton.EditBuild,
                    EItemInfoButton.CheckMagazine,
                    EItemInfoButton.LoadAmmo,
                    EItemInfoButton.UnloadAmmo,
                    EItemInfoButton.Reload,
                    EItemInfoButton.Load,
                    EItemInfoButton.Unload,
                    EItemInfoButton.Disassemble,
                    EItemInfoButton.ApplyMagPreset,
                    EItemInfoButton.TopUp,
                }
            );
            __2 = new Il2CppSystem.Collections.Generic.List<EItemInfoButton>();
            foreach (var option in exclusions) __2.Add(option);
        }

        static string Local(string en, string zh, string ja)
        {
            var lang = LocalizationManager.Instance.Culture ?? "en";
            if (lang == "ch" || lang.StartsWith("zh"))
                return zh;
            if (lang == "jp" || lang.StartsWith("ja"))
                return ja;
            return en;
        }

        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<
            Item,
            Il2CppSystem.Collections.Generic.List<ItemAttribute>
        > pages = new System.Runtime.CompilerServices.ConditionalWeakTable<
            Item,
            Il2CppSystem.Collections.Generic.List<ItemAttribute>
        >();

        static Il2CppSystem.Collections.Generic.List<ItemAttribute> PageAttributes(Item item) =>
            IsShield(item) ? pages.GetValue(item, MakeArmorRows) : item.Attributes;

        static string ClassSummary(Item item, ShieldCondition hp)
        {
            float body = ShieldSettings.Armor(item, false);
            float window = ShieldSettings.Armor(item, true);
            if (hp.WindowMax <= 0 || Mathf.Approximately(body, window))
                return body.ToString("0.#");
            return $"{body:0.#} / {window:0.#}";
        }

        static EFT.UI.MultiLineInfo ArmorBreakdown(Item item, ShieldCondition hp)
        {
            bool hasWindow = hp.WindowMax > 0;
            var lines = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<EFT.UI.SingleLineInfo>(
                hasWindow ? 2 : 1
            );
            float bodyClass = ShieldSettings.Armor(item, false);
            lines[0] = Part(false, bodyClass, hp.Body, hp.BodyMax);
            if (hasWindow)
                lines[1] = Part(true, ShieldSettings.Armor(item, true), hp.Window, hp.WindowMax);
            return new EFT.UI.MultiLineInfo(lines, Local("ARMOR POINTS", "护甲点数", "アーマーポイント"));

            EFT.UI.SingleLineInfo Part(bool window, float level, float current, float maximum)
            {
                string name = window
                    ? Local("VIEWPORT", "观察窗", "防弾窓")
                    : Local("SHIELD BODY", "盾身", "盾本体");
                float scale = ShieldSettings.Scale(item, window);
                // EFT has badges for integer classes only. Never round a fractional class up.
                int rank = Mathf.RoundToInt(level);
                string label = window && Mathf.Approximately(level, bodyClass)
                    ? "<space=1.5em>"
                    : rank >= 1 && rank <= 6 && Mathf.Approximately(level, rank)
                        ? ArmorPlatesFormatter.FormatArmorClassIcon(rank)
                        : level.ToString("0.#");
                string text = $"{label} {name} - {current * scale:0.#} / {maximum * scale:0.#}";
                return new EFT.UI.SingleLineInfo(text, string.Empty, false);
            }
        }

        static Il2CppSystem.Collections.Generic.List<ItemAttribute> MakeArmorRows(Item item)
        {
            var condition = ShieldCondition.Load(item);
            var rows = new Il2CppSystem.Collections.Generic.List<ItemAttribute>();
            Add(
                EItemAttributeId.ArmorPoints,
                () => Local("Armor points", "护甲点数", "アーマーポイント"),
                () => ShieldSettings.Total(item, condition.Body, condition.Window),
                () =>
                    ShieldSettings.Total(item, condition.Body, condition.Window).ToString("0.#")
            );
            Add(
                EItemAttributeId.ArmorZone,
                () => Local("Armor areas", "防护区域", "防護部位"),
                () => condition.WindowMax > 0 ? 2 : 1,
                () =>
                    condition.WindowMax > 0
                        ? Local("Shield body / Viewport", "盾身 / 观察窗", "盾本体 / 防弾窓")
                        : Local("Shield body", "盾身", "盾本体")
            );
            var stats = ShieldStats.For(item);
            Add(
                EItemAttributeId.ArmorClass,
                () => Local("Armor class", "防弹等级", "アーマークラス"),
                () => ShieldSettings.Armor(item, false),
                () => ClassSummary(item, condition),
                () => ArmorBreakdown(item, condition)
            );
            if (stats.HasPenalties)
            {
                AddPenalty(EItemAttributeId.Ergonomics, stats.Ergonomics);
                AddPenalty(EItemAttributeId.ChangeMovementSpeed, stats.Movement);
                AddPenalty(EItemAttributeId.ChangeTurningSpeed, stats.Turning);
            }
            return rows;
            void AddPenalty(EItemAttributeId id, float value)
            {
                rows.Add(
                    new ItemAttribute(Il2CppSystem.Enum.ToObject(Il2CppInterop.Runtime.Il2CppType.Of<EItemAttributeId>(), (int)id).Cast<Il2CppSystem.Enum>())
                    {
                        Name = id.GetName(),
                        Base = (Func<float>)(() => value),
                        StringValue = (Func<string>)(() => $"{value:0.#} %"),
                        LabelVariations = EItemAttributeLabelVariations.Colored,
                        DisplayType = (Func<EItemAttributeDisplayType>)(() => EItemAttributeDisplayType.Compact),
                    }
                );
            }
            void Add(
                EItemAttributeId id,
                Func<string> title,
                Func<float> number,
                Func<string> value,
                Func<EFT.UI.MultiLineInfo> details = null
            )
            {
                var row = new ItemAttribute(
                    Il2CppSystem.Enum.ToObject(Il2CppInterop.Runtime.Il2CppType.Of<EItemAttributeId>(), (int)id)
                        .Cast<Il2CppSystem.Enum>()
                )
                {
                    DisplayNameFunc = title,
                    Base = number,
                    StringValue = value,
                    DisplayType = (Func<EItemAttributeDisplayType>)(() => details == null
                        ? EItemAttributeDisplayType.Compact
                        : EItemAttributeDisplayType.CompactWithTooltip),
                };
                if (details != null)
                    row.MultiLineInfo = details;
                rows.Add(row);
            }
        }

        const string GlassTemplate = "59e366c186f7741778269d85";
        static Item glassIconItem;

        static void UseShieldPartIcon(ref Item __0)
        {
            if (__0 == null)
                return;
            if (
                (
                    __0.TemplateId == "692340510000000000000011"
                    || __0.TemplateId == "692340510000000000000013"
                    || __0.TemplateId == "692340510000000000000014"
                )
                && __0.CurrentAddress is SlotItemAddress address
                && IsShield(address.Slot.ParentItem)
            )
            {
                __0 = address.Slot.ParentItem;
            }
            else if (
                __0.TemplateId == "692340510000000000000012"
                || __0.TemplateId == "692340510000000000000015"
            )
            {
                glassIconItem ??= Comfort.Common.Singleton<ItemFactory>.Instance.CreateItem(
                    MongoID.Generate(),
                    GlassTemplate,
                    null
                );
                __0 = glassIconItem;
            }
        }

        static void HideGunCondition(
            Item ____item,
            UnityEngine.Component ____charDurability,
            GameObject ____masteringPanel,
            UnityEngine.Component ____charMastering,
            EFT.UI.ItemInfoWindowLabels ____itemLabels
        )
        {
            if (!IsShield(____item))
                return;
            if (____charDurability) ____charDurability.gameObject.SetActive(false);
            if (____masteringPanel) ____masteringPanel.SetActive(false);
            if (____charMastering) ____charMastering.gameObject.SetActive(false);
            if (____itemLabels) ____itemLabels.SetItemTypeText(
                Local("Gear > Shields", "装备 > 盾牌", "装備 > シールド"),
                false
            );
        }

        static void Caption(GridItemView __instance, ref string __0)
        {
            if (Shields.Model(__instance.Item))
                __0 = string.Empty;
        }

        static void IconHash(Item __0, ref int __result)
        {
            if (Shields.Model(__0))
                __result ^= 0x524F4E46;
        }
    }
}
