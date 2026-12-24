using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Core;
using Game.Screens;

namespace Game.Check
{
    /// <summary>One line or choice of a story, with its text in the language the file is drafted in.</summary>
    internal sealed record InkText(string Id, string Text, string Speaker, string File, string Draft);

    /// <summary>A line or choice that has no #id: yet. The text command adds one.</summary>
    internal sealed record MissingId(string File, int Line, bool IsChoice, string Knot);

    /// <summary>
    /// Reads the Ink scripts line by line and finds what the Ink compiler cannot know about:
    /// C2 to C6, C21, C22 and C26 from section 12 of the data model.
    /// </summary>
    internal sealed class InkScan
    {
        private static readonly string[] KnownTags = { "id", "by", "pose", "sfx", "go", "play", "show", "hold" };
        private static readonly string[] Views = { "reading", "pages" };
        private const string Functions = "flag|seen|trust|decision|question|names|wrote|marked|suspicion|empty_pages|set_flag|add_trust|observe|decide";

        private readonly IReadOnlyList<GameContent> _campaigns;
        private readonly GameContent _c;
        private readonly List<Problem> _found = new List<Problem>();
        private readonly Dictionary<string, string> _ids = new Dictionary<string, string>();
        private readonly HashSet<string> _knots = new HashSet<string>();
        private readonly List<InkText> _texts = new List<InkText>();
        private readonly List<MissingId> _missing = new List<MissingId>();
        private readonly List<(string Place, string Spot, string Activity)> _walks = new List<(string, string, string)>();
        private string _draft;

        public IReadOnlyList<Problem> Problems => _found;
        public IReadOnlyList<InkText> Texts => _texts;

        /// <summary>Where #go: sends somebody. C20 checks that the scene has the spot.</summary>
        public IReadOnlyList<(string Place, string Spot, string Activity)> Walks => _walks;
        public IReadOnlyList<MissingId> Missing => _missing;

        // Where we are
        private string _file;
        private int _line;
        private string _knot;
        private readonly Stack<string> _blocks = new Stack<string>();   // what each open { is about
        private bool? _choiceHold;                                      // the choice just above, if nothing was said since

        private InkScan(IReadOnlyList<GameContent> campaigns)
        {
            _campaigns = campaigns;
            _c = campaigns[0];
        }

        public static IReadOnlyList<Problem> Run(IReadOnlyList<GameContent> campaigns, IEnumerable<(string Name, string Text)> files) =>
            Scan(campaigns, files).Problems;

        public static InkScan Scan(IReadOnlyList<GameContent> campaigns, IEnumerable<(string Name, string Text)> files)
        {
            var scan = new InkScan(campaigns);
            foreach (var file in files) scan.ReadFile(file.Name, file.Text);

            foreach (var a in scan._c.Activities.Values.Where(a => !scan._knots.Contains(a.Knot)))
                scan._found.Add(new Problem("C2", true, "activities.json: '" + a.Id + "' plays the knot '" + a.Knot + "', which is in no Ink file"));
            return scan;
        }

        private void ReadFile(string name, string text)
        {
            _file = name;
            _knot = null;
            _blocks.Clear();
            _choiceHold = null;
            var draft = Regex.Match(text, @"^\s*//\s*draft:\s*(\S*)", RegexOptions.Multiline);
            _draft = draft.Success ? draft.Groups[1].Value.Trim().ToLowerInvariant() : null;
            if (_draft != null && _draft != "ru" && _draft != "en")
            {
                _found.Add(new Problem("C3", true, name + ": write // draft: ru or // draft: en"));
                _draft = null;
            }

            // Remove /* comments */ but keep the line numbers.
            text = Regex.Replace(text, @"/\*.*?\*/", m => new string('\n', m.Value.Count(ch => ch == '\n')), RegexOptions.Singleline);
            var lines = text.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                _line = i + 1;
                Read(Regex.Replace(lines[i], @"//.*", "").Trim());
            }
        }

        private void Read(string s)
        {
            if (s.Length == 0 || Regex.IsMatch(s, @"^(INCLUDE|EXTERNAL|VAR|CONST|LIST|TODO)\b")) return;
            if (Regex.IsMatch(s, @"\b(RANDOM|SEED_RANDOM|LIST_RANDOM)\s*\(|\{\s*(~|shuffle\b)"))
                Error("C2", "no randomness. Saves work by repeating choices, so a scene must always play the same way");

            var knot = Regex.Match(s, @"^={2,}\s*(function\s+)?(\w+)");
            if (knot.Success)
            {
                _knot = knot.Groups[2].Value;
                _knots.Add(_knot);
                _blocks.Clear();
                _choiceHold = null;
            }
            else if (s[0] == '=') _choiceHold = null;                                     // a stitch
            else if (s[0] == '~') Logic(s);
            else if (s.StartsWith("->") || s.StartsWith("<-")) _choiceHold = null;        // a divert
            else if (s[0] == '{') OpenBlock(s);
            else if (s[0] == '}') CloseBlock(s);
            else if (s[0] == '*' || s[0] == '+') Choice(s);
            else if (s[0] == '-') BranchOrGather(s);
            else TextLine(s);
        }

        // ---- Blocks: { condition: ... } ----

        private void OpenBlock(string s)
        {
            if (s.Contains('}'))
            {
                var end = s.LastIndexOf('}');
                var inner = s.Substring(1, end - 1);
                var rest = s.Substring(end + 1).Trim();
                var colon = inner.IndexOf(':');
                var parts = (colon < 0 ? inner : inner.Substring(colon + 1)).Split('|').Select(p => p.Trim());
                if (colon < 0 || parts.Any(p => p.Length > 0 && !p.StartsWith("->")) || (rest.Length > 0 && !rest.StartsWith("->")))
                    Error("C5", "no text inside or beside { } on one line. Write each version as a full line of its own");
                Logic(inner);
                _choiceHold = null;
                return;
            }

            var head = s.Substring(1);
            var split = HeaderEnd(head);
            var subject = (split < 0 ? head : head.Substring(0, split)).Trim();
            Logic(subject);
            _blocks.Push(subject);
            if (split >= 0) Read(head.Substring(split + 1).Trim());
        }

        private void CloseBlock(string s)
        {
            if (_blocks.Count > 0) _blocks.Pop();
            Read(s.Substring(1).Trim());
        }

        private void BranchOrGather(string s)
        {
            var rest = Regex.Replace(s, @"^(-(?!>)\s*)+", "");
            var split = _blocks.Count > 0 ? HeaderEnd(rest) : -1;
            if (split >= 0)
            {
                var header = rest.Substring(0, split).Trim();
                Logic(header);
                var value = Regex.Match(header, "^\"([^\"]*)\"$");
                if (value.Success) Compare(_blocks.Peek(), value.Groups[1].Value);
                Read(rest.Substring(split + 1).Trim());
                return;
            }

            _choiceHold = null;
            rest = Regex.Replace(rest, @"^\(\w+\)\s*", "");
            if (rest.Length > 0) Read(rest);
        }

        /// <summary>The colon that ends a condition, or -1. A colon after # belongs to a tag.</summary>
        private static int HeaderEnd(string s)
        {
            var quoted = false;
            for (var i = 0; i < s.Length; i++)
            {
                if (s[i] == '"') quoted = !quoted;
                else if (s[i] == '#' && !quoted) return -1;
                else if (s[i] == ':' && !quoted) return i;
            }
            return -1;
        }

        // ---- Text ----

        private void Choice(string s)
        {
            var rest = Regex.Replace(s, @"^([*+]\s*)+", "");
            rest = Regex.Replace(rest, @"^\(\w+\)\s*", "");
            for (var m = Regex.Match(rest, @"^\{([^}]*)\}\s*"); m.Success; m = Regex.Match(rest, @"^\{([^}]*)\}\s*"))
            {
                Logic(m.Groups[1].Value);
                rest = rest.Substring(m.Length);
            }

            _choiceHold = false;
            if (rest.StartsWith("->")) return;   // a choice Ink takes by itself when nothing else is left

            var inside = Regex.Match(rest, @"^\[(.*)\]\s*(->\s*[\w.]+)?$");
            if (!inside.Success) { Error("C3", "put the whole choice inside [ ], with its tags"); return; }
            if (inside.Groups[1].Value.Contains("<t=")) Error("C22", "no words to look up inside a choice");
            _choiceHold = Text(inside.Groups[1].Value, true).Contains("hold");
        }

        private void TextLine(string s)
        {
            _choiceHold = null;
            Text(Regex.Replace(s, @"\s*->\s*[\w.]+\s*$", ""), false);
        }

        /// <summary>Checks one displayed text with its tags. Returns the names of the tags.</summary>
        private List<string> Text(string s, bool choice)
        {
            var parts = s.Split('#');
            var text = parts[0].Trim();
            var tags = parts.Skip(1).Select(p => p.Split(new[] { ':' }, 2)).Select(p => (Name: p[0].Trim(), Value: p.Length > 1 ? p[1].Trim() : "")).ToList();

            if (text.Length == 0) Error("C3", "there are tags but no text");
            if (text.IndexOfAny(new[] { '{', '}', '|' }) >= 0 || text.Contains("<>"))
                Error("C5", "no variables, variations or glue in a text. Write each version as a full line of its own");

            var ids = tags.Where(t => t.Name == "id").Select(t => t.Value).ToList();
            if (ids.Count == 0) _missing.Add(new MissingId(_file, _line, choice, _knot ?? "start"));
            if (ids.Count != 1) Error("C3", ids.Count == 0 ? "this text has no #id:. The text command can add one" : "this text has more than one #id:");
            else if (!Regex.IsMatch(ids[0], @"\A[a-z0-9_]+(\.[a-z0-9_]+)*\z")) Error("C3", "'" + ids[0] + "' is not a valid id");
            else if (_ids.TryGetValue(ids[0], out var other)) Error("C3", "the id '" + ids[0] + "' is already used in " + other);
            else
            {
                _ids.Add(ids[0], Here);
                var by = tags.Where(t => t.Name == "by").Select(t => t.Value).FirstOrDefault();
                _texts.Add(new InkText(ids[0], text, by, _file, _draft));
            }

            foreach (var t in tags)
            {
                if (!KnownTags.Contains(t.Name)) Error("C3", "unknown tag '#" + t.Name + "'");
                if (t.Name == "by" && Known("person", t.Value, _c.People.Keys)) Present(t.Value);
                if (t.Name == "show") Known("view", t.Value, Views);
                if (t.Name == "play") Known("work for the hands", t.Value, HandWork.Names);
                if (t.Name == "go")
                {
                    var go = t.Value.Split('@');
                    if (go.Length != 2 || go[1].Length == 0) Error("C4", "write #go:person@spot");
                    else if (Known("person", go[0], _c.People.Keys))
                    {
                        Present(go[0]);
                        foreach (var a in ActivitiesOfKnot()) _walks.Add((a.Place, go[1], a.Id));
                    }
                }
            }

            foreach (Match m in Regex.Matches(text, @"<t=([^>]*)>")) Known("word", m.Groups[1].Value, _c.Terms.Keys, "C22");
            if (Regex.Matches(text, "<t=").Count != Regex.Matches(text, "</t>").Count) Error("C22", "a word to look up is <t=id>word</t>");
            return tags.Select(t => t.Name).ToList();
        }

        /// <summary>C26: in Unity somebody who is not listed would not be there to speak. Alexei always is.</summary>
        private void Present(string person)
        {
            foreach (var a in ActivitiesOfKnot().Where(a => person != "alexei_gorin" && !a.With.Contains(person) && !a.Maybe.Contains(person)))
                Error("C26", "'" + person + "' takes part, but activities.json does not list them in '" + a.Id + "'. Add them to with, or to maybe if they are there only sometimes");
        }

        // ---- Functions ----

        private void Logic(string s)
        {
            foreach (Match m in Regex.Matches(s, @"\b(" + Functions + @")\s*\(([^)]*)\)(?:\s*[!=]=\s*""([^""]*)"")?"))
            {
                Call(m.Groups[1].Value, m.Groups[2].Value.Split(',').Select(a => a.Trim()).ToArray());
                if (m.Groups[3].Success) Compare(m.Value, m.Groups[3].Value);
            }
        }

        private void Call(string name, string[] args)
        {
            var count = name == "question" || name == "suspicion" || name == "empty_pages" ? 0 : name == "add_trust" || name == "decide" ? 2 : 1;
            var strings = name == "add_trust" ? args.Take(1) : args;
            if ((count == 0 && args[0] != "") || (count > 0 && (args.Length != count || strings.Any(a => !Regex.IsMatch(a, "^\"[^\"]+\"$")))))
            {
                Error("C4", name + " needs " + (count == 0 ? "nothing in its brackets" : count + (count == 1 ? " id" : " values") + " written directly in quotes"));
                return;
            }

            var first = args[0].Trim('"');
            switch (name)
            {
                case "flag": case "set_flag": Known("flag", first, _c.Flags.Keys); break;
                case "seen": case "wrote": Known("observation", first, _c.Observations.Keys); break;
                case "names": Known("person", first, _c.People.Keys); break;
                case "marked":
                    if (Known("person", first, _c.People.Keys) && _c.People[first].Limit == 0)
                        Error("C4", "'" + first + "' has no limit in people.json, so marked is never true");
                    break;
                case "decision": Known("decision", first, _c.Decisions.Keys); break;
                case "trust": Known("group", first, Enum.GetNames(typeof(TrustGroup))); break;

                case "observe":
                    if (Known("observation", first, _c.Observations.Keys) && DaysOfKnot().Any(d => d != _c.Observations[first].Day))
                        Error("C4", "'" + first + "' belongs to the day '" + _c.Observations[first].Day + "', but this scene is played on another day");
                    break;

                case "add_trust":
                    Known("group", first, Enum.GetNames(typeof(TrustGroup)));
                    if (args[1] != "1" && args[1] != "-1") Error("C4", "trust changes by 1 or -1");
                    if (ThisRepeats()) Error("C21", "a scene that repeats must not change trust");
                    break;

                case "decide":
                    if (!Known("decision", first, _c.Decisions.Keys)) break;
                    Known("option of '" + first + "'", args[1].Trim('"'), _c.Decisions[first].Options);
                    if (ThisRepeats()) Error("C21", "a scene that repeats must not make a decision");
                    if (_c.Decisions[first].Major && _choiceHold != true)
                        Error("C6", "'" + first + "' is a major decision. Put decide directly under a choice with #hold");
                    if (!_c.Decisions[first].Major && _choiceHold == true)
                        Error("C6", "'" + first + "' is not a major decision, so its choice does not need #hold");
                    break;
            }
        }

        /// <summary>Checks a value that a question is compared with, as in { question(): - "OneChild": ... }</summary>
        private void Compare(string question, string value)
        {
            var m = Regex.Match(question, @"\b(question|wrote|decision)\s*\(\s*(?:""([^""]*)"")?");
            if (!m.Success || value == "") return;
            IEnumerable<string> allowed = null;
            switch (m.Groups[1].Value)
            {
                case "question": allowed = Enum.GetNames(typeof(Question)); break;
                case "wrote": allowed = Enum.GetNames(typeof(Framing)); break;
                case "decision": if (_c.Decisions.TryGetValue(m.Groups[2].Value, out var d)) allowed = d.Options; break;
            }
            if (allowed != null && !allowed.Contains(value))
                Error("C4", m.Groups[1].Value + " never returns '" + value + "'. Possible values: " + string.Join(", ", allowed));
        }

        private IEnumerable<ActivityDef> ActivitiesOfKnot() => _c.Activities.Values.Where(a => a.Knot == _knot);
        private bool ThisRepeats() => ActivitiesOfKnot().Any(a => a.Repeats);

        private IEnumerable<string> DaysOfKnot()
        {
            var activities = ActivitiesOfKnot().Select(a => a.Id).ToList();
            return _campaigns.SelectMany(c => c.Days).Where(d => d.Phases.Any(p => p.Activities.Any(activities.Contains))).Select(d => d.Id).Distinct();
        }

        private bool Known(string kind, string id, IEnumerable<string> known, string check = "C4")
        {
            if (known.Contains(id)) return true;
            Error(check, "there is no " + kind + " '" + id + "'");
            return false;
        }

        private string Here => _file + ", line " + _line;
        private void Error(string check, string text) => _found.Add(new Problem(check, true, Here + ": " + text));
    }
}
