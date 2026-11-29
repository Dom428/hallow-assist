// Hallow Assist 1.14: helping from a phone - Hallow Assist for Android 1.0 is a third kind of helper, next to the app and the browser.
//  - The phone's sealed hello says "client":"android". This PC now tells its person so: the Allow question says "They're using
//    Hallow Assist on a phone." (as it already said for a web browser), and Connection history writes "(phone)" after the name.
//    Before 1.14 an Android helper counted as "app" - nothing else changes: the same consent, bar, Ctrl+Alt+End and limits.
//  - Nothing new is allowed for a phone: it speaks exactly the browser viewer's protocol (no direct connection, no sound, no
//    recording, single files only - no "files2"), and the Allow question, the red bar and every limit are the same for every helper.
using System;

namespace HallowAssist
{
    public static class HelperKind
    {
        public const string App = "app", Browser = "browser", Phone = "phone";
        // the "client" of the helper's sealed hello -> what this PC calls it (anything unknown is the app, as before 1.14)
        public static string Of(string client) { return client == "browser" ? Browser : client == "android" ? Phone : App; }
        // the sentence the Allow question ends with
        public static string ConsentNote(string kind) { return kind == Browser ? " They're using a web browser." : kind == Phone ? " They're using Hallow Assist on a phone." : ""; }
        // after the helper's name in Connection history
        public static string HistoryTag(string kind) { return kind == Browser ? " (browser)" : kind == Phone ? " (phone)" : ""; }
    }
}