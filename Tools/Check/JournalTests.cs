using System;
using System.Collections.Generic;
using System.Linq;
using Game.App;
using Game.Core;
using Game.Screens;

namespace Game.Check
{
    /// <summary>Tests for the journal: random hands use it on every evening of the game, and nothing may give away what a sentence does.</summary>
    internal static class JournalTests
    {
        public static void RunOnTheGame(GameContent c, AutoPlayer auto, TextTable words)
        {
            Order(c);
            var rules = new Rules(c);
            int written = 0, torn = 0, ticks = 0, pages = 0;
            foreach (var day in c.Days)
                for (var phase = 0; phase < day.Phases.Count; phase++)
                    if (day.Phases[phase].Kind == PhaseKind.CaseFile)
                        for (var seed = 1; seed <= 20; seed++)
                        {
                            var hands = new Random(seed);
                            var state = auto.PlayTo(day.Id, seed, phase);
                            var desk = new JournalDesk(state, c);
                            Test.Is(desk.IsToday && desk.Looked == null, "the journal opens on the page of this evening");
                            for (var i = 0; i < 60; i++)
                            {
                                Look(desk, state, c, words);
                                pages++;
                                ticks += desk.Page.Torn ? 0 : desk.Page.Entries.Count(desk.IsTicked);
                                if (hands.Next(5) == 0) { desk.Turn(hands.Next(2) * 2 - 1); continue; }
                                var item = desk.Items[hands.Next(desk.Items.Count)];
                                if (item.Act == DeskAct.Close) continue;
                                var command = desk.Do(item);
                                if (command == null) continue;
                                var page = desk.Page.Day;
                                var result = rules.Apply(state, command);
                                Test.Is(result.Error == null, "the rules accept what the journal offers: " + command + " " + result.Error);
                                if (result.Error != null) break;
                                state = result.State;
                                desk.Follow(state);
                                Test.Is(desk.Page.Day == page && desk.Looked == null, "the same page stays open");
                                if (command is WriteEntry) written++; else torn++;
                            }
                            while (desk.Turn(1)) { }
                            if (desk.Looked != null) desk.Do(desk.Items.Last());
                            desk.Do(desk.Items.Last());
                            Test.Is(desk.IsClosed, "the journal can be closed at any time");
                        }
            Test.Is(written > 0 && torn > 0 && ticks > 0, "lines were written, pages torn out and ticks seen");
            Console.WriteLine("Journal: " + pages + " looks at it, " + written + " lines written, " + torn + " pages torn out, " + ticks + " pencil ticks.");
        }

        private static void Order(GameContent c)
        {
            foreach (Framing f in Enum.GetValues(typeof(Framing)))
                for (var place = 0; place < 3; place++)
                {
                    var share = c.Observations.Keys.Count(o => JournalPlan.Order(o)[place] == f) / (double)c.Observations.Count;
                    Test.Is(share > 0.15 && share < 0.55, "the place of a sentence does not tell its kind: " + f + " is number " + (place + 1) + " in " + share.ToString("P0"));
                }
            Test.Is(c.Observations.Keys.All(o => JournalPlan.Order(o).Distinct().Count() == 3), "all three sentences are offered");
        }

        private static void Look(JournalDesk desk, GameState state, GameContent c, TextTable words)
        {
            var ok = desk.Items.All(i => words.Get(i.TextId, GameLanguage.Ru) != null) && (desk.TitleId == null || words.Get(desk.TitleId, GameLanguage.Ru) != null);
            if (!ok) Test.Is(false, "everything in the journal has words");
            foreach (var i in desk.Items)
                if (i.Hold != (i.Act == DeskAct.Write || i.Act == DeskAct.Tear || i.Act == DeskAct.Close))
                    Test.Is(false, "what cannot be undone must be held, and nothing else: " + i);
            if (desk.Items.Any(i => i.Act == DeskAct.Look) && desk.Page.Entries.Count >= Rules.MaxEntries) Test.Is(false, "a full page takes no more lines");
            if (!state.Done.Contains(JournalPlan.TicksShownIn) && desk.Page.Entries.Any(desk.IsTicked)) Test.Is(false, "no ticks before Lidin has shown them");
        }
    }
}
