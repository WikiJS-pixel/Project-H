using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Screens;
using Game.Story;
using Game.World;
using UnityEngine;

namespace Game.App
{
    /// <summary>
    /// Asks the rules what comes next and does it, until the game is over. No other code may decide what comes next.
    /// The screens and the world do their job and return to it.
    /// </summary>
    public sealed class GameLoop : MonoBehaviour
    {
        private const float CardSeconds = 2.6f;

        [SerializeField] private PlaceLoader _places;
        [SerializeField] private PlayerControl _control;
        [SerializeField] private Stage _stage;

        private ActivityPlayer _player;
        private Curtain _curtain;
        private DialogueView _dialogue;
        private JournalView _journal;
        private HandsView _hands;
        private RecordView _record;
        private NotebookView _notebook;
        private GameText _text;
        private TalkKeys _keys;
        private Session _session;
        private SpotUse _used;
        private bool _talking, _skipping;
        private IReadOnlyList<string> _repeat = Array.Empty<string>();   // choices of a loaded game that have not been repeated yet

        /// <summary>True for a point of the screen that belongs to the interface.</summary>
        public Func<Vector2, bool> IsInterface { get; set; }

        /// <summary>The player can walk. The hint about walking is shown only then.</summary>
        public bool IsExploring => _control != null && _control.enabled;

        /// <summary>Something has happened that must not be lost: a choice, a written line, a door, a new part of the day. Bookmark tells what to keep.</summary>
        public event Action Reached;

        /// <summary>The last scene is over.</summary>
        public event Action Ended;

        public void Open(string storyJson, Session any, GameText text, Curtain curtain, DialogueView dialogue, JournalView journal, HandsView hands, RecordView record, NotebookView notebook)
        {
            _player = new ActivityPlayer(storyJson, any);
            _text = text;
            _curtain = curtain;
            _dialogue = dialogue;
            _journal = journal;
            _hands = hands;
            _record = record;
            _notebook = notebook;
            _stage.Used += use => _used = use;
            _control.enabled = false;
            _keys = new TalkKeys();
        }

        private void OnDestroy() => _keys?.Dispose();

        /// <summary>Plays from a state. With choices, the running activity is taken up where it was left.</summary>
        public void Play(Session session, IReadOnlyList<string> choices = null)
        {
            Halt();
            _session = session;
            _player.Use(session);
            _repeat = choices ?? Array.Empty<string>();
            StartCoroutine(Run());
        }

        /// <summary>Stops everything at once and goes black.</summary>
        public void Halt()
        {
            StopAllCoroutines();
            _talking = _skipping = false;
            _control.enabled = false;
            _dialogue.Close();
            _stage.EndTalk();
            _hands.Close();
            _record.Close();
            _notebook.Close();
            _journal.Close();
            _curtain.Shut();
            _places.Leave();
        }

        /// <summary>
        /// What is needed to go on later. In the middle of a talk that is the state before it, and the choices made since.
        /// So nothing that has been said can be lost or taken back.
        /// </summary>
        public (GameState State, IReadOnlyList<string> Choices) Bookmark() =>
            _talking ? (_player.StartState, _player.Choices.ToList()) : (_session.State, _repeat);

        /// <summary>For the developer: runs through the talk with random choices.</summary>
        public void SkipTalk() => _skipping = _talking;

        private IEnumerator Run()
        {
            string day = null;
            var phase = -1;
            (string Place, string Spot) here = (null, null);   // where Alexei was last put, or walked to

            while (true)
            {
                Reached?.Invoke();
                var s = _session.State;
                if (s.Day != day || s.Phase != phase)
                {
                    // A new part of the day begins somewhere else, or at least later.
                    if (s.Day != day && s.Phase == 0 && !s.Over) yield return ShowDay(s.Day);
                    day = s.Day;
                    phase = s.Phase;
                    here = (null, null);
                }

                var next = _session.Rules.GetNext(s);
                switch (next.Kind)
                {
                    case NextKind.Explore:
                        if (here.Place != s.Place) yield return Arrive(s.Place, s.Spot, next.Exits.Select(e => e.To).ToList());
                        else Show();
                        here = (s.Place, null);
                        yield return WaitForUse();
                        if (_used.Exit != null)
                        {
                            _session.Submit(new Enter(_used.Exit));
                            here = (null, null);
                        }
                        else
                        {
                            _session.Submit(new StartActivity(_used.Activity));
                            here = (s.Place, _used.Spot);
                        }
                        break;

                    case NextKind.Play:
                        if (s.Running == null) _session.Submit(new StartActivity(next.Activities[0]));
                        s = _session.State;
                        if (here != (s.Place, s.Spot)) yield return Arrive(s.Place, s.Spot, Array.Empty<string>());
                        else Show();
                        here = (s.Place, s.Spot);
                        yield return Talk();
                        _session.Submit(new FinishActivity());
                        break;

                    case NextKind.WriteFile:
                        yield return _curtain.Close();
                        yield return Write();
                        _session.Submit(new Advance());
                        break;

                    case NextKind.Advance:
                        yield return _curtain.Close();
                        _session.Submit(new Advance());
                        break;

                    default:
                        yield return _curtain.Close();
                        yield return ShowCard(UiText.End);
                        Halt();
                        Ended?.Invoke();
                        yield break;
                }
            }
        }

        // ---- What it does ----

        private IEnumerator Arrive(string place, string spot, IReadOnlyCollection<string> neighbours)
        {
            yield return _curtain.Close();
            _places.Want(place);
            while (!_places.IsReady(place)) { _places.Want(place); yield return null; }
            _places.Enter(place, spot);
            Show();
            _places.KeepOnly(neighbours);
            yield return _curtain.Open();
        }

        private void Show() => _stage.Show(_places.View, _session.State, _session.Rules, _session.Content);

        private IEnumerator WaitForUse()
        {
            _used = null;
            _control.enabled = true;
            while (_used == null)
            {
                yield return null;
                if (_used == null && _keys.Read().Note) yield return LookThroughNotebook();
            }
            _control.enabled = false;
        }

        private IEnumerator LookThroughNotebook()
        {
            _control.enabled = false;
            _notebook.Open(_session.State, _session.Content);
            while (_notebook.IsOpen) { yield return null; if (_notebook.IsOpen) _notebook.Tick(_keys.Read()); }
            _control.enabled = true;
        }

        /// <summary>For Esc. Returns whether there was anything to close.</summary>
        public bool CloseNotebook()
        {
            var wasOpen = _notebook.IsOpen;
            _notebook.Close();
            return wasOpen;
        }

        private IEnumerator Talk()
        {
            var before = _player.Begin(_repeat);
            _talking = true;
            _repeat = Array.Empty<string>();
            _dialogue.Open(before);
            if (_player.LastPlay != null) _hands.Restore(_player.LastPlay);
            _stage.LookAt(_session.Content.Activities[_session.State.Running].With.FirstOrDefault());
            while (true)
            {
                for (var line = _player.Next(); line != null; line = _player.Next())
                {
                    if (line.Speaker != null) _stage.Bring(line.Speaker);
                    if (line.Go != null) Walk(line.Go);
                    if (line.Id == null || _skipping) continue;
                    if (line.Play != null) _hands.Open(line.Play);

                    _stage.LookAt(line.Speaker);
                    _dialogue.Say(line, !_hands.IsOpen && _stage.IsSeen(line.Speaker));
                    while (!_dialogue.IsRead && !_skipping) { yield return null; _dialogue.Tick(_keys.Read(), Time.unscaledDeltaTime); }
                    if (_hands.IsOpen && !_hands.IsDone) yield return UseHands();
                    if (line.Show != null && !_skipping) yield return ShowRecord(line.Show);
                }

                var options = _player.Options();
                if (options.Count == 0) break;
                if (!_skipping)
                {
                    _dialogue.Ask(options);
                    while (_dialogue.Chosen == null && !_skipping) { yield return null; _dialogue.Tick(_keys.Read(), Time.unscaledDeltaTime); }
                }
                _player.Choose(_dialogue.Chosen ?? options[UnityEngine.Random.Range(0, options.Count)].Id);
                Reached?.Invoke();   // before the reply is shown, so that leaving cannot take the choice back
            }
            _talking = _skipping = false;
            _dialogue.Close();
            _hands.Close();
            _stage.EndTalk();
        }

        /// <summary>The line has been read, and now the hands do their part. The picture stays for the lines that follow.</summary>
        private IEnumerator UseHands()
        {
            _dialogue.StepAside(true);
            while (!_hands.IsDone && !_skipping) { yield return null; _hands.Tick(_keys.Read(), Time.unscaledDeltaTime); }
            _dialogue.StepAside(false);
        }

        /// <summary>The journal itself comes on the table. The line that asked for it has been read.</summary>
        private IEnumerator ShowRecord(string view)
        {
            _dialogue.StepAside(true);
            _record.Open(view, _session.State, _session.Content);
            while (!_record.IsDone && !_skipping) { yield return null; if (!_record.IsDone) _record.Tick(_keys.Read(), Time.unscaledDeltaTime); }
            _record.Close();
            _dialogue.StepAside(false);
        }

        /// <summary>person@spot</summary>
        private void Walk(string go)
        {
            var parts = go.Split('@');
            _stage.Walk(parts[0], parts[1]);
        }

        /// <summary>The journal lies open until the player closes it. The rules carry out what he asks for, line by line.</summary>
        private IEnumerator Write()
        {
            _journal.Open(_session.State, _session.Content);
            while (true)
            {
                yield return null;
                var command = _journal.Tick(_keys.Read(), Time.unscaledDeltaTime);
                if (_journal.IsClosed) break;
                if (command == null) continue;
                _session.Submit(command);
                Reached?.Invoke();
                _journal.Follow(_session.State);
            }
            _journal.Close();
        }

        private IEnumerator ShowDay(string day)
        {
            yield return _curtain.Close();
            _places.Leave();
            yield return ShowCard("day." + day);
        }

        private IEnumerator ShowCard(string id)
        {
            for (var time = 0f; time < CardSeconds; time += Time.unscaledDeltaTime)
            {
                _curtain.Write(_text.Get(id));   // every frame, because the language may change
                yield return null;
                if (IsNextPressed()) break;
            }
            _curtain.Write(null);
        }

        private bool IsNextPressed() => _keys.IsNext(IsInterface);

#if UNITY_EDITOR
        public void Link(PlaceLoader places, PlayerControl control, Stage stage)
        {
            _places = places;
            _control = control;
            _stage = stage;
        }
#endif
    }
}
