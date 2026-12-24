using System;
using System.Collections.Generic;
using System.Linq;
using Game.App;
using Game.Core;
using Game.Screens;

namespace Game.Check
{
    /// <summary>Tests for the journal on the table: whatever the player wrote, tore out, burned or signed, it can be read and turned to the end.</summary>
    internal static class ShowTests
    {
        public static void RunOnTheGame(GameContent c, AutoPlayer auto, TextTable words)
        {
            int silent = 0, copies = 0, stubs = 0, signed = 0, nothing = 0, games = 0, full = 0;
            var last = c.Days.First(d => d.Phases.Any(p => p.Activities.Contains("interrogation.table")));
            for (var seed = 1; seed <= 60; seed++)
            {
                var played = auto.PlayTo(last.Id, seed);
                foreach (var fate in new[] { "delivered", "hidden", "burned", "named" })
                    foreach (var pages in new Func<FilePage, FilePage>[] { p => p, p => p with { Torn = p.Day != played.Pages.Last().Day }, p => p with { Entries = new FileEntry[0] }, p => p with { Entries = Full(p, c) }, p => p with { Copied = false } })
                    {
                        games++;
                        var state = played with { Decisions = played.Decisions.Where(d => d.Key != Rules.FileDecision).Append(new KeyValuePair<string, string>(Rules.FileDecision, fate)).ToDictionary(d => d.Key, d => d.Value), Pages = played.Pages.Select(pages).ToList() };
                        var sheets = RecordPlan.Sheets(state, c);
                        var record = new SurvivingRecord(state, c);
                        Words(sheets, words);
                        copies += sheets.Count(s => s.Kind == SheetKind.Copy || s.Kind == SheetKind.CopyOfTorn);
                        stubs += sheets.Count(s => s.Kind == SheetKind.Stub);
                        if (sheets.Count == 0) nothing++;
                        if (sheets.Any(s => s.IsSigned)) signed++;
                        if (fate == "burned" && sheets.Any(s => s.LastLineId != null || s.Lines.Any(l => l.IsTicked))) Test.Is(false, "a copy has no last line and no ticks");
                        if (fate != "burned" && sheets.Last().LastLineId == null) Test.Is(false, "the line of the last night stands under the last page");

                        var desk = new RecordDesk("reading", state, c);
                        var read = 0;
                        for (var i = 0; i < 3000 && !desk.IsDone; i++)
                        {
                            var before = desk.IsWaiting;
                            if (before && desk.Sheet != null && desk.Sheet.Kind == SheetKind.Stub) Test.Is(false, "nobody reads from a torn-out page");
                            if (before) read++;
                            desk.Update(before, 1 / 60f);
                        }
                        Test.Is(desk.IsDone && read >= 1 && read <= 3, "the reading comes to its end");
                        var isEmpty = desk.Sheet == null || desk.Line >= desk.Sheet.Lines.Count;
                        if (isEmpty != (record.Reading.Child == null)) Test.Is(false, "he ends at an empty line only if there is nothing about a child");
                        if (isEmpty) silent++;
                        if (isEmpty && sheets.Count > 0 && sheets.All(s => s.Kind == SheetKind.Stub || s.Lines.Count == Rules.MaxEntries)) full++;
                        if (desk.Line > Rules.MaxEntries) Test.Is(false, "there is such a line on the page");

                        Turn(new RecordDesk("pages", state, c), sheets.Count);
                    }
            }
            Test.Is(silent > 0 && silent < games && copies > 0 && stubs > 0 && signed > 0 && nothing > 0, "every kind of page was on the table");

            // While Lidin shows him the ticks, they can be seen, and not before.
            var service = c.Days.First(d => d.Phases.Any(p => p.Activities.Contains(JournalPlan.TicksShownIn)));
            var phase = service.Phases.ToList().FindIndex(p => p.Activities.Contains(JournalPlan.TicksShownIn));
            var ticked = 0;
            for (var seed = 1; seed <= 40; seed++)
            {
                var state = auto.PlayTo(service.Id, seed, phase) with { Running = null };
                if (RecordPlan.Sheets(state, c).Any(s => s.Lines.Any(l => l.IsTicked))) Test.Is(false, "no ticks before Lidin shows them");
                var shown = new RecordDesk("pages", state with { Running = JournalPlan.TicksShownIn }, c);
                if (!shown.Sheets.Any(s => s.Lines.Any(l => l.IsTicked))) continue;
                ticked++;
                if (!shown.Sheet.Lines.Any(l => l.IsTicked)) Test.Is(false, "the book is open at a page with a tick");
            }
            Test.Is(ticked > 0, "Lidin shows the ticks");
            Console.WriteLine("Record: " + games + " journals read aloud, " + silent + " times he stopped at an empty line, " + copies + " copies, " + stubs + " stubs, " + nothing + " times nothing was left.");
        }

        private static IReadOnlyList<FileEntry> Full(FilePage page, GameContent c) =>
            c.Observations.Values.Where(o => o.Day == page.Day).OrderBy(o => o.About.Any(p => c.People[p].Group == PersonGroup.Child)).Take(Rules.MaxEntries).Select(o => new FileEntry(o.Id, Framing.Accuse)).ToList();

        private static void Words(IReadOnlyList<Sheet> sheets, TextTable words)
        {
            foreach (var id in sheets.SelectMany(s => s.Lines.Select(l => l.TextId).Append(s.LastLineId).Append("day." + s.Day)).Where(id => id != null))
                if (words.Get(id, GameLanguage.Ru) == null) Test.Is(false, "everything on a page has words: " + id);
            foreach (var s in sheets.Where(s => s.LastLineId != null))
                if (!words.Get(s.LastLineId, GameLanguage.Ru).StartsWith("«Ночь на 17 июля")) Test.Is(false, "the last line is the one he wrote: " + s.LastLineId);
        }

        private static void Turn(RecordDesk desk, int count)
        {
            for (var i = 0; i < count + 1; i++) desk.Do(RecordAct.Earlier);
            var seen = 1;
            while (desk.Do(RecordAct.Later)) seen++;
            if (seen != Math.Max(1, count)) Test.Is(false, "every page can be turned to");
            desk.Do(RecordAct.PutAway);
            if (!desk.IsDone) Test.Is(false, "the journal can be put away");
        }
    }
}
