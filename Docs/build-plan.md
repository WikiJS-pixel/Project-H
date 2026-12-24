# Build plan

**Project:** Not Relevant to the Case / К делу не относится
**Updated:** 22 December 2026
**Built from:** `architecture.md` (short: **A**) and `data-model.md` (short: **D**). "D7" means section 7 of the data model. "C7" is a check from D12.

Follow the steps in order. Each one ends with something you can run. Do not start a step until the one before it is done, because later steps assume that earlier ones work.

## Overview

| Stage | Steps | You end up with | Gate before going on |
| --- | --- | --- | --- |
| 1. Setup | 1–2 | A clean project where rules can be tested without Unity | Both programs build |
| 2. The game without Unity | 3–8 | Rules, scenes, checks, and a version you can play in a terminal | `check` passes |
| 3. Paper test | 9–10 | All ten days as text, in Russian | **The question lands** |
| 4. Walkable prototype | 11–20 | The same story in Unity with grey places and full exploration | **People explore without being told to, and hesitate over the File** |
| 5. One finished day | 21–23 | Day 3 with final art, movement and sound | **You would show it to a stranger** |
| 6. Full story as text | 24–28 | All ten days playable in the terminal. Steps 24–26 are done; 27 and 28 remain | A historian has read it |
| 7. Full production | 29–31 | The whole game in Unity | Plays from start to end |
| 8. Release | 32–34 | Both languages, tested | All checks pass at release level |

**Commit at checkpoints,** not after every step: steps 2, 5, 8, 9, 14, 17, 20, 23, then after each finished day.

### Where we are (22 December 2026)

| Done | Notes |
| --- | --- |
| Steps 1–8 | 355 tests, `check` passes |
| Step 9, and steps 24–26 with it | The writer wrote all ten days in Russian. The campaign is still called `prototype` but holds all ten days, 65 scenes and 48 observations. `check` passes with no errors and no warnings |
| Old spelling removed | Modern spelling only. `ru_plain` and `--plain` are gone; C15 refuses old letters. Data contract version 2 |

**Next:** step 10 on the whole game, in Russian. In parallel: step 27 (translation into English) and step 28 (outside readers). Then stage 4.

Two ideas hold the order together:

- **Words before pictures.** A scene is played in the terminal before anyone draws it.
- **Walking is built once.** Steps 12 to 14 make exploration for one grey room. Every other place then needs only art and spots, not code.

---

## Stage 1. Setup

### Step 1. Prepare the repository

**From:** A2, A4

1. Put the four documents in `Docs/`.
2. In Unity's Package Manager, add **Input System**, **2D Animation** and **Newtonsoft Json** (`com.unity.nuget.newtonsoft-json`).
3. Move the Ink plugin into the repository. In the Package Manager, select **Ink** and choose **Manage > Customize**. The folder must be named exactly `Packages/com.inkle.ink-unity-integration`.
4. Create `Assets/Scripts/Core` and `Assets/Scripts/Story`. Move your existing dialogue code to `Assets/Scripts/Screens/Dialogue`, from inside Unity.
5. Install the .NET 10 SDK.

**Done when** the project opens without errors, your test scene still runs, and `git status` shows the plugin inside `Packages/`.

### Step 2. Assemblies and the check tool

**From:** A5, A8

1. Create `Game.Core.asmdef` in `Scripts/Core` with no references, and **No Engine References** switched on.
2. Create `Game.Story.asmdef` in `Scripts/Story`:

```json
{
  "name": "Game.Story",
  "references": ["Game.Core", "Ink-Libraries"],
  "noEngineReferences": true
}
```

3. Create `Game.asmdef` in `Scripts/`. It may use `Game.Core`, `Game.Story`, `Ink`, `Ink-Libraries` and Input System. Add 2D Animation in step 21. Newtonsoft needs no entry.
4. Create `Tools/Check/Check.csproj`. It compiles the same files as Unity:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <LangVersion>9</LangVersion>
    <NoWarn>$(NoWarn);CS0436;CS1591</NoWarn>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="../../Assets/Scripts/Core/**/*.cs" />
    <Compile Include="../../Assets/Scripts/Story/**/*.cs" />
    <Compile Include="../../Packages/com.inkle.ink-unity-integration/InkLibs/**/*.cs" />
  </ItemGroup>
</Project>
```

5. Add `.github/workflows/check.yml`:

```yaml
name: check
on: [push]
jobs:
  check:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with: { dotnet-version: 10.0.x }
      - run: dotnet run --project Tools/Check -- check
```

6. In `.gitignore`, ignore `/Tools/**/bin/` and `/Tools/**/obj/`, and add `!/Tools/Check/Check.csproj`, because the usual Unity template ignores every `.csproj`.

**Done when** Unity compiles, and `dotnet run --project Tools/Check` starts and prints one line.

---

## Stage 2. The game without Unity

### Step 3. Types

**From:** D3 to D6. **Make:** `IsExternalInit.cs`, `Content.cs`, `State.cs`, `Commands.cs` in `Scripts/Core`

Copy them from the data model. Do not add anything yet.

**Done when** both Unity and the check tool compile them.

### Step 4. Rules

**From:** D6. **Make:** `Rules.cs`, `Session.cs`, and tests in `Tools/Check/RulesTests.cs`

Write the rules in this order, with a test for each before moving on:

| Order | Part | Tests to write |
| --- | --- | --- |
| 1 | `SetFlag`, `AddTrust`, `Observe`, `Decide` | Unknown IDs refused. Repeats change nothing. A decision is made once. Trust stops at 3 |
| 2 | `StartActivity`, `FinishActivity` | One at a time. `Repeats` activities are not added to `Done` |
| 3 | `GetNext` for scenes | Scenes come in order, then `Advance` |
| 4 | `GetNext` for exploration, `Enter` | Only open doors work. No activity can start in another place. A free activity keeps the phase open. A main one ends it |
| 5 | `WriteEntry`, `TearPage` | Only in the evening, only today's observations, no more than three, only earlier pages can be torn |
| 6 | `Advance` | An empty evening still leaves a sealed page. Lidin copies only untorn pages. Alexei lands at the phase's starting spot |
| 7 | `Session` | `Changed` gets the state before and after. A refused command changes nothing |

**Done when** every row of the command table in D6 has a passing test.

### Step 5. The record and the journal

**From:** D6 (journal), D7. **Make:** `Record.cs`, `Journal.cs`, tests

Test every cell of the first table in D7, all four questions, the three strengths of a charge, and `Reading` with each of its parts missing.

**Done when** those tests pass. This is the code the ending rests on, so do not leave gaps.

### Step 6. Loading content

**From:** D4, D11 (JSON settings). **Make:** `Scripts/App/ContentLoader.cs`, the files in `Data/Content`

1. Write `ContentLoader` with no Unity types in it: it takes the text of each file and returns a `GameContent`. Both Unity and the check tool use it. Add the file and the NuGet package `Newtonsoft.Json` to `Check.csproj`.
2. Create the content files with two or three rows each, copied from D4.
3. Write checks C1, C9, C10, C18 and C19. They need only the content files.

**Done when** a misspelled person or a missing door back stops `check` with a message that names the file and the ID.

### Step 7. Ink

**From:** D8, D10. **Make:** `Contract.ink`, `Main.ink`, `ActivityPlayer.cs`, the sample scene `Children/Cards.ink`

1. Write `ActivityPlayer` with `Begin`, `Next`, `Options` and `Choose`.
2. Bind the eight queries and four commands exactly as in D8. Queries are safe to read ahead. Commands are not.
3. Add replay to `Begin`. Test that a save made after any choice reloads to the same state, and that a save with a removed choice stops without crashing.
4. Write checks C2 to C6, C21 and C22.

**Done when** the card scene plays from a test, and its trust and observation reach the state.

### Step 8. The check tool in full

**From:** A7, A8, D9, D11, D12. **Make:** `check`, `play` and `text` in `Tools/Check`, and two files in `Scripts/App` that use no Unity types: `TextTable.cs`, which reads the CSV files, and `SaveJson.cs`, which reads and writes saves

1. **Random players.** 2,000 per campaign. Half are *hurried* and walk straight to a main activity, half are *curious* and wander first. Each fills the File in one of three ways: at random, about the people nobody has written about yet, or for the charges. Every save made on the way is loaded again. This gives C7, C8, C11 to C14 and C23.
2. **`play`.** Shows the place, the people in it, the doors and what can be done, as numbered lines. Then the dialogue, then the File. `--save NAME` keeps a save in `Saves/NAME.json`, and running it again continues from there.
3. **`text`.** Adds missing `#id:` tags, fills `story.csv` from Ink, adds empty rows to `file.csv` and `ui.csv`. `text list` lists what is missing or not approved (C15), and `text approve` approves lines.
4. C20 needs `spots.json`, which does not exist yet. Switch it on in step 14.

**Done when** you can play a tiny campaign from start to end in the terminal, and GitHub shows a green mark.

---

## Stage 3. Paper test

### Step 9. Write the prototype

**Done in December 2026, and more:** the writer wrote all ten days (see step 25), in Russian, as the source text. The plan below is kept as it was.

**From:** D4, D8, D9, and section 9 of the GDD

Days `whitewash` and `children`, then `interrogation`. In the full game the same scenes are reused, so write them properly.

| Day | Part | Place | Main activities | Free activities | Observations |
| --- | --- | --- | --- | --- | --- |
| `whitewash` | Scene | Guardroom | | | `windows` |
| | Shift | Guardroom, upper floor, yard | The family's rooms (Maria, Demidova). The woodpile (Nicholas, Botkin) | Senka and the sugar | `maria_asks`, `demidova`, `wood`, `fresh_air`, `senka_sugar` |
| | Free hour | Street, home, Agafya's room | His mother. Agafya | Two people in the street | `portrait`, `three_sons` |
| | File | | | | |
| `children` | Scene | Upper floor | | | `suitcases`, `carried`, `kitchen` |
| | Shift | Guardroom, upper floor, yard | Cards with Anastasia. Nicholas on the bench | The corridor, where Trupp stands. The painted window | `card_lesson`, `nicholas_war` |
| | Free hour | Street, home, Leib's shop | Leib. His mother | The market | `leib_pogrom`, `brother` |
| | Meal | Guardroom | Matvei's table. Senka's table | | `matvei_fired`, `chain` |
| | File. Lidin copies | | | | |
| `interrogation` | Scene | Interrogation room | | | |

Then:

1. Write 17 observations with three sentences each, in both languages, side by side. That is 102 short texts. They are the most important words in the prototype.
2. Write the scenes, each in its stronger language, and adapt them to the other.
3. Give the investigator all four questions and all four testimonies.
4. Write about ten words for the glossary.

**Done when** `check` passes with no errors, and the whole prototype can be played in both languages.

### Step 10. Run the paper test

Five testers, in Russian, each with `play --save NAME`. The whole game is written, so test all ten days; a tester who stops after Day 3 still tells you about the first Monday and the first evenings. English testers wait for step 27. Say only that it is an unfinished game with text. Watch, and ask nothing until the end. Keep every tester's file from `Saves`, because it contains their whole File.

| What you see | What to do |
| --- | --- |
| They go silent, turn back, or argue with the question | Go on |
| It works only on people who forgot the children | Rewrite the other three questions |
| Nearly everyone writes about everyone | Make the charges more tempting: change the points in `Charges`, or the evidence. Test again |
| Nearly everyone writes only for the charges | The children's scenes are too thin. Rewrite them |
| "You never told me" | Lidin did not explain the File clearly. Rewrite that scene |
| They skim the File's sentences | The three framings sound too similar |

**Gate.** Do not open stage 4 until the question lands. Everything after this is expensive to change.

---

## Stage 4. Walkable prototype

Everything here is grey boxes, plain figures and a system font. No final art.

### Step 11. The shell

**From:** A6 (startup), A7, D9. **Make:** `Game.unity`, `App.cs`, `GameData.cs`, `Settings.cs`

1. `Game.unity` with `App`, a camera and one UI Toolkit document per layer: world marks, dialogue, full screens, menu.
2. `GameData` links `Main.ink`, the JSON files and the CSV tables. `App` loads them and creates the `Session`.
3. Use `TextTable` from step 8 for Russian and English. Changing the language raises an event, and everything on screen asks for its text again.
4. A hidden developer panel: day, phase, place, flags, trust, record, jump to any day. It is the only place where hidden numbers may be shown.

**Done when** pressing Play shows "person.anastasia" in either language, and broken content shows a readable error instead of starting.

### Step 12. Walking in one room

**From:** A6 (the world). **Make:** `PlaceView.cs`, `WalkLine.cs`, `Walker.cs`, `PlayerControl.cs`, `FollowCamera.cs`, scene `Places/upper_floor.unity`

1. Draw the upper floor as grey boxes: stairs, corridor, dining table, two bedrooms, commandant's door.
2. `WalkLine`: a list of points with a handle for each in the Scene view. Lines can be joined, which gives stairs.
3. `Walker`: finds the way along joined lines and moves at a steady speed. Slow down and turn in two or three frames, so that it does not slide.
4. Controls: click to walk, double click to walk fast, A and D or a stick to walk directly. Clicking again changes the target at once.
5. Camera: follows with a small delay, stops at the edges of the place.

**Done when** walking through the empty corridor feels pleasant for a minute. Try it with a mouse and with a gamepad. Every later hour of the game depends on this feeling.

### Step 13. Spots, people and the mark

**From:** A6, A9, D4. **Make:** `SpotMarker.cs`, `Actor.cs`, `CastSpawner.cs`, `Screens/Prompt`

1. `SpotMarker` holds the ID, where to stand, which way to face and where the mark floats.
2. `Prompt` shows the mark when Alexei is near or the mouse is over it. It shows a watch if the activity is main.
3. One key or button shows all marks in the place.
4. Clicking a spot walks there first, then uses it. Moving away cancels it.
5. A main activity needs press and hold. Build `HoldButton` now, in `Screens/Common`, with the "press twice" option.
6. `CastSpawner` places everyone from `Next.Cast`. A person with nothing to say has no mark, but stands there and is visible.

**Done when** Alexei can walk to grey Anastasia and the game prints `children.cards`.

### Step 14. Doors and the main loop

**From:** A6 (main loop), D6 (`GetNext`). **Make:** `GameLoop.cs`, `PlaceLoader.cs`, `DayCard`, seven more place scenes, the **Export Spots** tool

1. `GameLoop` asks `GetNext` and does one of five things. No other code may decide what comes next.
2. `PlaceLoader` loads a place over `Game.unity`, with a short fade. Load the neighbours in advance, so that doors open without a pause.
3. Grey scenes for `guardroom`, `yard`, `street`, `home`, `agafya_room`, `leib_shop` and `interrogation`.
4. Export Spots writes `spots.json`. Switch on C20.
5. A Unity test loads each place and walks from every spot to every other.
6. The day card between days, with both calendars.

**Done when** you can walk from the guardroom through the yard to the street and into Leib's shop, the gate is shut during the shift, and a main activity moves the day on. Dialogue can still be a printed line.

### Step 15. Dialogue

**From:** A6 (one choice), A9, D8 (tags). **Make:** `DialogueView.cs`, `LineLabel.cs`, `Dialogue.uxml`, `Dialogue.uss`

This is the work you have already begun.

1. Take lines from `ActivityPlayer`, not from Ink directly.
2. Put the speech bubble over the speaker's `Actor`. Narration goes to the bottom.
3. Choices are a list at the bottom, for mouse, keys and gamepad. `#hold` choices use `HoldButton`.
4. Tags: `#pose:` changes the figure, `#go:` walks it, `#sfx:` plays a sound.
5. `LineLabel` handles marked words and opens the note beside the text.
6. The camera moves closer when a talk begins, and back when it ends. The talk happens in the place, not on another screen.
7. Keep the last lines, so the player can scroll back within the scene.

**Done when** both days can be played from start to end, except for writing in the File, and the language can be changed in the middle of a sentence.

### Step 16. The File

**From:** A9, D6, D7, and section 2 of the GDD. **Make:** `Screens/CaseFile`, `Screens/Common/PageElement`

Give this step the most care in the whole plan.

1. The page: date, three lines, an empty margin.
2. Beside it, today's observations as short reminders, in the order they happened. **All look the same.** No icons for charges or children.
3. Choosing one shows three finished sentences with no labels. The player can read them all and go back.
4. Hold to write. The sentence appears as handwriting, word by word. It is now permanent.
5. The first page with the charges: bare, faint or dark ink, from `Charges.Strength`. When a charge changes, its ink darkens while the player watches.
6. Turning to earlier pages. Hold to tear one out, with a sound and a ragged stub.
7. Closing the book early is always allowed, with no warning and no "are you sure".

**Done when** five people have used it and nobody asked what the screen is for. Nothing on it may hint at what was left out (R7).

### Step 17. Saving

**From:** D11. **Make:** `SaveStore.cs`, slot selection

1. Write in the background, one file at a time, with a temporary file and a `.bak`.
2. Save at every moment in the D11 table. `GameLoop`, `DialogueView` and `CaseFile` each have exactly one line that asks for it.
3. Loading: create the `Session` from the state. If an activity was running, call `Begin` with the choices and show the returned lines.
4. Test by force: close the game in the middle of a talk, while walking, while writing, and while the file is being saved.

**Done when** none of those loses more than the current line, and no choice can be undone by quitting.

### Step 18. Hands-on activities

**From:** D8 (`#play:`), A9. **Make:** `Screens/Hands`, one class per activity

1. One shared frame: it opens over the place, the line waits, it closes by itself.
2. For the prototype: **sawing** (a steady back-and-forth rhythm with Nicholas at the other end) and **cards** (a short hand played against Anastasia).
3. No points, no failure, always possible to skip. If the result of a game matters to the story, it must be an Ink choice instead, because the state never hears about the activity.

**Done when** both work with a mouse, keyboard and gamepad, and loading a save in the middle of one simply starts it again.

### Step 19. Journal and the record of 1919

**From:** D6 (journal), D7, A9. **Make:** `Screens/Journal`, `Screens/Record`

1. Journal tabs: people met, words, map. The map shows open places, and clicking one walks there by sending the `Enter` commands on the way.
2. Record: the surviving pages on a table, using `PageElement`. Originals, Lidin's copies with his remarks, and torn stubs.
3. `#show:reading` turns to the entries from `Reading`. Where `Child` is null, it turns to an empty line and stays there.
4. `#show:pages` lets the player turn back freely, for as long as they like.
5. `#show:log` shows the log lines, which are the decisions `first_log` and `last_log`.

**Done when** the interrogation plays correctly with an empty File, a torn File and a full one.

### Step 20. Play the grey prototype

Five new testers per language. Besides the table in step 10, watch for these:

| What you see | What to do |
| --- | --- |
| They go straight to the watch marks and look at nothing else | Put better small scenes near the paths they already walk |
| They feel they must click everything | Fewer free activities, each one shorter |
| They get lost or walk back and forth | Smaller places, or move the spots closer together |
| They are surprised that time moved on | The watch mark is not clear enough |
| They pause before writing an entry | It works |

**Gate.** The prototype now answers both big questions: the idea works, and exploring it is a pleasure. If one is missing, stay here.

---

## Stage 5. One finished day

Make `children` (Day 3) look and sound final. It shows what the whole game will look like and how the art is made.

### Step 21. Figures and places

**From:** A2, A4 (names), A9

1. Make **one** figure both ways: as a cut-out with 2D Animation, and as a few hand-drawn frames. Put both in the corridor and choose. Cut-outs suit the lubok style and reuse poses. Drawn frames look richer and need every pose drawn.
2. Set the sizes: figure height, line thickness, camera distance, picture resolution. Write them into `architecture.md`.
3. Paint the Day 3 places in separate layers: far, middle, walking level, front. Keep doors and furniture separate, so that a place can change from day to day.
4. Draw the Day 3 cast. Each needs standing, walking, turning, two or three talking poses, and one pose that belongs only to them.

**Done when** someone can add a new person by making one prefab named after the ID, without touching code.

### Step 22. Type, spelling and the three styles

**From:** A7, A9, D4 (`VoiceStyle`)

1. Choose a typeface for each voice in `people.json`: `Plain`, `Official` and `Handwriting`, and a `Court` voice for the family, Botkin and the servants if you take that decision (GDD section 11). The old spelling used to mark the old world; now type alone must. Run C16 on each font before buying or committing to it.
2. Both languages get the same typefaces where they have the letters, and matching ones where they do not.
3. Build the three USS themes: icon, lubok, poster. Mix them by day.
4. Options: text size, a plain font, "press twice".

**Done when** a reader can tell who is speaking from the letters alone, in both languages.

### Step 23. Sound

1. Walking on wood, earth and stone. Doors. The pen. The tearing of a page.
2. One background sound per place. The street is heard only dimly through the painted windows.
3. Music for the family, the town and the File. Silence should be common.

**Gate.** Day 3 plays from the morning to the closed File, with nothing grey in it. Show it to strangers.

---

## Stage 6. Full story as text

Write and play everything in the terminal first. Day 3 tells you how long scenes should be.

### Step 24. The skeleton

**Done** by the writer, inside `campaign.prototype.json`. Rename it to `campaign.full.json` when stage 4 needs a short campaign again.

**From:** D4. **Make:** `campaign.full.json`, all places, people and activities, with one-line placeholder scenes

`check` runs on the whole game from now on. C7, C8, C13 and C23 show at once where a day offers too little, a person cannot be written about, or a charge cannot be proved.

### Step 25. Write the days

**Done.** The writer followed this table. Differences: Day 2 gained a meal (Senka's letter, or Fyodor on the Lena); Senka is arrested on Day 6, so Matvei takes his post on Day 7; Lidin's first Monday is on Day 3.

The table is a proposal for the content. Names in `code` are observations. Every evening needs at least two observations that come from scenes nobody can miss, so that a hurried player still has more than three (C7).

| Day | Parts and places | Main activities | Observations | Special |
| --- | --- | --- | --- | --- |
| 1 `arrival` | Scene: the door. Shift: house, yard. Free hour: street, home. Meal | Luggage with Demidova, or the gate with Avdeev. His mother, or the crowd at the fence. Senka, or Matvei | None. There is no File yet | Teaches walking, time and meals. Ends with the **first log line** |
| 2 `whitewash` | As in the prototype, plus a meal | Adds: the factory men, or Senka | Adds `lena` | Who taught him to write |
| 3 `children` | As in the prototype | | `suitcases`, `carried`, `kitchen`, `card_lesson`, `nicholas_war`, `leib_pogrom`, `brother`, `matvei_fired`, `chain` | Lidin does *not* copy yet. In the full game he copies only on Day 5 |
| 4 `name` | Scene: nuns at the gate. Shift: house, yard. Scene: alone with Nicholas. Free hour: street, convent gate, home. Meal | Anastasia's birthday, or Demidova's laundry. Sister Varvara, or the factory widow | `milk`, `birthday`, `olga_book`, `laundry`, `sorrow`, `lena_widow`, `basket` | **Major decision: the name** |
| 5 `letters` | Scene: the translation, in Lidin's office. Shift: house. Free hour: street, Agafya, home. Scene: the night vigil, seen from the fence | Dr. Botkin, or Trupp and the lamps. Agafya, or the market | `translation`, `open_window`, `reply`, `maria_19`, `botkin_stays`, `trupp_lamp`, `pension`, `pamphlet` | The two dates that do not match. **Major decision: the letters.** Lidin copies |
| 6 `yurovsky` | Scene: the new commandant. Shift: fence. Free hour: street, Leib, home. Meal: Popov house | The gap by the yard, or the gap by the kitchen. Leib, or Senka's family. Matvei, or the factory men | `inventory`, `watch_boy`, `tatiana_fence`, `cook_smoke`, `leib_brother`, `senka_taken`, `matvei_order`, `lena_song` | First day outside. The upper floor is closed for good |
| 7 `service` | Shift: fence. Scene: the prayer. Free hour: street, convent gate, home. Scene: Lidin's office | The yard wall, or the kitchen gap. Sister Varvara, or his mother | `prayer`, `grille`, `laughter`, `botkin_letter`, `demidova_call`, `varvara_boy`, `mother_asks` | **The indictment**, read aloud. No trial. The last page |
| 8 `watch` | Explore: Popov house, street, home. Scene: the File. Scene: the watch | The kitchen boy, or his mother | None | **Major decision: the File.** Revolvers are collected. No music. **The last log line** |
| 9 `interrogation` | Scene | | None | Reading, question, the log, **testimony** |
| 10 `demolition` | Explore: the street in 1977 | The girl | None | The last sentence depends on what he admitted |

That is 48 observations in six evenings: 9, 9, 7, 8, 8 and 7 from Day 2 to Day 7.

**Charges and their evidence**

| Charge | Observations |
| --- | --- |
| `january` | `portrait`, `matvei_fired`, `sorrow`, `matvei_order` |
| `war` | `wood`, `three_sons`, `nicholas_war`, `brother`, `pension` |
| `lena` | `lena`, `lena_widow`, `lena_song` |
| `pogroms` | `leib_pogrom`, `pamphlet`, `leib_brother` |
| `escape` (forged) | `translation`, `open_window`, `reply` |

**Who can be written about, and when**

| Person | Evenings | Person | Evenings |
| --- | --- | --- | --- |
| Olga | 3, 4 | Botkin | 2, 5, 7 |
| Tatiana | 3, 6 | Demidova | 2, 4, 7 |
| Maria | 2, 5, 7 | Kharitonov | 3, 6 |
| Anastasia | 3, 4, 7 | Trupp | 3, 5 |
| The boy | 3, 4, 6, 7 | | |

Write the days in this order: **2 and 3** (extend the prototype), **4, 5, 7, 8** (they hold the major decisions), **1** (easier once you know what it must teach), **6**, then **10**. Play each in `play` before starting the next.

### Step 26. The interrogation and the endings

**Done,** with the 1977 sentences following from the testimony. Two points from the GDD's list remain open: whether the Monster ending shows Leib's arrest clearly enough, and whether his mother learns the truth in every branch.

1. Extend the prototype's scene. Parts, in order: how the File came here (its four fates), the reading, the question, the log, the offer of a simple story, the testimony.
2. For each testimony, write what contradicts it, using `wrote()`, `names()`, `charge()` and `decision()`.
3. Write the four endings, then the 1977 sentences.
4. Make a table of File fate × question × testimony: 4 × 4 × 4 = 64 combinations. Write differences in single lines, not in separate scenes, and let the random players visit all 64.

**Done when** every combination plays and none contradicts what the player did.

### Step 27. Both languages to the end

Russian is the source. About 1,080 lines need English: 1,002 have none, and 77 have an English draft made before the writer rewrote the Russian. Translate scene by scene with the `note` column, then play each day with `play --lang en`. `text` must list no missing lines. Two people read each File entry together, one per language, and confirm that they state the same fact with the same framing.

### Step 28. Outside readers

A historian reads the full script. A specialist reads every line about the pogroms, Yurovsky and the "simple story". Both work from the list in section 8 of the GDD. Fix, run `check`, and read the changed scenes again.

**Gate.** The script is locked except for small fixes.

---

## Stage 7. Full production

### Step 29. Build the remaining places in grey

| Place | From | Needs something new |
| --- | --- | --- |
| `fence` | Day 5 | **Gaps**: a hands-on activity that shows the yard through a narrow crack. Listening: sounds with short captions |
| `popov_house` | Day 6 | No. Reuses the guardroom's parts |
| `convent_gate` | Day 4 | No |
| `lidin_office` | Day 5 | Papers that can be read full screen, for the two dates |
| `street_1977` | Day 10 | Alexei's old figure, with a slow walk |

Play the whole game in grey before painting anything.

### Step 30. Special scenes

| Scene | Built from | New work |
| --- | --- | --- |
| The indictment (Day 7) | `Charges.Quoted`, `PageElement` | `#show:indictment`: the headings that stand, with the player's own sentences under them |
| The watch (Day 8) | `fence`, the log | Darkness, the truck, time passing without choices. Make it in sound first |
| The log (Days 1 and 8) | `decide("first_log", …)`, `decide("last_log", …)` | One line written by hand, like an entry |
| The vigil (Day 5) | `fence` | One lit window |
| 1977 | `street_1977` | The house disappearing while he talks |

### Step 31. Art, sound and hands-on work for every day

Finish days completely, one at a time, in story order. For each day:

1. Paint its new places and changes to old ones.
2. Draw its new people and poses.
3. Add its hands-on activity: 1 carrying a trunk, 2 sugar and sawing, 3 cards, 4 folding linen, 5 comparing two papers, 6 the gap in the fence, 7 turning the indictment, 8 the log.
4. Add sound and music.
5. Play the day three times: hurried, curious, and only with a gamepad.

**Gate.** The game plays from the first door to 1977 with nothing grey in it.

---

## Stage 8. Release

### Step 32. Testing

| Test | How |
| --- | --- |
| Rules, order, saves, all questions and charges | `check`, at release level |
| Every screen with the longest line of each language | The Unity test from A8 |
| Saves from every earlier public build | Keep one save per day from each build and load them all |
| Mouse only, keyboard only, gamepad only | One full playthrough each |
| Largest text, plain font, "press twice" | One full playthrough with all of them on |
| People who know the history, and people who do not | Watch them, as in step 10 |

### Step 33. Menu, options and opening notes

Title, three slots, options, credits. An opening note says what is invented, that the family dies in every version, and what the game will not show. Sources are listed in the menu.

### Step 34. Build and ship

1. Every line approved in both languages (C15).
2. Freeze the IDs: save the list that C17 compares against.
3. Build for Windows. If you use IL2CPP, add `link.xml` for `Game.Core` and test loading a save in that build.
4. Play the final build once in each language, from an empty machine.
5. After release, fix lines freely. Saves survive it (D11). Never rename an ID.

---

## Where each part of the documents is built

| Document section | Step |
| --- | --- |
| D3–D5 IDs, content, state | 3, 6 |
| D6 Commands, `GetNext`, session, journal | 4, 5 |
| D7 Surviving record | 5, 19, 30 |
| D8 Ink contract | 7, 15 |
| D9 Text | 8, 11, 27 |
| D10 Playing a scene | 7, 15 |
| D11 Saves | 7, 17 |
| D12 Checks | C1, C9, C10, C18, C19: 6. C2–C6, C21, C22: 7. C7, C8, C11–C15, C23: 8. C20: 14. C16: 22. C17: 34 |
| A4–A5 Folders, assemblies | 1, 2 |
| A6 Main loop, world, saving | 11–14, 17 |
| A7 Text | 11, 22 |
| A8 Check tool | 2, 8 |
| A9 Screens | 13 Prompt, 14 Day card, 15 Dialogue, 16 File, 18 Hands, 19 Journal and Record, 33 Menu |

## Start here

1. Step 1, then step 2.
2. Pause the Unity dialogue screen. It comes back as step 15, when the code that feeds it exists.
3. Begin step 3 by copying the four files from `data-model.md`.
