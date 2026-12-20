# Architecture

**Project:** Not Relevant to the Case / К делу не относится
**Updated:** 20 December 2026 · **Companion files:** `gdd.en.md`, `data-model.md`, `build-plan.md`

## 1. The idea

This is a game about exploring, talking and writing. Nearly everything that can go wrong is in the rules, the scripts or the translations, not in movement or graphics. So:

> **The whole game runs without Unity. Unity shows it.**

A small test program can play from 30 April 1918 to 1977 in a fraction of a second. It can do that thousands of times on every push and report what broke. The test program walks through doors like the player does. Unity draws the world, moves Alexei inside a place, plays sound and takes input.

## 2. Technology

| Area | Choice | Reason |
| --- | --- | --- |
| Engine | Unity 6.7 LTS | Already set up. Released this month, with two years of fixes [1] |
| Story | Ink, plugin 2.0 | Already works. Writers can use Inky without Unity |
| World | 2D sprites in Unity scenes, one scene per place | Places are built and lit by eye, in the editor |
| Characters | Cut-out figures with Unity's 2D Animation package | Suits the folk-print style. One rig serves many poses |
| Input | Unity's Input System package | Mouse, keyboard and gamepad from the same actions |
| Interface | UI Toolkit for everything that is not the world | One system for layout and text |
| Text | Our own small CSV tables | See section 7 |
| JSON | Newtonsoft, Unity's own package | Reads C# records. Core does not know about it |
| Checks | A .NET console program, also run by GitHub Actions | No Unity licence needed on the server |

**Stay on 6.7 LTS for this game.** Unity 7 replaces the runtime [2]. Nothing here needs it, and Core and Story will move easily if you ever do.

## 3. Layers

```text
   Game          world, screens, sound, saves        Unity lives only here
     │           reads Data/Text, Art, Audio
     ▼
   Game.Story    plays one Ink scene                 Ink, no Unity
     │           reads Data/Story
     ▼
   Game.Core     state and rules                     plain C#
                 reads Data/Content

   Tools/Check   uses Game.Story and Game.Core to play and check everything
```

1. **Core** knows what is true and what is allowed, including which doors are open.
2. **Story** plays one Ink scene and turns its function calls into commands.
3. **Game** turns IDs into places, people, words and sound, and walks Alexei from spot to spot.

Each layer uses only the ones below it. Core does not know that Ink exists, and Story does not know which language is on.

## 4. Folders

The Unity project is the root of the repository. Create a folder when its first file appears.

```text
/
├─ Assets/
│  ├─ Scripts/                  Only C#
│  │  ├─ Core/                  Content, State, Commands, Rules, Record, Journal, Session
│  │  ├─ Story/                 ActivityPlayer.cs
│  │  ├─ App/                   Startup, main loop, saves, text, sound, settings
│  │  ├─ World/                 Places, walking, spots, people, camera
│  │  ├─ Screens/               One folder per screen
│  │  │  ├─ Common/             HoldButton, PageElement
│  │  │  ├─ DayCard/
│  │  │  ├─ Prompt/             The mark and name over a spot
│  │  │  ├─ Dialogue/           DialogueView.cs
│  │  │  ├─ Hands/              Short hands-on activities
│  │  │  ├─ Journal/            People, words, map
│  │  │  ├─ CaseFile/           Writing, turning and tearing pages, the charges
│  │  │  ├─ Record/             1919: the surviving pages, the log
│  │  │  └─ Menu/               Title, slots, options
│  │  ├─ Editor/
│  │  └─ Tests/                 Tests that need Unity
│  │
│  ├─ Data/                     What the game reads
│  │  ├─ Story/                 Main.ink, Contract.ink, one folder per day
│  │  ├─ Content/               people, places, activities, observations, charges,
│  │  │                         decisions, flags, terms, campaign.full,
│  │  │                         campaign.prototype, spots (written by the editor)
│  │  └─ Text/                  story.csv, file.csv, ui.csv
│  │
│  ├─ UI/                       UXML and USS, same folder names as Screens
│  │  └─ Common/                Panel settings, shared styles, the three themes
│  ├─ Art/                      Places/, People/, Hands/
│  ├─ Audio/
│  ├─ Fonts/
│  ├─ Scenes/                   Game.unity
│  │  └─ Places/                upper_floor.unity, yard.unity…
│  └─ Settings/                 From the Unity template
│
├─ Packages/
│  └─ com.inkle.ink-unity-integration/    The Ink plugin, copied into the repository
├─ Tools/
│  └─ Check/                    The console program and the rule tests
├─ Docs/                        gdd, data-model, architecture
├─ .github/workflows/check.yml
└─ ProjectSettings/
```

**Why the plugin is copied in.** Unity and the check tool must use the same version of Ink. With the source in `Packages/`, both compile the same files. Plugin 2.0 no longer writes a `.json` next to each script [3], so the tool compiles Ink itself.

### Names

| What | Style | Example |
| --- | --- | --- |
| Folders, C#, UXML, USS, Ink files | `PascalCase` | `Cards.ink` |
| Ink knots | `snake_case`, day first | `children_cards` |
| USS classes, UXML names | `kebab-case` | `page-title` |
| Place scenes, art and sound | The ID they belong to | `yard.unity`, `anastasia.prefab`, `floorboard.wav` |
| IDs | See `data-model.md` | `children.card_lesson` |

Art is found by ID, so adding a person or a place needs no code.

## 5. Assemblies

Unity enforces the layers with assembly definitions.

| Assembly | Folder | May use | "No Engine References" |
| --- | --- | --- | --- |
| `Game.Core` | `Scripts/Core` | Nothing | On |
| `Game.Story` | `Scripts/Story` | `Game.Core`, `Ink-Libraries` | On |
| `Game` | `Scripts/App`, `Scripts/World`, `Scripts/Screens` | Both, Ink, Unity, Newtonsoft | Off |
| `Game.Editor` | `Scripts/Editor` | Everything | Off |
| `Game.Tests` | `Scripts/Tests` | Everything | Off |

`Game` also needs the packages it uses: Input System, 2D Animation and Newtonsoft. `Game.asmdef` sits in `Scripts/`. The other folders have their own.

In our code, write `Ink.Runtime.Story` in full. `Story` alone means our own `Game.Story` namespace.

## 6. How it runs

### Startup

1. `Game.unity` is always loaded. It holds `App`, the camera and the interface. Place scenes are loaded on top of it, one at a time.
2. `App` has a `GameData` asset, a ScriptableObject that points to `Main.ink` (`InkFile`), the JSON files and the CSV tables. They are linked by hand once, so nothing is searched for at run time.
3. `App` builds `GameContent`, the text tables and the `Session`. If content is broken, it shows the error and stops.

### Main loop

```text
repeat
    next = rules.GetNext(session.State)
    Play       → load the place, play the dialogue, then FinishActivity
    Explore    → load the place, let the player walk until a spot is used:
                     a door       → Enter
                     an activity  → StartActivity
    WriteFile  → CaseFile screen, then Advance
    Advance    → Advance, and a day card if the day has changed
    End        → credits
```

This loop is the only code that decides what comes next. A screen does its job and returns. Screens do not open each other. The journal and the menu are the exception: they can be opened over the world or a dialogue at any time and change no state.

### The world

Each place is a Unity scene with one `PlaceView` at its root.

| Class | Job |
| --- | --- |
| `PlaceLoader` | Loads the scene for `State.Place`, fades, puts Alexei at `State.Spot` |
| `PlaceView` | Lists the spots and walk lines of one place, and its camera limits |
| `WalkLine` | Points joined into a line the player can walk on. Stairs join two lines |
| `Walker` | Moves a figure along the lines to a target. Used by Alexei and by `#go:` |
| `SpotMarker` | A named point: its ID, where to stand, which way to face, where the mark floats |
| `PlayerControl` | Click, keys or stick. Finds the nearest usable spot |
| `Actor` | One person on screen: rig, pose, facing, the point where a speech bubble hangs |
| `CastSpawner` | Places the people from `Next.Cast` at their spots |
| `FollowCamera` | Follows Alexei, stops at the edges, moves closer for dialogue |

How a spot becomes usable:

1. When the state changes, `GameLoop` takes the new `Next`.
2. For each spot, it looks for an exit, then for the first activity in `Next.Activities` with this place and spot.
3. A spot with neither shows nothing. Otherwise `Prompt` shows its mark, and a small watch if the activity is main.

`PlaceView` knows nothing about the story, and Core knows nothing about coordinates. They meet only in the names of spots. An editor tool, **Export Spots**, writes the names from every place scene to `Data/Content/spots.json`, so that the check tool can compare them with the content.

### One choice, step by step

1. The player holds a choice. `DialogueView` calls `player.Choose(id)`.
2. `App` saves `StartState` and `Choices`. Only now is the choice final.
3. `DialogueView` calls `player.Next()`. Ink runs on, and its commands reach `Session`.
4. `Session` replaces the state and raises `Changed`. Sound and interface react.
5. The line arrives as an ID. The text table gives the words in the current language.

Changing the language repeats step 5 for what is on screen. Nothing else has to happen.

### Saving

Files go to `Application.persistentDataPath`. They are written in the background, one at a time, and quitting waits for the last one. Format and moments are in `data-model.md`, section 11.

## 7. Text

**Decision: our own tables, not Unity's Localization package.** We need three columns that follow each other (Russian, modern-spelling Russian, English), approval that expires, and tables that the check tool can read without Unity. What remains is a dictionary lookup.

```text
 Ink scene (drafted in ru or en) ──► tool ──► story.csv ──► game
                                                 ▲
                     the other language ─────────┘
```

- `TextTable.Get(id)` returns the string. In development a missing one shows its ID.
- The voice style of the speaker picks the font and class: `.voice-old`, `.voice-new`, `.voice-hand`.
- Leave 30% spare room in text boxes.
- Signs in the art stay in Russian. English shows a caption when the player points at them.
- Fonts need ѣ, і, ѳ and ѵ. Old Standard is a good first candidate. Check it with C16 before using it.

## 8. The check tool

`Tools/Check` is a .NET console program. Its project file includes the same source files as Unity: `Scripts/Core`, `Scripts/Story`, the plugin's `InkLibs`, and three files from `Scripts/App` that use no Unity types: `ContentLoader.cs`, `SaveJson.cs` and `TextTable.cs`.

| Command | Does | Who uses it |
| --- | --- | --- |
| `check` | Runs C1 to C23 from `data-model.md`. With `--release`, unfinished text is an error | Everyone before a commit, GitHub on every push |
| `play prototype --lang ru --save NAME` | Plays the game as text in the terminal, with numbered choices. The save goes to `Saves/NAME.json` | Writers, and the paper test |
| `text` | Adds missing `#id:` tags, updates `story.csv`, adds empty rows to `file.csv` and `ui.csv`, drafts `ru_plain` | Writers |
| `text list`, `text approve ID...` | Lists texts that are missing or not approved. Approves lines written in both languages | Writers, the editor |

`play` is the paper test. The first step of the GDD needs no Unity work at all.

### What is tested where

| What | How |
| --- | --- |
| Rules and the surviving record | Small tests in `Tools/Check`, milliseconds each |
| Scenes, order of the game, saves | Random playthroughs in `check` |
| Text fits, fonts, screens open | A Unity test that opens each screen with the longest lines |
| Every spot can be reached on foot | A Unity test that loads each place and walks from every spot to every other |
| Walking feels good | People |
| Whether the question lands | People |

## 9. Screens

| Screen | Contents | Notes |
| --- | --- | --- |
| Prompt | The mark and name over a spot, the watch on main activities | One key shows all marks |
| Dialogue | Speech bubbles over the speakers, narration and choices at the bottom | The line you have on screen now becomes its first part |
| Hands | Sawing, cards, sewing and so on | Picture and touch only. It never changes the state |
| Journal | People met, words, map | Reads `Journal` and `Next`. Clicking an open place on the map sends the `Enter` commands on the way there |
| Day card | Date in both calendars | Also covers loading |
| CaseFile | Today's page, what was observed, three sentences, the charges | **Build this one best.** It should feel like paper |
| Record | Surviving pages, stubs, copies with Lidin's remarks, the log | Uses the same page element as CaseFile |
| Menu | Title, three slots, options | |

**Speech bubbles** are UI Toolkit elements. Each frame, the point above the `Actor` is converted with `RuntimePanelUtils.CameraTransformWorldToPanel`, and the bubble is kept inside the screen.

**Words to look up** use UI Toolkit's `<link>` tag and its pointer events. Unity still marks those events as experimental [4], so only one class, `LineLabel`, may touch them. On a gamepad, one button opens the first marked word of the line.

**Hold to confirm** is one shared control: 0.6 seconds, visible progress, cancelled by letting go, the same on mouse, keyboard and gamepad, with a "press twice" option.

**The poster takeover** is three USS themes on `Common`, mixed by day, and a colour setting on each place scene. Backgrounds are not redrawn.

## 10. Order of work

See `build-plan.md`.

## 11. Decisions

| Decision | Status |
| --- | --- |
| Unity 6.7 LTS, Ink plugin, UI Toolkit only | Kept from your version |
| Autosave only, press and hold, separate folders for scripts, data and assets | Kept |
| Core without Unity | Kept, and extended to Ink scenes |
| Localization: our own tables | **Closed** (was open) |
| Automatic checks: console tool and GitHub Actions | **Closed** (was open) |
| Exploration like *Pentiment*: one Unity scene per place, over a permanent `Game.unity` | **Decided by you** |
| Time moves only with main activities | New |
| Cut-out figures with 2D Animation | Proposed. Decide at step 21 of the plan |
| The Ink plugin is copied into `Packages/` | New |
| Saves replay choices instead of storing Ink's state | New |
| Windows only at first, or Mac and Linux too? | Open |

If you later build with IL2CPP, add a `link.xml` for `Game.Core`. Otherwise Unity may strip constructors that only the JSON reader uses.

## Sources

1. [Unity 6.7 released](https://gamefromscratch.com/unity-6-7-released/), GameFromScratch
2. [Unity scripting update, June 2026](https://discussions.unity.com/t/coreclr-scripting-and-serialization-update-june-2026/1723299) and [October 2026](https://discussions.unity.com/t/coreclr-scripting-and-net-update-october-2026/1738338), Unity
3. [Ink plugin 2.0.0 release notes](https://github.com/inkle/ink-unity-integration/releases), inkle
4. [Add hyperlinks in text](https://docs.unity3d.com/Manual/ui-systems/add-hyperlinks-in-text.html), Unity manual
