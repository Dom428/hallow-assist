// Hallow Assist 1.16: unattended access you can see and check.
//  - Settings > Unattended access starts with a status block: on or off and what it's doing right now (waiting for you,
//    someone connected, paused, can't reach the relay ...), this PC's code, who has connected to it unattended before (from
//    Connection history - names and the kind of device: phone, app, browser) and the last unattended connection. When it's off,
//    one accent button "Turn on unattended access..." opens the same password dialog as the switch - nothing is turned on
//    without the unattended password and Start with Windows, exactly as before.
//  - The Help page's Get help card says whether unattended access is on, with the same button when it's off.
//  - Honest wording: there's no list of allowed phones. Anyone who has this PC's code AND its unattended password can connect;
//    turning it off forgets both (a new code and password next time).
//  - status.json gets "unattendedState" (off / starting / waiting / connected / paused / locked / offline / norelay),
//    "unattendedLast" (local ISO time of the last unattended session, null = none) and "unattendedLastKind" (phone / app /
//    browser) - never a name, code or password.
//  - The consent message tells the helper "unattendedOn" (whether this PC has unattended access turned on at all), so Hallow
//    Assist for Android 1.7 can say, in a session that needed Allow, how to turn it on. Older helpers ignore the field.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace HallowAssist
{
    public static class UnattendedInfo
    {
        public const string Off = "off", Starting = "starting", Waiting = "waiting", Connected = "connected", Paused = "paused", Locked = "locked", Offline = "offline", NoRelay = "norelay";

        // what unattended access is doing now. hostState = the running HostSession's state (null = none), hostUnattended = it's
        // the unattended one, paused = stopped on purpose (Get help is running), lockLeft = the wrong-password pause still to go
        public static string State(bool on, bool relaySet, string hostState, bool hostUnattended, bool paused, TimeSpan lockLeft)
        {
            if (!on) return Off;
            if (!relaySet) return NoRelay;
            if (lockLeft > TimeSpan.Zero) return Locked;
            if (hostState != null && hostState != "Ended" && !hostUnattended) return Paused;   // someone is getting help by code
            if (hostState == null) return paused ? Paused : Starting;
            if (!hostUnattended) return paused ? Paused : Starting;
            if (hostState == "Connected" || hostState == "Asking") return Connected;
            if (hostState == "Ended") return paused ? Paused : Offline;
            if (hostState == "Starting") return Starting;
            return Waiting;   // Waiting / Checking
        }

        public static string Headline(string state, TimeSpan lockLeft)
        {
            switch (state)
            {
                case Off: return "Unattended access is off";
                case NoRelay: return "Unattended access is on - set the relay address first";
                case Locked: return "Unattended access is paused for " + Math.Max(1, (int)Math.Ceiling(lockLeft.TotalMinutes)) + " min after 5 wrong passwords";
                case Paused: return "Unattended access is on - paused while you get help";
                case Connected: return "Unattended access is on - someone is connected now";
                case Offline: return "Unattended access is on - can't reach the relay right now (trying again)";
                case Starting: return "Unattended access is on - starting";
                default: return "Unattended access is on - waiting for you";
            }
        }
        // green = reachable, amber = on but not reachable now, muted = off
        public static string Tone(string state) { return state == Off ? "muted" : state == Waiting || state == Connected ? "good" : "warn"; }

        public const string OffText = "Nobody can connect to this PC unless you click Get help and then Allow. Turn it on for your own PCs, so you can reach them from your phone or another PC without anyone there.";
        public const string WhoRule = "Anyone who has this PC's code and its unattended password can connect - there's no list of allowed phones. Turning it off forgets both (a new code and password next time).";

        // the helpers (name + kind) who connected unattended, newest first, each once; at most max
        public static List<HistoryEntry> Helpers(IEnumerable<HistoryEntry> history, int max = 4)
        {
            var o = new List<HistoryEntry>(); var seen = new HashSet<string>();
            foreach (var e in history ?? new List<HistoryEntry>())
            {
                if (e == null || !e.Unattended) continue;
                var key = Clean(e.Helper).ToLowerInvariant() + "|" + Kind(e.Client);
                if (!seen.Add(key)) continue;
                o.Add(e); if (o.Count >= max) break;
            }
            return o;
        }
        // Connection history keeps the kind (HelperKind: phone / browser / app; anything else = app)
        static string Kind(string k) { return k == HelperKind.Phone || k == HelperKind.Browser ? k : HelperKind.App; }
        public static string KindWord(string kind) { kind = Kind(kind); return kind == HelperKind.Phone ? "phone" : kind == HelperKind.Browser ? "browser" : "PC"; }

        public static string WhoText(IEnumerable<HistoryEntry> history)
        {
            var all = (history ?? new List<HistoryEntry>()).Where(e => e != null && e.Unattended).ToList();
            var list = Helpers(all, 4);
            if (list.Count == 0) return "Nobody has connected unattended yet.";
            var total = Helpers(all, 1000).Count;
            var names = string.Join(", ", list.Select(e => Clean(e.Helper) + " (" + KindWord(e.Client) + ")"));
            return "Connected unattended before: " + names + (total > list.Count ? " and " + (total - list.Count) + " more" : "") + ".";
        }
        // the newest unattended session (history is newest first)
        public static HistoryEntry Last(IEnumerable<HistoryEntry> history) { return (history ?? new List<HistoryEntry>()).FirstOrDefault(e => e != null && e.Unattended); }
        public static string LastText(IEnumerable<HistoryEntry> history, DateTime now)
        {
            var e = Last(history);
            if (e == null) return "Last unattended connection: none yet.";
            DateTime s; if (!DateTime.TryParse(e.Start, null, System.Globalization.DateTimeStyles.RoundtripKind, out s)) return "Last unattended connection: " + Clean(e.Helper) + " (" + KindWord(e.Client) + ").";
            s = Local(s);
            DateTime end; bool ended = DateTime.TryParse(e.End, null, System.Globalization.DateTimeStyles.RoundtripKind, out end); if (ended) end = Local(end);
            var day = s.Date == now.Date ? "today" : s.Date == now.Date.AddDays(-1) ? "yesterday" : s.ToString("d MMM yyyy");
            var mins = ended && end > s ? (int)Math.Round((end - s).TotalMinutes) : 0;
            var len = !ended ? "still connected" : mins < 1 ? "under a minute" : mins < 60 ? mins + " min" : (mins / 60) + " h " + (mins % 60) + " min";
            return "Last unattended connection: " + day + " " + s.ToString("HH:mm") + " - " + Clean(e.Helper) + " (" + KindWord(e.Client) + "), " + len + ".";
        }
        static DateTime Local(DateTime d) { return d.Kind == DateTimeKind.Utc ? d.ToLocalTime() : d; }   // as Connection history reads its times
        static string Clean(string n) { var s = new string((n ?? "").Where(ch => !char.IsControl(ch)).ToArray()).Trim(); if (s.Length == 0) s = "Someone"; return s.Length > 40 ? s.Substring(0, 40) : s; }

        // status.json: when and from what kind of device - never who
        public static string LastTime(IEnumerable<HistoryEntry> history)
        {
            var e = Last(history); if (e == null) return null;
            DateTime s; return DateTime.TryParse(e.Start, null, System.Globalization.DateTimeStyles.RoundtripKind, out s) ? Family.Time(Local(s)) : null;
        }
        public static string LastKind(IEnumerable<HistoryEntry> history) { var e = Last(history); return e == null ? null : Kind(e.Client); }

        // ---- the status block (Settings) and the short line (Help page)
        public static FrameworkElement Block(string state, TimeSpan lockLeft, string code, IEnumerable<HistoryEntry> history, DateTime now, Action turnOn, Action showHistory)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 2, 0, 10) };
            var head = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            var dot = new Ellipse { Width = 10, Height = 10, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center, Fill = Dot(state) };
            DockPanel.SetDock(dot, Dock.Left); head.Children.Add(dot);
            var h = Ui.T(Headline(state, lockLeft), 14, true); h.TextWrapping = TextWrapping.Wrap; head.Children.Add(h);
            sp.Children.Add(head);
            var lines = new StackPanel { Margin = new Thickness(20, 0, 0, 0) };
            if (state == Off)
            {
                lines.Children.Add(Wrap(Ui.Muted(OffText, 12, 10)));
                var b = Ui.Btn("Turn on unattended access...", turnOn, true, "Asks for a strong password for this PC, then starts with Windows"); b.HorizontalAlignment = HorizontalAlignment.Left; b.Padding = new Thickness(16, 7, 16, 7);
                lines.Children.Add(b);
            }
            else
            {
                if (!string.IsNullOrEmpty(code)) lines.Children.Add(Wrap(Ui.T("This PC's code: " + Ui.FormatCode(code) + " - use it with your unattended password.", 12.5, false, null, 4)));
                lines.Children.Add(Wrap(Ui.Muted(WhoText(history), 12, 2)));
                lines.Children.Add(Wrap(Ui.Muted(LastText(history, now), 12, 2)));
                lines.Children.Add(Wrap(Ui.Muted(WhoRule, 11.5, 6)));
                var hb = Ui.Ghost("Connection history", showHistory); hb.HorizontalAlignment = HorizontalAlignment.Left; hb.Margin = new Thickness(-8, 0, 0, 0);
                lines.Children.Add(hb);
            }
            sp.Children.Add(lines);
            return sp;
        }
        // the Help page: one quiet line, plus Turn on... when it's off
        public static FrameworkElement Line(string state, TimeSpan lockLeft, Action turnOn)
        {
            var row = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
            var dot = new Ellipse { Width = 8, Height = 8, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center, Fill = Dot(state) };
            DockPanel.SetDock(dot, Dock.Left); row.Children.Add(dot);
            if (state == Off)
            {
                var b = Ui.Ghost("Turn on...", turnOn); b.Margin = new Thickness(6, -4, 0, -4); DockPanel.SetDock(b, Dock.Right); row.Children.Add(b);
            }
            var t = Ui.Muted(state == Off ? "Unattended access is off: your phone can't reach this PC without someone here." : Headline(state, lockLeft) + " (see Settings).", 12); t.TextWrapping = TextWrapping.Wrap; t.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(t);
            return row;
        }
        static Brush Dot(string state) { var tone = Tone(state); return tone == "good" ? Ui.Green : tone == "warn" ? Ui.Amber : Ui.R("Muted"); }
        static TextBlock Wrap(TextBlock t) { t.TextWrapping = TextWrapping.Wrap; return t; }
    }
}
