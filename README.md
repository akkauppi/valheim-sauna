# Valheim Sauna

Build a wood-fired sauna with friends and earn Valheim’s **Rested** effect by bathing. A sheltered bench and a hot kiuas get you started. Build the bench into the warm layer above the stones, with the ceiling close overhead, to get more time out on your next expedition.

## Install the test build

1. Download `ValheimSauna-0.1.0.zip` from [Releases](https://github.com/akkauppi/valheim-sauna/releases).
2. Install [BepInExPack for Valheim 5.4.2333](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/) and [Jötunn 2.30.3](https://thunderstore.io/c/valheim/p/ValheimModding/Jotunn/) in your test profile.
3. Extract the ZIP into the Valheim install or profile directory containing `BepInEx`. The plugin belongs at `BepInEx/plugins/ValheimSauna/ValheimSauna.dll`.
4. For multiplayer, install the same mod version and dependencies on the dedicated server and each client. Start with a new test world and test characters.

The DLL was compiled against the local Steam build **27032906**. The first release is a prototype. See the playtest below for the in-game checks.

## Build and bathe

Build a **Kiuas** (15 stone) and a **Sauna bench** (6 wood) from the Hammer’s Furniture tab. Build a roof and walls around the bench. Leave a route for the kiuas’s native hearth smoke to escape. Put the bench within four metres of the stones with an open path for the steam. Fuel the kiuas with Use. Use the Alternate Placement modifier together with Use on the lit kiuas to throw *löyly*.

One throw opens a 45-second window for everyone. Sit for 20 continuous seconds during that window. Solo players can throw first and then sit. The bench reports the current toe height and ceiling clearance when you sit. If you have a longer Rested effect already, the session preserves it.

| Layout | Rested duration |
| --- | ---: |
| Ordinary rest or campfire | 8 min |
| Basic sauna | 10 min |
| Basic sauna with the ceiling 100–120 cm above the seat | 13 min |
| Basic sauna with toes at or above the top of the stones | 15 min |
| Both sauna layout checks | 18 min |

The two layout checks must hold throughout the session to earn both bonuses. The durations and ranges are test-build balance choices. Rested still uses the game’s regeneration and skill experience modifiers. Furniture comfort no longer extends its timer in this mod.

## Design references

- **Feet in the warm layer.** Pälsi’s law of löyly puts the feet above the stones. The mod compares the lower of the two animated toe bones to the kiuas’s stone line. If the rig lacks toe transforms, the prototype estimates their height at 45 cm below the seat. A lower kiuas and a higher bench can both improve the result. [Saunologia, Law of Löyly](https://saunologia.fi/why-sauna-designers-should-care-about-the-law-of-loyly/) · [Saunologia, bench dimensions](https://saunologia.fi/critical-sauna-bench-dimensions-for-comfort-and-better-loyly/)
- **Ceiling close to the bench.** The 100–120 cm dimension is from the top of the seat to the ceiling. The game samples it vertically at each seat, so sloped ceilings and mixed bench heights can earn different results within one room. It awards the full bonus for meeting the two measured relationships, with no fixed room footprint. [Saunologia, interior design](https://saunologia.fi/in-english/finnish-sauna-essentials-part-6/) · [Finnish Sauna Society, Finnish sauna characteristics, p. 17](https://sauna.fi/wp-content/uploads/2023/06/Sauna-lehti_2-2023_VERKKOON.pdf#page=17)
- **Fresh air and smoke.** Valheim’s hearth smoke, shelter check and a direct path for the steam are the game’s proxies. Real ventilation depends on the heater and system. VTT’s experiments on vent placement used mechanical exhaust and found that air mixing mattered for vertical temperature distribution. The mod does not model airflow, temperature or air quality. [Saunologia, air quality](https://saunologia.fi/in-english/finnish-sauna-essentials-part-5/) · [VTT, temperature and ventilation of the Finnish sauna](https://cris.vtt.fi/en/publications/saunan-l%C3%A4mp%C3%B6tilat-ja-ilmanvaihto/)
- **Later progression.** Give the *savusauna* its own cycle of heating, clearing the room and bathing on stored heat. Give the *vihta* an optional shared-session interaction, with its reward separate from good bench and ceiling geometry. Both are planned after the first multiplayer playtest. [Finnish Sauna Society, heaters](https://sauna.fi/en/sauna-knowledge/sauna-heater/) · [Finnish Sauna Society, a good smoke sauna](https://sauna.fi/saunatietoa/saunan-rakentaminen-ja-kaytto/hyva-savusauna/) · [Finnish Sauna Society, vihta](https://sauna.fi/saunatietoa/saunavihta-ja-vihdonta/saunavihdan-laatuohje/)

## Playtest

1. Check that the BepInEx log reports that the kiuas and sauna bench registered. Place them in a test world and confirm you can add wood and sit.
2. Rest by an ordinary campfire and check for about 8 minutes Rested. Try the sauna with low toes and a high ceiling, then try changing one dimension at a time. Check for 10, 13, 15 and 18 minutes with a fresh timer.
3. With two players, throw once and have both sit. Try standing up before 20 seconds, blocking the path with a wall, removing the roof, and running out of fuel. Those interruptions should prevent finishing a session until the conditions hold again.
4. Save, reload and repeat the two-player check on a dedicated test server. Inspect the BepInEx logs on both clients and the server.

## Build from source

Use the .NET 8 SDK and local copies of the game and dependency assemblies.

```bash
./build.sh /path/to/valheim_Data/Managed /path/to/BepInEx/core /path/to/Jotunn.dll
dotnet run --project tests
```

The build produces `dist/ValheimSauna.dll`. The console tests exercise the layout bonuses and ceiling boundaries. The test game still needs to verify prefab registration, player interaction and synchronization.
