# Scout · AoE II DE companion

Scout is a second-monitor Windows companion for Age of Empires II Definitive Edition. It detects public 1v1 matchups, compares 56 civilizations and displays both technology trees offline.

![Scout comparing Britons and Franks](overview.png)

## Build from source

Scout targets **.NET 10**. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on a supported Windows 10 or 11 machine. Open `Scout.sln` in an IDE that supports .NET 10, or open PowerShell in the repository root. Quit any running copy of Scout before rebuilding.

```powershell
.\build.cmd
.\src\Scout\bin\Release\net10.0-windows\Scout.exe
```

`build.cmd` builds the solution and runs the core regression tests. To also exercise the Windows Forms interface, run `.\build.cmd test-ui`. No third-party NuGet packages are required.

To build or run directly with the SDK:

```powershell
dotnet build Scout.sln --configuration Release
dotnet run --project src/Scout --configuration Release
dotnet run --project tests/Scout.Tests --configuration Release
dotnet run --project tests/Scout.UiTests --configuration Release
```

The core regression suite also runs on Linux or macOS with the .NET 10 SDK. The desktop app and UI regression suite require Windows.

To create a portable, self-contained Windows x64 release (no separate desktop runtime installation needed):

```powershell
dotnet publish src/Scout/Scout.csproj --configuration Release --runtime win-x64 --self-contained true --output publish
```

Keep the files in the publish output together and launch `publish\Scout.exe`. The executable is unsigned. Framework-dependent builds instead require the .NET 10 Desktop Runtime on the destination machine.

**Upgrading from the .NET Framework version** — Quit the old copy from the tray first. If it starts with Windows, disable that option in the old copy before moving it. Enable it again in the new version if desired. Scout retains the existing per-user registry settings.

## Window controls

Drag the blue-gray title bar to move Scout. The dash minimizes it to the taskbar. The × hides it in the system tray. Double-click the gold watchtower shield to restore Scout. Right-click the shield and choose Quit to exit. The window remains fixed in size.

## Quick test

1. With both selectors empty and no active game, click **Example** for Britons versus Franks. Choosing either civilization disables Example so it cannot overwrite your picks. Switching views preserves both selections. Look for Longbowman and Throwing Axeman. Franks should lack Bracer, Britons should lack Paladin. Choose any pair in the dropdowns while offline.
2. Select **Unit lines** and compare Persians versus Poles. Look for Savar and Winged Hussar. Scroll the center panel for the blacksmith breakdown. **Overview** returns to bonuses and gaps.
3. Drag Scout to the desired display. Leave the AoE profile field blank for Steam or enter a numeric AoE profile ID and click **Save**. The AoE ID differs from SteamID64. **Use live** clears manual selections and displays the current detected game. Close the window to keep watching. Double-click the watchtower icon to restore, or right-click to quit.
4. Start a public standard 1v1. A new match replaces the example and opens Scout. Check both sides, the profile ID and whether keyboard focus stays in the game. Try a random pick, a mirror and two consecutive games. Record whether cards appear while loading or how long after play begins. If detection lags, select the civilizations manually. A manual selection during a match stays until **Use live**, saving the profile or a new match ID.
5. Hide the window mid-game and check it stays hidden until the next match. Verify game exit, optional sign-in startup and monitor removal.

## Tech trees

Choose **Your tree** or **Opponent tree** to see the selected civilization offline. Each side remembers its own building. Use the building dropdown to switch branches or select **All buildings**. Ages run from top to bottom. Arrows connect upgrades in the same column. Red crosses mark unavailable entries. Use Prev and Next to change buildings. On wide branches such as University, use Left and Right above the chart or Shift + mouse wheel to move one column at a time. Age labels stay fixed. The diagram shows standard availability, not live research. **Open full tree online** opens the corresponding civilization on aoe2techtree.net in your default browser.

## Data scope

This is a standard civilization reference. Availability is independent of the opponent's research, age and resources. Changes from mods, full tech tree, allied bonuses and special modes are outside the catalog. Standard bonuses can compensate for missing upgrades.

The overview separates missing upgrades within a line from absent lines. Eleven land-unit categories group regional alternatives under the familiar line name. These alternatives can have different roles. Blacksmith data covers all 15 attack and armor upgrades. Other missing technologies tracks Bloodlines, Thumb Ring and Siege Engineers. This is a selected comparison, not a complete tree. The pinned data has not been independently checked against every in-game description or the installed patch.

Scout checks for AoE2DE_s.exe every five seconds. During play it sends the active Steam ID for automatic mapping or uses the manually configured AoE ID, and requests match history by AoE profile ID from data.aoe2companion.com about every 15 seconds. Private, offline and team matches may require manual selection. Detection requires the service to publish an unfinished two-player roster. Incomplete responses may clear the screen. Games over six hours old are ignored.

## Source and tests

The SDK-style solution contains four projects:

- `src/Scout.Core`: match parsing, civilization catalog, and tree data models. Targets `net10.0` and embeds `catalog.json` and `trees.json` in Scout.Core.dll.
- `src/Scout`: Windows Forms application targeting `net10.0-windows`, including the embedded app and tray icon.
- `tests/Scout.Tests`: cross-platform console-based regression suite covering all 3,136 ordered matchups, match status and the embedded civilization/tree data.
- `tests/Scout.UiTests`: Windows-only console-based UI regression suite covering display and match transitions without a running game.

The migration preserves the existing dependency-free regression harnesses; run them with `dotnet run` as shown above. GitHub Actions runs both the core and Windows suites. Scout uses the civilization key first, falls back to civName, maps Maya to Mayans and Inca to Incas, and keeps unresolved picks pending. Windows live matchmaking and focus behavior still require manual verification.

Scout.ico contains nine sizes of the original shield design. To regenerate it from Scout.svg, run `node icon.cjs` with sharp installed. The included icon is ready to build.

Run python import_catalog.py followed by python import_trees.py to regenerate catalog.json and trees.json from the pinned source before rebuilding. To update, review new IDs, aliases and regional lines, change the revision and source hashes, update the displayed revision, review the catalog diff and rerun tests. See PLAN.md for the original roadmap.

## Credits

[Siege Engineers AoE2 Tech Tree](https://github.com/SiegeEngineers/aoe2techtree/tree/e56728e76b7d08301fba7b18d5f16bc8554c109a) supplied data/trees, data/data.json and data/locales/en/strings.json. See TECHTREE-LICENSE.txt. Match lookup uses [AoE2 Companion](https://aoe2companion.com/), following the approach in [Insta Scout](https://github.com/aliencoded/aoe2-stats-overlay-rust).

Age of Empires II © Microsoft Corporation. Scout was created under Microsoft's [Game Content Usage Rules](https://www.xbox.com/en-us/developers/rules) using assets from Age of Empires II, and it is not endorsed by or affiliated with Microsoft.
