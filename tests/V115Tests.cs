// Hallow Assist 1.15 unit tests: helping with a phone (Hallow Assist for Android 1.3's Get help). The phone is the host of an ordinary
// session, so these check what this PC does with it: a made-up phone frame sealed host -> viewer opens and lands in the picture, a phone's
// consent is view-only whatever it says about control, there's no direct offer and no recording, a click becomes a chat line saying where,
// and the window fits a phone's shape. Made-up data only (a drawn picture, invented names) - no relay, network or real screen.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;

namespace HallowAssist.Tests
{
    public static partial class Run
    {
        static byte[] MadeUpJpeg(int w, int h, Color c)
        {
            using (var b = new Bitmap(w, h)) { using (var g = Graphics.FromImage(b)) g.Clear(c); using (var ms = new MemoryStream()) { b.Save(ms, ImageFormat.Jpeg); return ms.ToArray(); } }
        }
        static void SetField(object o, string name, object value) { o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(o, value); }

        static void V115()
        {
            // where a click on their phone points, in words (3 x 3 regions, with the percentages)
            Ok(PhoneHost.PointText(60000, 5000) == "Look near the top right of your screen (92% across, 8% down)." &&
               PhoneHost.PointText(32768, 32768) == "Look in the middle of your screen (50% across, 50% down)." &&
               PhoneHost.PointText(32768, 64000) == "Look near the bottom of your screen, in the middle (50% across, 98% down)." &&
               PhoneHost.PointText(0, 30000) == "Look on the left side of your screen, halfway down (0% across, 46% down)." &&
               PhoneHost.PointText(5000, 65535) == "Look near the bottom left of your screen (8% across, 100% down).",
                "a point on their phone in words: " + PhoneHost.PointText(60000, 5000));
            // a tall phone window fits a 1080p work area, keeps roughly the phone's shape and never gets too narrow
            var s1 = PhoneHost.WindowSize(1080, 2400, new System.Windows.Rect(0, 0, 1920, 1040));
            var s2 = PhoneHost.WindowSize(720, 1280, new System.Windows.Rect(0, 0, 1366, 728));
            var s3 = PhoneHost.WindowSize(0, 0, new System.Windows.Rect(0, 0, 800, 560));
            Ok(s1.Height <= 1040 * 0.92 + 0.5 && s1.Width >= 360 && s1.Width < 520 && s2.Height <= 728 && s2.Width >= 360 && s3.Height >= 480 && s3.Width >= 360,
                "the phone window fits the screen and stays narrow (" + s1 + ", " + s2 + ", " + s3 + ")");

            // round trip: a made-up phone frame (one JPEG tile, the whole picture) sealed by the host (the phone) opens here and is drawn
            SessionKeys vk, hk; Pair(out vk, out hk);
            var phone = new Channel(hk, true); var pc = new Channel(vk, false);
            var jpeg = MadeUpJpeg(90, 200, Color.FromArgb(30, 200, 90));
            var fr = new FrameMsg { Mon = 0, SrcW = 1080, SrcH = 2400, EncW = 90, EncH = 200, Seq = 1, Flags = 1, Tiles = new List<Tile> { new Tile { X = 0, Y = 0, W = 90, H = 200, Jpeg = jpeg } } };
            var opened = FrameMsg.Parse(pc.Open(phone.Seal(fr.Encode())));
            var fb = new FrameBuffer(); fb.Resize(opened.EncW, opened.EncH); var area = fb.Apply(opened.Tiles[0]);
            int px = (100 * 90 + 45) * 4;
            Ok(opened.SrcW == 1080 && opened.SrcH == 2400 && opened.Tiles.Count == 1 && area.Width == 90 && area.Height == 200 && fb.Pixels[px + 1] > 170 && fb.Pixels[px + 2] < 70,
                "a made-up phone frame sealed by the phone opens here and lands in the picture (green " + fb.Pixels[px + 1] + ")");
            var tampered = phone.Seal(fr.Encode()); tampered[tampered.Length - 5] ^= 1;
            Ok(Throws(() => pc.Open(tampered), "changed"), "a changed phone frame is refused");

            // a phone's consent: view-only even if it claimed control, no direct offer, no recording, a click points in a chat line
            var v = new ViewerSession(new Uri("wss://relay.invalid/ws"), "602481375", "K7MX2P", "Dom");
            SessionKeys vk2, hk2; Pair(out vk2, out hk2);
            var host = new Channel(hk2, true); SetField(v, "chan", new Channel(vk2, false));
            v.State = ViewerState.Waiting;
            Invoke(v, "OnSealed", host.Seal(Msg.JsonMsg(new Dictionary<string, object> { { "t", "consent" }, { "allowed", true }, { "control", true }, { "clipboard", true }, { "phone", true }, { "host", "Gran's phone" },
                { "monitors", new[] { new Dictionary<string, object> { { "i", 0 }, { "w", 1080 }, { "h", 2400 }, { "primary", true } } } } })));
            Ok(v.State == ViewerState.Connected && v.HostPhone && !v.ControlAllowed && !v.ClipboardAllowed && !v.CanControl && v.Banner == PhoneHost.Banner && v.HostName == "Gran's phone" && v.Monitors.Length == 1 && v.Monitors[0].H == 2400,
                "a phone's consent is view-only (it said control: true), with its name and size");
            Ok(!v.DirectOffered, "no direct connection is offered to a phone (it only talks to the relay)");
            Ok(v.StartRecording() == PhoneHost.RecordRefused && v.Rec == ViewerSession.RecState.Off, "a phone session can't be recorded");
            var said = v.Point(60000, 5000);
            Ok(said == PhoneHost.PointText(60000, 5000) && v.Point(10, 10) == null, "a click points in a chat line (at most one every 0.6 s)");
            Invoke(v, "OnSealed", host.Seal(fr.Encode()));
            Ok(v.Frames == 1 && v.Screen.W == 90 && v.Screen.H == 200, "the phone's frame through the session lands in its picture");
            v.End("test", false);

            // a PC's consent is unchanged: not a phone, its control as it said, Point does nothing
            var w = new ViewerSession(new Uri("wss://relay.invalid/ws"), "481207365", "K7MX2P", "Dom") { AllowDirect = false };
            SessionKeys vk3, hk3; Pair(out vk3, out hk3);
            var host3 = new Channel(hk3, true); SetField(w, "chan", new Channel(vk3, false)); w.State = ViewerState.Waiting;
            Invoke(w, "OnSealed", host3.Seal(Msg.JsonMsg("t", "consent", "allowed", true, "control", true, "clipboard", false, "rec", true)));
            Ok(w.State == ViewerState.Connected && !w.HostPhone && w.ControlAllowed && w.Banner == "" && w.Point(100, 100) == null && w.HostCanRecord, "a PC's consent is as before (not a phone, control as allowed, no pointing)");
            w.End("test", false);
        }
    }
}
