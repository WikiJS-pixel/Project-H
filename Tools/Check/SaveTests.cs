using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.App;
using Game.Core;
using Game.Screens;

namespace Game.Check
{
    /// <summary>Tests for the files of the playthroughs: interrupted at any moment, damaged, erased, made by another version.</summary>
    internal static class SaveTests
    {
        private static readonly SaveJson _json = new SaveJson();

        public static void RunOnTheGame(GameContent c, AutoPlayer auto)
        {
            var folder = Path.Combine(Path.GetTempPath(), "nrc-saves-" + Guid.NewGuid().ToString("N"));
            try
            {
                Interrupted(folder);
                Store(Path.Combine(folder, "store"), c, auto);
                Fitting(c, auto);
                Menu(c, auto);
            }
            finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
        }

        /// <summary>The game is closed by force after each step of the writing.</summary>
        private static void Interrupted(string folder)
        {
            var path = Path.Combine(folder, "a.json");
            for (var i = 1; i <= 3; i++) SafeFile.Write(path, "save " + i);
            Test.Is(File.ReadAllText(path) == "save 3" && File.ReadAllText(path + ".bak") == "save 2" && !File.Exists(path + ".tmp"), "a file, and the one before it");

            File.WriteAllText(path + ".tmp", "sav");
            Test.Is(File.ReadAllText(SafeFile.Copies(path)[0]) == "save 3", "stopped while the new file was being written: the old one counts");
            File.WriteAllText(path + ".tmp", "save 4");
            File.Delete(path + ".bak");
            Test.Is(File.ReadAllText(SafeFile.Copies(path)[0]) == "save 3", "stopped before the old file was moved");
            File.Move(path, path + ".bak");
            Test.Is(File.ReadAllText(SafeFile.Copies(path)[0]) == "save 4", "stopped between the two moves: the new file is whole");
            SafeFile.Write(path, "save 5");
            Test.Is(File.ReadAllText(path) == "save 5", "and the next save works as always");
            SafeFile.Delete(path);
            Test.Is(SafeFile.Copies(path).Count == 0, "nothing is left of an erased file");
        }

        private static void Store(string folder, GameContent c, AutoPlayer auto)
        {
            var states = new[] { auto.PlayTo(c.Days[2].Id, 1), auto.PlayTo(c.Days[4].Id, 2), auto.PlayTo(c.Days[5].Id, 3) };
            SaveFile Save(GameState s, string time = null) => new SaveFile { Campaign = c.Campaign, State = s, SavedAtUtc = time ?? "2026-12-24T19:49:05.1234567Z" };

            var store = new SaveStore(folder, c);
            Test.Is(Enumerable.Range(0, 4).All(i => store.Read(i).IsFree), "without files every place is free");
            for (var i = 0; i < 200; i++) store.Write(1 + i % 2, Save(states[i % 3]));
            Test.Is(_json.Same(store.Read(1).Save.State, states[198 % 3]), "what has just been saved can be read at once");
            store.Finish();
            Test.Is(store.Failure == null, "nothing failed: " + store.Failure);

            var again = new SaveStore(folder, c);
            Test.Is(_json.Same(again.Read(1).Save.State, states[198 % 3]) && _json.Same(again.Read(2).Save.State, states[199 % 3]), "the newest save of each game is on the disk");
            Test.Is(again.Read(1).Save.SavedAtUtc == "2026-12-24T19:49:05.1234567Z", "the time comes back as it was written");

            store.Write(1, Save(states[1]));
            store.Finish();
            File.WriteAllText(store.PathOf(1), "{ \"version\": ");
            Test.Is(new SaveStore(folder, c).Read(1).CanGoOn, "a damaged file is replaced by the one before it");
            File.WriteAllText(store.PathOf(1) + ".bak", "");
            Test.Is(new SaveStore(folder, c).Read(1).Problem == SaveProblem.Broken, "if both are damaged, the player is told");
            File.WriteAllText(store.PathOf(2), _json.Write(Save(states[0])).Replace("\"version\": 2", "\"version\": 99"));
            Test.Is(new SaveStore(folder, c).Read(2).Problem == SaveProblem.Newer, "a save of a newer game is not replaced by an older copy");

            again = new SaveStore(folder, c);
            again.Write(3, Save(states[0]));
            again.Erase(3);
            again.Erase(1);
            again.Finish();
            Test.Is(again.Read(3).IsFree && again.Read(1).IsFree && new SaveStore(folder, c).Read(3).IsFree, "an erased game does not come back, even if it was being written");

            // A folder that cannot be made, because there is a file with its name
            var blocked = Path.Combine(folder, "blocked");
            File.WriteAllText(blocked, "");
            var sick = new SaveStore(blocked, c);
            sick.Write(1, Save(states[1]));
            sick.Finish();
            Test.Is(sick.Failure != null && _json.Same(sick.Read(1).Save.State, states[1]), "if the disk refuses, the player is told and can go on");
            File.Delete(blocked);
            sick.Write(1, Save(states[1]));
            sick.Finish();
            Test.Is(sick.Failure == null, "and the notice goes away when saving works again");
        }

        private static void Fitting(GameContent c, AutoPlayer auto)
        {
            for (var seed = 1; seed <= 3; seed++)
                foreach (var day in c.Days)
                    Test.Is(SaveStore.Fits(new SaveFile { Campaign = c.Campaign, State = auto.PlayTo(day.Id, seed) }, c), "a save of this game fits it: " + day.Id);

            var s = auto.PlayTo(c.Days[5].Id, 1);
            bool Fits(GameState state) => SaveStore.Fits(new SaveFile { Campaign = c.Campaign, State = state }, c);
            Test.Is(!Fits(s with { Day = "gone" }) && !Fits(s with { Place = "gone" }) && !Fits(s with { Running = "gone" }) && !Fits(s with { Phase = 99 })
                && !Fits(s with { Observed = new[] { "gone" } }) && !Fits(s with { Flags = new[] { "gone" } }) && !Fits(s with { Done = new[] { "gone" } })
                && !Fits(s with { Decisions = new Dictionary<string, string> { ["gone"] = "a" } })
                && !Fits(s with { Pages = new[] { new FilePage(s.Day, new[] { new FileEntry("gone", Framing.Record) }) } })
                && !SaveStore.Fits(new SaveFile { Campaign = "another", State = s }, c), "a save that names something unknown is refused");
        }

        /// <summary>Random hands on the first screen, with every mix of free, running, finished and damaged games.</summary>
        private static void Menu(GameContent c, AutoPlayer auto)
        {
            var state = auto.PlayTo(c.Days[1].Id, 1);
            SaveSlot Slot(int number, int kind) => kind == 0 ? new SaveSlot(number, null, null) : kind == 1 ? new SaveSlot(number, null, SaveProblem.Broken)
                : new SaveSlot(number, new SaveFile { State = kind == 2 ? state : state with { Over = true }, SavedAtUtc = "2026-12-2" + number }, null);

            var hands = new Random(1);
            for (var mix = 0; mix < 256; mix++)
            {
                var slots = Enumerable.Range(0, 4).Select(i => Slot(i, mix >> (2 * i) & 3)).ToList();
                var desk = new MenuDesk(slots, false);
                var going = desk.Items.Where(i => i.Act == MenuAct.GoOn).Select(i => i.Slot.Number).ToList();
                if (!going.SequenceEqual(slots.Where(s => s.CanGoOn).Select(s => s.Number).Reverse())) Test.Is(false, "games that can go on are offered, the newest first");
                for (var i = 0; i < 20; i++)
                {
                    if (desk.Items.Any(x => x.Hold != (x.Act == MenuAct.Erase))) Test.Is(false, "only erasing must be held");
                    var item = desk.Items[hands.Next(desk.Items.Count)];
                    var full = slots.Skip(1).All(s => !s.IsFree);
                    if (item.Act == MenuAct.New && (item.Slot == null) != full) Test.Is(false, "a new game is offered a free place, if there is one");
                    if (item.Slot != null && item.Act == MenuAct.New && !item.Slot.IsFree) Test.Is(false, "a new game never writes over another one");
                    if (!desk.Do(item) && item.Act == MenuAct.New && !desk.IsFull) Test.Is(false, "without a free place the player is told");
                }
            }
            Test.Is(true, "the first screen was used");
        }
    }
}
