using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    /// <summary>One mistake in the content. Check is its number in section 12 of the data model.</summary>
    public sealed record Problem(string Check, bool IsError, string Text);

    /// <summary>Finds mistakes that the files alone can show: C1, C9, C10, C18, C19, C26 and C27.</summary>
    public static class ContentCheck
    {
        /// <param name="knownDays">Days of every campaign. An observation may belong to a day this campaign leaves out.</param>
        public static IReadOnlyList<Problem> Run(GameContent content, IEnumerable<string> knownDays)
        {
            var search = new Search(content, knownDays);
            search.Names();
            search.Doors();
            search.Observations();
            search.Days();
            return search.Found;
        }

        /// <summary>C20: every spot the content names is in the scene of its place. The names come from spots.json, which Unity writes.</summary>
        public static IReadOnlyList<Problem> Spots(GameContent content, IReadOnlyDictionary<string, IReadOnlyList<string>> built)
        {
            var needed = content.Activities.Values.Select(a => (a.Place, a.Spot, Where: "activities.json: '" + a.Id + "'"))
                .Concat(content.Places.Values.SelectMany(p => p.Exits.Select(e => (Place: p.Id, e.Spot, Where: "places.json: the door from '" + p.Id + "' to '" + e.To + "'"))))
                .Concat(content.Places.Values.SelectMany(p => p.Exits.Select(e => (Place: e.To, Spot: e.Arrive, Where: "places.json: coming from '" + p.Id + "'"))))
                .Concat(content.Days.SelectMany(d => d.Phases.Where(p => p.Place != null).Select(p => (p.Place, p.Spot, Where: "the campaign: a part of '" + d.Id + "'"))))
                .Concat(content.Days.SelectMany(d => d.Phases.SelectMany(p => p.Cast).Select(c => (c.Place, c.Spot, Where: "the campaign: '" + c.Person + "' in '" + d.Id + "'"))));
            var found = new List<Problem>();
            foreach (var n in needed.Where(n => n.Place != null && n.Spot != null))
            {
                if (!built.TryGetValue(n.Place, out var spots)) found.Add(new Problem("C20", true, n.Where + ": the place '" + n.Place + "' has no scene"));
                else if (!spots.Contains(n.Spot)) found.Add(new Problem("C20", true, n.Where + ": the scene of '" + n.Place + "' has no spot '" + n.Spot + "'"));
            }
            return found.GroupBy(p => p.Text).Select(g => g.First()).ToList();
        }

        private sealed class Search
        {
            private readonly GameContent _c;
            private readonly HashSet<string> _days;
            private readonly List<Problem> _found = new List<Problem>();

            public IReadOnlyList<Problem> Found => _found;

            public Search(GameContent content, IEnumerable<string> knownDays)
            {
                _c = content;
                _days = new HashSet<string>(knownDays);
            }

            // C1: IDs are well formed, and everything that is named exists.
            public void Names()
            {
                Ids("people.json", _c.People.Keys);
                Ids("flags.json", _c.Flags.Keys);
                Ids("decisions.json", _c.Decisions.Keys);
                Ids("observations.json", _c.Observations.Keys);
                Ids("activities.json", _c.Activities.Keys);
                Ids("places.json", _c.Places.Keys);
                Ids("terms.json", _c.Terms.Keys);
                Ids(Campaign, _c.Days.Select(d => d.Id));

                if (_c.People.ContainsKey("alexei"))
                    Error("C1", "people.json: 'alexei' is not allowed. Use 'alexei_gorin' or 'tsarevich'");
                foreach (var twice in _c.Days.GroupBy(d => d.Id).Where(g => g.Count() > 1))
                    Error("C1", Campaign + ": the day '" + twice.Key + "' is there twice");

                foreach (var d in _c.Decisions.Values.Where(d => d.Options == null || d.Options.Count < 2))
                    Error("C1", "decisions.json: '" + d.Id + "' needs at least two options");
                if (!_c.Decisions.TryGetValue(Rules.FileDecision, out var file) || file.Options?.Contains(Rules.Burned) != true)
                    Error("C1", "decisions.json: there must be a decision 'file' with the option 'burned'. The code depends on it");

                foreach (var t in _c.Terms.Values) Exists("terms.json", t.Id, "day", t.Day, _days, "any campaign");

                foreach (var a in _c.Activities.Values)
                {
                    const string f = "activities.json";
                    Exists(f, a.Id, "place", a.Place, _c.Places.Keys, "places.json");
                    Filled(f, a.Id, "spot", a.Spot);
                    Filled(f, a.Id, "knot", a.Knot);
                    foreach (var p in a.With.Concat(a.Maybe)) Exists(f, a.Id, "person", p, _c.People.Keys, "people.json");
                    foreach (var p in a.With.Intersect(a.Maybe)) Error("C26", f + ": '" + a.Id + "' has '" + p + "' both in with and in maybe");
                    NeedsExist(f, a.Id, a.Needs);
                    if (a.Main && a.Repeats) Error("C1", f + ": '" + a.Id + "' cannot be both main and repeats");
                }
            }

            // C18, first half: every door has a matching door back.
            public void Doors()
            {
                const string f = "places.json";
                foreach (var p in _c.Places.Values)
                {
                    if (p.Exits == null) { Error("C1", f + ": '" + p.Id + "' has no list of exits. Write [] if there are none"); continue; }
                    foreach (var twice in p.Exits.GroupBy(e => e.To).Where(g => g.Count() > 1))
                        Error("C18", f + ": '" + p.Id + "' has more than one door to '" + twice.Key + "'");

                    foreach (var e in p.Exits)
                    {
                        NeedsExist(f, p.Id, e.Needs);
                        Filled(f, p.Id, "spot", e.Spot);
                        Filled(f, p.Id, "arrive", e.Arrive);
                        if (!Exists(f, p.Id, "place", e.To, _c.Places.Keys, f)) continue;
                        var back = _c.Places[e.To].Exits?.FirstOrDefault(b => b.To == p.Id);
                        if (back == null)
                            Error("C18", f + ": there is a door from '" + p.Id + "' to '" + e.To + "', but none back");
                        else if (back.Spot != e.Arrive || back.Arrive != e.Spot)
                            Error("C18", f + ": the door between '" + p.Id + "' and '" + e.To + "' uses different spots in each direction");
                    }
                }
            }

            // C9: every entry must be about somebody, or nobody could be harmed or remembered by it.
            public void Observations()
            {
                const string f = "observations.json";
                foreach (var o in _c.Observations.Values)
                {
                    Exists(f, o.Id, "day", o.Day, _days, "any campaign");
                    if (o.About == null || o.About.Count == 0) { Error("C9", f + ": '" + o.Id + "' is about nobody"); continue; }
                    if (o.Weight < 1) Error("C9", f + ": '" + o.Id + "' needs a weight of at least 1");
                    if (o.About.Count > 2) Error("C9", f + ": '" + o.Id + "' is about more than two people");

                    foreach (var p in o.About)
                        Exists(f, o.Id, "person", p, _c.People.Keys, "people.json");
                }
            }

            // C10, C18 (second half) and C19: each day can be played.
            public void Days()
            {
                if (_c.Days.Any(d => d.Phases?.Any(p => p.Kind == PhaseKind.CaseFile) == true) && !_c.Days.Any(d => d.LidinCopies))
                    Error("C10", Campaign + ": Lidin never copies the File, so nothing would survive a fire");

                foreach (var day in _c.Days.Where(d => d.ActsAfter < 1 || d.Weight < 1))
                    Error("C10", Campaign + ": '" + day.Id + "' needs actsAfter and weight of at least 1");

                foreach (var day in _c.Days)
                {
                    if (day.Phases == null || day.Phases.Count == 0) { Error("C1", Campaign + ": '" + day.Id + "' has no phases"); continue; }
                    for (var i = 0; i < day.Phases.Count; i++)
                    {
                        var phase = day.Phases[i];
                        var where = Campaign + ": '" + day.Id + "', phase " + (i + 1);
                        var known = phase.Activities.Where(_c.Activities.ContainsKey).Select(a => _c.Activities[a]).ToList();
                        foreach (var a in phase.Activities.Where(a => !_c.Activities.ContainsKey(a)))
                            Error("C1", where + ": the activity '" + a + "' is not in activities.json");

                        if (phase.Kind == PhaseKind.Explore) Explore(phase, where, known);
                        else if (phase.Kind == PhaseKind.Scenes && phase.Activities.Count == 0) Error("C19", where + ": there are no scenes");
                    }
                }
            }

            private void Explore(PhaseDef phase, string where, List<ActivityDef> activities)
            {
                var missing = phase.Places.Where(p => !_c.Places.ContainsKey(p)).ToList();
                foreach (var p in missing) Error("C1", where + ": the place '" + p + "' is not in places.json");
                if (phase.Place == null || phase.Spot == null) { Error("C19", where + ": it needs a 'place' and a 'spot' to start from"); return; }
                if (!phase.Places.Contains(phase.Place)) { Error("C19", where + ": it starts in '" + phase.Place + "', which is not open"); return; }
                if (missing.Count > 0) return;

                foreach (var p in phase.Places.Except(Reachable(phase, true)))
                    Error("C18", where + ": '" + p + "' is open but cannot be reached on foot from '" + phase.Place + "'");
                foreach (var a in activities.Where(a => !phase.Places.Contains(a.Place)))
                    Error("C19", where + ": '" + a.Id + "' is in '" + a.Place + "', which is not open");

                foreach (var a in activities.Where(a => a.Place != null && _c.Places.ContainsKey(a.Place)))
                    foreach (var e in (_c.Places[a.Place].Exits ?? Array.Empty<ExitDef>()).Where(e => e.Spot == a.Spot && phase.Places.Contains(e.To)))
                        Error("C27", where + ": '" + a.Id + "' is on the spot '" + a.Spot + "', which is also the door to '" + e.To + "'. Give the door a spot of its own in places.json");

                foreach (var c in phase.Cast)
                {
                    Exists(where, "cast", "person", c.Person, _c.People.Keys, "people.json");
                    NeedsExist(where, "cast", c.Needs);
                    if (!phase.Places.Contains(c.Place)) Error("C19", where + ": '" + c.Person + "' stands in '" + c.Place + "', which is not open");
                    if (string.IsNullOrEmpty(c.Spot)) Error("C1", where + ": '" + c.Person + "' has no spot");
                }

                // Counts only what no flag or trust can take away.
                var free = Reachable(phase, false);
                var mains = activities.Count(a => a.Main && a.Needs == null && free.Contains(a.Place));
                if (mains == 0) Error("C19", where + ": no main activity is always available, so the player could be stuck");
                else if (mains == 1) Warning("C19", where + ": there is only one main activity, so nothing is lost by choosing it");
            }

            private HashSet<string> Reachable(PhaseDef phase, bool throughLockedDoors)
            {
                var seen = new HashSet<string> { phase.Place };
                var queue = new Queue<string>(seen);
                while (queue.Count > 0)
                    foreach (var e in _c.Places[queue.Dequeue()].Exits ?? Array.Empty<ExitDef>())
                        if (phase.Places.Contains(e.To) && (throughLockedDoors || e.Needs == null) && seen.Add(e.To))
                            queue.Enqueue(e.To);
                return seen;
            }

            private string Campaign => "campaign." + _c.Campaign + ".json";

            private void Ids(string file, IEnumerable<string> ids)
            {
                foreach (var id in ids.Where(id => !IsValid(id)))
                    Error("C1", file + ": '" + id + "' is not a valid id. Use lowercase Latin letters, digits, underscores and dots");
            }

            private static bool IsValid(string id) =>
                !string.IsNullOrEmpty(id) && id.Split('.').All(part =>
                    part.Length > 0 && part.All(ch => (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '_'));

            private void NeedsExist(string file, string owner, Needs needs)
            {
                if (needs == null) return;
                foreach (var flag in needs.Flags.Concat(needs.NotFlags)) Exists(file, owner, "flag", flag, _c.Flags.Keys, "flags.json");
            }

            private void Filled(string file, string owner, string field, string value)
            {
                if (string.IsNullOrEmpty(value)) Error("C1", file + ": '" + owner + "' has no " + field);
            }

            private bool Exists(string file, string owner, string kind, string id, IEnumerable<string> known, string home)
            {
                if (id != null && known.Contains(id)) return true;
                Error("C1", file + ": '" + owner + "' names the " + kind + " '" + id + "', which is not in " + home);
                return false;
            }

            private void Error(string check, string text) => _found.Add(new Problem(check, true, text));
            private void Warning(string check, string text) => _found.Add(new Problem(check, false, text));
        }
    }
}
