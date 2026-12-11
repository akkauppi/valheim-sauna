# Rebuilding the playable world

The lab generator places stock Valheim stairs, a ladder, floor tiles, a three-place bench and roof pieces. The four kiuas prefabs come from the mod. A separate developer plugin drives the native player controller to catch placement, collision and shelter regressions.

1. Copy your Windows game and its mod loader into a separate test directory. Build the mod with the main README command. Build the test plugin with the same arguments after `./build.sh --lab`. Put both DLLs and Jötunn in the **test copy’s** BepInEx plugins directory.
2. Make an empty directory for testing and an empty file named `loyly-test-directory` inside. Launch the test copy with `-loyly-build -loyly-dir "C:\path\to\test-dir" -savedir "C:\path\to\test-dir"`. A test character builds the four cabins on a repeatable seed near spawn and the game saves and exits. Check `build-report.txt`.
3. Copy the completed test directory. Launch the test game on the **copy** with `-loyly-walk` in place of `-loyly-build`. Keep graphics enabled. Read `walk-report.txt` and the in-game photographs in the copied directory.

Each trial starts on the ground outside a cabin. The driver uses ordinary movement through the open front, up both flights and back down. It opens the supply chest with Use, takes its wood or refined eitr, then aims the game's hover ray at the stone heater and bench. After bathing, it reads the actual Rested timer. Only the outdoor starting position changes between independent trials. The test plugin stays idle without its explicit flags. The world works with just the released sauna mod and its dependencies.
