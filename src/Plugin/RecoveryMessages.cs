using System;
using System.Collections.Generic;
using System.Linq;
using KSP.UI.Screens;

namespace PhilsReusabilitySuite
{
    /// <summary>
    /// S53 (Phil, 2026-12-01: "Could we make recoveries from Phil's Hangar create a message, like the way contracts do when
    /// they complete?"): every stage that comes home or is lost, and every Recover-button recovery, also leaves a message in
    /// KSP's Messages app (the envelope), kept with the save like a finished contract's. Green for a stage home whole or a
    /// ship recovered, yellow for a hard landing, red for a lost stage, blue for a sale. The screen messages stay. None in
    /// KRASH simulations, and none for forecasts.
    /// </summary>
    static class RecoveryMessages
    {
        public enum Kind { Whole, Hard, Lost, Sold }

        /// <summary>One message as the suite posted it (the self-test reads them).</summary>
        public sealed class Posted
        {
            public Kind Kind;
            public string Title, Text;
        }

        public static readonly List<Posted> All = new List<Posted>();

        public static MessageSystemButton.MessageButtonColor Color(Kind k) =>
            k == Kind.Whole ? MessageSystemButton.MessageButtonColor.GREEN : k == Kind.Hard ? MessageSystemButton.MessageButtonColor.YELLOW
            : k == Kind.Lost ? MessageSystemButton.MessageButtonColor.RED : MessageSystemButton.MessageButtonColor.BLUE;

        public static MessageSystemButton.ButtonIcons Icon(Kind k) =>
            k == Kind.Whole ? MessageSystemButton.ButtonIcons.COMPLETE : k == Kind.Hard ? MessageSystemButton.ButtonIcons.ALERT
            : k == Kind.Lost ? MessageSystemButton.ButtonIcons.FAIL : MessageSystemButton.ButtonIcons.MESSAGE;

        /// <summary>Leaves a message: a title, and its lines (empty ones left out).</summary>
        public static void Post(Kind kind, string title, IEnumerable<string> lines)
        {
            if (Krash.SimActive) return;
            string text = string.Join("\n", lines.Where(l => !string.IsNullOrEmpty(l)).ToArray());
            All.Add(new Posted { Kind = kind, Title = title, Text = text });
            try
            {
                MessageSystem ms = MessageSystem.Instance;
                if (ms == null) { Log.Warn("No Messages app here, so no message for: " + title); return; }
                ms.AddMessage(new MessageSystem.Message(title, text, Color(kind), Icon(kind)), true);
            }
            catch (Exception ex) { Log.Warn("Couldn't leave a message for " + title + ": " + ex.Message); }
        }
    }
}
