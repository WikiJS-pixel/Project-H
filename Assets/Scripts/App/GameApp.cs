using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.Screens;
using Game.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Game.App
{
    /// <summary>
    /// Starts the game and holds what everything else needs: the content, the words, the session.
    /// It lives in Game.unity, which stays loaded for the whole game.
    /// </summary>
    public sealed class GameApp : MonoBehaviour
    {
        [SerializeField] private GameData _data;
        [SerializeField] private string _campaign = "prototype";

        [Header("Layers, from the back to the front")]
        [SerializeField] private UIDocument _world;
        [SerializeField] private UIDocument _dialogue;
        [SerializeField] private UIDocument _screens;
        [SerializeField] private UIDocument _menu;
        [SerializeField] private UIDocument _developer;

        [Header("The world")]
        [SerializeField] private PlaceLoader _places;
        [SerializeField] private PlayerControl _control;
        [SerializeField] private Stage _stage;
        [SerializeField] private GameLoop _loop;

        private SettingsFile _settingsFile;
        private Settings _settings;
        private AutoPlayer _autoPlayer;
        private DeveloperPanel _panel;
        private StartView _start;
        private DialogueView _talk;
        private JournalView _journal;
        private HandsView _hands;
        private VisualElement _hint;
        private VisualElement _notice;
        private TalkKeys _keys;
        private SaveStore _store;
        private int _slot;   // the playthrough that is being played
        private int _jumps;

        public GameContent Content { get; private set; }
        public GameText Text { get; private set; }
        public Session Session { get; private set; }

        /// <summary>The state is new, after a command or because another playthrough has begun.</summary>
        public event Action StateChanged;

        private void Start()
        {
            var missing = Missing();
            if (missing != null)
            {
                Debug.LogError("The scene is not set up: " + missing + ". In the Unity menu choose Game > Set Up Project.", this);
                enabled = false;
                return;
            }

            _settingsFile = new SettingsFile(Path.Combine(Application.persistentDataPath, "settings.json"));
            _settings = _settingsFile.Read();
            try { Open(); }
            catch (Exception e)
            {
                // The game never starts half broken. A mistake in the files is told in words, anything else with its place in the code.
                enabled = false;
                _menu.rootVisualElement.Clear();
                _menu.rootVisualElement.Add(ProblemView.Build(e is ContentException ? e.Message : e.ToString(), _settings.Language));
                if (e is ContentException) Debug.LogError(e.Message, this);
                else Debug.LogException(e, this);
            }
        }

        /// <summary>What the scene still needs before the game can show anything, or null if everything is linked.</summary>
        public string Missing()
        {
            if (_data == null) return "App has no GameData";
            foreach (var (name, layer) in new[] { ("World", _world), ("Dialogue", _dialogue), ("Screens", _screens), ("Menu", _menu), ("Developer", _developer) })
            {
                if (layer == null) return "App has no layer " + name;
                if (layer.panelSettings == null) return "UI " + name + " has no Panel Settings";
            }
            if (_places == null || _control == null || _stage == null || _loop == null) return "App has no places to walk in";
            return null;
        }

        private void Open()
        {
            var story = _data.Story;
            if (story == null) throw new ContentException("Main.ink: the game does not know this file. In the Unity menu choose Game > Set Up Project");
            if (!story.isCompiled || story.hasErrors)
                throw new ContentException("The story has mistakes:\n" + string.Join("\n", story.errors.Take(12).Select(e => e.relativeFilePath + ", line " + e.lineNumber + ": " + e.content)
                    .Concat(story.unhandledCompileErrors)));

            var (content, words) = Startup.Load(_campaign, _data.Content, _data.Text);
            Content = content;
            Text = new GameText(words, _settings.Language);
            Text.Changed += RememberLanguage;
            Session = new Session(content);

            _hint = _data.Layout("WalkHint").Instantiate().Q<VisualElement>("walk-hint");
            Localizer.Bind(_hint, Text);
            _hint.style.display = DisplayStyle.None;
            _dialogue.rootVisualElement.Add(_hint);

            // The black lies over the world and the talk, and under the page and the menu.
            var curtain = new Curtain(_screens.rootVisualElement, _data.Layout("DayCard"));
            _talk = new DialogueView(_dialogue.rootVisualElement, _data.Layout("Dialogue"), _data.Layout("Choice"), Text) { PressTwice = _settings.PressTwice };
            _stage.Open(_data.Person, new PromptLayer(_world.rootVisualElement, _data.Layout("Prompt"), Text), _talk);
            _control.IsInterface = _loop.IsInterface = IsInterface;
            _control.PressTwice = _settings.PressTwice;
            _journal = new JournalView(_screens.rootVisualElement, _data.Layout("Journal"), _data.Layout("Page"), _data.Layout("Choice"), Text) { PressTwice = _settings.PressTwice };
            _hands = new HandsView(_dialogue.rootVisualElement, _data.Layout, Text) { PressTwice = _settings.PressTwice };
            var record = new RecordView(_dialogue.rootVisualElement, _data.Layout("Record"), _data.Layout("Page"), _data.Layout("Choice"), Text);
            var notebook = new NotebookView(_dialogue.rootVisualElement, _data.Layout("Notebook"), Text);
            _loop.Open(story.storyJson, Session, Text, curtain, _talk, _journal, _hands, record, notebook);
            _loop.Reached += Save;
            _loop.Ended += ShowStart;

            _store = new SaveStore(Path.Combine(Application.persistentDataPath, "Saves"), content);
            _keys = new TalkKeys();
            _start = new StartView(_menu.rootVisualElement, _data.Layout("Start"), _data.Layout("Choice"), Text, IsDeveloper) { PressTwice = _settings.PressTwice };
            _notice = _data.Layout("Notice").Instantiate().Q<VisualElement>("notice");
            Localizer.Bind(_notice, Text);
            _menu.rootVisualElement.Add(_notice);
            ShowStart();
            if (IsDeveloper)
            {
                _panel = new DeveloperPanel(this);
                _developer.rootVisualElement.Add(_panel);
            }

#if UNITY_EDITOR
            // Play was pressed while the scene of a place was open: go straight there.
            var place = UnityEditor.SessionState.GetString(VisitKey, "");
            if (place != "") Visit(place);
#endif
        }

        /// <summary>In the editor and in development builds.</summary>
        public bool IsDeveloper => Application.isEditor || Debug.isDebugBuild;

        private bool IsPlaying { get; set; }

        private void Update()
        {
            if (_store == null) return;
            _hint.style.display = _loop.IsExploring ? DisplayStyle.Flex : DisplayStyle.None;
            _notice.style.display = _store.Failure != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (_start.IsOpen) Do(_start.Tick(_keys.Read(), Time.unscaledDeltaTime));
            if (Keyboard.current == null) return;

            // The key left of 1: ` on an English keyboard, Ё on a Russian one.
            if (_panel != null && Keyboard.current.backquoteKey.wasPressedThisFrame) _panel.Toggle();
            if (Keyboard.current.escapeKey.wasPressedThisFrame && IsPlaying && !_loop.CloseNotebook()) Pause();
        }

        // ---- The first screen and the saves ----

        private void ShowStart()
        {
            IsPlaying = false;
            var slots = Enumerable.Range(IsDeveloper ? SaveStore.Developer : 1, SaveStore.Slots + (IsDeveloper ? 1 : 0)).Select(_store.Read).ToList();
            _start.Show(slots, !Application.isEditor);
        }

        private void Do(MenuItem item)
        {
            if (item == null) return;
            switch (item.Act)
            {
                case MenuAct.GoOn: Play(item.Slot.Number, item.Slot.Save.State, item.Slot.Save.Choices); break;
                case MenuAct.New: Play(item.Slot.Number, new Rules(Content).NewGame()); break;
                case MenuAct.Erase:
                    try { _store.Erase(item.Slot.Number); }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.LogWarning("The save could not be erased. " + e.Message, this); }
                    ShowStart();
                    break;
                case MenuAct.Folder: Application.OpenURL("file://" + _store.Folder); break;
                case MenuAct.Quit: Application.Quit(); break;
            }
        }

        /// <summary>The only place where the game is saved. The player never does it himself, and cannot go back.</summary>
        private void Save()
        {
            var (state, choices) = _loop.Bookmark();
            _store.Write(_slot, new SaveFile
            {
                Campaign = Content.Campaign, GameVersion = Application.version, SavedAtUtc = DateTime.UtcNow.ToString("o"),
                State = state, Choices = choices
            });
        }

        /// <summary>Back to the first screen. Going on starts exactly here.</summary>
        private void Pause()
        {
            Save();
            _loop.Halt();
            ShowStart();
        }

        private void OnApplicationQuit() => _store?.Finish();

        private void OnDestroy() => _keys?.Dispose();

        private void Play(int slot, GameState state, IReadOnlyList<string> choices = null)
        {
            _slot = slot;
            Session = new Session(Content, state);
            Session.Changed += (before, after) => StateChanged?.Invoke();
            Session.Rejected += why => Debug.LogError("A command was refused. " + why, this);
            IsPlaying = true;
            _start.Hide();
            _loop.Play(Session, choices);
            StateChanged?.Invoke();
        }

        /// <summary>All layers share one panel. Mice count from the bottom of the screen, panels from the top.</summary>
        private bool IsInterface(Vector2 screen)
        {
            var panel = _menu.rootVisualElement.panel;
            return panel.Pick(RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y))) != null;
        }

        // ---- What the developer asks for ----

        /// <summary>A part of a day, as if somebody had played up to it. Every jump plays a different game.</summary>
        public void JumpTo(string day, int phase = 0) => Play(SaveStore.Developer, PlayTo(day, phase));

        /// <summary>The first moment of the story in which Alexei can be in this place.</summary>
        public void Visit(string place)
        {
            var visit = StagePlan.FirstVisit(place, Content);
            if (visit == null) { Debug.LogWarning("The story never comes to '" + place + "'."); return; }
            var state = PlayTo(visit.Value.Day, visit.Value.Phase);
            Play(SaveStore.Developer, visit.Value.Spot == null ? state : state with { Place = place, Spot = visit.Value.Spot });
        }

        public void SkipTalk() => _loop.SkipTalk();

        private GameState PlayTo(string day, int phase)
        {
            _autoPlayer = _autoPlayer ?? new AutoPlayer(Content, _data.Story.storyJson);
            return _autoPlayer.PlayTo(day, ++_jumps, phase);
        }

        public bool PressTwice
        {
            get => _settings.PressTwice;
            set
            {
                _control.PressTwice = value;
                _talk.PressTwice = value;
                _journal.PressTwice = value;
                _hands.PressTwice = value;
                _start.PressTwice = value;
                Remember(_settings with { PressTwice = value });
            }
        }

        private void RememberLanguage() => Remember(_settings with { Language = Text.Language });

        private void Remember(Settings settings)
        {
            _settings = settings;
            try { _settingsFile.Write(_settings); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.LogWarning("The settings could not be saved. " + e.Message, this); }
        }

#if UNITY_EDITOR
        /// <summary>The editor leaves the name of the open place here. See PlayFromPlace.</summary>
        public const string VisitKey = "Game.Visit";

        public void Link(PlaceLoader places, PlayerControl control, Stage stage, GameLoop loop)
        {
            _loop = loop;
            _places = places;
            _control = control;
            _stage = stage;
        }

        public void Link(GameData data, UIDocument world, UIDocument dialogue, UIDocument screens, UIDocument menu, UIDocument developer)
        {
            _data = data;
            _world = world;
            _dialogue = dialogue;
            _screens = screens;
            _menu = menu;
            _developer = developer;
        }
#endif
    }
}
