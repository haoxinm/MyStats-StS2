# MyStats - Slay the Spire 2 Mod

A mod for **Slay the Spire 2** that displays per-card **pick rate** and **win rate** directly on cards when they appear in reward screens and shops.

## Features

- **Pick Rate** (white, bottom-right) -- how often you pick a card vs. skip it
- **Win Rate** (green, top-right) -- your win rate in runs where you picked the card
- Displays on cards in **card reward screens**, **shops**, and **event grid selections** (e.g., card transform, upgrade)
- Bootstraps historical stats from the game's `progress.save` on first load
- Saves stats separately so the game's save files are never modified

## Screenshots

*Coming soon*

## Installation

1. Download the latest release zip from the [Releases](../../releases) page
2. Extract `MyStats.dll` and `MyStats.json` into your Slay the Spire 2 mods folder:
   ```
   Steam/steamapps/common/Slay the Spire 2/mods/MyStats/
   ```
3. Launch the game -- the mod loads automatically

## Building from Source

```
cd "Steam/steamapps/common/Slay the Spire 2/mods/MyStats"
dotnet build
```

The build automatically copies `MyStats.dll` and `MyStats.json` to the mods folder.

**Do not** use `dotnet publish` -- it attempts a Godot .pck export that requires the Godot editor.

## How Stats Are Calculated

| Stat | Formula |
|---|---|
| Pick Rate | `times_picked / (times_picked + times_skipped)` |
| Win Rate | `times_won / (times_won + times_lost)` |

- **Picked** = selected from a card reward or purchased from a shop
- **Skipped** = appeared in a card reward that was skipped or where another card was chosen
- **Won/Lost** = attributed to all cards picked during a run when it ends in victory or defeat
- Shop non-purchases do not count as skips (gold constraints make it not a real decision)

## Known Limitations

- **Run-end tracking**: The exact method called when a run ends has not been identified yet, so win/loss counters only reflect historical data from `progress.save` and do not update live during play.
- **Card choice list**: The field holding offered cards in `CardReward` has not been confirmed, so the skip denominator may be undercounted.
- **Shop card model**: The field for `CardModel` on `MerchantCardEntry` is guessed via reflection and may not resolve on all game versions.

## Architecture

- **No external dependencies** -- does not use BaseLib or any other mod libraries
- All Harmony patches are applied manually (no `PatchAll()`) for stability
- Stats are stored in `{AppData}/SlayTheSpire2/mystats/card_stats.json`

## Credits

- Project structure based on [Alchyr/ModTemplate-StS2](https://github.com/Alchyr/ModTemplate-StS2)
- All code was written by [Claude Opus 4.6](https://www.anthropic.com/claude) (Anthropic's AI coding agent), including architecture design, Harmony patches, Godot UI overlay, data persistence, and all bug fixes documented in the development process

## License

MIT
