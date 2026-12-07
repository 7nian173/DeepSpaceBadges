using System;
using System.IO;
using System.Text.RegularExpressions;

internal static class VerifyInvariants
{
    private static int failures;
    private static string root;

    private static void Check(string name, bool ok, string detail)
    {
        Console.WriteLine((ok ? "[PASS] " : "[FAIL] ") + name + "  " + detail);
        if (!ok) failures++;
    }

    private static string Read(string file) { return File.ReadAllText(Path.Combine(root, file)); }

    public static int Main(string[] args)
    {
        root = args.Length > 0 ? args[0] : "src";
        string renderer = Read("BadgeRenderer.cs");
        string decider = Read("BadgeDecider.cs");
        string quick = Read("QuickBadge.cs");
        string host = Read("BadgeHost.cs");
        string compat = Read("ModCompat.cs");
        string inspect = Read("Patch_Inspection.cs");
        string click = Read("Patch_DoubleClick.cs");
        string sprites = Read("BadgeSprites.cs");

        int lines = 0;
        foreach (string f in Directory.GetFiles(root, "*.cs")) lines += File.ReadAllLines(f).Length;
        Check("line-budget", lines <= 1343, "lines=" + lines + " target<=1343");

        int patches = 0;
        foreach (string f in Directory.GetFiles(root, "*.cs")) patches += Regex.Matches(File.ReadAllText(f), @"\[HarmonyPatch\(").Count;
        Check("patch-count", patches == 30, "HarmonyPatch attributes=" + patches);

        Check("I1 blacklist gate", renderer.Contains("ModEntry.Enabled && !ModCompat.Blacklisted(el)"), "Render enters badges only when enabled and not blacklisted");
        Check("I1 disabled path hides", renderer.Contains("if (!ModEntry.Enabled) { BadgeHost.Hide(el); return; }"), "no node creation after disable");
        Check("I2 price floor", quick.Contains("Math.Max(0.0") && quick.Contains("percent != 0") && quick.Contains("Debug.Assert(percent >= -100)"), "both factors clamped at 0; 0% returns false; debug assert");
        int needsAt = decider.IndexOf("internal static bool NeedsAppraisal");
        Check("I4 inspectable gate", needsAt >= 0 && decider.IndexOf("TagInspectable", needsAt) >= 0
            && decider.IndexOf("GunCompat.IsGunLike", needsAt) > decider.IndexOf("TagAppraisal", needsAt), "tags checked before gun-like scan");
        Check("I5 ownership function", compat.Contains("return under && !front;"), "single bool; front is negative");
        Check("I6 double-click guard", click.Contains("currentInspectingItem == newItem"), "same item does not re-enter OnInspectItem");
        Check("I7 refresh idempotent", Regex.IsMatch(host, @"internal static void RequestRefreshAll\(\)\s*\{\s*dirty = true;\s*cursor = 0;"), "RequestRefreshAll only sets dirty + cursor");
        Check("I8 shutdown nodes", host.Contains("States.Clear()") && host.Contains("Order.Clear()") && host.Contains("BadgeSprites.ClearCache()"), "states/order/sprite cache cleared");
        Check("I8 cache disposal", sprites.Contains("internal static void ClearCache()") && sprites.Contains("Destroy(s.texture)"), "texture cache has explicit disposal");
        Check("I9 config poll", host.Contains("ConfigPoll") && host.Contains("ConfigChanged()"), "snapshot compare, 16-frame poll");
        Check("I13 inspection owned", inspect.Contains("if (!GeneralHelper.IsItemOwned(gameItem)) return;"), "only owned items get supplemental panel");
        Check("dead-code removed", !compat.Contains("IsDarkroomOrStoreContainer") && !host.Contains("lastConfig") && !renderer.Contains("EnsureNode"), "no removed symbols");

        Console.WriteLine(failures == 0 ? "RESULT: PASS" : "RESULT: FAIL (" + failures + ")");
        return failures == 0 ? 0 : 1;
    }
}

