// Hallow Assist 1.14 unit tests: a phone (Hallow Assist for Android, "client":"android") is told apart from the app and the
// browser - in the Allow question and in Connection history - and a real HostSession records it, with the same consent as ever.
using System;
using System.Collections.Generic;
using System.Linq;

namespace HallowAssist.Tests
{
    public static partial class Run
    {
        static void V114()
        {
            Ok(HelperKind.Of("android") == "phone" && HelperKind.Of("browser") == "browser" && HelperKind.Of("app") == "app" && HelperKind.Of(null) == "app" && HelperKind.Of("Android") == "app" && HelperKind.Of("tv") == "app",
                "helper kind: android -> phone, browser -> browser, anything else (also none) -> app as before");
            Ok(HelperKind.ConsentNote("phone") == " They're using Hallow Assist on a phone." && HelperKind.ConsentNote("browser") == " They're using a web browser." && HelperKind.ConsentNote("app") == "",
                "the Allow question says a phone / a web browser (nothing for the app)");
            var now = new DateTime(2026, 11, 29, 20, 0, 0);
            Func<string, string> line = c => History.Describe(new HistoryEntry { Start = now.AddMinutes(-30).ToString("o"), End = now.AddMinutes(-10).ToString("o"), Helper = "Dom", Client = c }, now);
            Ok(line("phone").Contains("Dom (phone)  -  20 min") && line("browser").Contains("Dom (browser)  -  ") && line("app").Contains("Dom  -  20 min") && line(null).Contains("Dom  -  20 min"),
                "Connection history: (phone) / (browser) after the name, nothing for the app or an older entry (" + line("phone") + ")");
            // a real host session: the phone's hello is recorded as "phone", and nothing is shared before the answer
            foreach (var c in new[] { "android", "browser", "app" })
            {
                var h = new HostSession(new HostOptions { Screen = new SyntheticSource() });
                string asked = null; h.ConsentNeeded += (n, s, a) => { asked = n; };
                h.State = HostState.Checking;
                Invoke(h, "OnJson", new Dictionary<string, object> { { "t", "hello" }, { "name", "Dom" }, { "client", c }, { "version", "1.0" } });
                Ok(h.HelperClient == HelperKind.Of(c) && h.State == HostState.Asking && asked == "Dom" && h.FramesSent == 0, "host session: a hello from " + c + " is a " + h.HelperClient + " helper, still asking");
                h.End("test", false);
            }
            // a helper who says goodbye and leaves at once: the relay's "peer-left" (and anything else) after the end changes nothing
            var e = new HostSession(new HostOptions { Screen = new SyntheticSource() });
            e.State = HostState.Connected; e.End("The helper ended the session.", false);
            Invoke(e, "OnText", "{\"t\":\"peer-left\"}"); Invoke(e, "OnText", "{\"t\":\"paired\"}"); Invoke(e, "OnBinary", new byte[] { Msg.VHello, 1 });
            Ok(e.State == HostState.Ended && e.EndReason == "The helper ended the session.", "an ended session stays ended when the relay says the helper left right after their goodbye (was: back to waiting on a closed link)");
        }
        static void Invoke(object o, string method, params object[] args)
        {
            o.GetType().GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(o, args);
        }
    }
}