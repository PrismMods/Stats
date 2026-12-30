<div align="center">

  English | [한국어](README_kr.md)

  # Stats

  Play statistics for **A Dance of Fire and Ice** (3.4), on animated full-screen pages.

  [![Latest Release](https://img.shields.io/github/v/release/PrismMods/Stats?include_prereleases&sort=date&label=release&logo=github&style=flat-square)](https://github.com/PrismMods/Stats/releases)
  [![Downloads](https://img.shields.io/github/downloads/PrismMods/Stats/total?style=flat-square&logo=github&label=downloads)](https://github.com/PrismMods/Stats/releases)

  <img src="readme/keypresses.png" width="49%" alt="Keypresses page: the total and a keyboard shaded by count">
  <img src="readme/judgements.png" width="49%" alt="Judgements page: the average X-Accuracy and the count of each judgement">
  <img src="readme/clears.png" width="49%" alt="Clears page: clears and pure perfects">
  <img src="readme/when-you-play.png" width="49%" alt="When you play page: a calendar of the days played and the time played by hour">
  <img src="readme/over-time.png" width="49%" alt="Over time page: graphs of the time played and the average X-Accuracy">
  <img src="readme/extras.png" width="49%" alt="Extras page: runs, levels played, longest perfect combo and more">
</div>
<br>

Stats records what you play in A Dance of Fire and Ice (ADOFAI) and shows it as numbers, graphs and lists. Recording starts when you install the mod, so earlier play is not included.

It needs ADOFAI 3.4, does not work on 3.3 or earlier, and is tested on 3.4.0 on macOS only. **Windows and Linux are untested.** The mod is in English and Korean.

## Install

Two downloads are available; install only one of them.

| Mod loader | File |
|---|---|
| Unity Mod Manager (0.32.4 or later) or Celestine | `Stats-<version>.zip` |
| MelonLoader | `ML-Stats-<version>.zip` |

A mod loader is a program that starts mods together with the game. On macOS and Linux, [Celestine Client](https://github.com/PrismMods/CelestineClient/releases/latest) installs one for you.

### Unity Mod Manager or Celestine

1. Close the game.
2. Download `Stats-<version>.zip` from the [releases page](https://github.com/PrismMods/Stats/releases).
3. In Steam, right-click **A Dance of Fire and Ice** and choose **Manage** > **Browse local files**. The game folder opens.
4. Open the zip. It contains one folder, named `Stats`.
5. Drag the `Stats` folder into the `Mods` folder in the game folder (`UMMMods` under MelonLoader's UMMBridge).
6. Start the game and press **Alt+S** (**Option+S** on a Mac). Stats opens.

### MelonLoader

1. Start the game once with MelonLoader installed, then close it. MelonLoader creates a folder named `Mods` in the game folder.
2. Download `ML-Stats-<version>.zip` from the [releases page](https://github.com/PrismMods/Stats/releases).
3. In Steam, right-click **A Dance of Fire and Ice** and choose **Manage** > **Browse local files**. The game folder opens.
4. Open the zip, then open the `Mods` folder inside it. It contains a file named `Stats.dll` and a folder named `StatsFiles`.
5. Drag `Stats.dll` and `StatsFiles` into the `Mods` folder in the game folder. Do not drag the `Mods` folder itself out of the zip, because macOS would replace your existing folder and delete every mod in it.
6. Start the game and press **Alt+S** (**Option+S** on a Mac). Stats opens.

## Controls

Stats opens in a menu, in the level editor and while a level is paused. It does not open during play or while you type in a text field.

| Action | Control |
|---|---|
| Open or close Stats | **Alt+S** (**Option+S** on a Mac), or **Open Stats** on the mod's page in Unity Mod Manager or Celestine |
| Change the page | Mouse wheel, or the up and down arrow keys |
| Show the details of a number: a graph over time, and lists by level, key, pitch and more | Click the number |
| Leave the details, or close Stats | **Esc** |
| Choose the period | **All time**, **Year**, **Month** or **Week** at the top, and the arrows beside them |
| Save this page or all pages as pictures, and open their folder | **Share** |

The first page shows your Steam name, and so does a picture of it.

## Pages

| Page | Content |
|---|---|
| **STATS** | Time played in levels |
| **Keypresses** | Total, favorite key, average keys per second (KPS), and a keyboard: click a key for its count |
| **Judgements** | Average XAcc (X-Accuracy), and the count and share of each judgement, for **Real attempts** (default) or **Clears only** |
| **Deaths in real attempts** | Total, closest call and deadliest level |
| **Clears** | Clears, pure perfects, no-miss clears, levels attempted, share of them cleared, and most cleared level. The details list every clear with its date, X-Accuracy and judgements. |
| **Favorite level** | The level with the most time, with its real attempts, clears and best run |
| **Over time** | Graphs of the time played and the average XAcc |
| **When you play** | A calendar of the days played, and the time played by hour of the day |
| **Extras** | Runs, levels played, longest perfect combo, longest session, most days in a row, and favorite hour |
| **Practice**, **Speed trials** | The runs of these two groups (see [Counting Rules](#counting-rules)) |
| **Level editor** | Editing time, levels edited, and tiles, events and decorations placed |
| **Playtime by instance** | The playtime that Celestine Client recorded for each game instance. The page appears only with that record, under **All time**. |
| **Settings** | The [settings](#settings) and credits |

The perfect judgements are separated as in the game's **XPerfect Judgment Text** setting.

## Counting Rules

Every run in an official or custom level belongs to one group. A test play in the level editor is a run too.

| Group | Runs |
|---|---|
| Main numbers | At 100% pitch, from the beginning of the level |
| **Practice** | Below 100% pitch from the beginning, or at any pitch from partway through the level or in the game's practice mode |
| **Speed trials** | Above 100% pitch, from the beginning of the level |

Pitch is the speed that you choose in the game, not the pitch that a level sets for itself.

The pages before **Practice** show the main numbers, with these exceptions, which include all three groups: the time on the first page, **Keypresses**, the time played on **Over time**, **When you play**, and the longest session, most days in a row and favorite hour on **Extras**.

**Not counted:**

- A run with autoplay on at any moment, including its time and keypresses.
- A run from the beginning that does not get past 10% of the level (changeable in the [settings](#settings)).
- Tiles that the level plays by itself.
- With no-fail, everything after your first miss except time and keypresses. Such a run is not a clear.

**Real attempts.** A real attempt is a run from the beginning on the **Strict** difficulty that gets past 10% of the level with more than 95% X-Accuracy (both changeable). Every clear also counts as a real attempt. In the main numbers, judgements, deaths and average XAcc come from real attempts only. **Practice** and **Speed trials** use every counted run.

**Strict only.** Clears, no-miss clears and pure perfects also need **Strict**. If you play only on Normal or Lenient, they stay at zero, and the main numbers have no judgements, deaths or average XAcc.

**Average XAcc.** The miss that ends a run counts as a death, not as a judgement. The average can therefore be higher than the X-Accuracy in the game.

**Practice sections.** No-miss and pure perfect sections count only at 100% pitch on **Strict**. A section lasts to its end, or to a death after at least 10 judgements. The misses that caused the death do not count.

On the **Practice** page, drag the ends of the slider to limit the pitches, or click one pitch to see it alone. The most used difficulty is under each pitch.

## Settings

The settings are on the last page.

| Setting | Purpose | Range | Default |
|---|---|---|---|
| **Counted run: progress** | How far a run from the beginning must get to be recorded. A real attempt needs it too. | 0 to 95% | 10% |
| **Real attempt: X-Accuracy** | The X-Accuracy that a real attempt must exceed | 50 to 99.9% | 95% |
| **Language** | Language of the mod | **Same as the game**, **English**, **한국어** | **Same as the game** |
| **Shortcut** | Key that opens and closes Stats: with Ctrl, Alt or Cmd, or a function key alone | | **Alt+S** |
| **Reload Stats** | Loads the mod again while the game runs. Not available with MelonLoader. | | |

Click a percentage to type a value. The two percentages apply to new runs only.

## Data and Privacy

Your record stays on your computer. Stats does not upload it.

**Network use.** Each time the game starts, Stats asks GitHub for the list of its releases, and downloads a newer version if there is one. The request contains nothing about your play. GitHub receives your IP address, as with any download. You cannot turn this check off.

**Storage.** Everything is in the `PrismStats` folder in the game folder:

| Name | Content |
|---|---|
| `stats.json`, `days` | The record, in total and by day: time, runs, judgements, clears, the number of presses of each key, the levels played, and the work in the level editor |
| `settings.json` | The settings |
| `frames` | One picture of each level, taken from the game's screen while you play, with what other mods draw on it. The camera picture of CamDisplay, also in Quartz, is left out: it disappears from the screen for one frame while the picture is taken. It is the background of **Favorite level**. |
| `pictures` | The pictures saved with **Share** |
| `before reset <date>` | The record from before a reset |

- Stats counts only the keys that the game takes as hits in a level. It does not record what you type elsewhere.
- The record contains the file paths of your custom levels, which can include your computer's user name. Consider this before you give the folder to someone.
- To move the record to another computer, close the game and copy the `PrismStats` folder.
- **Reset stats**, clicked twice, starts the record from zero for all periods. The settings and all pictures stay.

## Updates

Stats installs a new version automatically and shows a card in the game. The new version takes effect the next time the game starts. Your record and settings stay.

## Uninstall

1. Close the game.
2. In Steam, right-click **A Dance of Fire and Ice** and choose **Manage** > **Browse local files**. The game folder opens.
3. Open the `Mods` folder and delete the `Stats` folder. With MelonLoader, delete `Stats.dll` and `StatsFiles` instead.

Your record stays in `PrismStats`, and Stats uses it again if you reinstall the mod. To delete the record too, delete the `PrismStats` folder. This cannot be undone.

## Notes

- **Unofficial.** Stats is not made by or affiliated with 7th Beat Games.
- **Stability.** Mods and mod loaders can crash the game or make it unstable. After the game updates, uninstall your mod loader, then install it again once your mods support the new version.
- **Major AI use.** AI tools wrote much of this project's code and documentation. People direct, review and test the work.

## Build from Source

The build needs the game, the .NET SDK and a [PrismLib](https://github.com/PrismMods/PrismLib) checkout beside this one.

| Command | Purpose |
|---|---|
| `lib/update-prismlib.sh` | Downloads the libraries that Stats is built with. |
| `./test.sh` | Runs the tests that do not need the game. |
| `./deploy.sh [UMM\|ML]` | Builds Stats and installs it into the game. |
| `./release.sh [version]` | Runs the checks and builds both zips. |

## License

GPL-3.0. See [LICENSE](LICENSE).
