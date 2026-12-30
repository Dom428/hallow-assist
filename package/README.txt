HALLOW ASSIST - remote help for friends and family

See and control a PC with their OK, from your PC, phone or TV browser.

HOW TO INSTALL
1. Right-click the zip > Properties > tick "Unblock" > OK
2. Right-click the zip > Extract All
3. Double-click INSTALL.bat (no admin needed)
4. In Hallow Assist > Settings, set your relay address (both people use the same one).
   The relay is the "server" folder in this zip - see NAS-DEPLOY.md
   (https://github.com/Dom428/hallow-assist/blob/main/NAS-DEPLOY.md).

GETTING HELP
- Click Get help. Read the code and password to the person helping you.
- When they connect you see their name and a safety code: click Allow or Deny.
  Nothing is shared before Allow.
- While they're connected a red bar stays at the top of your screen.
  Disconnect there, press Ctrl+Alt+End, or close Hallow Assist to end it.

HELPING SOMEONE
- Type their code and password under Help someone - or open your relay's address in
  any browser (phone, tablet, TV, another PC).
- Mouse and keyboard (if they allowed it), their monitors, chat, copied text and copied
  files, files both ways (they're asked first), picture quality, recording on your PC.
- Ctrl+Alt+Del and admin (UAC) prompts can't be used remotely: they click those themselves.

NEW IN 1.18
- A new look: neutral black or clean white, rounder corners. The gear at the top right opens
  Settings, the arrow next to its name goes back.

NEW IN 1.17
- Switches, tabs and option buttons work for screen readers and other accessibility tools (before, they only looked switched: nothing was saved).

NEW IN 1.16
- Unattended access at a glance: Settings shows whether it's on and what it's doing (waiting,
  someone connected, paused, can't reach the relay), this PC's code, who has connected to it
  unattended (phone, PC or browser) and the last time. When it's off, "Turn on unattended
  access..." asks for its password as before. The Help page says whether your phone can reach
  this PC. Anyone with the code and the unattended password can connect - turn it off to lock
  everyone out.
- In a web browser (update the relay's files - relay 1.4): Sound plays their PC's sound while
  they share it, and Record records the session as a video file to save - their red bar says
  "Recording" first.
- Hallow Assist for Android 1.7 shows whether a PC allows unattended access and how to turn it on.

NEW IN 1.15.1
- Questions and messages on this PC (closing during a session, removing one of Your PCs, restarting their PC, updates ...)
  show as Hallow's own card over the window, light or dark, with clear buttons ("Restart their PC" / "Cancel"), the
  ones that end or delete something in red, the safe choice focused.

NEW IN 1.15
- Helping with someone's phone: in Hallow Assist for Android 1.3 they tap Get help and read you a
  code and password - type them under Help someone. Their phone asks them first (your name and the
  safety code). You see the phone's screen in a narrow window, view-only: chat, and click their
  screen to send "Look near the top right of your screen". Never recorded. Same relay - no update.

NEW IN 1.14
- Helping from a phone: Hallow Assist for Android (a separate app). Your PC's Allow question then
  says "They're using Hallow Assist on a phone.", and Connection history writes "(phone)".
- Relay 1.3 can hand out the Android app's signed updates (APP_DIR - see NAS-DEPLOY.md).
- Fix: when a helper said goodbye and left at once, this PC could go back to "waiting" on a
  closed code (with unattended access: unreachable until Hallow Assist restarted).

NEW IN 1.13.2
- Update prompts show the full version number (e.g. v1.4.1).

NEW IN 1.13.1
- Cleaner wording: Hallow's own names on everyday screens; the parts that power it are listed under Settings > About

NEW IN 1.13
- A cleaner, calmer look matching Hallow Hub: Help and Settings tabs at the top, the rarer
  things (connection history, received files, recordings, updates) in the ... menu.

LIGHT AND DARK (new in 1.11)
- Follows the Light / Dark / Same as Windows switch in Hallow Toolkit. Settings > Look
  can override it for Hallow Assist. The red bar stays red in both modes.

UNATTENDED ACCESS (your own PCs only)
- Off by default. Settings > Unattended access needs its own strong password and
  Start with Windows. The red bar still shows while you're connected.
- Sound isn't shared in unattended sessions unless you turn that on in Settings.
- Copied files are shared in unattended sessions without a question (and noted in Connection
  history) unless you turn on "Ask before my own PCs share files in unattended sessions".
- In unattended sessions your helper app can turn clipboard sharing on (the red bar says so) unless
  you turn off "Let my own PCs' clipboard be turned on remotely".

PRIVACY
- End-to-end encrypted: your relay passes sealed messages along and can't see screens,
  keys, chat or files. Crash reports stay on this PC. Nothing else is sent anywhere.

WHAT'S NEW IN 1.9
- Your own PCs (unattended sessions): the helper can turn clipboard sharing on and off from the
  viewer ("Their clipboard"), so copied text and "Copy their files here" work with nobody there. The
  red bar says "Clipboard shared (turned on by <helper>)". Sessions started with Get help are
  unchanged: only the person at the PC turns it on. Settings > "Let my own PCs' clipboard be turned
  on remotely" (on by default). A PC with 1.8 or earlier: "That PC needs Hallow Assist 1.9".

WHAT'S NEW IN 1.8
- New app icon: a hand holding a heart, in the Hallow family style (the relay's web page too).

WHAT'S NEW IN 1.7
- Your own PCs (unattended sessions) share their copied files without a question: "Copy their files
  here" sends them right away (you're still asked before saving), the PC's Connection history says
  "copied N files from this PC: <names>" with the time, and its red bar briefly says "Files copied by
  <helper>". Sessions started with Get help still ask, as in 1.6. To keep the question on your own
  PCs, turn on Settings > "Ask before my own PCs share files in unattended sessions" (off by default).

WHAT'S NEW IN 1.6
- "Copy their files here" now asks the person being helped first: their PC shows which files and how
  big, with Allow / Deny (Deny if nobody answers in 60 s; Ctrl+Alt+End still ends the session).
  Nothing leaves their PC before Allow. Both PCs need 1.6 for this - a 1.6 helper says
  "They need Hallow Assist 1.6 to share files this way" to an older PC.

WHAT'S NEW IN 1.5
- Your PCs can get their password from Hallow Keys (2.6 or newer): ... > Password... > "Password from
  Hallow Keys" and the item's name. You approve each use in Keys; the password is used once and wiped,
  never stored or logged. Turn on Keys > Settings > Developer tools > command line first.
- Copied files both ways while clipboard sharing is on: "Send the files I copied" / "Copy their files here"
  in the viewer, "Send copied files" on the red bar. One question for all the files; afterwards they're
  on the receiver's clipboard too (Ctrl+V in any folder). Same safety rules as other files.
- Session recording on the helper's PC (off until you click Record): Videos\Hallow Assist, MP4 with
  Hallow Clips' FFmpeg if it's there, otherwise AVI. The person helped sees "Recording" on the red bar
  the whole time and can press Stop recording; it never starts without that notice.
- Settings: pick where received files go.

WHAT'S NEW IN 1.4
- Wake-on-LAN for Your PCs: after one unattended session your app knows that PC's network adapter, and
  Wake (in Your PCs) wakes it - same network only, with Wake-on-LAN turned on in its BIOS / network adapter.
- Session sound, off on both sides: the helper turns on Sound, you click Share sound on the red bar
  (it then says "Sound shared"). Only your speakers' sound, never the microphone. App viewer only.
- Direct connection fixes: only switches after the helper's app proves itself, prefers your real home
  network over virtual adapters, and a dropped direct connection carries on through the relay.

WHAT'S NEW IN 1.3
- Direct connection on the same network: faster and smoother, same encryption. The helper's PC
  may ask once to allow Hallow Assist on private networks. Settings has a switch to turn it off.

WHAT'S NEW IN 1.2
- Online dots in Your PCs, a connection history on the PC being helped (Settings),
  drawing on their screen (app and browser), and Restart their PC for your own PCs -
  Hallow Assist connects again by itself when it's back. Update your relay to 1.2 for the dots.

WHAT'S NEW IN 1.1
- Your PCs: save your own PCs (unattended access) and connect with one click.
- Unattended access really comes back after its 15-minute pause.
- Received files are marked as from the internet, and the prompt warns about programs and scripts.
- Safer file names and picture sizes; the relay no longer drops you when a slow helper leaves.

CREDITS
Icons: Font Awesome Free 7.3.1 by Fonticons, Inc. (https://fontawesome.com), licensed CC BY 4.0 - see FontAwesome-LICENSE.txt.
