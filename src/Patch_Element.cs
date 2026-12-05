using System;
using HarmonyLib;
using UnityEngine;

namespace DeepSpaceBadges
{
    /// <summary>
    /// 元素层的重画入口。角标跟着格子的布局走，所以挂在 ValidateSelectLocked 的出口；
    /// 背景显隐、幽灵层显隐切换后也要重算一次。
    /// </summary>
    internal static class Patch_Element
    {
        [HarmonyPatch(typeof(GameItemElement), "ValidateSelectLocked", new Type[] { typeof(bool) })]
        internal static class ValidateSelectLockedPatch
        {
            private static void Postfix(GameItemElement __instance)
            {
                BadgeRenderer.SafeRender(__instance);
            }
        }

        [HarmonyPatch(typeof(GameItemElement), "UpdateFakeReal", new Type[] { typeof(int) })]
        internal static class UpdateFakeRealPatch
        {
            private static void Postfix(GameItemElement __instance)
            {
                BadgeRenderer.SafeRender(__instance);
            }
        }

        [HarmonyPatch(typeof(GameItemElement), "ToggleBackground", new Type[] { typeof(bool), typeof(float), typeof(float) })]
        internal static class ToggleBackgroundPatch
        {
            private static void Postfix(GameItemElement __instance)
            {
                BadgeRenderer.SafeRender(__instance);
            }
        }

        [HarmonyPatch(typeof(GameItemElement), "ToggleFakeBackground", new Type[] { typeof(bool), typeof(float), typeof(float) })]
        internal static class ToggleFakeBackgroundPatch
        {
            private static void Postfix(GameItemElement __instance)
            {
                BadgeRenderer.SafeRender(__instance);
            }
        }

        [HarmonyPatch(typeof(GameItemElement), "ToggleFakeBackground", new Type[] { typeof(bool), typeof(Vector4) })]
        internal static class ToggleFakeBackgroundColorPatch
        {
            private static void Postfix(GameItemElement __instance)
            {
                BadgeRenderer.SafeRender(__instance);
            }
        }
    }
}
