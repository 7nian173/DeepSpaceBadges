using System;
namespace DeepSpaceBadges
{
    internal static class QualityBadge
    {
        internal const string TagWineScore = "WINE_SCORE_INT";
        internal const string TagFermentRemaining = "FERMENTATION_TIME_REMAINING_INT";
        internal const string TagYeastPower = "WINE_YEAST_POWER_INT";
        internal const string TagYeast = "WINE_YEAST_TAG";
        internal static bool TryGet(GameItem item, out int value, out int count)
        {
            value = 0; count = 0;
            if (item == null) return false;
            if (ModCompat.TryBerryScore(item, out value)) return true;
            if (TryWineScore(item, out value)) { count = FermentCount(item); return true; }
            if (item.IsTag(TagYeast))
            {
                value = 1; count = FermentCount(item);
                if (count <= 0) count = 1;
                return true;
            }
            return false;
        }
        private static bool TryWineScore(GameItem item, out int score)
        {
            score = 0;
            try
            {
                if (!item.IsTag(TagWineScore)) return false;
                TagState state = item.GetTagReadonly(TagWineScore);
                if (state == null) return false;
                score = state.GetInt();
                return true;
            }
            catch (Exception) { return false; }
        }
        internal static int FermentCount(GameItem item)
        {
            try
            {
                if (!item.IsTag(TagFermentRemaining) || !item.IsTag(TagYeastPower)) return 0;
                int remaining = item.GetTagReadonly(TagFermentRemaining).GetInt();
                int power = item.GetTagReadonly(TagYeastPower).GetInt();
                if (remaining <= 0) return 0;
                if (power < 1) power = 1;
                return (remaining + power - 1) / power;
            }
            catch (Exception) { return 0; }
        }
        internal static string Format(int value) { return BadgeSprites.NumberText(value); }
        internal static bool IsFixture(GameItem item)
        {
            try
            {
                return item != null && (item.IsGameItemType("MACHINE") || item.IsTag("STANDARD_MACHINE_TAG")
                    || item.IsTag("BROKEN_MACHINE_TAG"));
            }
            catch (Exception) { return false; }
        }
    }
}
