// Hallow Assist 1.13 unit tests: the Hallow Hub look. The new styles (Tab, Ghost, Pill, slim ScrollBar) are in the theme,
// every colour they use has a light value, and their text reads in both modes (quiet text, tab labels, a switched-on Pill).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace HallowAssist.Tests
{
    public static partial class Run
    {
        static void V113()
        {
            string xaml;
            using (var s = typeof(Look).Assembly.GetManifestResourceStream("HallowAssist.Theme.xaml")) using (var r = new StreamReader(s)) xaml = r.ReadToEnd();
            Ok(new[] { "Tab", "Ghost", "Pill", "SbThumb", "SbPage" }.All(k => xaml.Contains("x:Key=\"" + k + "\"")) && xaml.Contains("<Style TargetType=\"ScrollBar\">"),
                "theme: Hub's Tab, Ghost, Pill and slim scroll bar styles");
            Ok(Look.Map2("#C8CCD3") == "#3A3F48", "light palette: quiet button text #C8CCD3 -> #3A3F48 (as Hallow Hub)");
            var bad = new List<string>();
            foreach (var light in new[] { false, true })
            {
                var t = Look.BuildXaml(xaml, Accent.Default, light);
                string bg = light ? "#F5F6F8" : "#0F1114", panel = light ? "#FFFFFF" : "#16191D";
                Action<string, string, string, double> need = (what, fg, b, min) => { if (fg == null || b == null || Look.Contrast(fg, b) < min) bad.Add((light ? "light " : "dark ") + what + " " + fg + " on " + b); };
                var ghost = StyleValue(t, "Ghost", "Foreground"); need("ghost text", ghost, bg, 4.5); need("ghost text on a card", ghost, panel, 4.5);
                var tab = StyleValue(t, "Tab", "Foreground"); need("tab label", tab, bg, 4.5);
                var pill = Regex.Match(t, "<Style x:Key=\"Pill\"[\\s\\S]*?</Style>").Value;
                var pbg = Regex.Match(pill, "x:Key=\"CheckedBg\" Color=\"(#[0-9A-Fa-f]{6})\"").Groups[1].Value;
                var pfg = Regex.Matches(pill, "Property=\"Foreground\" Value=\"(#[0-9A-Fa-f]{6})\"").Cast<Match>().Select(m => m.Groups[1].Value).ToList();
                need("pill text", pfg.Count > 0 ? pfg[0] : null, bg, 4.5);
                need("switched-on pill", pfg.Count > 1 ? pfg[1] : null, pbg.Length == 7 ? pbg : null, 4.5);
            }
            Ok(bad.Count == 0, "the new styles read in light and dark (" + string.Join("; ", bad) + ")");
        }
    }
}
