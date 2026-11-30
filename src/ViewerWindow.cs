// Hallow Assist "Help someone" window: their screen, their monitors, control (if they allowed it), chat, clipboard, files,
// quality and connection stats. Ctrl+Alt+Del can't be sent from a normal app - the button says so.
using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace HallowAssist
{
    public class ViewerWindow : Window
    {
        [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint type);
        readonly ViewerSession v;
        readonly Image img; readonly Border stage; readonly TextBlock status, banner, stats, safetyText; readonly StackPanel monitors;
        readonly ToggleButton controlBtn, clipBtn, drawBtn, soundBtn, recBtn, theirClipBtn; readonly MenuItem sendCopiedBtn, getCopiedBtn, restartBtn; readonly ComboBox quality; readonly Border waitPanel;
        // v1.2: drawing on their screen - strokes go out in small batches while you drag
        bool snapRec;
        bool drawOn, drawing; long strokeId = new Random().Next(1, 1 << 30); readonly System.Collections.Generic.List<int> drawPts = new System.Collections.Generic.List<int>(); DispatcherTimer drawFlush;
        WriteableBitmap wb; ChatWindow chat;
        bool controlOn = true; int pending; System.Drawing.Rectangle dirty = System.Drawing.Rectangle.Empty; readonly object dirtyLock = new object();
        long lastFrames, lastBytes; DateTime lastStats = DateTime.UtcNow;
        // v1.15: their phone (view-only): a narrow window, only Chat and Disconnect; a click points (a chat line + a ring here)
        bool phoneLayout; readonly Canvas marks; readonly Button sendFileBtn, moreBtn; readonly Grid stageGrid;

        public ViewerWindow(ViewerSession session, string code)
        {
            v = session;
            Ui.Dress(this, "Hallow Assist - helping " + Ui.FormatCode(code), 1180);
            SizeToContent = SizeToContent.Manual; Height = 760; WindowStartupLocation = WindowStartupLocation.CenterScreen;
            MinWidth = 640; MinHeight = 420;
            var dp = new DockPanel();
            // toolbar (v1.13, the Hallow Hub look): quiet toggles on the left; quality, More and Disconnect (the one accent) on the right
            var top = new DockPanel { Margin = new Thickness(12, 8, 12, 8) };
            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
            var bar = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            monitors = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 8, 0) };
            bar.Children.Add(monitors);
            controlBtn = new ToggleButton { Content = "Control", Style = Ui.S("Pill"), Margin = new Thickness(0, 2, 4, 2), IsChecked = true, ToolTip = "Use their mouse and keyboard (when they allowed it)" };
            controlBtn.Click += (s, e) => { controlOn = controlBtn.IsChecked == true; };
            bar.Children.Add(controlBtn);
            clipBtn = new ToggleButton { Content = "Sync clipboard", Style = Ui.S("Pill"), Margin = new Thickness(0, 2, 4, 2), ToolTip = "Copied text goes both ways (only if they turned on clipboard sharing)" };
            clipBtn.Click += (s, e) => v.ClipSync = clipBtn.IsChecked == true;
            bar.Children.Add(clipBtn);
            // v1.9: your own PCs (unattended sessions): turn clipboard sharing on their PC on / off from here
            theirClipBtn = new ToggleButton { Content = RemoteClip.ToggleLabel(false), Style = Ui.S("Pill"), Margin = new Thickness(0, 2, 4, 2), ToolTip = RemoteClip.ToggleTip, Visibility = Visibility.Collapsed };
            theirClipBtn.Click += (s, e) => { var r = v.SetRemoteClipboard(!v.ClipboardAllowed); if (r != null) Note(r); Refresh(); };
            bar.Children.Add(theirClipBtn);

            // v1.4: their PC's sound - off until you turn it on, and only while they share it
            soundBtn = new ToggleButton { Content = "Sound", Style = Ui.S("Pill"), Margin = new Thickness(0, 2, 4, 2), ToolTip = "Hear their PC's sound. Off until you turn it on, and it only plays while they have Share sound on (their red bar says so)." };
            soundBtn.Click += (s, e) => v.SetSound(soundBtn.IsChecked == true);
            bar.Children.Add(soundBtn);
            drawBtn = new ToggleButton { Content = "Draw", Style = Ui.S("Pill"), Margin = new Thickness(0, 2, 4, 2), ToolTip = "Draw on their screen to show them where to click (lines fade after a few seconds). Right-click clears. Works in view-only sessions too." };
            drawBtn.Click += (s, e) => { drawOn = drawBtn.IsChecked == true; img.Cursor = drawOn ? Cursors.Pen : Cursors.Arrow; if (!drawOn) EndStroke(); };
            bar.Children.Add(drawBtn);
            // v1.5: recording on this PC (off until you click it; their red bar says Recording the whole time)
            recBtn = new ToggleButton { Content = "Record", Style = Ui.S("Pill"), Margin = new Thickness(0, 2, 4, 2),
                ToolTip = "Record what you see (and hear, if they share sound) to " + v.RecFolder + " on this PC. Their red bar says Recording the whole time - it can't start until their PC confirms that - and it stops if they press Stop recording or the session ends." };
            recBtn.Click += (s, e) => { if (v.Rec == ViewerSession.RecState.Off) Note(v.StartRecording() ?? ""); else v.StopRecording("You stopped recording.", true); Refresh(); };
            bar.Children.Add(recBtn);
            bar.Children.Add(Bb("Chat", OpenChat));
            sendFileBtn = Bb("Send a file", PickFile); bar.Children.Add(sendFileBtn);
            quality = new ComboBox { Style = Ui.S("Combo"), Width = 130, Margin = new Thickness(0, 2, 4, 2), ToolTip = "Picture quality" };
            foreach (var q in new[] { "Auto quality", "Best picture", "Balanced", "Fastest" }) quality.Items.Add(new ComboBoxItem { Content = q });
            quality.SelectedIndex = 0;
            quality.SelectionChanged += (s, e) => v.SetQuality(new[] { "auto", "best", "balanced", "fast" }[Math.Max(0, quality.SelectedIndex)]);
            right.Children.Add(quality);
            // the rarer things in one More menu: copied files both ways (v1.5; only while they share their clipboard, the receiving
            // side is asked first), restarting your own PC, and why Ctrl+Alt+Del isn't there
            var menu = new ContextMenu();
            sendCopiedBtn = new MenuItem { Header = "Send the files I copied" };
            sendCopiedBtn.Click += (s, e) => Note(v.SendCopiedFiles() ?? "");
            sendCopiedBtn.ToolTip = "Copy files in Explorer on this PC, then click here: they're asked, and once they accept, the files are on their clipboard - paste them into any folder there with Ctrl+V.";
            getCopiedBtn = new MenuItem { Header = "Copy their files here" };
            getCopiedBtn.Click += (s, e) => Note(v.GetCopiedFiles());
            getCopiedBtn.ToolTip = "Ask for the files they copied in Explorer on their PC: they're asked first (Allow / Deny) and nothing is sent unless they allow it; then you're asked before saving, and the files are in your received-files folder and on your clipboard (paste with Ctrl+V).";
            restartBtn = new MenuItem { Header = "Restart their PC...", Visibility = Visibility.Collapsed };
            restartBtn.Click += (s, e) => ConfirmRestart();
            restartBtn.ToolTip = "Your own PCs only (unattended access): Windows restarts and Hallow Assist connects again by itself when it's back.";
            var cad = new MenuItem { Header = "Ctrl+Alt+Del - ask them to press it", IsEnabled = false };
            ToolTipService.SetShowOnDisabled(cad, true);
            cad.ToolTip = "Ctrl+Alt+Del can't be sent: Windows only accepts it from their own keyboard. Ask them to press it.";
            foreach (var it in new[] { sendCopiedBtn, getCopiedBtn, restartBtn, cad }) { ToolTipService.SetShowOnDisabled(it, true); menu.Items.Add(it); }
            var more = Ui.Ghost("More", null, true, "More: copied files, restart their PC, Ctrl+Alt+Del"); more.Margin = new Thickness(0, 2, 6, 2);
            more.ContextMenu = menu; more.Click += (s, e) => Ui.Drop(more, menu);
            right.Children.Add(more); moreBtn = more;
            var end = Ui.Btn("Disconnect", () => v.End("You ended the session.", true), true); end.Margin = new Thickness(0, 2, 0, 2);
            right.Children.Add(end);
            DockPanel.SetDock(right, Dock.Right); top.Children.Add(right); top.Children.Add(bar);
            DockPanel.SetDock(top, Dock.Top); dp.Children.Add(top);
            banner = new TextBlock { Background = Ui.L("#3A2E14"), Foreground = Ui.Amber, Padding = new Thickness(12, 6, 12, 6), TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };
            DockPanel.SetDock(banner, Dock.Top); dp.Children.Add(banner);
            var foot = new DockPanel { Margin = new Thickness(12, 5, 12, 6) };
            stats = Ui.Muted("", 11.5); DockPanel.SetDock(stats, Dock.Right); foot.Children.Add(stats);
            status = Ui.Muted("", 11.5); foot.Children.Add(status);
            DockPanel.SetDock(foot, Dock.Bottom); dp.Children.Add(foot);
            // the screen
            img = new Image { Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Arrow, Focusable = true };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            var grid = new Grid(); stageGrid = grid;
            grid.Children.Add(img);
            marks = new Canvas { IsHitTestVisible = false }; grid.Children.Add(marks);   // v1.15: where you pointed on their phone
            var wp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MaxWidth = 460 };
            wp.Children.Add(Ui.T("Waiting for them to click Allow...", 17, true, null, 10));
            var sb = new Border { Background = Ui.R("PanelHi"), CornerRadius = new CornerRadius(10), Padding = new Thickness(14, 10, 14, 10), Margin = new Thickness(0, 0, 0, 10) };
            var sr = new DockPanel();
            safetyText = new TextBlock { FontSize = 26, FontWeight = FontWeights.Bold, Foreground = Ui.Accent, Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center }; DockPanel.SetDock(safetyText, Dock.Left);
            sr.Children.Add(safetyText); sr.Children.Add(Ui.Muted("Safety code - read it out; they should see the same 4 digits. Different digits = hang up.", 12));
            sb.Child = sr; wp.Children.Add(sb);
            wp.Children.Add(Ui.Muted("Everything is end-to-end encrypted - your relay only passes sealed messages along.", 12));
            waitPanel = new Border { Child = wp, Background = Ui.R("Panel"), CornerRadius = new CornerRadius(10), Padding = new Thickness(24), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            grid.Children.Add(waitPanel);
            stage = new Border { Background = Ui.L("#0C0A10"), Child = grid, Focusable = true };
            dp.Children.Add(stage);
            Content = dp;

            drawFlush = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) }; drawFlush.Tick += (s, e) => FlushStroke();
            img.MouseMove += (s, e) => { if (drawOn) { if (drawing) { int dx, dy; Norm(e, out dx, out dy); drawPts.Add(dx); drawPts.Add(dy); } return; } if (Ok()) { int nx, ny; Norm(e, out nx, out ny); v.Move(nx, ny); } };
            img.MouseDown += (s, e) =>
            {
                img.Focus();
                if (v.HostPhone)   // v1.15: a phone is view-only - a left click points there in a chat line
                {
                    if (e.ChangedButton == MouseButton.Left) { int px, py; Norm(e, out px, out py); var said = v.Point(px, py); if (said != null) { ShowMark(e.GetPosition(stageGrid)); if (chat != null) chat.Add("You", said, true); Note("Sent: " + said); } }
                    e.Handled = true; return;
                }
                if (drawOn)
                {
                    if (e.ChangedButton == MouseButton.Right) { v.ClearDraw(); e.Handled = true; return; }
                    if (e.ChangedButton != MouseButton.Left) return;
                    int dx, dy; Norm(e, out dx, out dy); strokeId++; drawing = true; drawPts.Clear(); drawPts.Add(dx); drawPts.Add(dy);
                    img.CaptureMouse(); drawFlush.Start(); e.Handled = true; return;
                }
                if (!Ok()) return; int nx, ny; Norm(e, out nx, out ny); img.CaptureMouse(); v.Button(Btn(e.ChangedButton), true, nx, ny); e.Handled = true; };
            img.MouseUp += (s, e) => { if (drawOn) { if (drawing && e.ChangedButton == MouseButton.Left) { EndStroke(); img.ReleaseMouseCapture(); } e.Handled = true; return; } if (!Ok()) return; int nx, ny; Norm(e, out nx, out ny); v.Button(Btn(e.ChangedButton), false, nx, ny); img.ReleaseMouseCapture(); e.Handled = true; };
            img.MouseWheel += (s, e) => { if (Ok()) v.Wheel(e.Delta, 0); };
            PreviewKeyDown += (s, e) => Key(e, true);
            PreviewKeyUp += (s, e) => Key(e, false);
            Deactivated += (s, e) => ReleaseKeys();
            AllowDrop = true;
            Drop += (s, e) => { var f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f == null) return; if (v.HostPhone) { Note("Files can't be sent to their phone in a Get help session."); return; } foreach (var p in f) Note(v.SendFile(p)); };
            Closing += (s, e) => { if (v.State != ViewerState.Ended) v.End("You ended the session.", true); if (chat != null) chat.ForceClose(); };

            v.Changed += () => Dispatcher.BeginInvoke(new Action(Refresh));
            v.Painted += r => { lock (dirtyLock) dirty = dirty.IsEmpty ? r : System.Drawing.Rectangle.Union(dirty, r); if (System.Threading.Interlocked.Exchange(ref pending, 1) == 0) Dispatcher.BeginInvoke(new Action(Paint), DispatcherPriority.Render); };
            v.Chat += t => Dispatcher.BeginInvoke(new Action(() => { OpenChat(); chat.Add("Them", t, false); }));
            v.Note += t => Dispatcher.BeginInvoke(new Action(() => Note(t)));
            v.Files.Offered += (name, size, answer) => Dispatcher.BeginInvoke(new Action(() => new PromptWindow("They want to send you a file", name + " (" + Transfers.Size(size) + "). It goes into " + v.Files.Folder + "." + Transfers.Warning(name), "Accept", "Decline", answer) { Owner = this }.Show()));
            v.Files.OfferedMany += (names, total, clip, answer) => Dispatcher.BeginInvoke(new Action(() => new PromptWindow(Transfers.BatchTitle("They", names.Length, clip), Transfers.BatchText(names, total, v.Files.Folder, clip && v.ClipboardAllowed), "Accept", "Decline", answer) { Owner = this }.Show()));
            if (!Snap.On) { var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; t.Tick += (s, e) => ShowStats(); t.Start(); }
            Refresh();
        }
        void FlushStroke() { if (drawPts.Count >= 2) { v.SendDraw(strokeId, drawPts.ToArray()); var lx = drawPts[drawPts.Count - 2]; var ly = drawPts[drawPts.Count - 1]; drawPts.Clear(); if (drawing) { drawPts.Add(lx); drawPts.Add(ly); } } }
        void EndStroke() { if (!drawing) return; FlushStroke(); drawing = false; drawPts.Clear(); drawFlush.Stop(); }
        void ConfirmRestart()
        {
            if (!v.CanRestart) return;
            var r = MessageBox.Show(this, "Restart this PC now?\n\nWindows restarts in 10 seconds (unsaved work there is lost). Hallow Assist connects again by itself when it's back - " +
                "if Windows asks someone to sign in first, it connects after that.", "Hallow Assist - restart their PC", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (r == MessageBoxResult.Yes) v.RequestRestart();
        }
        Button Bb(string label, Action a) { var b = Ui.Ghost(label, a); b.Margin = new Thickness(0, 2, 4, 2); return b; }
        bool Ok() { return controlOn && v.CanControl; }
        static int Btn(MouseButton b) { return b == MouseButton.Right ? 1 : b == MouseButton.Middle ? 2 : 0; }
        void Norm(MouseEventArgs e, out int nx, out int ny)
        {
            var p = e.GetPosition(img);
            nx = (int)Math.Round(Math.Max(0, Math.Min(1, p.X / Math.Max(1, img.ActualWidth))) * 65535);
            ny = (int)Math.Round(Math.Max(0, Math.Min(1, p.Y / Math.Max(1, img.ActualHeight))) * 65535);
        }
        readonly System.Collections.Generic.HashSet<int> held = new System.Collections.Generic.HashSet<int>();
        void Key(KeyEventArgs e, bool down)
        {
            if (!(img.IsKeyboardFocused || stage.IsKeyboardFocused) || !Ok()) return;
            var k = e.Key == System.Windows.Input.Key.System ? e.SystemKey : e.Key;
            int vk = KeyInterop.VirtualKeyFromKey(k); if (vk == 0) return;
            int scan = (int)MapVirtualKey((uint)vk, 4);   // MAPVK_VK_TO_VSC_EX: 0xE0xx for extended keys
            if (scan == 0) return;
            if ((scan & 0xFF00) == 0xE100) return;
            if (vk == 0x2D || vk == 0x2E || (vk >= 0x21 && vk <= 0x28) || vk == 0x5B || vk == 0x5C || vk == 0x5D || vk == 0x6F || vk == 0xA3 || vk == 0xA5) scan = 0xE000 | (scan & 0xFF);
            if (down) held.Add(scan); else held.Remove(scan);
            v.Key(scan, down); e.Handled = true;
        }
        void ReleaseKeys() { foreach (var s in held.ToArray()) v.Key(s, false); held.Clear(); }

        void Paint()
        {
            System.Threading.Interlocked.Exchange(ref pending, 0);
            System.Drawing.Rectangle r; lock (dirtyLock) { r = dirty; dirty = System.Drawing.Rectangle.Empty; }
            lock (v.ScreenLock)
            {
                var fb = v.Screen; if (fb.W == 0) return;
                if (wb == null || wb.PixelWidth != fb.W || wb.PixelHeight != fb.H) { wb = new WriteableBitmap(fb.W, fb.H, 96, 96, PixelFormats.Bgr32, null); img.Source = wb; r = new System.Drawing.Rectangle(0, 0, fb.W, fb.H); }
                r.Intersect(new System.Drawing.Rectangle(0, 0, fb.W, fb.H)); if (r.IsEmpty) return;
                wb.WritePixels(new Int32Rect(r.X, r.Y, r.Width, r.Height), fb.Pixels, fb.W * 4, (r.Y * fb.W + r.X) * 4);
            }
        }
        public void Refresh()
        {
            status.Text = v.Status + (v.Safety != null && v.State == ViewerState.Connected ? "  ·  safety code " + v.Safety : "");
            safetyText.Text = v.Safety ?? "----";
            waitPanel.Visibility = v.State == ViewerState.Connected ? Visibility.Collapsed : Visibility.Visible;
            banner.Text = v.Banner; banner.Visibility = string.IsNullOrEmpty(v.Banner) ? Visibility.Collapsed : Visibility.Visible;
            drawBtn.IsEnabled = v.State == ViewerState.Connected; if (!drawBtn.IsEnabled && drawOn) { drawOn = false; drawBtn.IsChecked = false; img.Cursor = Cursors.Arrow; EndStroke(); }
            restartBtn.Visibility = v.HostUnattended ? Visibility.Visible : Visibility.Collapsed; restartBtn.IsEnabled = v.CanRestart;
            controlBtn.IsEnabled = v.ControlAllowed; controlBtn.IsChecked = v.ControlAllowed && controlOn; controlBtn.Content = v.ControlAllowed ? "Control" : "View only";
            clipBtn.IsEnabled = v.ClipboardAllowed; if (!v.ClipboardAllowed) { clipBtn.IsChecked = false; v.ClipSync = false; }
            theirClipBtn.Visibility = v.HostUnattended ? Visibility.Visible : Visibility.Collapsed;   // v1.9
            theirClipBtn.IsEnabled = v.State == ViewerState.Connected; theirClipBtn.IsChecked = v.ClipboardAllowed; theirClipBtn.Content = RemoteClip.ToggleLabel(v.ClipboardAllowed);
            soundBtn.IsEnabled = v.State == ViewerState.Connected && v.HostHasSound; soundBtn.IsChecked = v.SoundOn;
            soundBtn.Content = v.SoundOn && !v.HostSharesSound ? "Sound (they haven't shared it)" : "Sound";
            sendCopiedBtn.IsEnabled = getCopiedBtn.IsEnabled = v.State == ViewerState.Connected && v.ClipboardAllowed;
            if (v.PullWaiting) getCopiedBtn.IsEnabled = false;   // v1.6: their PC is asking them
            getCopiedBtn.Header = v.PullWaiting ? FilePull.WaitingText : "Copy their files here";
            var rec = snapRec ? ViewerSession.RecState.On : v.Rec;
            recBtn.IsEnabled = v.State == ViewerState.Connected || rec != ViewerSession.RecState.Off; recBtn.IsChecked = rec != ViewerSession.RecState.Off;
            recBtn.Content = rec == ViewerSession.RecState.Asking ? "Record (waiting for their PC...)" : rec == ViewerSession.RecState.On ? "\u25cf Recording " + SessionRecorder.Elapsed(snapRec ? TimeSpan.FromSeconds(83) : DateTime.Now - v.RecStarted) : "Record";

            stats.ToolTip = string.IsNullOrEmpty(v.PathNote) ? null : v.PathNote;
            monitors.Children.Clear();
            if (v.Monitors.Length > 1)
                for (int i = 0; i < v.Monitors.Length; i++)
                {
                    var n = i; var b = new ToggleButton { Content = "Screen " + (i + 1), Style = Ui.S("Pill"), Margin = new Thickness(0, 2, 4, 2), IsChecked = v.Monitor == i };
                    b.Click += (s, e) => { v.SetMonitor(n); };
                    monitors.Children.Add(b);
                }
            if (v.HostPhone && !phoneLayout) PhoneLayout();
            if (v.State == ViewerState.Ended) { Title = "Hallow Assist - session ended"; waitPanel.Visibility = Visibility.Collapsed; banner.Text = v.EndReason; banner.Visibility = Visibility.Visible; }
        }
        // v1.15: their phone - nothing that needs control, a clipboard, files, sound or recording; a tall narrow window shaped like the phone
        void PhoneLayout()
        {
            phoneLayout = true;
            foreach (var el in new UIElement[] { controlBtn, clipBtn, theirClipBtn, soundBtn, drawBtn, recBtn, sendFileBtn, quality, moreBtn, monitors }) el.Visibility = Visibility.Collapsed;
            Title = "Hallow Assist - helping with their phone";
            img.Cursor = Cursors.Hand; MinWidth = 320; MinHeight = 420;
            // the status line and the stats under each other (side by side they don't fit a narrow window)
            DockPanel.SetDock(stats, Dock.Bottom); stats.TextWrapping = TextWrapping.Wrap; status.TextWrapping = TextWrapping.Wrap; stats.Margin = new Thickness(0, 2, 0, 0);
            if (Snap.On) return;
            var m = v.Monitors.Length > 0 ? v.Monitors[0] : null;
            var sz = PhoneHost.WindowSize(m != null ? m.W : 0, m != null ? m.H : 0, SystemParameters.WorkArea);
            Width = sz.Width; Height = sz.Height;
            Left = SystemParameters.WorkArea.Left + (SystemParameters.WorkArea.Width - Width) / 2; Top = SystemParameters.WorkArea.Top + (SystemParameters.WorkArea.Height - Height) / 2;
        }
        // a ring where you pointed, fading out in 2.5 s (only on this PC - their phone gets the chat line)
        void ShowMark(Point p)
        {
            var fill = Ui.AccentFill.Clone(); fill.Opacity = 0.2;
            var ring = new System.Windows.Shapes.Ellipse { Width = 44, Height = 44, Stroke = Ui.AccentFill, StrokeThickness = 4, Fill = fill };
            Canvas.SetLeft(ring, p.X - 22); Canvas.SetTop(ring, p.Y - 22); marks.Children.Add(ring);
            var fade = new System.Windows.Media.Animation.DoubleAnimation(1, 0, TimeSpan.FromSeconds(2.5)) { BeginTime = TimeSpan.FromSeconds(0.6) };
            fade.Completed += (s, e) => marks.Children.Remove(ring);
            ring.BeginAnimation(OpacityProperty, fade);
        }
        void ShowStats()
        {
            var now = DateTime.UtcNow; var secs = Math.Max(0.5, (now - lastStats).TotalSeconds);
            var fps = (v.Frames - lastFrames) / secs; var kbps = (v.FrameBytes - lastBytes) * 8 / secs / 1000;
            lastFrames = v.Frames; lastBytes = v.FrameBytes; lastStats = now;
            if (v.State == ViewerState.Connected) stats.Text = fps.ToString("0") + " fps  ·  " + (kbps >= 1000 ? (kbps / 1000).ToString("0.0") + " Mbit/s" : kbps.ToString("0") + " kbit/s") + "  ·  " + v.RttMs + " ms" + (v.QualityLabel != "" ? "  ·  " + v.QualityLabel : "") + (v.Direct ? "  ·  direct" : "  ·  via relay") + "  ·  encrypted" + (v.HostPhone ? PhoneHost.StatusTail : "");
        }
        void OpenChat()
        {
            if (chat == null) { chat = new ChatWindow("them") { Owner = this, Topmost = false }; chat.Send = t => v.SendChat(t); }
            if (!chat.IsVisible) chat.Show();
        }
        void PickFile()
        {
            var d = new Microsoft.Win32.OpenFileDialog { Title = "Send a file to them (they're asked first)" };
            if (d.ShowDialog(this) == true) Note(v.SendFile(d.FileName));
        }
        void Note(string t) { if (!string.IsNullOrEmpty(t)) status.Text = t; }

        // --snap: a made-up picture, never a real screen
        public void SnapRecording() { snapRec = true; Refresh(); }
        public void SnapFill()
        {
            v.State = ViewerState.Connected; v.ControlAllowed = true; v.Safety = "4827"; v.Status = "Connected."; v.QualityLabel = "good";
            v.Monitors = SyntheticSource.Mons;
            var src = new SyntheticSource(); System.Collections.Generic.List<System.Drawing.Rectangle> d; src.Capture(0, 1, out d);
            lock (v.ScreenLock) { v.Screen.Resize(src.FrameW, src.FrameH); Buffer.BlockCopy(src.Frame, 0, v.Screen.Pixels, 0, src.Frame.Length); }
            dirty = new System.Drawing.Rectangle(0, 0, src.FrameW, src.FrameH); Paint();
            stats.Text = "15 fps  ·  2.4 Mbit/s  ·  38 ms  ·  good  ·  direct  ·  encrypted";
            Refresh();
        }
        // v1.15: a made-up phone screen (a settings list), never a real one; marked = a pointing ring as after a click
        public void SnapFillPhone(bool marked)
        {
            v.State = ViewerState.Connected; v.HostPhone = true; v.Safety = "4827"; v.Status = "Connected."; v.Banner = PhoneHost.Banner;
            v.Monitors = new[] { new MonitorInfo { W = 1080, H = 2400, Primary = true } };
            int w = 540, h = 1200;
            using (var bmp = new System.Drawing.Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppRgb))
            {
                using (var g = System.Drawing.Graphics.FromImage(bmp))
                {
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    g.Clear(System.Drawing.Color.FromArgb(246, 244, 250));
                    using (var top = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(60, 64, 90))) g.FillRectangle(top, 0, 0, w, 48);
                    using (var f = new System.Drawing.Font("Segoe UI", 15)) g.DrawString("12:41", f, System.Drawing.Brushes.White, 20, 12);
                    using (var f = new System.Drawing.Font("Segoe UI", 26, System.Drawing.FontStyle.Bold)) g.DrawString("Settings", f, System.Drawing.Brushes.Black, 24, 80);
                    using (var f = new System.Drawing.Font("Segoe UI", 17)) using (var line = new System.Drawing.Pen(System.Drawing.Color.FromArgb(218, 211, 230)))
                        foreach (var it in new[] { "Wi-Fi", "Bluetooth", "Display", "Sound", "Notifications", "Battery", "Apps", "Made-up test screen" }.Select((t, i) => new { t, i }))
                        {
                            int y = 170 + it.i * 110;
                            using (var dot = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(120 + it.i * 15, 92, 192))) g.FillEllipse(dot, 28, y + 8, 40, 40);
                            g.DrawString(it.t, f, System.Drawing.Brushes.Black, 92, y + 10); g.DrawLine(line, 92, y + 80, w - 24, y + 80);
                        }
                }
                var bd = bmp.LockBits(new System.Drawing.Rectangle(0, 0, w, h), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
                lock (v.ScreenLock) { v.Screen.Resize(w, h); for (int y = 0; y < h; y++) Marshal.Copy(bd.Scan0 + y * bd.Stride, v.Screen.Pixels, y * w * 4, w * 4); }
                bmp.UnlockBits(bd);
            }
            dirty = new System.Drawing.Rectangle(0, 0, w, h); Paint();
            stats.Text = "4 fps  ·  310 kbit/s  ·  64 ms  ·  via relay  ·  encrypted" + PhoneHost.StatusTail;
            Refresh();
            if (marked) { v.Status = "Sent: " + PhoneHost.PointText(52000, 9000); Refresh(); }
        }
    }
}
