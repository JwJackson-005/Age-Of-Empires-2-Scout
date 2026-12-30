# Scout · Step 1 Windows test build

Extract the ZIP to a permanent folder and run **Scout.exe** on Windows 10 or 11 with .NET Framework 4.8. The executable is unsigned. No administrator rights, Mono installation or game modification required.

1. Click **Preview** to check the example pairing. Click again to clear it. Drag the window to your preferred display. Scout remembers the monitor and centers itself when reopened.
2. Leave the field blank for Steam, or paste the numeric AoE profile ID from your player profile URL and click **Save**. SteamID64 and AoE profile ID are different. While AoE2DE_s.exe runs, Scout sends the Steam ID for automatic lookup and the AoE profile ID for match queries to data.aoe2companion.com. The profile ID displayed in the status line should be yours.
3. Optionally enable **Start with Windows**. Close the window to keep watching in the tray. Double-click the information icon to restore or right-click to quit. Disable startup before moving or deleting the executable.
4. Start a standard online 1v1. Scout checks for the game every five seconds and queries the service about every 15 seconds during play. Detection depends on the service publishing the active roster. Private, offline and team games are outside this build. Records older than six hours are ignored. An empty or incomplete roster can clear the window. Use the tray to restore it if needed.

## Windows acceptance test

Record the loading time, first playable moment and time both picks appear. Verify correct sides, random picks, mirrors and keyboard focus. Hide mid-game and check it stays hidden. Play a second match and verify automatic reopening. Check game exit, sign-in and monitor removal. Report delays separately from wrong picks. No live Windows test has been performed in the build environment.

## Build from source

Run build.cmd from an extracted folder on Windows with .NET Framework 4.8. Tests use synthetic match responses. Match.cs contains the detector and session state. Scout.cs handles Windows, networking and presentation. PLAN.md describes the two stages. The database and full cards belong to Step 2.
