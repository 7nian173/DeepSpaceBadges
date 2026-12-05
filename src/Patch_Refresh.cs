using System;
using HarmonyLib;

namespace DeepSpaceBadges
{
    /// <summary>
    /// 状态变了就立刻重画：这些 Helper 是鉴定/评级/净化/液体变化的真实出口，
    /// 统一只标记脏，由 BadgeHost 分帧重算，避免一次操作触发整场景重建。
    /// </summary>
    internal static class Patch_Refresh
    {
        [HarmonyPatch(typeof(ItemFeature), "ExposeFeature", new Type[] { typeof(bool), typeof(bool) })]
        internal static class ExposeFeaturePatch
        {
            private static void Postfix()
            {
                BadgeHost.RequestRefreshAll();
            }
        }

        [HarmonyPatch(typeof(ItemFeature), "SetExposed", new Type[] { typeof(bool) })]
        internal static class SetExposedPatch
        {
            private static void Postfix()
            {
                BadgeHost.RequestRefreshAll();
            }
        }

        [HarmonyPatch(typeof(ChemicalProductHelper), "GradeProduct", new Type[] { typeof(GameItem) })]
        internal static class GradeProductPatch
        {
            private static void Postfix()
            {
                BadgeHost.RequestRefreshAll();
            }
        }

        [HarmonyPatch(typeof(ChemicalProductHelper), "SetPurityFeature", new Type[] { typeof(GameItem), typeof(ItemCondition), typeof(ItemCondition) })]
        internal static class SetPurityFeatureTwoPatch
        {
            private static void Postfix()
            {
                BadgeHost.RequestRefreshAll();
            }
        }

        [HarmonyPatch(typeof(ChemicalProductHelper), "SetPurityFeature", new Type[] { typeof(GameItem), typeof(ItemCondition) })]
        internal static class SetPurityFeatureOnePatch
        {
            private static void Postfix()
            {
                BadgeHost.RequestRefreshAll();
            }
        }

        [HarmonyPatch(typeof(WaterFeatureHelper), "SetPresumedPurity", new Type[] { typeof(GameItem), typeof(int) })]
        internal static class SetPresumedPurityPatch
        {
            private static void Postfix()
            {
                BadgeHost.RequestRefreshAll();
            }
        }

        [HarmonyPatch(typeof(WaterFeatureHelper), "UpdateWaterFeature", new Type[] { typeof(GameItem), typeof(bool) })]
        internal static class UpdateWaterFeaturePatch
        {
            private static void Postfix()
            {
                BadgeHost.RequestRefreshAll();
            }
        }

        [HarmonyPatch(typeof(WaterFeatureHelper), "UpdateWaterFeatureFake", new Type[] { typeof(GameItem), typeof(int) })]
        internal static class UpdateWaterFeatureFakePatch
        {
            private static void Postfix()
            {
                BadgeHost.RequestRefreshAll();
            }
        }

        [HarmonyPatch(typeof(WaterFeatureHelper), "OnLiquidChanged", new Type[] { typeof(GameItem), typeof(bool) })]
        internal static class OnLiquidChangedPatch
        {
            private static void Postfix()
            {
                BadgeHost.RequestRefreshAll();
            }
        }

        [HarmonyPatch(typeof(GunHelper), "SetEquipmentCondition", new Type[] { typeof(GameItem), typeof(ItemFeatureList.EquipmentCondition) })]
        internal static class SetEquipmentConditionPatch
        {
            private static void Postfix()
            {
                BadgeHost.RequestRefreshAll();
            }
        }

        [HarmonyPatch(typeof(MachinePurifier), "PurifyContainer", new Type[] { typeof(GameItem), typeof(GameItem), typeof(bool) })]
        internal static class PurifyContainerPatch
        {
            private static void Postfix()
            {
                BadgeHost.RequestRefreshAll();
            }
        }

        [HarmonyPatch(typeof(GameSlotInventory), "UncheckedAccept", new Type[] { typeof(GameItem) })]
        internal static class SlotAcceptPatch
        {
            private static void Postfix()
            {
                BadgeHost.RequestRefreshAll();
            }
        }

        [HarmonyPatch(typeof(GameSlotInventory), "Expel", new Type[] { typeof(GameItem) })]
        internal static class SlotExpelPatch
        {
            private static void Postfix()
            {
                BadgeHost.RequestRefreshAll();
            }
        }

        [HarmonyPatch(typeof(GameGridInventory), "UncheckedAccept", new Type[] { typeof(GameItem) })]
        internal static class GridAcceptPatch
        {
            private static void Postfix()
            {
                BadgeHost.RequestRefreshAll();
            }
        }

        [HarmonyPatch(typeof(GameGridInventory), "Expel", new Type[] { typeof(GameItem) })]
        internal static class GridExpelPatch
        {
            private static void Postfix()
            {
                BadgeHost.RequestRefreshAll();
            }
        }

        // ---- v0.3：荧光莓品质 / 收获 / 归属翻转 ----

        [HarmonyPatch(typeof(WineHelper), "SetBerryCondition", new Type[] { typeof(GameItem), typeof(int), typeof(int) })]
        internal static class SetBerryConditionPatch
        {
            private static void Postfix()
            {
                BadgeHost.RequestRefreshAll();
            }
        }

        [HarmonyPatch(typeof(PlantHarvest), "Output", new Type[] { typeof(PlantHarvestContext), typeof(GameItem) })]
        internal static class PlantHarvestOutputPatch
        {
            private static void Postfix(GameItem item)
            {
                ModCompat.MarkPlayerProduced(item);
                BadgeHost.RequestRefreshAll();
            }
        }

        [HarmonyPatch(typeof(PlantHarvestContext), "Output", new Type[] { typeof(GameItem) })]
        internal static class HarvestContextOutputPatch
        {
            private static void Postfix(GameItem item)
            {
                ModCompat.MarkPlayerProduced(item);
                BadgeHost.RequestRefreshAll();
            }
        }

        [HarmonyPatch(typeof(GeneralHelper), "SetItemOwned", new Type[] { typeof(GameItem), typeof(bool) })]
        internal static class SetItemOwnedPatch
        {
            private static void Postfix()
            {
                BadgeHost.RequestRefreshAll();
            }
        }
    }
}
