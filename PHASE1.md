# Towers of Babble Companion

Phase 1 investigation · December 15, 2026

## Findings

| Area | Evidence from the local installation | Implication |
| --- | --- | --- |
| Installed build | Steam app 4984400, build 27163748, Unity 6000.3.10f1. The assembly hash differs from the community wiki’s build 26603191. | Use the wiki to identify hypotheses. Verify rules and schemas against the installed build before assigning compatibility. |
| Dictionary | The installed StreamingAssets/units.json is readable JSON and contains 195,492 distinct ASCII spellings. Rows include an explicit kind and a stored letter score. Optional fields cover building stats, specials and modifier deltas. | A versioned local adapter can provide game-dictionary suggestions and stored classifications without running the game or using Word2Vec. |
| Lookup restrictions | The local blacklist intersects 134 rows. Among the remaining rows, 126 are shorter than the wiki’s ordinary three-letter minimum. Filtering on those two conditions leaves 195,232 candidates. | Treat this as a candidate count. An accepted submission also depends on the current run, alternate modes and other runtime rules. |
| Base letter points | For all 195,232 candidates, the sum from the wiki’s base letter point table exactly matches the stored scrabble field. | The imported field can be shown as base letter points for this build. Color effects, quests, level score and other calculated values require separate evidence. |
| Player save | Both idle save copies use parallel keys and values arrays with 21 entries. Neither exposes an obvious rack, tile, hold, wildcard, board or quest field. The values are scalar and none looks like serialized JSON. The assembly contains live rack, staging and quest controller members. | A progression save may support some unlock information. There is currently insufficient evidence to make any save file the automatic rack source. |
| Other local files | session.txt, known_words.txt and class_unlocks.txt exist. An idle metadata watch observed no changes. Steam cloud configuration lists the latter two plus save.json. | File presence and idle behavior do not establish live update frequency. Test each candidate file during visible gameplay before reading any live fields. |
| Semantics | Current managed code loads resources named semantic_vectors, semantic_axes and semantic_pairs. All three names occur in the installed resources.assets file. Old-build research reports 195,492 vectors with 64 signed-byte components. | There is a plausible local import path. Current asset IDs, vector geometry, index ordering, quantization and gameplay calculations remain unverified. |

Raw kinds in the current file are 110,141 towers, 8,508 harvesters, 33,754 quality modifiers and 43,089 action modifiers. Imported properties such as damage, range or modifier deltas should be labeled as stored values until the runtime transforms have been matched. Representative rows included AXE as a harvester, FORT and DOCTOR as towers, and HAPPY as a quality modifier. No personal save values, game resources or extracted vector data were exported.

Local compatibility fingerprints are listed below. A match establishes which files were inspected. Support for a build also requires schema and mechanics checks.

| File | SHA-256 |
| --- | --- |
| Managed/Assembly-CSharp.dll | C54E00D06B532C27B69A2ED382FAEC6C3C17F09DB9FEE4091EE7CC2349965106 |
| StreamingAssets/units.json | 52F478231542FBC3C79BD776C36FD92F10BF08E366EED1B2024310462961CF6B |

## Live rack validation

Live follow-up on build 27163748, December 15, 2026. With wave one still waiting to start, a single authorized Shuffle visibly reordered the ten rack tiles. The five monitored save and progression files showed no metadata change. A directory-wide metadata check after the action also showed no file modified at or after the shuffle. This rules out these files as a current source of rack order for this observed action. Rack composition changes from rerolls or played words were outside this test.

A second live pass watched the entire save directory, the installed game directory and the local Steam folder for app 4984400 recursively for 155 seconds. Two shuffles visibly reordered the rack and one reroll visibly changed its letter composition. The watcher reported zero filesystem notifications, including about 55 seconds after the reroll. A synthetic write separately confirmed that the same watcher detected file changes. The save directory's newest write timestamp remained earlier than the test. This is evidence against using these locations as a live rack provider for shuffle or reroll. It leaves later persistence after a played word, wave transition or exit unresolved. Proceed with manual entry and prototype recognition from the game window, whose rack was visible before and after all three actions.

### Installed code and file audit

Read the Windows build's managed assembly as a PE file on disk, without loading it into the game or inspecting its process. The assembly and word catalog hashes still matched the fingerprints above. Decoded method bodies, traced direct managed calls from the rack actions, and searched the assembly for readers of the rack and staging accessors, filesystem writers, preference setters and pipe callers.

| Path or file | Current-build evidence |
| --- | --- |
| Live rack | GameController.Awake creates the Rack and deals the starting hand. The UI's Shuffle callback reaches Rack.Shuffle through GameController.UIShuffleRack. Shuffle operates on the live tile collection with no reachable file-write calls in the inspected managed path. Reroll replaces the live collection. Its reachable save-related branch comes through sound volume settings and legacy settings import, with no rack serialization observed. |
| Visible rack and colors | UITileRack.Update rebuilds the UI from a signature derived from rack contents, staging positions and letter tiers. UITileRack.Rebuild reads GameController's live rack and staging getters. UITile.Show renders the character and point value and gets the tile color from LetterBuffs. The inspected rack readers were gameplay and UI methods. |
| save.json and backups | SaveFile.Save serializes its separate key/value store and replaces the save via a temporary file and backup. Both local snapshots had 22 key/value pairs in this pass. Their values were strings with no inline JSON detected. The audited starting-hand, shuffle, reroll, staging and word-submission paths did not serialize the rack into this store. |
| known_words.txt and class_unlocks.txt | KnownWords.Add can append a newly discovered word after submission. TowerClassUnlocks.Add records class progression. A write from a successful play can therefore occur without giving the companion the current rack. |
| session.txt and tower_bricks.tsv | LeaderboardClient uses session.txt for its session. TowerFeed uses tower_bricks.tsv as a communal tower-feed cache. Their payloads are unnecessary for the rack feature and must stay outside the acquisition adapter. |
| PlayerPrefs and the pipe library | The observed preference writers handle settings and communal-feed metadata. The only managed caller found for UnityNamedPipe construction was DiscordPresence.Start. No usable rack feed was identified in either route. |
| StreamingAssets | UnitDatabase.Load reads the unit catalog and applies the installed blacklist and baseline stat adjustments. GameController.Submit separately checks current level rules before accepting a word. The catalog remains suitable for dictionary lookup and stored stats independently of rack acquisition. |

This is a static audit of the installed managed code combined with observed actions. It does not prove the behavior of arbitrary native plugins or untested future builds. No game files were changed, no session credentials or personal save values were reported, and no semantic data or hidden runtime state was extracted.

Run the probe from the project root. The optional final argument is the number of seconds to poll save metadata. The probe opens data read-only, prints aggregate dictionary and save schema findings, and records timestamps and file metadata without printing save values. Node is used for this investigation tool only.

```powershell
$game = 'E:\SteamLibrary\steamapps\common\Towers of Babble'
$save = Join-Path $env:USERPROFILE 'AppData\LocalLow\EHG\TowersOfBabble'
node tools/phase1-probe.mjs $game $save 180
```

During an ordinary run, record when the rack appears, change one visible field at a time through normal play, and compare against the UTC timestamps. Include staging and unstaging, reordering or holding tiles if applicable, rerolls, spending letters, wave transitions, menu return and normal exit. Include colors and wildcards when observable. For any file that reliably changes, inspect only candidate fields for the corresponding visible state. Measure median and worst-case lag across several actions. A write triggered by exit or a wave transition cannot represent the live rack between those events. Test whether short reads, file replacement or identical metadata hide intermediate changes before settling on monitoring.

For a file-backed adapter, combine change notifications with a bounded poll to recover missed events. Retry partial or locked reads briefly, validate an allowlisted snapshot, and retain the last valid snapshot with an explicit stale indicator when validation fails. If the save route cannot keep up, prototype Windows Graphics Capture with a user-selected game window. Restrict recognition to the rack region, classify visible glyphs and tile markings, and abstain on ambiguous characters rather than guessing. Start with a manually triggered refresh in the prototype, then measure capped automatic capture across window modes, UI scaling, resolution, tile motion, and occlusion. Keep manual correction available. Avoid shipping game screenshots or sprite templates without verified rights. [Microsoft Windows Graphics Capture documentation](https://learn.microsoft.com/windows/uwp/audio-video-camera/screen-capture)

### Windowed recognition proof of concept

Captured the open game at 1920×1080 fullscreen, at 1913×1080 in a normal window, and after actually resizing that window to 1279×749. These are capture dimensions, including the title bar in windowed mode. The title bar shifted the first rack downward by approximately 30 pixels. The small window also shrank and repositioned the tiles.

| Frame | Correctly read tiles | Notes |
| --- | --- | --- |
| 1913×1080 windowed | 10/10 | Independent frame, same rack as the fullscreen calibration. |
| 1279×749 windowed | 10/10 | Actual game layout after a native resize. |
| 1279×749 after Shuffle | 10/10 | New tile order. The color detector initially missed a highlighted interior tile. Spacing from its neighbors located the missing cell and the glyph matcher read it. |
| 1920×1080 after restoration | 10/10 | Fullscreen again, with the shuffled order still visible. |
| 921×539 downsample | 9/10 | Synthetic reduction of the smaller window capture, with one glyph marked unknown. This does not establish a minimum window size. |

The recognition prototype in tools/rack-vision.mjs accepts decoded RGBA frames and calibrates from a caller's labeled rack. It searches a relative lower window region for the aligned tile row and compares normalized glyph shapes. No screenshots or calibrated game glyphs are bundled. The live test covered seven distinct letters from one rack and one shuffle. It leaves other letters, edge highlights, upgraded tile colors, staging, multiple rack rows, UI themes, DPI settings and occlusion unverified. The code includes synthetic regressions for resizing, duplicate letters, recovering an interior highlight and preserving unknown glyphs. The desktop capture adapter and automatic refresh are still pending.

## Provisional architecture

| Option | Fit |
| --- | --- |
| C# / .NET 10 LTS with WPF | Leading candidate. WPF supplies data binding, accessible native controls, sortable grids, and an always-on-top window. The solver stays in a UI-independent library. Local build tooling needs an SDK. |
| C# / .NET with WinForms | Also viable. An editable rack and sortable grid are straightforward, although custom per-tile visuals and richer data binding favor WPF. |
| Electron or Tauri | Both can build a desktop UI. Electron brings a bundled browser runtime. Tauri adds a web and Rust toolchain. Revisit if cross-platform UI becomes a priority. |

Only .NET 8 runtimes were detected locally, and no .NET SDK was listed. WinForms and WPF still need a short build and capture comparison before the stack is final. [Microsoft desktop guide](https://learn.microsoft.com/dotnet/desktop) · [Microsoft .NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy)

- Place tile models, dictionary indexing, rack search and filter predicates in the core library. Each tile has a stable identity and visible properties. Use letter multiplicities and wildcard deficits to reject impossible candidates, then assign concrete tiles deterministically according to verified rules and the selected ranking. Include allocation tests for duplicate letters with different properties.
- Keep acquisition and game-specific interpretation in the compatibility layer. Give manual, save and capture sources a shared rack snapshot with source, timestamp and current/stale/unavailable state. Keep data validation, lookup restrictions, rule profiles and optional import adapters out of the UI. Match supported file schemas and build provenance, including an explicit unknown-build state.
- Let the desktop layer handle rack editing, filters, ranking, status and settings. Distinguish game-dictionary membership, dictionary-only matches, stored base points and verified calculated points. Keep unsupported values blank with a reason.
- Keep semantic data versioned independently. Confirm the index-to-word mapping and scale before computing relationships. Treat explicit pairs and axes as separate inputs. Match observed game behavior before using numeric similarities for ranked suggestions. Generic dictionaries and semantic data should be independently replaceable.

A local Node experiment used length buckets and sparse letter counts to search the candidate set. Across 50 lookups using three synthetic nine-tile racks, including duplicate letters and blanks, it measured about 2.5 ms median and 6.5 ms at the 95th percentile for candidate matching. Loading and preparing the data took about 0.54 s in that run. This excludes tile assignment, ranking, UI, capture and simultaneous gameplay. Use a simple length-bucket index initially and benchmark the shipped engine before considering a trie or more complex indexing.

## Implementation sequence

1. Finish the live-rack experiment and compare ordinary, colored and wildcard plays against observed player-visible behavior. Verify the current build’s lookup and minimum-length rules, including whether and when the documented blacklist and overrides apply. Keep board state and quest automation pending until their sources are established.
2. Build the core around a synthetic fixture and configurable local import. Test exhaustive search against a simple reference on small fixtures, duplicate and special tile allocation, wildcard deficits, import validation, base score, and filter combinations. Provide generic text word-list support for installations with unavailable game data.
3. Deliver the desktop MVP with manual rack entry, deterministic recommendations, sortable results, basic filters and explicit source status. Integrate a live provider once the timing and recognition checks pass. Measure latency and resource use alongside ordinary gameplay.
4. Add verified quest predicates, effective scoring and building properties. Validate named in-game examples and add regressions when behavior differs. Add semantic search after a sanctioned data source and verified relationship fixtures are available. Keep advanced board, relic and multi-word strategy out of the MVP critical path.
5. Prepare release assets after initial usability and compatibility checks. Include contributor docs, update guidance, automated builds and a license for original code once approved. Obtain publication authorization before creating a public repository.

## Level word restrictions

Read-only inspection of Steam build 27163748 verified the word checks in `GameController.WordRuleFail` and the player-visible descriptions in `LevelMods.Apply`. The companion models the minimum word length and base point total through its existing fields, plus the required letter, first and last letter types, repeated letters, and valuable letter counts through **Level modifiers**. The game treats Y as eligible for both vowel and consonant edge rules. Repeated letters can be separated, and each occurrence contributes separately to valuable letter counts. Tower and mod limits that need the current board or inventory remain gameplay checks.

## Third-party data and open questions

The Steam listing, developer site and sources reviewed yielded no official machine-readable export, companion policy or explicit redistribution grant for the data files. Local readability is separate from permission to redistribute. Keep the loader capable of using permitted copies directly from a user-selected install. Ask the developer about a supported export, terms for local imports, and permission to redistribute dictionary, classification or semantic data. A generic English Speller Database word list is a fallback candidate after checking the licenses and notices for the specific generated edition. Label its matches as dictionary-only. The license for the original companion code remains open.

Word2Vec supplies vector representations, and the supplied developer statement identifies the underlying technique. The public research and local method names leave the game’s exact preprocessing and relationship pipeline unresolved. No vector assets were exported or parsed in this phase. Screen recognition accuracy, exact submission eligibility and effective scoring also remain unverified. [Original Word2Vec paper](https://arxiv.org/abs/1301.3781)

## Sources

- [Official Steam listing](https://store.steampowered.com/app/4984400/Towers_of_Babble/) · [Everybody House Games](https://everybodyhousegames.com/)
- [Installed build listing](https://steamdb.info/patchnotes/27163748/) · [Steam cloud file configuration](https://steamdb.info/app/4984400/ufs/)
- [Community evidence and scope](https://towersofbabble.nozomi.wiki/w/Build_and_Evidence) · [Word mechanics](https://towersofbabble.nozomi.wiki/w/Word_Mechanics) · [Buildings and mods](https://towersofbabble.nozomi.wiki/w/Buildings_and_Mods) · [Quests and scoring](https://towersofbabble.nozomi.wiki/w/Quests_and_Scoring)
- [English Speller Database project and license materials](https://github.com/en-wl/wordlist)
