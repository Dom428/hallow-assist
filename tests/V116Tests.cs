// Hallow Assist 1.16 unit tests: unattended access you can see - its state from the app's parts, the headline for each state,
// who connected unattended (names and kinds from made-up history, each once, newest first), the last unattended connection,
// what status.json may say (a time and a kind, never a name), and the status block / Help line built in both looks (Turn on...
// only when it's off). Then the browser viewer's sound: proto.js's IMA ADPCM decoder must match this app's encoder byte for byte
// (checked by the integration test, which runs proto.js) - here the C# side's own round trip of the same test tone.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;

namespace HallowAssist.Tests
{
    public static partial class Run
    {
        static void V116()
        {
            var z = TimeSpan.Zero;
            Ok(UnattendedInfo.State(false, true, "Waiting", true, false, z) == "off" && UnattendedInfo.State(false, false, null, false, false, z) == "off", "1.16: unattended off is off, whatever else is going on");
            Ok(UnattendedInfo.State(true, false, null, false, false, z) == "norelay", "1.16: on without a relay address = set the relay first");
            Ok(UnattendedInfo.State(true, true, "Waiting", true, false, TimeSpan.FromMinutes(9)) == "locked", "1.16: after 5 wrong passwords = paused (locked) for the minutes left");
            Ok(UnattendedInfo.State(true, true, "Waiting", true, false, z) == "waiting" && UnattendedInfo.State(true, true, "Checking", true, false, z) == "waiting", "1.16: the unattended session waiting (or checking a password) = waiting for you");
            Ok(UnattendedInfo.State(true, true, "Connected", true, false, z) == "connected" && UnattendedInfo.State(true, true, "Asking", true, false, z) == "connected", "1.16: someone in the unattended session = connected");
            Ok(UnattendedInfo.State(true, true, "Waiting", false, true, z) == "paused" && UnattendedInfo.State(true, true, "Connected", false, true, z) == "paused", "1.16: Get help by code running = paused while you get help");
            Ok(UnattendedInfo.State(true, true, "Ended", true, false, z) == "offline" && UnattendedInfo.State(true, true, "Ended", true, true, z) == "paused", "1.16: the unattended session ended by itself = can't reach the relay (trying again); stopped on purpose = paused");
            Ok(UnattendedInfo.State(true, true, null, false, false, z) == "starting" && UnattendedInfo.State(true, true, "Starting", true, false, z) == "starting", "1.16: nothing running yet = starting");
            var heads = new[] { "off", "norelay", "locked", "paused", "connected", "offline", "starting", "waiting" }.Select(s => UnattendedInfo.Headline(s, TimeSpan.FromSeconds(61))).ToList();
            Ok(heads.Distinct().Count() == 8 && heads[0] == "Unattended access is off" && heads[2].Contains("2 min") && heads.Skip(1).All(h => h.StartsWith("Unattended access is")) && heads.All(h => h.Length <= 80),
                "1.16: a headline for each state, all different and short (" + heads[2] + ")");
            Ok(UnattendedInfo.Tone("off") == "muted" && UnattendedInfo.Tone("waiting") == "good" && UnattendedInfo.Tone("connected") == "good" && UnattendedInfo.Tone("offline") == "warn" && UnattendedInfo.Tone("locked") == "warn",
                "1.16: green when your PC can be reached, amber when it's on but can't, grey when off");
            Ok(UnattendedInfo.WhoRule.Contains("no list of allowed phones") && UnattendedInfo.WhoRule.Contains("code and its unattended password"), "1.16: the block says plainly who can connect (anyone with the code and the unattended password)");

            // who and when, from made-up history (newest first)
            var now = new DateTime(2026, 12, 22, 18, 0, 0);
            var hist = new List<HistoryEntry> {
                new HistoryEntry { Start = now.AddMinutes(-50).ToString("o"), End = now.AddMinutes(-25).ToString("o"), Helper = "Dom", Client = HelperKind.Phone, Unattended = true },
                new HistoryEntry { Start = now.AddHours(-3).ToString("o"), End = now.AddHours(-3).AddMinutes(5).ToString("o"), Helper = "Sam", Client = HelperKind.App },   // attended: not counted
                new HistoryEntry { Start = now.AddDays(-1).ToString("o"), End = now.AddDays(-1).AddMinutes(70).ToString("o"), Helper = "Dom", Client = HelperKind.Phone, Unattended = true },   // the same phone again
                new HistoryEntry { Start = now.AddDays(-2).ToString("o"), End = now.AddDays(-2).AddMinutes(3).ToString("o"), Helper = "dom ", Client = HelperKind.App, Unattended = true },
                new HistoryEntry { Start = now.AddDays(-3).ToString("o"), End = now.AddDays(-3).AddMinutes(3).ToString("o"), Helper = "Office", Client = null, Unattended = true },   // an entry from before 1.14
                new HistoryEntry { Start = now.AddDays(-4).ToString("o"), End = now.AddDays(-4).AddMinutes(3).ToString("o"), Helper = "Tablet", Client = HelperKind.Browser, Unattended = true },
                new HistoryEntry { Start = now.AddDays(-5).ToString("o"), End = now.AddDays(-5).AddMinutes(3).ToString("o"), Helper = "Laptop", Client = HelperKind.App, Unattended = true },
                null };
            var who = UnattendedInfo.WhoText(hist);
            Ok(who == "Connected unattended before: Dom (phone), dom (PC), Office (PC), Tablet (browser) and 1 more.", "1.16: who connected unattended - each name and kind once, newest first, attended sessions left out (" + who + ")");
            Ok(UnattendedInfo.WhoText(new List<HistoryEntry>()) == "Nobody has connected unattended yet." && UnattendedInfo.WhoText(hist.Where(e => e != null && !e.Unattended)) == "Nobody has connected unattended yet." && UnattendedInfo.WhoText(null) == "Nobody has connected unattended yet.",
                "1.16: nobody yet (also when only attended sessions happened, or there's no history)");
            var last = UnattendedInfo.LastText(hist, now);
            Ok(last == "Last unattended connection: today 17:10 - Dom (phone), 25 min.", "1.16: the last unattended connection: when, who, how long (" + last + ")");
            var running = new List<HistoryEntry> { new HistoryEntry { Start = now.AddMinutes(-3).ToString("o"), Helper = "Dom", Client = HelperKind.Phone, Unattended = true } };
            Ok(UnattendedInfo.LastText(running, now).EndsWith("Dom (phone), still connected.") && UnattendedInfo.LastText(hist.Skip(2), now).Contains("yesterday 18:00") && UnattendedInfo.LastText(hist.Skip(2), now).Contains("1 h 10 min"),
                "1.16: still connected / yesterday / hours (" + UnattendedInfo.LastText(hist.Skip(2), now) + ")");
            Ok(UnattendedInfo.LastText(null, now) == "Last unattended connection: none yet.", "1.16: no unattended connection yet");
            var weird = new List<HistoryEntry> { new HistoryEntry { Start = "not a time", Helper = "  \u0007 ", Unattended = true }, new HistoryEntry { Start = now.ToString("o"), Helper = new string('x', 90), Unattended = true } };
            Ok(UnattendedInfo.LastText(weird, now) == "Last unattended connection: Someone (PC)." && UnattendedInfo.WhoText(weird).Contains(new string('x', 40) + " (PC)") && !UnattendedInfo.WhoText(weird).Contains(new string('x', 41)),
                "1.16: a broken or very long history entry still reads well (no control characters, names cut at 40)");
            var t = UnattendedInfo.LastTime(hist); DateTime tt;
            Ok(t != null && DateTime.TryParse(t, out tt) && Math.Abs((tt - now.AddMinutes(-50)).TotalSeconds) < 2 && UnattendedInfo.LastKind(hist) == "phone" && UnattendedInfo.LastTime(null) == null && UnattendedInfo.LastKind(new List<HistoryEntry>()) == null,
                "1.16: status.json gets the last unattended time and kind (" + t + ", phone), null when there's none");
            Ok(!(t ?? "").Contains("Dom") && UnattendedInfo.LastKind(hist.Skip(4)) == "app", "1.16: status.json never names the helper; an entry from before 1.14 counts as the app");

            // the block and the line, in both looks: Turn on... only when off, and it calls the existing flow (the password dialog)
            Exception err = null;
            var th = new Thread(() => { try { BlockChecks(hist, now); } catch (Exception e) { err = e; } });
            th.SetApartmentState(ApartmentState.STA); th.Start(); th.Join();
            Ok(err == null, "1.16: the status block checks ran" + (err != null ? " (" + err.Message + ")" : ""));

            // the browser viewer decodes the PC's sound: the C# encoder's packets of a 440 Hz tone decode back to it (proto.js's
            // decoder is checked against these same packets in tests\integration.mjs)
            var pcm = new short[AudioMsg.ChunkSamples]; for (int i = 0; i < pcm.Length; i++) pcm[i] = (short)(8000 * Math.Sin(2 * Math.PI * 440 * i / 16000.0));
            var st = new int[2]; var a1 = AudioMsg.FromPcm(pcm, pcm.Length, st); var a2 = AudioMsg.Parse(a1.Encode());
            var back = a2.ToPcm(); double err2 = 0; for (int i = 64; i < back.Length; i++) err2 = Math.Max(err2, Math.Abs(back[i] - pcm[i]));
            Ok(a2.Count == 640 && a2.SampleRate == 16000 && err2 < 1600, "1.16: the sound packets the browser now decodes round-trip here (largest error " + err2 + " of 8000)");
        }
        static void BlockChecks(List<HistoryEntry> hist, DateTime now)
        {
            var app = Application.Current ?? new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var keep = Look.Light;
            foreach (var light in new[] { false, true })
            {
                Look.Light = light; app.Resources.MergedDictionaries.Clear(); app.Resources.MergedDictionaries.Add(Theme1151(light));
                int turned = 0, history = 0;
                var off = UnattendedInfo.Block("off", TimeSpan.Zero, null, hist, now, () => turned++, () => history++);
                var on = UnattendedInfo.Block("waiting", TimeSpan.Zero, "715390246", hist, now, () => turned++, () => history++);
                var bOff = Find116<Button>(off); var bOn = Find116<Button>(on);
                var textsOn = Find116<TextBlock>(on).Select(x => x.Text).ToList(); var textsOff = Find116<TextBlock>(off).Select(x => x.Text).ToList();
                Ok(bOff.Count == 1 && (bOff[0].Content as string ?? Label116(bOff[0])).StartsWith("Turn on unattended access") && textsOff.Contains(UnattendedInfo.OffText),
                    "1.16 (" + (light ? "light" : "dark") + "): off - one accent Turn on unattended access... and what it means");
                bOff[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Ok(turned == 1, "1.16: Turn on... runs the existing turn-on (the switch's password dialog), nothing else");
                Ok(textsOn.Any(x => x.Contains("715 390 246")) && textsOn.Contains(UnattendedInfo.WhoText(hist)) && textsOn.Contains(UnattendedInfo.LastText(hist, now)) && textsOn.Contains(UnattendedInfo.WhoRule)
                    && !bOn.Any(b => Label116(b).StartsWith("Turn on")), "1.16 (" + (light ? "light" : "dark") + "): on - the code, who connected, the last time, the rule, no Turn on");
                foreach (var b in bOn) b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Ok(history == 1 && turned == 1, "1.16: the Connection history button opens the history");
                var lineOff = UnattendedInfo.Line("off", TimeSpan.Zero, () => turned++); var lineOn = UnattendedInfo.Line("waiting", TimeSpan.Zero, () => turned++);
                Ok(Find116<Button>(lineOff).Count == 1 && Find116<Button>(lineOn).Count == 0 && Find116<TextBlock>(lineOn).Any(x => x.Text.StartsWith("Unattended access is on - waiting")), "1.16: the Help page line - Turn on... only when it's off");
                // narrow: the block fits 380 px without anything wider than that
                var host = new Border { Child = on, Width = 380 }; host.Measure(new Size(380, double.PositiveInfinity)); host.Arrange(new Rect(0, 0, 380, host.DesiredSize.Height)); host.UpdateLayout();
                Ok(Find116<TextBlock>(on).All(x => x.ActualWidth <= 381) && host.DesiredSize.Height > 60, "1.16: the block wraps at a narrow width (" + Math.Round(host.DesiredSize.Height) + " px tall)");
            }
            Look.Light = keep;
        }
        // --adpcm-vector: three packets of a made-up tone sweep (one stream, so the predictor carries on) as this app sends them,
        // and the samples this app's decoder makes of them - JSON on stdout for tests\integration.mjs
        static int AdpcmVector()
        {
            var st = new int[2]; var packets = new List<string>(); var pcms = new List<string>();
            for (int p = 0; p < 3; p++)
            {
                var pcm = new short[AudioMsg.ChunkSamples];
                for (int i = 0; i < pcm.Length; i++) { int n = p * pcm.Length + i; pcm[i] = (short)Math.Max(-32768, Math.Min(32767, 20000 * Math.Sin(2 * Math.PI * (200 + n / 4.0) * n / 16000.0) + (n % 97 == 0 ? 9000 : 0))); }
                var m = AudioMsg.FromPcm(pcm, pcm.Length, st); var b = m.Encode();
                packets.Add("\"" + Hex(b) + "\""); pcms.Add("[" + string.Join(",", AudioMsg.Parse(b).ToPcm().Select(x => x.ToString())) + "]");
            }
            Console.WriteLine("{\"packets\":[" + string.Join(",", packets) + "],\"pcm\":[" + string.Join(",", pcms) + "]}");
            return 0;
        }
        static string Label116(Button b) { var s = b.Content as string; if (s != null) return s; var tb = Find116<TextBlock>(b.Content as DependencyObject); return tb.Count > 0 ? tb[0].Text : ""; }
        static List<T> Find116<T>(DependencyObject root) where T : DependencyObject
        {
            var o = new List<T>(); if (root == null) return o;
            var stack = new Stack<DependencyObject>(); stack.Push(root);
            while (stack.Count > 0)
            {
                var d = stack.Pop(); var x = d as T; if (x != null) o.Add(x);
                foreach (var ch in LogicalTreeHelper.GetChildren(d)) { var dd = ch as DependencyObject; if (dd != null) stack.Push(dd); }
            }
            o.Reverse(); return o;
        }
    }
}
