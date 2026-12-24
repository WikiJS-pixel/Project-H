# Not Relevant to the Case

**Working title in Russian:** К делу не относится · **Updated:** 22 December 2026
**Companion files:** `data-model.md`, `architecture.md`, `build-plan.md`. The writer's brief («Задание сценаристу») explains the same design for the writer, in Russian.

Yekaterinburg, 1918. You guard the last Tsar, and you are the only guard who can write, so you keep the log of what the prisoners do. Every evening you have room for three lines. A year later someone else reads them back to you.

## 1. Overview

**A man can be guilty, and his killing can still be a crime.**

Alexei Gorin, 20, a lathe hand from the Zlokazov works, joins the guard of the imprisoned Romanovs for 400 roubles a month. His father was shot on Bloody Sunday while carrying the Tsar's portrait. Alexei is the only man in the detachment who can sign his name, so the commissar Lidin gives him the duty log: what the prisoners do, whom they see, what they say. Lidin wants it for the trial Moscow has promised. Alexei wants one thing from that trial: for Nicholas to hear his father's name read out. There will be no trial.

|  |  |
| --- | --- |
| Genre | 2D narrative adventure with free exploration. No combat |
| Length | 4 to 5 hours, replayable |
| Platform | PC first |
| Languages | Russian is the source text. English is translated from it |
| Gameplay reference | *Pentiment*: walking through drawn places, talking, shared meals, limited time, judgment without certainty |
| Player | Likes story, moral pressure and history. Does not need to know the history |

### Pillars

1. **You keep the record.** The main action is choosing what goes on the page and how it is phrased.
2. **Every omission is the player's own.** The game offers more than fits, shows honestly what the log is for, and never comments on what was left out.
3. **History does not bend.** Nobody can be saved. The player decides what Alexei knew, wrote and admitted.
4. **Nobody is a symbol.** This covers the Tsar, the guards and the servants.

### The title

Lidin reads the log on Mondays. Over an entry about one of the daughters he says "Not relevant to the case." It is an ordinary remark in the second act and an accusation in the third. The phrase works equally well in both languages.

## 2. The log

This is the heart of the game. Everything else exists to fill it or to read it. In the code and the data model it is still called the File.

### Why Alexei keeps it

Alexei is not an investigator and collects no evidence. He is a guard who can write. On Day 1 the commandant Avdeev has him put one line in the duty book, because nobody else can. On Day 2 Lidin brings an account book from the engineer Ipatiev's study, its old accounts torn out, and makes it the Soviet's log of the prisoners: one page a day, a date at the top and three ruled lines.

Everyone knows the guard from the Ipatiev house "writes about the Tsar". That is why people talk to him. A widow wants her sons in the book. His mother wants his father's name in it. A guard who steals sugar wants to stay out of it. The prisoners know they are watched: Maria asks him to write that she asked about his family, and Nicholas behaves as if there were no book at all.

### An evening

On six evenings Alexei opens the log. He has seen or heard five to ten things that day, depending on how much the player explored. The page holds **three**. For each line the player picks an observation, then one of three finished sentences. The sentences carry no labels.

| What it does (never shown to the player) | Anastasia teaches Alexei cards |
| --- | --- |
| Accuses | "N. Romanov's daughter entertains the guard with cards. Discipline is slipping." |
| Records | "20:00. Dining room. A. Romanova taught the sentry a card game." |
| Explains | "She is bored and frightened. She invites anyone who does not turn away." |

- A line is written with press and hold. It cannot be edited.
- An earlier page can be torn out. The stub stays visible.
- What is not written that evening is lost.
- The player may close the log early. The empty lines stay empty.

The three sentences must differ in voice alone: an accusation sounds like the new newspapers, a record like a guard's log with times and places, an explanation like Alexei himself.

### What the log is for

Inside the cover Lidin has pencilled five headings. They are what a court will ask about. "Anything you see or hear about these, in the house or in town, write it down."

| Heading | Evidence comes from |
| --- | --- |
| The shooting of 9 January 1905 | Alexei's mother, old Matvei, Nicholas himself |
| The war | Agafya the widow, his brother's last letter, Nicholas |
| The Lena goldfields shooting, 1912 | Fyodor and the men from Sysert, Evdokia the widow |
| The pogroms | Leib the tailor, an old Black Hundreds leaflet |
| Conspiracy to escape (appears on Day 5) | Letters that the Cheka wrote itself |

A heading starts in faint ink and turns dark when there is enough under it. An accusation counts double, a record counts once, and an explanation counts for nothing. A heading stands at three. The player sees only the ink, not the arithmetic.

**Lidin's Mondays teach the rules.** He reads the log standing, in his coat, and remarks on what he finds: "Him. Good. That is what Moscow will read." "Your father. Keep him in. A court likes names." "The maid. The doctor. Nobody is going to try the maid, Gorin." The remarks depend on what the player wrote. Nobody explains the rules otherwise.

**This is why the player leaves people out.** The log has room for 18 lines. Making all five headings stand takes 10 lines from a player who accuses, or 15 from one who sticks to records, and on some evenings the facts are not there. The father's heading needs lines too. Every line about a girl with a deck of cards is a line not spent on him. Children and servants never count towards a heading, and nobody says so.

### The indictment

On Day 7 Lidin builds the indictment from the headings that stand and reads it to Alexei, heading by heading, in the player's own sentences. Then he lays a telegram on it: there will be no trial. The last page that evening is written for nobody, and it may be the most honest one.

### The first line and the last

On Day 1 Alexei writes one line in Avdeev's duty book: "Arrived, nothing to report" or what he actually saw. Lidin quotes it on Day 2. On the last night Alexei writes the final line in the log itself: what he heard, or only the truck, or "Nothing to report." If the log is burned, that line burns with it.

## 3. The question

In February 1919 an investigator puts whatever survived on the table. He reads aloud from the player's own pages, quotes the last line if it survived, and then asks about whoever is missing.

| The surviving log | What he asks |
| --- | --- |
| No child appears | "And the children? Where are the children in it?" |
| Some children appear | He asks about one who does not, by name |
| All five children appear, but not all four servants | "Eleven people went down those stairs. Four of them were not Romanovs." |
| Everyone appears | "So you wrote about each of them. You saw them. When did you understand?" |

**No player gets a clean pass.** Many players will write about the children out of sympathy, and a single question about children would leave them untouched. They are the ones most likely to have forgotten the maid, the cook and the valet: working people, whom Alexei's revolution was for.

The player can turn back through the pages. The game adds no music, score or comment.

## 4. Story

The script for all ten days exists in Russian and passes every check (December 2026).

| | Day | Date | What happens | What the player decides |
| --- | --- | --- | --- | --- |
| **I. The Headings** | 1. Arrival | Tue 30 April | The factory men sign up to guard; only Alexei signs his name. Nicholas, Alexandra and Maria arrive. Something hard in the maid's pillow | The first line in the duty book |
| | 2. Whitewash | 15 May | The windows are painted over. Lidin hands over the log and asks who taught Alexei to write. His mother shows him the portrait | His teacher |
| | 3. The children | Mon 27 May | Lidin's first Monday reading. The other children have arrived. The sailor Nagorny objects to a theft and is taken away | Cards with Anastasia, or a first real talk with Nicholas |
| | 4. The name | Tue 18 June | Nuns bring milk and eggs. Anastasia turns 17. Alexei is alone with Nicholas | **Says his father's name in anger, in grief, or not at all** |
| **II. The Verdict** | 5. The letters | Wed 26 June | Lidin copies the log and has Alexei fair-copy a misdated translation. The family sits up all night, dressed, waiting for rescuers who do not exist. Maria turns 19 at midnight | **Warns them, reports, or stays silent** |
| | 6. The new commandant | Thu 4 July | Yurovsky replaces Avdeev and arrests Senka for theft. Alexei writes the inventory of the jewels and is sent to the outer fence | Speaks up for Senka, informs on him, or stays silent |
| | 7. The service | Sun 14 July | Through the fence he hears "With the saints give rest". Lidin reads the indictment. There will be no trial | The last page, written for nobody |
| | 8. The watch | Tue 16 July | The revolvers are collected. The kitchen boy is sent away. A truck comes | **The log: hand it in, hide it, burn it, or sign it with his full name. Then the last line** |
| **III. The Witness** | 9. The interrogation | February 1919 | The Whites hold the city. The investigator has the log | **What he testifies** |
| **Epilogue** | 10. The demolition | September 1977 | Alexei is 79. A girl asks what the building was | Answers follow from his testimony |

### Scenes that carry the game

**The door (Day 1).** Alexei expects a tyrant. A tired man in an officer's coat without shoulder boards nods to the sentry as he has nodded to thousands. Alexei has no sentence ready for that.

**The first Monday (Day 3).** Lidin reads the log and, in a few remarks, shows what it is for. This is where the player learns the rules without being told.

**The name (Day 4).** In anger, Nicholas says he gave no such order, then that they were his soldiers. In grief, he takes off his cap and asks what the father was like. He never says the name aloud.

**The dates (Day 5).** The letters are in French, which Alexei cannot read. The Russian translation he copies is dated the day *before* the letter was found. Lidin knows and defends it: without a conspiracy Moscow will give no trial. The player can still write it down, and it is the easiest heading in the log.

**The prayer (Day 7).** The deacon sings "With the saints give rest", which is sung for the dead. Alexei hears it from outside. He cannot know who it is for.

**The watch (Day 8).** Alexei's revolver has been collected. He stands at the fence with the log. There is a truck engine and then other sounds. The killing is never shown, and the player is never offered a way in.

### The log's fate

| Choice | How the investigator gets it | Whom it touches |
| --- | --- | --- |
| Hand it in | From Lidin's desk, left in a hurry | Lidin. His remarks are in it |
| Hide it | From under his mother's mattress, beside the portrait | His mother. She keeps it without asking |
| Burn it | Only the copy Lidin made on Day 5 | Alexei. The last, most honest pages and the last line are gone |
| Sign it with his full name | From Lidin's desk, signed | Alexei. "Rare courage. Or rare stupidity" |

### Endings

The testimony picks the ending. The log decides what the investigator can throw back at him.

| Ending | Testimony | Cost | In 1977 |
| --- | --- | --- | --- |
| The Witness | Everything, including what he wrote and left out | Prison | He names all eleven to the girl, and she repeats them |
| The Monster | The simple villains he is offered | Freedom. He spells the tailor's name for the investigator | "Outsiders did it." He looks at where Leib's shop used to be |
| The Believer | It was necessary | His cause, at the price of his mother | "It was that kind of time." The girl asks about the children |
| The Silent | He saw nothing | He lives with it until 1977 | "A house like any other. A fence" |

## 5. Characters

**Alexei Gorin** wants a public verdict with his father's name in it. He needs to see that a verdict will not bring his father back. He believes that writing something down makes it fair. His father loved the Tsar, so he cannot accuse one without facing the other. He was born beyond the Narva Gate in Petersburg; after 1905 his mother took him and his brother to her family in the Urals.

### In the house (historical)

| Person | In the story |
| --- | --- |
| Nicholas | Polite, devout, evasive. Admits sorrow, never responsibility |
| Alexandra | Ill, proud, distrustful. Rarely speaks to guards |
| Olga | Understands the situation and says little. Reads the same page |
| Tatiana | Runs the household and negotiates |
| Maria | Asks guards about their families and remembers the answers |
| Anastasia | Funny, sharp and bored |
| Alexei, "the boy" | Thirteen and ill. Shares the hero's name |
| Dr. Botkin | Could leave, and stays. Argues with Alexei as an equal |
| Demidova, the maid | Works all day in front of Alexei. He has to decide to notice |
| Kharitonov the cook, Trupp the valet | Always in the picture, never introduced. The investigator will ask |
| Lyonka Sednev | The kitchen boy, sent away hours before |
| Nagorny, the sailor | Carries the boy. Gone by the end of Day 3 |
| Father Ioann (Storozhev) | Says the service on 14 July |

### Guards and officials

| Person | Status | In the story |
| --- | --- | --- |
| Avdeev | Historical | First commandant, former works committee chairman. Coarse, careless |
| Yurovsky | Historical | Second commandant. Correct and orderly, and more frightening |
| Lidin | Fictional | A lawyer who believes in the trial and will not risk himself for it |
| Senka Ryabov | Fictional | Alexei's bunkmate. Steals from the prisoners and feeds his sister's children with it. Arrested on Day 6 |
| Old Matvei | Fictional | Fired into the crowd at the Alexander Garden as a guardsman |
| Fyodor | Fictional | A Sysert man. His brother survived the Lena shooting |
| The investigator | Fictional | Intelligent and thorough. He already has the story he wants |

### The town (fictional)

| Person | What they bring |
| --- | --- |
| Darya, Alexei's mother | The portrait with the hole in it, and his brother's last letter |
| Agafya Lukina | A widow on his mother's landing. Lost three sons in the war |
| Evdokia Surina | A packer from the works. Her husband was killed on the Lena |
| Leib | A tailor. His wife and daughter were killed in 1905, his brother at Kishinev |
| Sister Varvara | Carries milk to the house for the sick boy |
| Nyura | Senka's sister, with three children |
| The girl, the excavator driver | 1977 |

## 6. Playing a day

The player walks Alexei through drawn places seen from the side, talks to whoever is there, and looks at whatever is worth looking at. *Pentiment* is the model.

| In *Pentiment* | Here |
| --- | --- |
| Walk freely through a town and an abbey | Walk through the house, the yard and the town |
| Some activities use up the time, and the rest are gone | One **main activity** ends each part of the day. A watch beside the prompt marks it, and it needs a confirmation |
| Looking and small talk cost nothing | The same. Curious players see more and have more to write |
| Choosing whom to eat with | The evening meal: choosing a table means choosing a confidence |
| Short hands-on activities | Sawing wood with Nicholas, the card game, the inventory, the lamps |
| Background choices open lines | Who taught you to write |
| Persuasion counts what you said before | The same, without showing the count |
| Underlined words open a note | The same, but never inside a choice |
| Journal with people, map and words | The same. It never hints at who is missing from the log |
| Handwriting and type as character | Typefaces by social world, and the log in Alexei's hand |

### The parts of a day

1. **Orders or a scene.** A post, an event.
2. **Shift.** Explore the house and yard. One main activity.
3. **Free hours.** Explore the town. One main visit.
4. **Meal.** The guardroom, later the Popov house. Choose a table.
5. **The log.** Days 2 to 7.

Some days leave a part out or add a scene. Where Alexei may go changes with the story: after 4 July the upper floor is closed, and he knows it only through the fence.

### Walking

- Side view, one walking line per place, with stairs and doors. Click to walk, or use keys or a stick.
- Everything that can be used shows the same small mark when Alexei is near. One key shows all marks in the place. A person who matters to the question looks no different from anyone else.
- The map in the journal shows open places. Clicking an open place takes Alexei there at once. There are no errands.
- **What is seen depends on where the player goes.** Trupp stands in the corridor. The player can pass him every day for a month.

**Dialogue.** Silence is always available and often best.

**Trust.** Kept for the family, the barracks, the town and Lidin. It is never shown or mentioned. It appears as a door left open or a conversation that stops.

**Permanence.** The game saves by itself after every choice. There is no manual save. The five major decisions in section 4 and every log line need press and hold.

**Accessibility.** Text size, a plain font, "press twice" instead of hold, full keyboard and gamepad control, no timed choices. A content note opens the game and says what it will and will not show.

### Places

| Place | Open on | What it is for |
| --- | --- | --- |
| Upper floor | Days 1 to 5 | The family's rooms and corridor |
| Guardroom | Days 1 to 5 | Orders, meals, Senka and Matvei |
| Yard | Days 1 to 5 | Walks, the woodpile, the laundry |
| Outer fence | Days 6 to 8 | Gaps in the boards, sounds, the last watch |
| Popov house | Days 6 to 8 | Guard quarters after the change of command |
| Street | Days 1 to 8 | The crowd, the water pump, the market |
| The Gorin home | Days 1 to 8 | His mother and the portrait |
| Agafya's room | Days 2 and 5 | The widow |
| Leib's shop | Days 3 and 6 | The tailor |
| Convent gate | Days 4 and 7 | Sister Varvara |
| Lidin's office | Days 5 and 7 | The translation, the indictment. Scenes only |
| The investigator's office | Day 9 | The table. Scene only |
| Karl Liebknecht Street, 1977 | Day 10 | The demolition |

## 7. Look, language and sound

**Three Russian traditions compete on screen.** Icon painting is used for the family and memory, lubok prints for the town, and revolutionary posters for the new power. The poster style takes over through frames, colour and type, so backgrounds do not have to be redrawn. 1977 is plain and grey.

**Type is a voice.** The whole game uses modern Russian spelling; the old orthography was dropped in December 2026 so that every reader can follow the text. Who is speaking now shows through typefaces alone, in both languages, as in *Pentiment*. The data gives each person a voice: `Plain`, `Official` (Lidin and Senka at present) or `Handwriting` (Alexei and his log). The two calendars still mark the two worlds: the family counts in the old style, the guardroom calendar in the new.

**Sound.** A solo voice, a worn piano, a distant choir. Once the windows are painted, the outside world is only heard. On the last night there is no music.

## 8. History and ethics

### Facts the story rests on

| Fact | Source |
| --- | --- |
| The outer guard was recruited from Zlokazov and Sysert workers; Avdeev, the first commandant, was a Zlokazov fitter | [1] |
| Moscow preferred a public trial, with Trotsky as prosecutor | [1] |
| Windows whitewashed 15 May. Grille installed 11 July | [1] |
| The other four children arrived 23 May | [2] |
| Nagorny and Ivan Sednev were removed a few days later and shot, after objecting to the seizure of a gold chain | [2], [3] |
| Alexandra's diary mentions the nuns' milk and eggs on 18 June | [4] |
| The rescue letters were in French and written for the Cheka | [1] |
| Nicholas's diary: the night they kept vigil fully dressed. Maria turned 19 (14 June old style) | [5] |
| Yurovsky replaced Avdeev on 4 July and had the jewellery inventoried and sealed | [1] |
| On 14 July the deacon sang a prayer for the dead that is usually read | [6] |
| Leonid Sednev was sent away on 16 July. Eleven people were killed that night | [1] |
| The outer guards were disarmed shortly before the killings | [7] |
| Medvedev, head of the outer guard, was questioned in February 1919 | [8] |
| The case passed to Sokolov on 7 February 1919 | [9] |
| The house was demolished in September 1977 | [1] |

**What is invented:** Alexei and his family, the log and every line in it, the misdated translation, Lidin, the investigator, the townspeople, Fyodor's song about the Lena, and every conversation. The opening note says so. Historical notes for individual lines are kept in the `note` column of `story.csv`.

**What is disputed:** who gave the order. The game shows only what Alexei could know.

### Rules

- The killings and the bodies are never shown.
- No romance between Alexei and the sisters.
- No invented crimes for real people.
- The pogroms, the war and 1905 carry real weight. Sympathy for the family must not erase them.
- The murders are never deserved, and the family's veneration as saints is never mocked.
- **The investigator's "simple story" is antisemitic, and the game must show that.** He asks for "a handful of monsters, with names, preferably not Russian". Yurovsky's origins are mentioned only by Leib, who fears what will be made of them. A specialist in this history reads every such line.
- A historian reviews the full script before release.

### Still to check before release

- The rumour that the Dowager Empress held shares in the Lena goldfields (Evdokia says "they say").
- The sentences after the Kishinev pogrom (Leib).
- The exact day Nagorny was taken away, where the outer guards slept after 4 July, and all portraits.
- The Monster ending only implies that Leib is arrested. Decide whether that is enough.
- His mother learns the truth explicitly only when the log is hidden with her.
- Ask a lawyer about Russian law on religious feelings before releasing there.

## 9. Production

### Scope

| | Full game | Status, December 2026 |
| --- | --- | --- |
| Days | 10 | All written |
| Scenes | 65 | All written; 329 paths play through |
| Evenings with the log | 6 | Written |
| Observations | 48, three sentences each | Written |
| Places | 13 | In the data; none built in Unity |
| People | 31, of whom 30 speak | Written |
| Russian text | About 11,600 words in scenes and 2,100 in the log | Done, not yet reviewed by outside readers |
| English text | The same | About 1,080 lines to translate |
| Voice acting | None | |

### Steps

The detailed plan is in `build-plan.md`.

| Step | Result | Move on when |
| --- | --- | --- |
| 1. Paper test | All ten days as text, in Russian | The question lands with five testers |
| 2. Prototype | Unity, walking through grey places, with the log as a real object | People look around on their own, and hesitate before writing a line |
| 3. Vertical slice | Day 3 with final art, movement and sound | You would show it to a stranger |
| 4. Production | Art and sound for everything, English text | It plays from start to end in both languages |
| 5. Release | Both languages tested, outside readers done | |

### What the paper test must prove

Watch what testers do and ask nothing until the end.

- **It works if** they go quiet, turn back through the pages, or argue with the question.
- **Look separately at testers who did write about the children.** If the question only works on those who forgot, the design has failed for the rest.
- **If nearly everyone writes about everyone,** the headings are not tempting enough. Fix the headings, not the question.
- **If someone says "you never told me",** the log was unclear about its purpose or hid the option. That is a fault in the game.

### What must survive any change

The three lines, the father's heading, Lidin's Mondays, the last line and the question.

## 10. Risks

| Risk | Response |
| --- | --- |
| The ending is fixed, so choices feel empty | Say in the opening note that the family dies. Let the log visibly change the indictment, the reading and the question |
| The question feels like a trick | Every child and servant can be written about. The game never hides the option |
| The game seems to excuse one side | Strong voices on every side, outside readers, and the rules in section 8 |
| Walking becomes slow and empty, which some reviewers said of *Pentiment* | Small places, travel from the map, no errands, and always someone new to see |
| The English reads like a translation | Translate scene by scene with the notes column, and have a native editor read it in play |
| Without the old spelling, the family and the guards read alike | Typefaces must carry the difference. Step 22 is done when a reader can tell who speaks from the letters alone |

## 11. Decisions for you

| Question | My answer |
| --- | --- |
| Final title | **Not Relevant to the Case / К делу не относится.** "The House of Special Purpose" is also a 2009 John Boyne novel about the Romanovs [10] |
| Which language is the source? | Russian. Decided when the writer was hired |
| Does Alexei's mother learn the truth? | Yes, always. The script shows it only in one branch so far |
| Does Nicholas say the father's name? | No |
| Should the family get a voice of its own in type? | Yes, I would add a `Court` voice for the family, Botkin and the servants, so that type marks the old world as the spelling used to |

## 12. What changed

| Earlier | Now | Why |
| --- | --- | --- |
| Alexei prepares evidence for the trial | Alexei keeps the duty log because he is the only guard who can write | A guard collecting evidence from prisoners did not make sense |
| The watch log is a separate book that always survives | The first line goes in Avdeev's duty book; the last line goes in the log and shares its fate | The writer's version, and it gives burning the log a cost |
| Old spelling for the family, Botkin, the servants and the investigator | Modern spelling everywhere; type carries the voices | Decided in December 2026, for readability |
| Russian and English written as equals | Russian is the source | The writer works in Russian |
| One question, about the children | Four, depending on who is missing | Players who wrote about the children would have felt nothing |
| The prototype is Days 2 and 3 | The whole game exists as text | The writer finished all ten days |

## Sources

1. [Murder of the Romanov family](https://en.wikipedia.org/wiki/Murder_of_the_Romanov_family), Wikipedia
2. [Pierre Gilliard, chapter XXII](https://www.alexanderpalace.org/gilliard/XXII.html), memoir of the children's tutor
3. [Nagorny and Sednev](https://tsarnicholas.org/category/sednev-ivan-dmitrievich), tsarnicholas.org (a monarchist site, useful for dates, partisan in tone)
4. [The Novo-Tikhvinsky Convent](https://tsarnicholas.org/category/novo-tikhvinsky-convent), same site, quoting Alexandra's diary
5. [Radzinsky, *The Last Tsar*, chapter 16](https://erenow.org/biographies/thelifeanddeathofnicholasii/16.php), quoting Nicholas's diary
6. [Testimony of Father Storozhev](https://www.theromanovfamily.com/?p=8495)
7. [Pavel Medvedev](https://en.wikipedia.org/wiki/Pavel_Spiridonovich_Medvedev), Wikipedia
8. [*The Last Days of the Romanovs*](https://gutenberg.org/cache/epub/65453/pg65453-images.html), the published depositions, Project Gutenberg
9. [Chapter 26 of the Sokolov report](https://alexanderpalace.org/palace/murder.php)
10. [*The House of Special Purpose*](https://www.goodreads.com/book/show/44790527), John Boyne

Secondary sources are enough for a draft. The diaries and depositions must be checked before the script is final.
