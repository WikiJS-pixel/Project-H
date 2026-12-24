using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Story
{
    /// <summary>One line to show. Everything except Id can be null. Without a Speaker it is narration.</summary>
    public sealed record Line(string Id, string Speaker, string Pose, string Sound, string Show, string Go, string Play);

    /// <summary>One choice. Hold means press and hold to confirm.</summary>
    public sealed record Option(string Id, bool Hold);

    /// <summary>
    /// Plays the running activity. Uses Ink and Core, never Unity, so tests can play the whole game.
    /// Loop: Begin, then Next until it returns null, then Options. If there are none, the scene is over.
    /// </summary>
    public sealed class ActivityPlayer
    {
        private readonly Ink.Runtime.Story _ink;
        private Session _session;
        private readonly List<string> _choices = new List<string>();

        /// <summary>The state when this activity began. Together with Choices this is a complete save.</summary>
        public GameState StartState { get; private set; }

        /// <summary>What the last #play: said, also while earlier choices were repeated. The picture for the hands is found again by it.</summary>
        public string LastPlay { get; private set; }

        /// <summary>Text IDs of the choices made so far.</summary>
        public IReadOnlyList<string> Choices => _choices;

        public ActivityPlayer(string storyJson, Session session)
        {
            _session = session;
            _ink = new Ink.Runtime.Story(storyJson) { allowExternalFunctionFallbacks = false };
            _ink.onError += (message, type) =>
            {
                if (type == Ink.ErrorType.Error) throw new InvalidOperationException(message);
            };
            Bind();
        }

        /// <summary>Serves another session from now on, for example after loading a save, without reading the story again.</summary>
        public void Use(Session session) => _session = session;

        /// <summary>
        /// Starts the running activity and repeats earlier choices. Stops early if a patch removed one of them.
        /// Returns the lines just before the last repeated choice, so a returning player sees what Alexei is answering.
        /// </summary>
        public IReadOnlyList<Line> Begin(IReadOnlyList<string> replay = null)
        {
            var before = new List<Line>();
            StartState = _session.State;
            _choices.Clear();
            LastPlay = null;
            _ink.ResetState();
            _ink.ChoosePathString(_session.Content.Activities[StartState.Running].Knot);

            foreach (var id in replay ?? Array.Empty<string>())
            {
                before = new List<Line>();
                for (var line = Next(); line != null; line = Next()) before.Add(line);
                if (Options().All(o => o.Id != id)) return before;
                Choose(id);
            }
            return before;
        }

        /// <summary>The next line, or null when the scene waits for a choice or has ended.</summary>
        public Line Next()
        {
            while (_ink.canContinue)
            {
                var text = _ink.Continue();
                var tags = Tags(_ink.currentTags);
                if (string.IsNullOrWhiteSpace(text) && tags.Count == 0) continue;
                LastPlay = Get(tags, "play") ?? LastPlay;
                return new Line(Get(tags, "id"), Get(tags, "by"), Get(tags, "pose"), Get(tags, "sfx"),
                    Get(tags, "show"), Get(tags, "go"), Get(tags, "play"));
            }
            return null;
        }

        /// <summary>The choices on offer. Empty when the scene has ended.</summary>
        public IReadOnlyList<Option> Options() => _ink.currentChoices
            .Select(c => Tags(c.tags))
            .Select(t => new Option(Get(t, "id"), t.ContainsKey("hold")))
            .ToList();

        public void Choose(string id)
        {
            var index = _ink.currentChoices.FindIndex(c => Get(Tags(c.tags), "id") == id);
            if (index < 0) throw new ArgumentException("This choice is not on offer: " + id);
            _ink.ChooseChoiceIndex(index);
            _choices.Add(id);
        }

        private void Bind()
        {
            Query("flag", a => _session.State.Flags.Contains(Text(a[0])));
            Query("seen", a => _session.State.Observed.Contains(Text(a[0])));
            Query("trust", a => (int)Rules.Band(_session.State, Group(a[0])));
            Query("decision", a => _session.State.Decisions.TryGetValue(Text(a[0]), out var option) ? option : "");
            Query("question", a => Record().Question.ToString());
            Query("names", a => Record().Names(Text(a[0])));
            Query("wrote", a => Record().Wrote(Text(a[0]))?.ToString() ?? "");
            Query("marked", a => Reader.Marked(_session.State, Text(a[0]), _session.Content));
            Query("empty_pages", a => Reader.EmptyPages(_session.State));
            Query("suspicion", a => (int)Reader.Of(_session.State, _session.Content));

            Command("set_flag", a => new SetFlag(Text(a[0])));
            Command("add_trust", a => new AddTrust(Group(a[0]), (int)a[1]));
            Command("observe", a => new Observe(Text(a[0])));
            Command("decide", a => new Decide(Text(a[0]), Text(a[1])));
        }

        private SurvivingRecord Record() => new SurvivingRecord(_session.State, _session.Content);

        // Ink reads ahead while it prepares a line. A question may be asked early. A command must not run early.
        private void Query(string name, Func<object[], object> answer) =>
            _ink.BindExternalFunctionGeneral(name, a => answer(a), lookaheadSafe: true);

        private void Command(string name, Func<object[], GameCommand> command) =>
            _ink.BindExternalFunctionGeneral(name, a => { _session.Submit(command(a)); return null; }, lookaheadSafe: false);

        private static string Text(object value) => (string)value;
        private static TrustGroup Group(object value) => (TrustGroup)Enum.Parse(typeof(TrustGroup), (string)value);

        private static Dictionary<string, string> Tags(List<string> tags)
        {
            var result = new Dictionary<string, string>();
            foreach (var tag in tags ?? new List<string>())
            {
                var parts = tag.Split(new[] { ':' }, 2);
                result[parts[0].Trim()] = parts.Length > 1 ? parts[1].Trim() : "";
            }
            return result;
        }

        private static string Get(Dictionary<string, string> tags, string key) =>
            tags.TryGetValue(key, out var value) ? value : null;
    }
}
