// Hallow Assist 1.18 tests: the plain header (two pages, so no icon bar). The window is built in a second process of this exe with an
// empty data folder (HALLOW_ASSIST_TESTDIR), so no real settings are read; nothing is shown.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace HallowAssist.Tests
{
    public static partial class Run
    {
        static void V118()
        {
            var dir = Path.Combine(Path.GetTempPath(), "HallowAssistHeader-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var psi = new ProcessStartInfo(typeof(Run).Assembly.Location, "--header") { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
                psi.EnvironmentVariables["HALLOW_ASSIST_TESTDIR"] = dir; psi.EnvironmentVariables["HALLOW_ASSIST_FAKE"] = "1";
                using (var p = Process.Start(psi))
                {
                    var lines = p.StandardOutput.ReadToEnd().Replace("\r", "").Split('\n').Where(l => l.Length > 5).ToList(); p.WaitForExit();
                    foreach (var l in lines) if (l.StartsWith("ok   ") || l.StartsWith("FAIL ")) Ok(l.StartsWith("ok"), l.Substring(5));
                    Ok(p.ExitCode == 0 && lines.Count > 0, "1.18: the header checks ran");
                }
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }
        static int HeaderChecks()
        {
            if (AssistSettings.TestDir == null) { Console.WriteLine("FAIL 1.18: needs a test folder"); return 1; }
            var t = new Thread(() => { try { Header118(); } catch (Exception e) { Ok(false, "1.18: " + e); } });
            t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join();
            return fail == 0 ? 0 : 1;
        }
        static IEnumerable<DependencyObject> Tree118(DependencyObject o)
        {
            yield return o;
            foreach (var k in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>()) foreach (var x in Tree118(k)) yield return x;
        }
        static T Field118<T>(object o, string name) { return (T)o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(o); }
        static void Header118()
        {
            Snap.On = true; AssistSettings.Frozen = true;
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            foreach (var light in new[] { false, true })
            {
                var mode = light ? " (light)" : " (dark)";
                Look.Light = light; app.Resources.MergedDictionaries.Clear(); app.Resources.MergedDictionaries.Add(Theme1151(light));
                var w = new MainWindow(new Controller(true, true));
                var gear = Field118<ToggleButton>(w, "settingsBtn"); var name = Field118<FrameworkElement>(w, "appTitle"); var set = Field118<FrameworkElement>(w, "settingsTitle");
                var back = Tree118(set).OfType<ButtonBase>().Single();
                Ok(name.Visibility == Visibility.Visible && set.Visibility == Visibility.Hidden && gear.IsChecked == false, "1.18: starts on Help with the app's name" + mode);
                gear.IsChecked = true; gear.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Ok(name.Visibility == Visibility.Hidden && set.Visibility == Visibility.Visible && gear.IsChecked == true, "1.18: the gear opens Settings" + mode);
                back.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Ok(name.Visibility == Visibility.Visible && gear.IsChecked == false, "1.18: the arrow goes back to Help" + mode);
                Ok(new ButtonBase[] { gear, back }.All(b => b.Focusable && b.ToolTip != null && b.Content is string && Icons.ForLabel((string)b.Content) != null), "1.18: gear and arrow have a name, an icon and a tooltip" + mode);
                w.UpdateBtn.Content = "Update to 10.10.10"; w.UpdateBtn.Visibility = Visibility.Visible;
                var root = (FrameworkElement)w.Content; root.Measure(new Size(560, double.PositiveInfinity)); root.Arrange(new Rect(0, 0, 560, root.DesiredSize.Height)); root.UpdateLayout();
                var head = (FrameworkElement)VisualParent118(name, 2); var right = head is DockPanel ? (FrameworkElement)((DockPanel)head).Children[0] : null;
                double end = name.TranslatePoint(new Point(name.DesiredSize.Width, 0), root).X, start = right.TranslatePoint(new Point(0, 0), root).X, stop = right.TranslatePoint(new Point(right.ActualWidth, 0), root).X;
                Ok(end <= start && stop <= 560, "1.18: the header fits a 560 px window with an update waiting (" + Math.Round(end) + " / " + Math.Round(start) + " - " + Math.Round(stop) + ")" + mode);
                w.Exiting = true; w.Close();
            }
        }
        static DependencyObject VisualParent118(DependencyObject o, int up) { while (up-- > 0) o = System.Windows.Media.VisualTreeHelper.GetParent(o); return o; }
    }
}
