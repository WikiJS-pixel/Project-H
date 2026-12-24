using System.Collections.Generic;
using System.Linq;
using Game.App;
using Game.Core;

namespace Game.Check
{
    /// <summary>Breaks a small, correct set of files in one way at a time, and expects a message that names the file and the id.</summary>
    internal static class ContentTests
    {
        private static readonly Dictionary<string, string> Good = new Dictionary<string, string>
        {
            ["people.json"] = @"[
                { 'id': 'maria', 'group': 'Child', 'voice': 'Plain', 'historical': true },
                { 'id': 'nicholas', 'group': 'Nicholas', 'voice': 'Plain', 'historical': true },
                { 'id': 'trupp', 'group': 'Servant', 'voice': 'Plain', 'historical': true } ]",
            ["flags.json"] = "[ { 'id': 'key', 'note': '' } ]",
            ["decisions.json"] = "[ { 'id': 'file', 'options': ['hidden', 'burned'], 'major': true } ]",
            ["observations.json"] = @"[
                { 'id': 'one.asks', 'day': 'one', 'about': ['maria'] },
                { 'id': 'one.wood', 'day': 'one', 'about': ['nicholas'], 'known': true } ]",
            ["activities.json"] = @"[
                { 'id': 'one.cards', 'place': 'hall', 'spot': 'table', 'knot': 'one_cards', 'with': ['maria'], 'main': true },
                { 'id': 'one.wood', 'place': 'yard', 'spot': 'woodpile', 'knot': 'one_wood', 'main': true },
                { 'id': 'one.remark', 'place': 'hall', 'spot': 'corner', 'knot': 'one_remark', 'repeats': true, 'needs': { 'flags': ['key'] } } ]",
            ["places.json"] = @"[
                { 'id': 'hall', 'exits': [ { 'to': 'yard', 'spot': 'door', 'arrive': 'steps' } ] },
                { 'id': 'yard', 'exits': [ { 'to': 'hall', 'spot': 'steps', 'arrive': 'door' } ] },
                { 'id': 'island', 'exits': [] } ]",
            ["terms.json"] = "[ { 'id': 'cheka', 'day': 'one' } ]",
            ["campaign.test.json"] = @"{ 'id': 'test', 'days': [ { 'id': 'one', 'lidinCopies': true, 'phases': [
                { 'kind': 'Explore', 'place': 'hall', 'spot': 'door', 'places': ['hall', 'yard'],
                  'activities': ['one.cards', 'one.wood', 'one.remark'],
                  'cast': [ { 'person': 'trupp', 'place': 'hall', 'spot': 'corner' } ] },
                { 'kind': 'CaseFile' } ] } ] }"
        };

        public static void Run()
        {
            Loading();
            Names();
            Doors();
            Observations();
            Days();
            Spots();
        }

        /// <summary>C20.</summary>
        private static void Spots()
        {
            var c = ContentLoader.Load(Reader(Good), "test");
            var all = c.Places.Keys.ToDictionary(p => p, p => (IReadOnlyList<string>)c.Activities.Values.Where(a => a.Place == p).Select(a => a.Spot)
                .Concat(c.Places[p].Exits.Select(e => e.Spot)).Concat(c.Places.Values.SelectMany(x => x.Exits).Where(e => e.To == p).Select(e => e.Arrive))
                .Concat(c.Days.SelectMany(d => d.Phases).Where(x => x.Place == p).Select(x => x.Spot)).Concat(c.Days.SelectMany(d => d.Phases).SelectMany(x => x.Cast).Where(x => x.Place == p).Select(x => x.Spot)).ToList());
            Test.Is(ContentCheck.Spots(c, all).Count == 0, "every spot of the content is in its scene");
            var table = c.Activities["one.cards"];
            all[table.Place] = all[table.Place].Where(s => s != table.Spot).ToList();
            Test.Is(ContentCheck.Spots(c, all).Any(p => p.Check == "C20" && p.IsError && p.Text.Contains("one.cards") && p.Text.Contains(table.Spot)), "should be found: a spot that the scene does not have");
            all.Remove(table.Place);
            Test.Is(ContentCheck.Spots(c, all).Any(p => p.Text.Contains("has no scene")), "should be found: a place without a scene");
        }

        private static void Loading()
        {
            var c = ContentLoader.Load(Reader(Good), "test");
            Test.Is(ContentCheck.Run(c, new[] { "one" }).Count == 0, "good content has no problems");
            Test.Is(c.Activities["one.cards"].Main && c.Activities["one.cards"].With.Single() == "maria", "optional fields are read");
            Test.Is(!c.Activities["one.wood"].Repeats && c.Activities["one.wood"].With.Count == 0, "missing optional fields are empty");
            Test.Is(c.Observations["one.wood"].Known && !c.Observations["one.asks"].Known, "what others saw is read");
            Test.Is(c.Days[0].ActsAfter == 1 && c.Days[0].Weight == 1, "a page acts the next day unless the campaign says otherwise");
            Test.Is(c.Activities["one.remark"].Needs.Flags.Single() == "key", "needs are read");
            Test.Is(c.Days[0].LidinCopies && c.Days[0].Phases[0].Cast.Single().Person == "trupp", "the campaign is read");

            Broken("a missing comma", "flags.json", "'key',", "'key'", "flags.json");
            Broken("a page that acts before it is read", "campaign.test.json", "'lidinCopies': true,", "'lidinCopies': true, 'actsAfter': 0,", "actsAfter");
            Broken("a misspelled field", "activities.json", "'spot': 'table'", "'sopt': 'table'", "activities.json", "sopt");
            Broken("a group that does not exist", "people.json", "'Servant'", "'Servent'", "people.json", "Servent");
            Broken("the same id twice", "people.json", "'trupp'", "'maria'", "people.json", "maria");
            Broken("an entry without an id", "terms.json", "'id': 'cheka', ", "", "terms.json");
            Broken("an empty file", "terms.json", Good["terms.json"], "", "terms.json");
        }

        private static void Names()
        {
            Broken("a capital letter in an id", "flags.json", "'key'", "'Key'", "flags.json", "Key");
            Broken("the forbidden id", "people.json", "'trupp'", "'alexei'", "people.json", "alexei");
            Broken("an unknown person in an activity", "activities.json", "['maria']", "['mariya']", "activities.json", "one.cards", "mariya");
            Broken("an unknown person who may be there", "activities.json", "'with': ['maria']", "'maybe': ['mariya']", "activities.json", "one.cards", "mariya");
            Broken("a person who is both there and maybe there", "activities.json", "'with': ['maria']", "'with': ['maria'], 'maybe': ['maria']", "activities.json", "one.cards", "both");
            Broken("an unknown place", "activities.json", "'yard'", "'yrad'", "activities.json", "one.wood", "yrad");
            Broken("an unknown flag", "activities.json", "['key']", "['kye']", "activities.json", "one.remark", "kye");
            Broken("an activity without a knot", "activities.json", ", 'knot': 'one_wood'", "", "activities.json", "one.wood", "knot");
            Broken("an activity that is main and repeats", "activities.json", "'repeats': true", "'repeats': true, 'main': true", "one.remark");
            Broken("a decision with one option", "decisions.json", "'hidden', ", "", "decisions.json", "file");
            Broken("no way to burn the File", "decisions.json", "'burned'", "'burnt'", "decisions.json", "burned");
            Broken("a word from an unknown day", "terms.json", "'one'", "'oen'", "terms.json", "cheka", "oen");
        }

        private static void Doors()
        {
            Broken("a door to nowhere", "places.json", "'to': 'yard'", "'to': 'yrad'", "places.json", "hall", "yrad");
            Broken("a door with no door back", "places.json", "{ 'to': 'hall', 'spot': 'steps', 'arrive': 'door' }", "", "places.json", "hall", "yard", "none back");
            Broken("a door that leads to the wrong spot", "places.json", "'arrive': 'steps'", "'arrive': 'gate'", "places.json", "hall", "yard", "different spots");
        }

        private static void Observations()
        {
            Broken("a day that does not exist", "observations.json", "'day': 'one', 'about': ['maria']", "'day': 'oen', 'about': ['maria']", "one.asks", "oen");
            Broken("an observation about nobody", "observations.json", "['maria']", "[]", "one.asks", "nobody");
            Broken("too many people at once", "observations.json", "['maria']", "['maria', 'nicholas', 'trupp']", "one.asks", "two people");
        }

        private static void Days()
        {
            const string f = "campaign.test.json";
            Broken("an activity that does not exist", f, "'one.cards', ", "'one.crads', ", f, "one.crads");
            Broken("an activity in a closed place", f, "['hall', 'yard']", "['hall']", f, "one.wood", "not open");
            Broken("an activity in a doorway", "activities.json", "'spot': 'table'", "'spot': 'door'", f, "one.cards", "yard", "spot of its own");
            Broken("a person in a closed place", f, "'person': 'trupp', 'place': 'hall'", "'person': 'trupp', 'place': 'island'", f, "trupp", "not open");
            Broken("a place that cannot be reached", f, "['hall', 'yard']", "['hall', 'yard', 'island']", f, "island", "reached");
            Broken("no starting place", f, "'place': 'hall', 'spot': 'door', ", "", f, "start");
            Broken("starting in a closed place", f, "'place': 'hall', 'spot': 'door'", "'place': 'island', 'spot': 'door'", f, "island", "not open");
            Broken("no main activity", f, "'one.cards', 'one.wood', ", "", f, "stuck");
            Broken("nothing survives a fire", f, "'lidinCopies': true, ", "", f, "fire");

            var one = Problems(f, "'one.cards', ", "");
            Test.Is(one.Count == 1 && !one[0].IsError, "a single main activity is only a warning");

            // A main activity behind a locked door does not count.
            var locked = new Dictionary<string, string>(Good);
            locked["places.json"] = locked["places.json"].Replace("'arrive': 'steps'", "'arrive': 'steps', 'needs': { 'flags': ['key'] }");
            locked[f] = locked[f].Replace("'one.cards', ", "");
            Test.Is(Problems(locked).Any(p => p.IsError && p.Text.Contains("stuck")), "a main activity behind a locked door is not enough");
        }

        // ---- Helpers ----

        private static void Broken(string what, string file, string old, string changed, params string[] expected)
        {
            var problems = Problems(file, old, changed).Where(p => p.IsError).ToList();
            Test.Is(problems.Any(p => expected.All(p.Text.Contains)), "should be found: " + what
                + ". Found instead: " + (problems.Count == 0 ? "nothing" : string.Join(" | ", problems.Select(p => p.Text))));
        }

        private static IReadOnlyList<Problem> Problems(string file, string old, string changed)
        {
            Test.Is(Good[file].Contains(old), "the test text is in " + file + ": " + old);
            return Problems(new Dictionary<string, string>(Good) { [file] = Good[file].Replace(old, changed) });
        }

        private static IReadOnlyList<Problem> Problems(Dictionary<string, string> files)
        {
            try { return ContentCheck.Run(ContentLoader.Load(Reader(files), "test"), new[] { "one" }); }
            catch (ContentException e) { return new[] { new Problem("C1", true, e.Message) }; }
        }

        // Single quotes keep the test files readable.
        private static System.Func<string, string> Reader(Dictionary<string, string> files) => file => files[file].Replace('\'', '"');
    }
}
