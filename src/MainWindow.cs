// Hallow Assist main window: "Get help" (show a code and password, nothing is shared until you click Allow) and
// "Help someone" (enter their code and password), plus settings: your relay, your name, unattended access, the Hallow links.
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace HallowAssist
{
    public class MainWindow : Window
    {
        readonly Controller c;
        StackPanel getHelp, helpSomeone; TextBox code, pw, nameBox, relayBox; TextBlock helpStatus, relayStatus, unattendedInfo, state;
        public Button UpdateBtn;
        public bool Exiting;

        public MainWindow(Controller controller)
        {
            c = controller;
            Ui.Dress(this, "Hallow Assist", 860);
            ResizeMode = ResizeMode.CanMinimize; WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Build();
            Closing += (s, e) => { if (!Exiting && !Snap.On) { e.Cancel = true; c.MainClosing(); } };
            AllowDrop = false;
        }

        // v1.18 (Graphite): a plain header - the app's name, or Settings with a way back; Settings and a More menu for the rarer things on the right -
        // the two cards on the Help page, and a slim status bar at the bottom for what's going on
        bool onSettings; FrameworkElement helpPage, settingsPage; System.Windows.Controls.Primitives.ToggleButton settingsBtn; FrameworkElement appTitle, settingsTitle;
        public void Build()
        {
            var root = new DockPanel();
            // ---- the header: the name (on Settings: back and the page's name); Update, Settings and More on the right
            var head = new DockPanel { Margin = new Thickness(24, 14, 18, 0), MinHeight = 38 };
            var names = new Grid { VerticalAlignment = VerticalAlignment.Center };
            appTitle = Ui.Header(18); names.Children.Add(appTitle);
            var back = Ui.Ghost("Back to Help", () => ShowSettings(false), true); back.Margin = new Thickness(-8, 0, 6, 0); back.VerticalAlignment = VerticalAlignment.Center;
            var st = Ui.T("Settings", 18, true); st.VerticalAlignment = VerticalAlignment.Center;
            settingsTitle = Ui.Row(back, st); names.Children.Add(settingsTitle);
            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            UpdateBtn = new Button { Style = Ui.S("Accent"), Visibility = Visibility.Collapsed, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            UpdateBtn.Click += (s, e) => c.InstallUpdate();
            right.Children.Add(UpdateBtn);
            settingsBtn = new SwitchToggle { Content = "Settings", Tag = "icon", Style = Ui.S("Ghost"), Width = 34, Height = 34, Padding = new Thickness(0), Margin = new Thickness(0, 0, 4, 0), ToolTip = "Settings: relay, look, unattended access, received files" };
            settingsBtn.Click += (s, e) => ShowSettings(settingsBtn.IsChecked == true);
            right.Children.Add(settingsBtn);
            var more = Ui.Ghost("More", null, true, "More: connection history, received files, recordings, updates"); more.Margin = new Thickness(0);
            more.Click += (s, e) => Ui.Drop(more, MoreMenu());
            right.Children.Add(more);
            DockPanel.SetDock(right, Dock.Right); head.Children.Add(right);
            head.Children.Add(names); DockPanel.SetDock(head, Dock.Top); root.Children.Add(head);
            // ---- bottom status bar: the latest message; the version and "end-to-end encrypted" on the right
            var foot = new Border { Padding = new Thickness(24, 8, 24, 10), MinHeight = 34 };
            var fd = new DockPanel();
            var ver = Ui.Muted("Hallow Assist " + Program.Version + "  ·  end-to-end encrypted", 11.5); ver.TextWrapping = TextWrapping.NoWrap; ver.VerticalAlignment = VerticalAlignment.Center; ver.Margin = new Thickness(16, 0, 0, 0);
            ver.ToolTip = "Everything between the two PCs is end-to-end encrypted; your relay can't see screens, keys or chat.";
            DockPanel.SetDock(ver, Dock.Right); fd.Children.Add(ver);
            state = Ui.T("", 11.5, false, Ui.R("Muted"), 0); state.VerticalAlignment = VerticalAlignment.Center; fd.Children.Add(state);
            foot.Child = fd; DockPanel.SetDock(foot, Dock.Bottom); root.Children.Add(foot);
            // ---- the pages, in one place: the hidden one still takes its room, so the window doesn't jump when you switch
            var pages = new Grid();
            var hp = new StackPanel { Margin = new Thickness(24, 16, 24, 14) };
            if (AssistSettings.WsUri(c.S.RelayUrl) == null)
            {
                var warn = new Border { Background = Ui.L("#3A2E14"), CornerRadius = new CornerRadius(16), Padding = new Thickness(16, 10, 10, 10), Margin = new Thickness(0, 0, 0, 16) };
                var wd = new DockPanel();
                var open = Ui.Ghost("Open Settings", () => ShowSettings(true)); open.Margin = new Thickness(10, 0, 0, 0); open.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(open, Dock.Right); wd.Children.Add(open);
                var wt = Ui.T("First, set the relay address in Settings. Hallow Assist connects through a relay that you or your helper run - its setup guide is NAS-DEPLOY.md, next to Hallow Assist's README.", 12.5, false, Ui.Amber); wt.VerticalAlignment = VerticalAlignment.Center; wd.Children.Add(wt);
                warn.Child = wd; hp.Children.Add(warn);
            }
            var grid = new Grid(); grid.ColumnDefinitions.Add(new ColumnDefinition()); grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) }); grid.ColumnDefinitions.Add(new ColumnDefinition());
            getHelp = new StackPanel(); helpSomeone = new StackPanel();
            var c1 = Ui.Card(getHelp, 22); var c2 = Ui.Card(helpSomeone, 22); Grid.SetColumn(c2, 2);
            grid.Children.Add(c1); grid.Children.Add(c2);
            hp.Children.Add(grid);
            helpPage = hp; pages.Children.Add(hp);
            var setp = BuildSettings(); setp.Margin = new Thickness(24, 0, 24, 14);
            settingsPage = setp; pages.Children.Add(setp);
            root.Children.Add(pages);
            Content = root;
            ShowSettings(onSettings);
            RefreshGetHelp(); RefreshHelpSomeone();
        }
        // v1.13: the Help or the Settings page
        public void ShowSettings(bool on)
        {
            onSettings = on;
            if (helpPage == null) return;
            helpPage.Visibility = on ? Visibility.Hidden : Visibility.Visible; settingsPage.Visibility = on ? Visibility.Visible : Visibility.Hidden;
            appTitle.Visibility = on ? Visibility.Hidden : Visibility.Visible; settingsTitle.Visibility = on ? Visibility.Visible : Visibility.Hidden; settingsBtn.IsChecked = on;
        }
        // v1.13: the rarer things, in one menu
        ContextMenu MoreMenu()
        {
            var m = new ContextMenu();
            m.Items.Add(Ui.Item("Connection history", "clock-rotate-left", () => c.ShowHistory()));
            m.Items.Add(Ui.Item("Open received files", "folder-open", () => OpenFolder(c.S.ReceiveDir())));
            m.Items.Add(Ui.Item("Open recordings", "film", () => OpenFolder(SessionRecorder.DefaultFolder())));
            m.Items.Add(new Separator { Background = Ui.R("Line"), Margin = new Thickness(4) });
            m.Items.Add(Ui.Item("Check for updates", "arrows-rotate", () => c.CheckForUpdate(true)));
            m.Items.Add(Ui.Item("Settings", "gear", () => ShowSettings(true)));
            return m;
        }

        static FrameworkElement CardTitle(string icon, string text)
        {
            var r = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
            var i = Icons.Make(icon, 18, Ui.R("Text")); i.Margin = new Thickness(0, 0, 10, 0); i.VerticalAlignment = VerticalAlignment.Center; r.Children.Add(i);
            r.Children.Add(new TextBlock { Text = text, FontSize = 17, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            return r;
        }

        public void RefreshGetHelp()
        {
            if (getHelp == null) return;
            getHelp.Children.Clear();
            getHelp.Children.Add(CardTitle("hand-holding-heart", "Get help"));
            var h = c.Host;
            if (h == null || h.State == HostState.Ended || h.Unattended)
            {
                getHelp.Children.Add(Ui.Muted("Someone you trust sees your screen - and, if you let them, uses your mouse and keyboard. They get a code and password from you, and nothing is shared until you click Allow.", 12.5, 12));
                var b = Ui.Btn("Get help", () => c.GetHelp(), true); b.HorizontalAlignment = HorizontalAlignment.Left; b.Padding = new Thickness(18, 8, 18, 8);
                b.IsEnabled = AssistSettings.WsUri(c.S.RelayUrl) != null;
                getHelp.Children.Add(b);
                if (h != null && h.State == HostState.Ended && !h.Unattended && h.EndReason != null) getHelp.Children.Add(Ui.T(h.EndReason, 12, false, Ui.Amber, 0));
                // v1.16: whether your phone (or another PC) can reach this one by itself - with Turn on... when it can't
                getHelp.Children.Add(UnattendedInfo.Line(c.UnattendedState(), c.UnattendedLock, () => c.SetUnattended(true)));
                return;
            }
            if (h.State == HostState.Starting) { getHelp.Children.Add(Ui.Muted("Connecting to the relay...", 13, 10)); var cb = Ui.Btn("Cancel", () => c.StopHost("Cancelled.")); cb.HorizontalAlignment = HorizontalAlignment.Left; getHelp.Children.Add(cb); return; }
            if (h.State == HostState.Connected)
            {
                getHelp.Children.Add(Ui.T(h.HelperName + " is connected" + (h.Control ? " and can use your mouse and keyboard." : " and can see your screen."), 14, true, null, 6));
                getHelp.Children.Add(Ui.Muted("Safety code " + h.Safety + ". The red bar at the top of your screen shows this too. Ctrl+Alt+End disconnects at once.", 12.5, 10));
                if (h.RecordingAsked) getHelp.Children.Add(Ui.T("\u25cf " + h.HelperName + " is recording this session on their PC - Stop recording is on the red bar.", 12.5, true, Ui.Red, 10));   // v1.5
                var db = Ui.Btn("Disconnect", () => c.StopHost("You disconnected."), true); db.HorizontalAlignment = HorizontalAlignment.Left; getHelp.Children.Add(db);
                return;
            }
            getHelp.Children.Add(Ui.Muted("Tell the person helping you these two (by phone or in person):", 12.5, 2));
            var codeRow = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            codeRow.Children.Add(Ui.Section("Code", 10)); ((FrameworkElement)codeRow.Children[0]).Margin = new Thickness(0, 10, 0, 0);
            codeRow.Children.Add(new TextBlock { Text = h.Code == null ? "..." : Ui.FormatCode(h.Code), FontSize = 34, FontWeight = FontWeights.Bold, FontFamily = new FontFamily("Consolas") });
            codeRow.Children.Add(Ui.Section("Password", 8)); ((FrameworkElement)codeRow.Children[2]).Margin = new Thickness(0, 8, 0, 0);
            codeRow.Children.Add(new TextBlock { Text = h.Password ?? "...", FontSize = 30, FontWeight = FontWeights.Bold, FontFamily = new FontFamily("Consolas") });
            getHelp.Children.Add(codeRow);
            var st = h.State == HostState.Checking ? "Someone is connecting - checking the password..." : h.State == HostState.Asking ? h.HelperName + " is asking to connect - answer the question on your screen." :
                h.WrongPasswords > 0 ? "Someone typed a wrong password (" + h.WrongPasswords + " of 3). Still waiting." : "Waiting for your helper. The code stops working if nobody uses it within 10 minutes.";
            getHelp.Children.Add(Ui.T(st, 12.5, false, h.WrongPasswords > 0 ? Ui.Amber : Ui.R("Muted"), 10));
            var copy = Ui.Btn("Copy code and password", () => { try { Clipboard.SetText("Hallow Assist code " + Ui.FormatCode(h.Code) + "  password " + h.Password); state.Text = "Copied - paste it into a message only to the person you trust."; } catch { } });
            getHelp.Children.Add(Ui.Row(copy, Ui.Ghost("Cancel", () => c.StopHost("Cancelled."))));
        }

        public void RefreshHelpSomeone()
        {
            if (helpSomeone == null) return;
            var keepCode = code != null ? code.Text : "";
            helpSomeone.Children.Clear();
            helpSomeone.Children.Add(CardTitle("display", "Help someone"));
            var v = c.Viewer;
            if (v != null && v.State != ViewerState.Ended)
            {
                helpSomeone.Children.Add(Ui.T(v.State == ViewerState.Connected ? "You're connected - their screen is in its own window." : v.Status, 13, true, null, 8));
                helpSomeone.Children.Add(Ui.Row(Ui.Btn("Show their screen", () => c.ShowViewer()), Ui.Btn("Disconnect", () => v.End("You ended the session.", true), true)));
                // v1.1: one of your own PCs (not a one-time password) can be kept in Your PCs
                if (v.State == ViewerState.Connected && !v.OneTimePassword && c.S.FindPc(v.Code) == null && c.S.Pcs.Count < AssistSettings.MaxPcs)
                {
                    var save = Ui.Btn("Save this PC to Your PCs", () =>
                    {
                        var d = new SavePcDialog(v.Code, false) { Owner = this };
                        if (d.ShowDialog() == true) { c.SavePc(d.PcName, v.Code, d.Remember ? v.PasswordKey : null, v.HostUnattended ? v.HostMac : null); Say("Saved to Your PCs."); }
                    });
                    save.HorizontalAlignment = HorizontalAlignment.Left; save.Margin = new Thickness(0, 10, 0, 0);
                    helpSomeone.Children.Add(save);
                }
                else
                {
                    // already one of Your PCs, password typed this time: offer to remember it (only after it worked)
                    var known = c.S.FindPc(v.Code);
                    if (v.State == ViewerState.Connected && known != null && known.Key == null && known.KeysItem == null && !v.UsedSavedKey && !v.OneTimePassword && v.PasswordKey != null)
                    {
                        var rem = Ui.Btn("Remember the password for " + known.Name, () =>
                        {
                            if (!Ask.Confirm(this, "Remember the password for " + known.Name + " on this PC?", "It's kept as a key made from it, encrypted for your Windows account - but anyone who can sign in as you here could then connect to " + known.Name + ".",
                                "Remember password", "Not now", false)) return;
                            c.SavePc(known.Name, known.Code, v.PasswordKey); Say("Password remembered for " + known.Name + ".");
                        });
                        rem.HorizontalAlignment = HorizontalAlignment.Left; rem.Margin = new Thickness(0, 10, 0, 0);
                        helpSomeone.Children.Add(rem);
                    }
                }
                return;
            }
            AddYourPcs(v);
            if (c.S.Pcs.Count > 0) helpSomeone.Children.Add(Ui.Section("With a code", 14));
            helpSomeone.Children.Add(Ui.Muted("Ask them to open Hallow Assist and click Get help - on their PC, or on their Android phone (you see its screen, view-only) - then type what it shows. Or use any browser (phone, tablet, TV) at your relay's address.", 12.5, 10));
            var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(92) }); g.ColumnDefinitions.Add(new ColumnDefinition());
            for (int i = 0; i < 3; i++) g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) });
            code = Ui.Field(keepCode); code.FontSize = 16; code.MaxLength = 13; pw = Ui.Field(); pw.FontSize = 16; pw.CharacterCasing = CharacterCasing.Normal; nameBox = Ui.Field(c.S.Name); nameBox.MaxLength = 40;
            AddRow(g, 0, "Their code", code); AddRow(g, 1, "Password", pw); AddRow(g, 2, "Your name", nameBox);
            helpSomeone.Children.Add(g);
            helpStatus = Ui.T(v != null && v.State == ViewerState.Ended ? v.EndReason : "", 12, false, Ui.Amber, 6);
            helpSomeone.Children.Add(helpStatus);
            var go = Ui.Btn("Connect", () =>
            {
                var cd = Kdf.NormCode(code.Text);
                if (cd.Length != 9) { helpStatus.Text = "The code has 9 digits."; return; }
                if (pw.Text.Trim().Length == 0) { helpStatus.Text = "Type the password they read out to you."; return; }
                if (nameBox.Text.Trim().Length == 0) { helpStatus.Text = "Type your name - they see it before they say yes."; return; }
                c.S.Name = nameBox.Text.Trim(); c.S.Save();
                c.Connect(cd, pw.Text, c.S.Name);
            }, true);
            go.IsDefault = true; go.HorizontalAlignment = HorizontalAlignment.Left; go.Padding = new Thickness(18, 8, 18, 8);
            go.IsEnabled = AssistSettings.WsUri(c.S.RelayUrl) != null;
            var add = Ui.Ghost("Add one of your PCs", AddPc); add.IsEnabled = c.S.Pcs.Count < AssistSettings.MaxPcs;
            var buttons = Ui.Row(go, add); buttons.HorizontalAlignment = HorizontalAlignment.Left;
            helpSomeone.Children.Add(buttons);
            if (focusPassword) { focusPassword = false; Dispatcher.BeginInvoke(new Action(() => pw.Focus()), System.Windows.Threading.DispatcherPriority.Input); }
        }

        // ---- v1.1: Your PCs (own PCs with unattended access): one-click Connect, newest first
        bool focusPassword;
        readonly System.Collections.Generic.Dictionary<string, System.Windows.Shapes.Ellipse> dots = new System.Collections.Generic.Dictionary<string, System.Windows.Shapes.Ellipse>();
        void PaintDot(System.Windows.Shapes.Ellipse d, string code)
        {
            string st; c.PcStatus.TryGetValue(code, out st);
            d.Fill = st == "online" ? Ui.Green : st == "busy" ? Ui.Amber : st == "offline" ? Ui.L("#575B61") : Brushes.Transparent;
            d.Stroke = st == null ? Ui.L("#575B61") : null; d.StrokeThickness = 1.2;
            d.ToolTip = st == "online" ? "Online - waiting for you" : st == "busy" ? "Online - someone is connected to it" : st == "offline" ? "Offline (switched off, asleep, or Hallow Assist isn't running there)" : "Not checked yet";
        }
        public void ShowPcStatus() { foreach (var kv in dots) PaintDot(kv.Value, kv.Key); }
        void AddYourPcs(ViewerSession last)
        {
            dots.Clear();
            if (c.WaitingForRestart)
            {
                var wr = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
                var stop = Ui.Btn("Stop waiting", () => { c.CancelRestartWait(); RefreshHelpSomeone(); }); DockPanel.SetDock(stop, Dock.Right); wr.Children.Add(stop);
                var wt = Ui.T("Waiting for your PC to restart - it reconnects by itself.", 12.5, false, Ui.Amber); wt.VerticalAlignment = VerticalAlignment.Center; wt.TextWrapping = TextWrapping.Wrap; wr.Children.Add(wt);
                helpSomeone.Children.Add(wr);
            }
            if (c.S.Pcs.Count == 0) return;
            helpSomeone.Children.Add(Ui.Section("Your PCs", 2));
            bool canGo = AssistSettings.WsUri(c.S.RelayUrl) != null;
            foreach (var pc in c.S.Pcs.OrderByDescending(p => p.LastUsed ?? "").ThenBy(p => p.Name))
            {
                var p = pc;
                var row = new DockPanel();
                // v1.5: Password... (typed, remembered, Hallow Keys) and Forget live in a small menu, so the row stays readable
                var more = Ui.Ghost("More", null, true, "Password, Forget"); more.Width = 30; more.Height = 30; more.Margin = new Thickness(4, 0, 0, 0); more.VerticalAlignment = VerticalAlignment.Center;
                var menu = new ContextMenu();
                var miPw = new MenuItem { Header = "Password..." };
                miPw.Click += (s, e) => { var d = new PcPasswordDialog(p) { Owner = this }; if (d.ShowDialog() == true) { c.SetPcPassword(p.Code, d.Mode, d.Item); Say(d.Mode == "keys" ? p.Name + " gets its password from Hallow Keys (item \u201c" + d.Item + "\u201d)." : "Saved."); } };
                var miForget = new MenuItem { Header = "Forget" };
                miForget.Click += (s, e) => { if (Ask.Confirm(this, "Remove " + p.Name + " from Your PCs?", p.Key != null ? "Its remembered password goes too." : null, "Remove", "Cancel", true)) c.ForgetPc(p.Code); };
                menu.Items.Add(miPw); menu.Items.Add(miForget);
                more.ContextMenu = menu; more.Click += (s, e) => { menu.PlacementTarget = more; menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom; menu.IsOpen = true; };
                DockPanel.SetDock(more, Dock.Right); row.Children.Add(more);
                var connect = Ui.Btn("Connect", () =>
                {
                    if (c.ConnectSaved(p)) return;
                    code.Text = Ui.FormatCode(p.Code); pw.Clear(); focusPassword = true;
                    helpStatus.Text = "Type the unattended password for " + p.Name + "."; helpStatus.Foreground = Ui.R("Muted");
                    pw.Focus();
                });
                connect.Margin = new Thickness(0);
                connect.IsEnabled = canGo && !c.AskingKeys; connect.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(connect, Dock.Right); row.Children.Add(connect);
                // v1.4: Wake-on-LAN, once this PC's network adapter is known (learned in an unattended session)
                if (Wol.ParseMac(p.Mac) != null)
                {
                    string st; c.PcStatus.TryGetValue(p.Code, out st);
                    var waking = c.Waking(p.Code);
                    var wake = Ui.Ghost(waking ? "Stop waiting" : "Wake", () => { if (c.Waking(p.Code)) c.CancelWake(); else c.Wake(p); });
                    wake.ToolTip = "Wake " + p.Name + " from sleep or off (Wake-on-LAN, network adapter " + Wol.ShowMac(p.Mac) + "). Only works on the same network as this PC, with Wake-on-LAN turned on in its BIOS and its network adapter's settings.";
                    wake.IsEnabled = waking || st != "online";
                    wake.Margin = new Thickness(0, 0, 6, 0); wake.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(wake, Dock.Right); row.Children.Add(wake);
                }
                var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
                var nameText = Ui.T(p.Name, 13, true); nameText.TextTrimming = TextTrimming.CharacterEllipsis; nameText.TextWrapping = TextWrapping.NoWrap;
                // v1.2: online dot (green = waiting for you, amber = someone is connected, grey = offline)
                var dot = new System.Windows.Shapes.Ellipse { Width = 9, Height = 9, Margin = new Thickness(0, 1, 7, 0), VerticalAlignment = VerticalAlignment.Center };
                dots[p.Code] = dot; PaintDot(dot, p.Code);
                var nameRow = new DockPanel(); DockPanel.SetDock(dot, Dock.Left); nameRow.Children.Add(dot); nameRow.Children.Add(nameText);
                info.Children.Add(nameRow);
                var detail = Ui.Muted(Ui.FormatCode(p.Code) + (p.KeysItem != null ? "  -  from Hallow Keys: " + p.KeysItem : p.Key != null ? "  -  remembered" : "  -  type the password"), 11.5); detail.TextTrimming = TextTrimming.CharacterEllipsis; detail.TextWrapping = TextWrapping.NoWrap; info.Children.Add(detail);
                info.ToolTip = p.KeysItem != null ? "Password from Hallow Keys: " + p.KeysItem + " (you approve it in Keys each time; it's never stored here)." : p.Key != null ? "The password is remembered on this PC (as an encrypted key)." : "You type the password each time.";
                row.Children.Add(info);
                // v1.13: a row with a hover background instead of lines; v1.10: picked from your phone ("connect <name>") -
                // outlined in the accent until you connect
                bool picked = c.SelectedPc == p.Code;
                var rb = new Border { Child = row, CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 6, 6, 6), Margin = new Thickness(-10, 0, -6, 2), Background = Brushes.Transparent,
                    BorderThickness = new Thickness(1.5), BorderBrush = picked ? Ui.Accent : Brushes.Transparent };
                if (picked) rb.Background = Ui.R("PanelHi");
                else { rb.MouseEnter += (s, e) => rb.Background = Ui.R("PanelHi"); rb.MouseLeave += (s, e) => rb.Background = Brushes.Transparent; }
                helpSomeone.Children.Add(rb);
            }
        }
        // v1.10 "connect <name>" (Hallow Remote / Hub): that PC outlined, its code in the box - Connect is still yours to click
        public void SelectPc(SavedPc p)
        {
            RefreshHelpSomeone();
            if (code == null || pw == null || helpStatus == null || !helpSomeone.Children.Contains(helpStatus)) return;
            code.Text = Ui.FormatCode(p.Code); pw.Clear();
            helpStatus.Text = PcShare.SelectedText(p); helpStatus.Foreground = Ui.R("Muted");
        }
        void AddPc()
        {
            var d = new SavePcDialog(null, true) { Owner = this };
            if (d.ShowDialog() != true) return;
            if (c.S.FindPc(d.Code) != null && !Ask.Confirm(this, "Replace it?", "That code is already in Your PCs.", "Replace", "Cancel", true)) return;
            c.SavePc(d.PcName, d.Code, d.Remember && !string.IsNullOrEmpty(d.Password) ? Kdf.PasswordKey(d.Password, d.Code) : null);
            Say("Added to Your PCs.");
        }
        static void AddRow(Grid g, int r, string label, FrameworkElement f)
        {
            var l = Ui.Muted(label, 12.5); l.VerticalAlignment = VerticalAlignment.Center; Grid.SetRow(l, r); g.Children.Add(l);
            f.VerticalAlignment = VerticalAlignment.Center; Grid.SetRow(f, r); Grid.SetColumn(f, 1); g.Children.Add(f);
        }

        public static readonly string[] LookChoices = { "Follow Hallow", "Light", "Dark" }, LookValues = { "hallow", "light", "dark" };
        // v1.13: the Settings page - sections with small labels, no frames
        FrameworkElement BuildSettings()
        {
            var sp = new StackPanel();
            sp.Children.Add(Ui.Section("Relay"));
            var rr = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            var lbl = Ui.Muted("Relay address", 12.5); lbl.Width = 110; lbl.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(lbl, Dock.Left); rr.Children.Add(lbl);
            var save = Ui.Btn("Save", SaveRelay); save.Margin = new Thickness(8, 0, 0, 0); DockPanel.SetDock(save, Dock.Right); rr.Children.Add(save);
            relayBox = Ui.Field(c.S.RelayUrl); rr.Children.Add(relayBox);
            sp.Children.Add(rr);
            relayStatus = Ui.Muted("Both people use the same relay, e.g. https://assist.example.com. The helper can also open that address in any browser.", 11.5, 8);
            relayStatus.Margin = new Thickness(110, 0, 0, 8);
            sp.Children.Add(relayStatus);
            sp.Children.Add(Ui.Switch("Connect directly when both PCs are on the same network - faster and smoother (the helper's PC may ask once to allow Hallow Assist on private networks)", !c.S.DirectOff, v => { c.S.DirectOff = !v; c.S.Save(); }));
            sp.Children.Add(Ui.Section("Look"));
            sp.Children.Add(Ui.Switch("Use the Hallow icon (when Hallow Hub runs, Hallow Assist lives in its tray menu)", c.S.UseHallowIcon, v => { c.S.UseHallowIcon = v; c.S.Save(); c.CheckHost(); }));
            sp.Children.Add(Ui.Switch("Use the Hallow accent (the colour picked in Hallow Toolkit)", c.S.UseHallowAccent, v => { c.S.UseHallowAccent = v; c.S.Save(); c.ApplyAccent(); }));
            // v1.11: light / dark
            var lk = new DockPanel { Margin = new Thickness(0, 4, 0, 6) };
            var ll = Ui.Muted("Look", 12.5); ll.Width = 110; ll.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(ll, Dock.Left); lk.Children.Add(ll);
            var look = new ComboBox { Style = Ui.S("Combo"), Width = 230, HorizontalAlignment = HorizontalAlignment.Left, ToolTip = "Follow Hallow = the Light / Dark / Same as Windows choice in Hallow Toolkit" };
            foreach (var o in LookChoices) look.Items.Add(new ComboBoxItem { Content = o });
            look.SelectedIndex = Math.Max(0, Array.IndexOf(LookValues, c.S.AppLook));
            look.SelectionChanged += (s, e) => { var v = LookValues[Math.Max(0, look.SelectedIndex)]; if (v == c.S.AppLook) return; c.S.AppLook = v; c.S.Save(); Dispatcher.BeginInvoke(new Action(c.ApplyAccent)); };
            lk.Children.Add(look); sp.Children.Add(lk);
            // unattended access - off by default
            sp.Children.Add(Ui.Section("Unattended access"));
            var ub = new StackPanel();
            // v1.16: the status block - on / off, what it's doing, who connected unattended, the last time; Turn on... when off
            unattendedBlock = new ContentControl { Content = UnattendedBlock(), Focusable = false };
            ub.Children.Add(unattendedBlock);
            ub.Children.Add(Ui.Switch("Unattended access to this PC - only for your own PCs (needs its own strong password and Start with Windows)", c.S.Unattended, v => c.SetUnattended(v)));
            unattendedInfo = Ui.Muted(UnattendedText(), 11.5, 0); unattendedInfo.Margin = new Thickness(52, 0, 0, 4);
            ub.Children.Add(unattendedInfo);
            if (c.S.Unattended) ub.Children.Add(Ui.Switch("Share this PC's sound in unattended sessions (you can still stop it on the red bar) - off by default", c.S.SoundUnattended, v => { c.S.SoundUnattended = v; c.S.Save(); }));
            if (c.S.Unattended) ub.Children.Add(Ui.Switch(OwnFiles.SettingText, c.S.AskOwnFiles, v => c.SetAskOwnFiles(v)));   // v1.7
            if (c.S.Unattended) ub.Children.Add(Ui.Switch(RemoteClip.SettingText, !c.S.ClipRemoteOff, v => c.SetClipRemote(v)));   // v1.9
            sp.Children.Add(ub);
            // v1.5: where received files go
            sp.Children.Add(Ui.Section("Received files"));
            var rf = new DockPanel();
            var reset = Ui.Ghost("Downloads", () => { c.S.ReceiveFolder = null; c.S.Save(); Build(); }); reset.ToolTip = "Back to Downloads\\Hallow Assist"; reset.Margin = new Thickness(4, 0, 0, 0); DockPanel.SetDock(reset, Dock.Right); rf.Children.Add(reset);
            var pick = Ui.Ghost("Change...", () =>
            {
                using (var d = new System.Windows.Forms.FolderBrowserDialog { Description = "Where should files you receive go?", SelectedPath = c.S.ReceiveDir() })
                    if (d.ShowDialog() == System.Windows.Forms.DialogResult.OK && System.IO.Directory.Exists(d.SelectedPath)) { c.S.ReceiveFolder = d.SelectedPath; c.S.Save(); Build(); }
            });
            pick.Margin = new Thickness(12, 0, 0, 0); DockPanel.SetDock(pick, Dock.Right); rf.Children.Add(pick);
            var rp = Ui.T(Snap.On ? @"C:\Users\you\Downloads\Hallow Assist" : c.S.ReceiveDir(), 12.5); rp.VerticalAlignment = VerticalAlignment.Center; rp.TextTrimming = TextTrimming.CharacterEllipsis; rf.Children.Add(rp);   // --snap: never a real path
            sp.Children.Add(rf);
            // (Check for updates, Connection history, received files and recordings: the More menu, top right)
            // v1.13.1: About - the one place that names what powers Hallow Assist (everyday screens use Hallow's own words)
            sp.Children.Add(Ui.Section("About"));
            sp.Children.Add(Ui.T("Hallow Assist " + Program.Version, 13, true));
            sp.Children.Add(Ui.Muted("Everything between the two PCs is end-to-end encrypted; your relay can't see screens, keys or chat. What powers it:", 11.5, 4));
            foreach (var l in new[] {
                "- Your own Hallow Assist relay (Node.js, no add-ons), run by you or your helper - it only passes sealed messages along",
                "- Windows' own cryptography (CNG: ECDH P-256, AES-256-GCM); WebCrypto in the browser viewer",
                "- FFmpeg from Hallow Clips, if it's on this PC: MP4 session recordings (otherwise a plain AVI; never downloaded here)",
                "- GitHub Releases: where the update check and updates come from",
                "- Font Awesome Free icons (CC BY 4.0)" })
                sp.Children.Add(Ui.Muted(l, 11, 2));
            return sp;
        }
        static void OpenFolder(string dir) { try { System.IO.Directory.CreateDirectory(dir); System.Diagnostics.Process.Start("explorer.exe", "\"" + dir + "\""); } catch { } }
        string UnattendedText()
        {
            // v1.16: the status block above says what it's doing; this line says what the switch does
            if (!c.S.Unattended) return "Turning it on asks for a strong password for this PC; Hallow Assist then starts with Windows.";
            return "Starts with Windows. Turning it off forgets this PC's code and unattended password.";
        }
        void SaveRelay()
        {
            var t = relayBox.Text.Trim();
            if (t.Length > 0 && AssistSettings.WsUri(t) == null) { relayStatus.Text = "That doesn't look like a relay address. Use https://... (plain http only for an address on this PC or your home network)."; relayStatus.Foreground = Ui.Amber; return; }
            c.S.RelayUrl = t; c.S.Save();
            relayStatus.Text = t.Length == 0 ? "No relay set." : "Saved. Checking " + AssistSettings.WebUrl(t) + "healthz ..."; relayStatus.Foreground = Ui.R("Muted");
            Build();
            c.CheckRelay(r => Dispatcher.BeginInvoke(new Action(() => { relayStatus.Text = r; })));
        }
        public void Say(string text, Brush color = null) { if (state != null) { state.Text = text; state.Foreground = color ?? Ui.R("Muted"); } }
        public void RefreshAll() { RefreshGetHelp(); RefreshHelpSomeone(); if (unattendedInfo != null) unattendedInfo.Text = UnattendedText(); if (unattendedBlock != null) unattendedBlock.Content = UnattendedBlock(); }
        ContentControl unattendedBlock;   // v1.16
        FrameworkElement UnattendedBlock() { return UnattendedInfo.Block(c.UnattendedState(), c.UnattendedLock, c.S.UnattendedCode, c.UnattendedHistory(), DateTime.Now, () => c.SetUnattended(true), () => c.ShowHistory()); }
    }
}
