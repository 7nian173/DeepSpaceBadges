using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DeepSpaceBadges
{
    internal sealed class BadgeState
    {
        internal GameObject RealGo;
        internal Image RealImg;
        internal GameObject FakeGo;
        internal Image FakeImg;

        // 快捷显示（价格增幅 / 品质数值）单独一套，可以和 ? 角标共存。
        internal GameObject RealQuickGo;
        internal Image RealQuickImg;
        internal GameObject FakeQuickGo;
        internal Image FakeQuickImg;

        // 品质数值右侧的小号 ×N（紧跟主字、底边对齐）。
        internal GameObject RealSupGo;
        internal Image RealSupImg;
        internal GameObject FakeSupGo;
        internal Image FakeSupImg;
    }

    /// <summary>
    /// 元素登记表 + 分帧重画调度。整帧扫描几百个物品会卡，
    /// 所以脏了就每帧最多重画 40 个，剩下的下一帧接着来。
    /// </summary>
    internal sealed class BadgeHost : MonoBehaviour
    {
        private const int PerFrame = 40;

        private static BadgeHost instance;
        private static readonly Dictionary<GameItemElement, BadgeState> States =
            new Dictionary<GameItemElement, BadgeState>();
        private static readonly List<GameItemElement> Order = new List<GameItemElement>();

        private static bool dirty;
        private static int cursor;
        private static int reportedErrors;
        private static string lastConfig;

        // ---------------------------------------------------------------
        internal static void Install()
        {
            if (instance != null)
            {
                return;
            }

            GameObject go = new GameObject("DeepSpaceBadges.Host");
            UnityEngine.Object.DontDestroyOnLoad(go);
            instance = go.AddComponent<BadgeHost>();
        }

        internal static void RequestRefreshAll()
        {
            dirty = true;
            cursor = 0;
        }

        internal static BadgeState GetState(GameItemElement el)
        {
            BadgeState st;
            if (States.TryGetValue(el, out st))
            {
                return st;
            }

            st = new BadgeState();
            States[el] = st;
            Order.Add(el);
            return st;
        }

        internal static void NoteError(Exception e)
        {
            reportedErrors++;
            if (ModEntry.Logger != null && reportedErrors <= 5)
            {
                ModEntry.Logger.Warning("badge render error: " + e);
            }
        }

        internal static void Shutdown()
        {
            dirty = false;
            cursor = 0;

            foreach (BadgeState st in States.Values)
            {
                DestroyGo(st.RealGo);
                DestroyGo(st.FakeGo);
                DestroyGo(st.RealQuickGo);
                DestroyGo(st.FakeQuickGo);
                DestroyGo(st.RealSupGo);
                DestroyGo(st.FakeSupGo);
            }

            States.Clear();
            Order.Clear();

            if (instance != null)
            {
                UnityEngine.Object.Destroy(instance.gameObject);
                instance = null;
            }
        }

        private static void DestroyGo(GameObject go)
        {
            if (go != null)
            {
                UnityEngine.Object.Destroy(go);
            }
        }

        // ---------------------------------------------------------------
        private void Update()
        {
            // 配置面板改任何显示项都不会触发游戏事件，这里顺手盯一下值变化。
            string config = ModEntry.CornerValue
                + "|" + ModEntry.QuickCornerValue
                + "|" + ModEntry.BadgePxValue
                + "|" + ModEntry.UnknownOn
                + "|" + ModEntry.QuickOn
                + "|" + ModEntry.ShowBerryOn
                + "|" + ModEntry.BerryShopUnknownOn
                + "|" + ModEntry.HideContainersOn
                + "|" + ModEntry.HideMachinesOn
                + "|" + ModEntry.BlacklistExtraValue
                + "|" + ModEntry.DetailTruthDirectOn
                + "|" + ModEntry.CompatOn;

            if (config != lastConfig)
            {
                lastConfig = config;
                dirty = true;
                cursor = 0;
            }

            if (!dirty)
            {
                return;
            }

            int processed = 0;
            while (processed < PerFrame && cursor < Order.Count)
            {
                GameItemElement el = Order[cursor];
                cursor++;
                processed++;

                if (el == null || el.IsDestroyed())
                {
                    continue;
                }

                BadgeRenderer.SafeRender(el);
            }

            if (cursor >= Order.Count)
            {
                dirty = false;
                cursor = 0;
                Prune();
            }
        }

        private static void Prune()
        {
            for (int i = Order.Count - 1; i >= 0; i--)
            {
                GameItemElement el = Order[i];
                if (el == null)
                {
                    Order.RemoveAt(i);
                    continue;
                }

                if (el.IsDestroyed())
                {
                    States.Remove(el);
                    Order.RemoveAt(i);
                }
            }
        }
    }
}
