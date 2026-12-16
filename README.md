# Towers of Babble Companion

Towers of Babble Companion is an unofficial offline word finder for *Towers of Babble*, currently available for **64-bit Windows**. It helps you see which words you can spell with the letters already on your rack.

The companion is designed to leave a role for the game's hint system. Search results show each word's base letter points and whether it makes a **Tower**, **Harvester**, or **Mod**. Use the in-game hint when you want a suggestion for a particular stat or ability.

## Features

- **Read Rack** fills in the letters from the visible, unstaged tiles when you click it. You can correct uncertain letters, skip them with **Ignore dots**, or type the rack yourself.
- **Word search** updates as you type. Filter by starting, ending, or required letters, word length, base points, and word type. Use `?` as a planning wildcard.
- **Contains** matches an exact sequence for plain text. A group of distinct letters such as `[SI]` matches S or I. A group with a repeat such as `[SSU]` requires two S’s and one U anywhere in the word. You can combine the sequence and both groups, as in `US [SSU] [PT]`.
- **Upgrade shortcuts** add manually identified **Silver**, **Gold**, or **Diamond** letters to the bracket group of choices in **Contains**. **Add All Upgrades** combines the tiers.
- **Quest filters** find individual words that fit patterns such as **Double pair**, **Vowel-heavy**, and **Palindrome**.
- **Level modifiers** narrow results to the word rules shown by your current level. Set first and last letter types, repeat rules, valuable letters, and a required letter. Use **Min length** and **Min points** for level minimums.
- **Always on top** keeps the companion above the game so you can check words on the same monitor without Alt+Tab. **Compact mode** shrinks it to a small, draggable bar you can move out of the way while you play. Double-click the bar or select **Restore** to reopen the full window. Both modes remember their own position while the app is open.

## Installation

1. Download [TowersOfBabbleCompanion-Windows-x64.exe](https://github.com/iAMsuperBlast/towers-of-babble-companion/releases/latest/download/TowersOfBabbleCompanion-Windows-x64.exe) and double-click it. It includes the .NET runtime and runs without an installer.
2. Open *Towers of Babble* and click **Read Rack** in the companion. You can also type your letters directly into the rack field.

The companion looks for the dictionary in your Steam libraries. If it can't find it, click **Open game dictionary** and select **units.json** in the game's **TowersOfBabble_Data\StreamingAssets** folder. Keep **blacklist.txt** beside it.

For the [portable ZIP](https://github.com/iAMsuperBlast/towers-of-babble-companion/releases/latest/download/TowersOfBabbleCompanion-Windows-x64.zip), extract the entire archive and open **TowersOfBabble.Desktop.exe** inside the extracted folder.

To report an issue, include the companion version, your Windows version, and the game build if you know it. For **Read Rack** issues, a screenshot of the visible rack and the companion's result helps reproduce the problem.

## Technical notes

The Core project handles catalog validation, word search, and rack recognition. The Steam project reads library metadata using paths supplied by the desktop app. The Windows app uses WPF for the interface and Windows Graphics Capture for **Read Rack**.

The dictionary and blacklist were verified on Steam build **27163748**. A compatible catalog with a different fingerprint loads with an **Unverified catalog** label. Level restrictions, upgraded tiles, bonuses, and special overrides can affect play. See [PHASE1.md](PHASE1.md) for data provenance and [QUESTS.md](QUESTS.md) for the quest filter rules.

### Build and test

Install the .NET 10 SDK for Windows. Double-click **Run-Companion.cmd** to build and launch from source, or run the build and tests from a terminal.

```powershell
dotnet build TowersOfBabble.slnx --configuration Release --disable-build-servers -m:1 -p:UseSharedCompilation=false
dotnet run --no-build --configuration Release --project tests/TowersOfBabble.Tests
```

To verify a local catalog, pass the full path to the game's **units.json** after `--` on the test command. The optional rack recognition experiment has separate tests in `tools/rack-vision.test.mjs`, which you can run with `node --test tools/rack-vision.test.mjs`.

Run `powershell -NoProfile -File tools/Build-WindowsZip.ps1` to build the Windows x64 ZIP. Add `-SingleFile` to build the standalone EXE. Both outputs go to `bin/windows-beta`.

### macOS and Linux ports

A port can reuse the .NET 10 Core and Steam projects. A desktop app with manual rack entry is the first milestone.

- Build a native or cross-platform interface and verify the game dictionary's location and format in each native Steam build. Test both default and secondary Steam libraries.
- For **Read Rack**, supply captured frames and compatible letter templates. On macOS, use ScreenCaptureKit and test Screen Recording permission. On Linux, test capture through the desktop portal and PipeWire on Wayland, and verify X11 separately if supported.
- Run the .NET tests and check the app against the installed game. Verify manual entry, dictionary discovery, compact mode, and always-on-top. If the port includes rack capture, test windowed and fullscreen play, display scaling, upgraded tiles, and multiple rack rows.

### License

The companion's original source and documentation are licensed under [MIT-0](LICENSE). The standalone EXE includes runtime notices under **Licenses**. The ZIP includes them as text files. The companion reads game data from the player's own installation.

## Changelog

### v1.1

- Added manual filters for level modifiers that restrict which words can be submitted.
- Updated the Contains filter to support repeated-letter requirements and added help for search filters and shortcuts.

### v1.0 (first public release)

- Added one-click rack reading, manual entry, and a review dialog for uncertain letters.
- Added word search with Tower, Harvester, and Mod filters, upgrade shortcuts, and quest patterns.
- Added always-on-top and compact mode.
- Packaged a standalone Windows x64 EXE and a portable ZIP.

Initial playtesting covered one Windows setup, including upgraded tiles, wide racks, and two-row racks.
