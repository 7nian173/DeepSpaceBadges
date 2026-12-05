using System;
using System.Collections.Generic;
using System.Text;

namespace DeepSpaceBadges
{
    /// <summary>
    /// 工坊 MOD 适配的公共判定。全部只用公开成员：
    /// ModHelper.IsModRunning / ModLoader.Mods / ModConfig.Find / GameItem.IsTag /
    /// GeneralHelper.IsItemOwned / GeneralHelper.IsInsideNonOwnedContainer。
    /// 不读任何 MOD 的私有成员，也不引入反射。
    /// </summary>
    internal static class ModCompat
    {
        internal const string IdGunsmith = "gunsmith_expansion";
        internal const string IdBrewing = "brewing_expansion";
        internal const string IdItemDetails = "item_details";

        internal const string TagMagnifier = "MAGNIFYING_GLASS";
        internal const string TagHand = "HAND_TAG";
        internal const string TagContainer = "CONTAINER_TAG";
        internal const string TagStandardMachine = "STANDARD_MACHINE_TAG";
        internal const string TagBrokenMachine = "BROKEN_MACHINE_TAG";
        internal const string TagBerry = "BERRY_TAG";
        internal const string TagBerryCondition = "BERRY_CONDITION_INT";

        private static bool? presentGunsmith;
        private static bool? presentBrewing;
        private static bool? presentItemDetails;

        // 本次会话里由玩家机器产出的物品（uniqueId）。跨读档不保留，读档后回落到归属标签。
        private static readonly HashSet<int> PlayerProduced = new HashSet<int>();

        internal static void ResetCache()
        {
            presentGunsmith = null;
            presentBrewing = null;
            presentItemDetails = null;
            PlayerProduced.Clear();
        }

        /// <summary>收获/机器产出时打上会话标记，让「自己种出来」的物品直接显示品质。</summary>
        internal static void MarkPlayerProduced(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            if (PlayerProduced.Count > 20000)
            {
                PlayerProduced.Clear();
            }

            PlayerProduced.Add(item.uniqueId);
        }

        internal static bool GunsmithPresent
        {
            get { return IsPresent(ref presentGunsmith, IdGunsmith); }
        }

        internal static bool BrewingPresent
        {
            get { return IsPresent(ref presentBrewing, IdBrewing); }
        }

        internal static bool ItemDetailsPresent
        {
            get { return IsPresent(ref presentItemDetails, IdItemDetails); }
        }

        private static bool IsPresent(ref bool? cache, string id)
        {
            if (cache.HasValue)
            {
                return cache.Value;
            }

            bool value = false;
            try
            {
                value = ModHelper.IsModRunning(id);
            }
            catch (Exception)
            {
                value = false;
            }

            cache = value;
            return value;
        }

        // ---------------------------------------------------------------
        internal static bool IsGunsmithItem(GameItem item)
        {
            return item != null && item.identifier != null && item.identifier.StartsWith("gsx_", StringComparison.Ordinal);
        }

        internal static bool IsBrewingItem(GameItem item)
        {
            return item != null && item.identifier != null && item.identifier.StartsWith("be_", StringComparison.Ordinal);
        }

        internal static bool IsDarkroomOrStoreContainer(GameItem item)
        {
            return item != null && item.IsTag(TagContainer);
        }

        /// <summary>
        /// 这个物品是否在「玩家这一边」：
        /// 1) 自身带 IS_OWNED_TAG；
        /// 2) 本次会话由玩家机器产出（收获出口打的标记）；
        /// 3) 在柜台（frontInvinvElement，客户拿来卖的货）里 → 不是；
        /// 4) 在玩家仓库/展示/文件/暗格里 → 是。
        /// 不再用「父容器不是非自有容器」这种宽松口径，避免把柜台上的客户货算成自己的。
        /// </summary>
        internal static bool IsPlayerContext(GameItem item)
        {
            if (item == null)
            {
                return false;
            }

            try
            {
                if (GeneralHelper.IsItemOwned(item))
                {
                    return true;
                }

                if (PlayerProduced.Contains(item.uniqueId))
                {
                    return true;
                }

                EmporiumEntry emporium = EmporiumEntry.Instance;
                if (emporium == null)
                {
                    return false;
                }

                if (emporium.frontInvinvElement != null && IsUnder(item, emporium.frontInvinvElement))
                {
                    return false;
                }

                if ((emporium.backInvinvElement != null && IsUnder(item, emporium.backInvinvElement))
                    || (emporium.invElement != null && IsUnder(item, emporium.invElement))
                    || (emporium.showcaseElement != null && IsUnder(item, emporium.showcaseElement))
                    || (emporium.docInvElement != null && IsUnder(item, emporium.docInvElement))
                    || (emporium.hiddenElement != null && IsUnder(item, emporium.hiddenElement)))
                {
                    return true;
                }
            }
            catch (Exception)
            {
                return false;
            }

            return false;
        }

        /// <summary>沿 GraphNodeStorage.parents 向上找，item 是否挂在 target 这棵子树下。</summary>
        private static bool IsUnder(GameItem item, GraphNodeStorage target)
        {
            if (item == null || target == null || item.parentInventory == null)
            {
                return false;
            }

            List<GraphNodeStorage> pending = new List<GraphNodeStorage>();
            HashSet<GraphNodeStorage> seen = new HashSet<GraphNodeStorage>();
            pending.Add(item.parentInventory);

            int guard = 0;
            while (pending.Count > 0 && guard < 512)
            {
                guard++;
                GraphNodeStorage node = pending[pending.Count - 1];
                pending.RemoveAt(pending.Count - 1);

                if (node == null || !seen.Add(node))
                {
                    continue;
                }

                if (node == target)
                {
                    return true;
                }

                List<GraphNodeStorage> parents = node.parents;
                if (parents == null)
                {
                    continue;
                }

                for (int i = 0; i < parents.Count; i++)
                {
                    if (parents[i] != null)
                    {
                        pending.Add(parents[i]);
                    }
                }
            }

            return false;
        }


        /// <summary>黑名单：容器 / 机器 / 配置里的额外标签或类型。</summary>
        internal static bool Blacklisted(GameItem item)
        {
            if (item == null)
            {
                return false;
            }

            try
            {
                if (ModEntry.HideContainersOn && item.IsTag(TagContainer) && !HasInformativeFeature(item))
                {
                    return true;
                }

                if (ModEntry.HideMachinesOn
                    && (item.IsGameItemType("MACHINE")
                        || item.IsTag(TagStandardMachine)
                        || item.IsTag(TagBrokenMachine)))
                {
                    // 酿酒拓展的机器（酵母反应器等）自带品质/次数数据，交给显示层判断；
                    // 其余机器只有在外观/破损特征时才吞掉，避免把有增益的机器一起藏了。
                    if (!(BrewingPresent && IsBrewingItem(item)) && !HasInformativeFeature(item))
                    {
                        return true;
                    }
                }

                string extra = ModEntry.BlacklistExtraValue;
                if (extra != null && extra.Length > 0)
                {
                    string[] parts = extra.Split(',');
                    for (int i = 0; i < parts.Length; i++)
                    {
                        string key = parts[i].Trim().ToUpperInvariant();
                        if (key.Length == 0)
                        {
                            continue;
                        }

                        if (item.IsTag(key) || item.IsGameItemType(key))
                        {
                            return true;
                        }
                    }
                }
            }
            catch (Exception)
            {
                return false;
            }

            return false;
        }

        /// <summary>
        /// 容器/机器身上有没有「值得显示」的特征：纯度、成色、酒质、鉴定类，
        /// 或除外观/破损之外的任何特征。只有纯外观/破损（如箱子的 −75% 破旧）才吞掉。
        /// </summary>
        private static bool HasInformativeFeature(GameItem item)
        {
            try
            {
                List<ItemFeature> features = item.itemFeatures;
                if (features == null)
                {
                    return false;
                }

                for (int i = 0; i < features.Count; i++)
                {
                    ItemFeature f = features[i];
                    if (f == null || f.isDisabled)
                    {
                        continue;
                    }

                    string cate = f.category;
                    if (cate == null)
                    {
                        continue;
                    }

                    if (cate == "CATEGORY_SHABBY"
                        || cate == "CATEGORY_SECOND_HAND"
                        || cate == "CATEGORY_RUSTED"
                        || cate == "CATEGORY_EXPIRED"
                        || cate == "CATEGORY_DENTED"
                        || cate == "CATEGORY_OPEN_BOX"
                        || cate == "CATEGORY_FREE"
                        || cate == "CATEGORY_MODULE_STUCK")
                    {
                        continue;
                    }

                    return true;
                }
            }
            catch (Exception)
            {
            }

            return false;
        }

        // ---------------------------------------------------------------
        /// <summary>
        /// 荧光莓/工坊果实的品质分。条件整数到五态沿用 InsBerryUI.OnInit 的 switch：
        /// 2=小果(+2)、1/0=正常(+1)、−1=未熟或过熟(0)、−2=发霉(−1)。
        /// </summary>
        internal static bool TryBerryScore(GameItem item, out int score)
        {
            score = 0;
            if (item == null || !item.IsTag(TagBerry))
            {
                return false;
            }

            try
            {
                TagState state = item.GetTagReadonly(TagBerryCondition);
                if (state == null)
                {
                    return false;
                }

                int condition = state.GetInt();
                if (condition == 2)
                {
                    score = 2;
                }
                else if (condition == 1 || condition == 0)
                {
                    score = 1;
                }
                else if (condition == -1)
                {
                    score = 0;
                }
                else if (condition == -2)
                {
                    score = -1;
                }
                else
                {
                    return false;
                }

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // ---------------------------------------------------------------
        /// <summary>持有放大镜或仿生机械手（且属于玩家上下文）。</summary>
        internal static bool HasInspectTool()
        {
            try
            {
                EmporiumEntry emporium = EmporiumEntry.Instance;
                if (emporium == null)
                {
                    return false;
                }

                List<GameItem> items = emporium.GetAllItems();
                if (items == null)
                {
                    return false;
                }

                for (int i = 0; i < items.Count; i++)
                {
                    GameItem item = items[i];
                    if (item == null)
                    {
                        continue;
                    }

                    if ((item.IsTag(TagMagnifier) || item.IsTag(TagHand)) && IsPlayerContext(item))
                    {
                        return true;
                    }
                }
            }
            catch (Exception)
            {
            }

            return false;
        }

        // ---------------------------------------------------------------
        /// <summary>ItemDetails 是否开了「直接显示真伪」。只读它自己的公开配置值。</summary>
        internal static bool ItemDetailsTruthOn()
        {
            if (!ModEntry.CompatOn || !ItemDetailsPresent)
            {
                return false;
            }

            try
            {
                ModConfig cfg = ModConfig.Find(IdItemDetails);
                if (cfg == null)
                {
                    return false;
                }

                ConfigEntry entry = cfg.Get("show_authenticity");
                if (entry == null)
                {
                    return false;
                }

                object boxed = entry.BoxedValue;
                if (boxed is bool)
                {
                    return (bool)boxed;
                }

                if (boxed is string)
                {
                    bool parsed;
                    if (bool.TryParse((string)boxed, out parsed))
                    {
                        return parsed;
                    }

                    string s = ((string)boxed).Trim().ToLowerInvariant();
                    return s == "on" || s == "true" || s == "always";
                }
            }
            catch (Exception)
            {
            }

            return false;
        }

        // ---------------------------------------------------------------
        /// <summary>配置面板用：列出三个目标 MOD 的版本与启停。</summary>
        internal static string Summary()
        {
            try
            {
                List<LoadedMod> mods = ModLoader.Mods;
                if (mods == null)
                {
                    return "MOD 检测：加载器未就绪";
                }

                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < mods.Count; i++)
                {
                    LoadedMod mod = mods[i];
                    if (mod == null || mod.Manifest == null)
                    {
                        continue;
                    }

                    string id = mod.Manifest.ID;
                    if (id != IdGunsmith && id != IdBrewing && id != IdItemDetails)
                    {
                        continue;
                    }

                    if (sb.Length > 0)
                    {
                        sb.Append(" / ");
                    }

                    sb.Append(mod.Manifest.Name);
                    sb.Append(" v");
                    sb.Append(mod.Manifest.ModVersion);
                    sb.Append(mod.IsEnabled ? " 启用" : " 未启用");
                }

                if (sb.Length == 0)
                {
                    return "MOD 检测：未发现 Gunsmith / 酿酒 / ItemDetails";
                }

                return "MOD 检测：" + sb.ToString();
            }
            catch (Exception)
            {
                return "MOD 检测：读取失败";
            }
        }
    }
}
