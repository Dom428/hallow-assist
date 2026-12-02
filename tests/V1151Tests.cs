// Hallow Assist 1.15.1 unit tests: Hallow's own dialog (Ask) instead of Windows' MessageBox - none left in src, verb buttons, the safe
// choice focused, Esc / Enter, destructive verbs in red, narrow windows, light and dark. Nothing is shown (Ask.Answer answers instead,
// the cards are only measured) and no settings are read: the theme is built from the default accent.
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace HallowAssist.Tests
{
    public static partial class Run
    {
        static void V1151()
        {
            // no MessageBox.Show anywhere in src (Hallow's own Ask instead) - fails if one comes back
            var src = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(typeof(Run).Assembly.Location), "..", "src"));
            var hits = Directory.Exists(src) ? Directory.GetFiles(src, "*.cs").Where(f => File.ReadAllText(f).Contains("MessageBox" + ".Show")).Select(Path.GetFileName).ToList() : null;
            Ok(hits != null && hits.Count == 0, "1.15.1: no Windows MessageBox in src (" + (hits == null ? "src not found" : string.Join(", ", hits)) + ")");
            // WPF needs an STA thread with an Application and the theme
            Exception err = null;
            var t = new Thread(() => { try { DialogChecks(); } catch (Exception e) { err = e; } });
            t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join();
            Ok(err == null, "1.15.1: the dialog checks ran" + (err != null ? " (" + err.Message + ")" : ""));
        }
        static string H1151(Color c) { return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }
        // the app's theme, light or dark, in the tests' own exe (its icon converters live in this assembly)
        static ResourceDictionary Theme1151(bool light)
        {
            var asm = typeof(Program).Assembly; string xaml;
            using (var s = asm.GetManifestResourceStream("HallowAssist.Theme.xaml")) using (var r = new StreamReader(s)) xaml = r.ReadToEnd();
            xaml = xaml.Replace(";assembly=HallowAssist\"", ";assembly=" + asm.GetName().Name + "\"");
            return (ResourceDictionary)System.Windows.Markup.XamlReader.Parse(Look.BuildXaml(xaml, Program.AccentHex, light));
        }
        static void DialogChecks()
        {
            var app = Application.Current ?? new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var keep = Look.Light;
            try
            {
                foreach (var light in new[] { false, true })
                {
                    Look.Light = light; app.Resources.MergedDictionaries.Clear(); app.Resources.MergedDictionaries.Add(Theme1151(light));
                    var mode = light ? "light" : "dark";
                    var a = new Ask("Restart their PC now?", "Windows restarts in 10 seconds (unsaved work there is lost).", "Restart their PC", "Cancel", true);
                    Ok(a.Safe == a.Cancel && (string)a.Verb.Content == "Restart their PC" && (string)a.Cancel.Content == "Cancel", "1.15.1: verb buttons, the safe one focused first (" + mode + ")");
                    var red = ((SolidColorBrush)a.Verb.Background).Color;
                    Ok(red.R > 0xB0 && red.G < 0x60 && Look.Contrast(H1151(red), "#FFFFFF") >= 4.5, "1.15.1: a destructive verb is red with readable white text (" + mode + ")");
                    Ok(a.Press(Key.Escape) && !a.Result, "1.15.1: Esc = the safe choice (" + mode + ")");
                    a.Result = true; Ok(a.Press(Key.Enter) && !a.Result, "1.15.1: Enter on the safe button = the safe choice (" + mode + ")");
                    Ok(!a.Press(Key.Space), "1.15.1: other keys are left alone");
                    a.Card.Measure(new Size(360, double.PositiveInfinity));
                    Ok(a.Card.DesiredSize.Width <= 360 && a.Card.DesiredSize.Height < 400, "1.15.1: the card fits a narrow window (" + Math.Round(a.Card.DesiredSize.Width) + " x " + Math.Round(a.Card.DesiredSize.Height) + ", " + mode + ")");
                    var bg = ((SolidColorBrush)Ui.R("Panel")).Color; var txt = ((SolidColorBrush)Ui.R("Text")).Color;
                    Ok(Look.Contrast(H1151(bg), H1151(txt)) >= 4.5, "1.15.1: the card's text is readable (" + mode + ")");
                    var q = new Ask("Clear the connection history on this PC?", null, "Clear history", "Cancel", true);
                    q.Card.Measure(new Size(440, double.PositiveInfinity));
                    Ok(q.Card.DesiredSize.Height < 160, "1.15.1: a question without details has no empty line (" + Math.Round(q.Card.DesiredSize.Height) + " px high)");
                    var m = new Ask("Unattended access", "Set the relay address first.", "Close", null, false);
                    Ok(m.Cancel == null && m.Safe == m.Verb && m.Press(Key.Escape) && !m.Result, "1.15.1: a message has one button and Esc closes it");
                    a.Close(); q.Close(); m.Close();
                }
            }
            finally { Look.Light = keep; }
            Ask asked = null;
            Ask.Answer = x => { asked = x; return true; };
            try
            {
                Ok(Ask.Confirm(null, "Close Hallow Assist?", "Closing Hallow Assist ends the session.", "End the session and close", "Keep it open", true) && asked.Danger && asked.Heading == "Close Hallow Assist?", "1.15.1: Confirm is true for the verb (like MessageBox's Yes)");
                Ask.Answer = x => false;
                Ok(!Ask.Confirm(null, "Q?", "words", "Do it", "Cancel", false), "1.15.1: Confirm is false for the safe choice");
            }
            finally { Ask.Answer = null; }
        }
    }
}
