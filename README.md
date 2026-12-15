# MitCall — Ultimate Dalamud Plugin

MitCall displays mitigation recommendations for **Futures Rewritten (Ultimate)**, **The Epic of Alexander (Ultimate)**, **The Weapons Refrain (Ultimate)**, or **The Unending Coil of Bahamut (Ultimate)**. Choose the active Ultimate in settings. The source sheets are exported in `timelines/`.

## How it works

- Detects the selected Ultimate by duty or territory and watches boss casts through the Dalamud API.
- Matches a cast name to a mechanic in the spreadsheet. The overlay shows the phase, mechanic, party slot, recommendation, and recent call history.
- Expands “Party Mit” into an action appropriate for your job. Tank recommendations use the selected tank composition and MT/OT slot; healer recommendations use the corresponding healer sheet.
- The source export also includes Double Caster & More, Double Shield, changelog, and credits tabs. Those are preserved as source data, but are not separate assignment profiles in the overlay.

FRU includes job-composition and healer tabs. The UCoB plan follows a PUG recommendations sheet; its tank examples are for WAR MT / GNB OT. For other tank compositions MitCall tells tanks to adapt those cooldowns instead of showing the mismatched example.

Calls appear when a recognized boss cast starts, providing the cast duration as advance notice. The time shown beside a mechanic is the spreadsheet's plan marker, not a countdown from the pull. Choose your party slot in settings. Tanks should also select their co-tank job. `Tank 1` is MT and `Tank 2` is OT. `Auto` selects a slot based on job, but cannot distinguish two tanks or healers with the same job.

To place the overlay anywhere, leave it unlocked and drag its title bar. Enable **Lock alert position** when it is where you want it: the frame and background disappear, only the text remains, and mouse clicks pass through to the game. Unlock it in settings whenever you need to move it again.

## In-game setup

1. In Dalamud, open **Settings → Experimental → Custom Plugin Repositories** and add: `https://raw.githubusercontent.com/alexy1223/Mitcall/main/pluginmaster.json`.
2. Install MitCall from **Available Plugins**.
3. Enter the selected Ultimate, then open the overlay with `/mitcall` or from the plugin menu.
4. Open settings with `/mitcall cfg`, select your party slot, and select your co-tank job if you are a tank.
5. To preview the overlay without entering FRU, click **Preview alert (15 seconds)** in settings or run `/mitcall test`. The sample is labeled as a preview and does not appear in call history.
6. `/mitcall reset` clears the call history and current pull sequence.

## Build

Requires the .NET SDK compatible with the Dalamud SDK used by this project. From the repository root:

```powershell
dotnet build .\src\MitCall.Plugin\MitCall.Plugin.csproj -c Release
```

The project uses `Dalamud.NET.Sdk` to build and package the plugin. The generated `latest.zip` contains the assembly, manifest, and plan data and is written to `src/MitCall.Plugin/bin/Release/MitCall.Plugin/`.

## Publishing updates

GitHub Actions builds the plugin and updates `pluginmaster.json` when a version tag in the form `vX.Y.Z` is pushed, for example `v0.1.1`. Keep `main` as the default branch and allow GitHub Actions to write repository contents. When the workflow succeeds, users can install or update MitCall from GitHub Releases.

## Scope and notes

MitCall is an overlay: it does not send game commands or activate actions for the player. Mechanic matching uses English client cast names and may need updates when the game or spreadsheet changes. Not every sheet event has a boss cast; only matched casts can trigger callouts. TEA includes LPDU/NAUR edits, while the UWU mitigation sheet is the community sheet by Ethel Malaguld and the UCoB source is a general PUG recommendations sheet. Check the linked source sheets for strategy-specific notes.
