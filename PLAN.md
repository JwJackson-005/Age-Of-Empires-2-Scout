# Age of Empires II DE matchup companion

**First release** — A Windows tray app for Steam players in standard ranked 1v1. When a match starts, a window appears on the second monitor with your civilization on the left and your opponent’s on the right. It stays visible without taking keyboard focus. Both sides can be selected manually, even offline.

## Step 1 — Detect and display the active match

The Windows prototype uses C# and Windows Forms. It starts in the tray at sign-in if enabled, watches for the game and displays player names, civilizations, map and match ID for a public 1v1. The Preview button shows example data. Automatic detection uses the JSON service only. No catalog is needed. Timing and Windows behavior still need live validation.

**The first thing to prove is timing.** The reference app uses a third-party service. A completed match response confirms the roster format, but only live testing can establish whether both civilizations arrive during loading or after play begins.

### Detect the two civilizations

The [reference project](https://github.com/aliencoded/aoe2-stats-overlay-rust) separates [Steam identity](https://github.com/aliencoded/aoe2-stats-overlay-rust/blob/main/src-tauri/src/steam.rs), [Companion requests](https://github.com/aliencoded/aoe2-stats-overlay-rust/blob/main/src-tauri/src/companion.rs) and [polling](https://github.com/aliencoded/aoe2-stats-overlay-rust/blob/main/src-tauri/src/poller.rs). Reuse that division. Player history, ratings and build predictions are unnecessary.

1. **Identify yourself once.** Read the Windows registry value `HKCU\Software\Valve\Steam\ActiveProcess\ActiveUser` as an unsigned account ID. Reject zero. Convert to SteamID64 by adding 76561197960265728 using 64-bit arithmetic. Send it as a decimal string to `/profiles?steam_id={steamId64}`. Show the resolved profile ID for verification. Cache the AoE profile ID per Steam account and support pasting it directly.
2. **Check for a game.** Use the base URL `https://data.aoe2companion.com/api` and request `/matches?profile_ids={profileId}&limit=1`. A sample request returned 20 rows despite the limit. Examine the records and select the newest qualifying start. Require a match ID, plausible start time, explicit null `finished`, no abandonment or result, and the local profile. A missing status field is ambiguous. Never open a recently completed game.
3. **Assign sides by ID.** Flatten `teams[].players[]`, retaining team IDs. Require two opposing players and exactly one matching local `profileId`. Normalize numeric and string IDs. Resolve `civ` or `civName` through a tested alias table. Never assume the first player is local. Mirror matches are valid. If a civ is random, unknown or missing, show a pending selector on that side and retry.
4. **Handle delayed results.** The reference also reads `/nightbot/match?profile_id={profileId}`, a text response that can arrive sooner. During testing, compare its timing with JSON. Use it as a provisional hint only when it explicitly indicates live play and the sides are unambiguous. Confirm against JSON before automatic opening. If JSON consistently arrives too late, test an opt-in local fallback that reads only the visible loading-screen names and civ labels using Windows OCR. Validate across resolutions, languages and UI mods before enabling it. Discard frames locally.
5. **Respect uncertainty.** If the API is down, the lobby is private, or this is a team game, offer manual selection in Step 2. A manual choice stays pinned until the player resumes detection or a new match begins. Disable standard availability claims for full-tech-tree games or unsupported mods.

The API is an external dependency. Confirm permitted usage and rate limits before shipping. Explain the profile lookup on setup, keep credentials out of the app, and offer manual-only mode with no network traffic.

### Show the window automatically

A small watcher has to be running before the match begins. Offer **Start with Windows** during setup using the current user’s Windows Run registry key. Start hidden in the tray and allow manual launch. Enforce a single instance.

| State | Behavior |
|---|---|
| Game closed | Check locally for `AoE2DE_s.exe`. Make no match requests. |
| Game running | Check for an active match, initially every 10–15 seconds if permitted. Honor Retry-After and back off on errors. |
| New match | On a verified new match ID, clear previous cards and show the saved window position without activation. Fall back to an available display if the monitor was disconnected. |
| Playing | Update pending fields in place. Once complete, continue polling every 15 seconds for match end. Remember dismissed IDs so polling cannot reopen a closed window. |
| End or exit | On confirmed finish, abandonment or game exit, hide the cards and resume watching. A network failure alone marks data stale. A newer verified ID can replace the old match immediately. |

Provide Show, Hide and Quit in the tray. Add manual civilization selection in Step 2. Verify non-activating display on Windows with the game in fullscreen and borderless modes.

### Step 1 acceptance checks

1. **Measure detection first.** In ten live ranked games, record loading-screen time, first playable moment, first correct roster from each source and window display time. Include random picks, a mirror and back-to-back games. Proposed target is correct cards within 15 seconds of gaining control in at least nine games, with zero reversed sides or false openings. If missed, retain manual mode and validate the local fallback before promising automatic detection.
2. **Validate the watcher.** Replay anonymized responses for completed, delayed, missing, duplicated and out-of-order matches. Test account switching, API throttling, game restart, monitor removal and manually dismissing a window. Confirm the game retains keyboard focus.

## Step 2 — Build and connect the local civilization database

After Step 1 passes live validation, import the catalog below. Resolve each detected civilization to a catalog key when the match changes or pending picks arrive. Render both cards in the existing window. If lookup fails, retain the detected names and show which data is missing. A catalog update must never interrupt the watcher.

### What the player sees

An abbreviated example using the checked tech-tree data follows. The actual cards show every civilization bonus and list all unique units. Align equivalent rows across the two cards.

| | You · Britons | Opponent · Franks |
|---|---|---|
| Selected bonuses | Shepherds work 25% faster. Foot archers gain +1 range in Castle Age and another +1 in Imperial. | Foragers work 15% faster. Mounted units get +20% HP from Feudal Age. |
| Team bonus | Archery Ranges work 10% faster | Knight line gets +2 line of sight |
| Unique unit | Longbowman · foot archer | Throwing Axeman · infantry |
| Missing unit upgrades, examples | Paladin | Arbalester |
| Bracer | Available | Unavailable |

Keep **unavailable to this civilization** distinct from **not yet researched**. This app only knows the tech tree. Show a short list of major gaps by default, with a toggle for all tracked upgrades. Use text alongside color. Keep manual selectors accessible while waiting for detection.

### Store the information locally

Maintain **56 civilization records for 3,136 ordered pairings**, including mirrors. Assemble each comparison from two lookups. Bundle a validated JSON snapshot with the app so a service outage cannot break the reference cards. Keep settings and current match state separate from the snapshot.

| Record | Fields and purpose |
|---|---|
| Snapshot | Schema version, source commit, verified game patch, language, import date |
| Civilization | Stable app key, display name, provider aliases, bonuses, team bonus, unique units with roles, optional unique techs, available unit and tech IDs |
| Tracked upgrade | Display name, category, source kind and ID, line, tier, applicable replacements |
| Match | Match ID, start time, local and opponent profile IDs and civ keys, detection status, manual overrides |

**Derive gaps at import time.** Check each tracked entry against the appropriate availability set. Unit endpoints such as Paladin use the Unit list. Blacksmith research such as Bracer uses Tech. Keep the two ID spaces separate. Group unavailable tiers by line and display the highest reachable tier. If the entire line is absent, say so once. Explicitly handle civilization-specific replacements, free upgrades and alternative lines. Mark unresolved mappings unknown and flag them for review.

Start with Champion, Halberdier, Arbalester, Elite Skirmisher, Heavy Cavalry Archer, Hussar, Paladin, Heavy Camel Rider, Siege Ram, Siege Onager and Heavy Scorpion. Track all three tiers of the five blacksmith lines covering melee attack, ranged attack, infantry armor, cavalry armor and archer armor. Add commonly checked technologies such as Thumb Ring, Bloodlines and Siege Engineers in a separate group.

### Populate and maintain the catalog

| Source | Use |
|---|---|
| [Siege Engineers data.json](https://github.com/SiegeEngineers/aoe2techtree/blob/master/data/data.json) | Read `civs`, each civilization’s `Unit`, `Tech`, `Building` and `help_string_id`, and the global definitions in `data`. |
| [English strings](https://github.com/SiegeEngineers/aoe2techtree/blob/master/data/locales/en/strings.json) | Resolve the help ID as a string key. Extract bonus bullets, team bonus, unique units and unique technologies. |
| [Interactive tech tree](https://aoe2techtree.net/), in-game tree and [official updates](https://www.ageofempires.com/news/) | Check exceptions, disputed entries and balance changes against the intended patch. |

The inspected snapshot contained 56 civs and all 56 English help IDs resolved. This checks coverage only. The help strings contain formatting and variable headings. Convert them into plain text at build time, review multi-unit entries and keep corrections in a separate versioned file. Never render downloaded HTML directly.

For each patch, pin both files to the same upstream commit, run the importer and review a report of added civs, changed bonuses and changed availability. Validate references and aliases, then package the approved snapshot. Keep the last working snapshot if validation fails. Show the verified patch and warn on a known mismatch. Check upstream licenses and [Microsoft’s Game Content Usage Rules](https://www.xbox.com/en-us/developers/rules) before distributing data or artwork.

### Step 2 acceptance checks

- **Build the offline comparison.** Import the full roster, check every card against the game and test all ordered pairs. Regression checks from the inspected data include Bracer (Tech 201) and Arbalester (Unit 492) for Britons only in the example pair, and Paladin (Unit 569) for Franks only.
- **Expand after validation.** Add team tabs, other platforms or a compact overlay only after the two-column workflow works reliably.
