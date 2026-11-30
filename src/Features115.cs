// Hallow Assist 1.15: helping someone's PHONE - Hallow Assist for Android 1.3's "Get help" shares the phone's screen with this PC.
//  - The phone is the host of an ordinary Hallow Assist session: it gets a 9-digit code from the same relay, makes a 6-character
//    one-time password, agrees the key exactly as a PC being helped does, and asks its person (Allow / Deny with your name and the
//    safety code). You type its code and password under Help someone as for a PC - nothing new on the relay, nothing new in the crypto.
//  - Its consent says "phone": true and "control": false. A phone is ALWAYS view-only: it has no input at all (it never reads the
//    input messages), so the viewer sends none and shows the phone's screen in a narrow window with only Chat and Disconnect.
//  - Pointing: a click on their screen can't show a pointer there (drawing over other apps needs Android's "display over other apps"
//    permission, which the phone app doesn't ask for), so it sends a chat line saying where - "Look near the top right of your screen" -
//    and shows a ring here for a moment so you see what you pointed at.
//  - Never recorded: Record isn't there, and StartRecording refuses for a phone (the phone never confirms a Recording notice anyway).
//    No direct connection is offered to a phone either (it only talks to the relay), so no firewall question.
using System;
using System.Windows;

namespace HallowAssist
{
    public static class PhoneHost
    {
        public const string Banner = "Their phone's screen - view only. Click the picture to point: they get a chat line saying where.";
        public const string RecordRefused = "Phone sessions are never recorded - Record isn't available.";
        public const string StatusTail = "  ·  not recorded";

        // where on their phone the helper clicked (0..65535 across and down), in words, as the chat line the phone shows
        public static string PointText(int nx, int ny)
        {
            int col = nx < 21845 ? 0 : nx < 43690 ? 1 : 2, row = ny < 21845 ? 0 : ny < 43690 ? 1 : 2;
            string[] rows = { "top", "middle", "bottom" }, cols = { "left", "middle", "right" };
            string where;
            if (row == 1 && col == 1) where = "in the middle of your screen";
            else if (col == 1) where = "near the " + rows[row] + " of your screen, in the middle";
            else if (row == 1) where = "on the " + cols[col] + " side of your screen, halfway down";
            else where = "near the " + rows[row] + " " + cols[col] + " of your screen";
            return "Look " + where + " (" + (int)Math.Round(nx / 655.35) + "% across, " + (int)Math.Round(ny / 655.35) + "% down).";
        }

        // the viewer window for a phone: a tall narrow window as close to the phone's shape as fits on this screen
        public static Size WindowSize(int phoneW, int phoneH, Rect work)
        {
            if (phoneW <= 0 || phoneH <= 0) { phoneW = 1080; phoneH = 2400; }
            double chromeW = 24, chromeH = 150;   // the window's edges, the toolbar, the banner and the status line
            double h = Math.Max(480, Math.Min(work.Height * 0.92, 980));
            double w = (h - chromeH) * phoneW / phoneH + chromeW;
            w = Math.Max(360, Math.Min(w, work.Width * 0.9));
            return new Size(Math.Round(w), Math.Round(h));
        }
    }
}
