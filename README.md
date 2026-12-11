# Valheim Sauna

An unofficial Valheim mod that makes building and bathing in a Finnish sauna part of getting ready for an expedition. Heat the stones, share a round of steam with friends, and head out with a longer **Rested** effect. A simple sauna works. A compact ceiling and a bench that brings your feet into the warm layer make it better.

**Version 0.2.1 playtest.** Build a rough sweat lodge, a wood sauna, a savusauna or a Mistlands kiuas. Each pour sends steam up from the stones. [Download the test build](https://github.com/akkauppi/valheim-sauna/releases).

![Valheim cutaway showing steam rising over a stone kiuas, with a bench on a raised platform and a low ceiling above it.](docs/images/sauna-cutaway.png)

*Staged cutaway captured in Valheim with the mod’s steam effect.*

## From fire to Rested

```mermaid
flowchart LR
    A["Heat the kiuas"] --> B["Throw löyly<br/>Start a shared steam window"]
    B --> C["Stay seated for 20 seconds"]
    C --> D["9–22 minutes Rested"]
```

[Install the test build](#install-the-test-build) · [Build your first sauna](#your-first-sauna-in-the-game) · [Read the sauna research](#how-the-mod-translates-sauna-design)

## Install the test build

1. Download `ValheimSauna-0.2.1.zip` from [Releases](https://github.com/akkauppi/valheim-sauna/releases).
2. Install [BepInExPack for Valheim 5.4.2333](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/) and [Jötunn 2.30.3](https://thunderstore.io/c/valheim/p/ValheimModding/Jotunn/) in your test profile.
3. Extract the ZIP into the Valheim install or profile directory containing `BepInEx`. The plugin belongs at `BepInEx/plugins/ValheimSauna/ValheimSauna.dll`.
4. For multiplayer, install the same mod version and dependencies on the dedicated server and each client. Start with a new test world and test characters.

The DLL was compiled against the local Steam build **27032906**. The game loaded the released DLL through BepInEx and registered all four heaters and the common bench in an isolated Windows test copy. See the playtest below for the remaining placement, interaction and multiplayer checks.

## Your first sauna in the game

1. **Build a room and furnish it.** Equip the Hammer and look under Furniture for **Kiuas** (15 stone) and **Sauna bench** (6 wood). Put the bench within four metres of the stones. Give the bench shelter and leave an open path within the room for the steam to reach it. Provide an outlet for the stove’s smoke using Valheim’s usual building pieces.
2. **Heat the stones and throw löyly.** Carry wood and use the kiuas to fuel it. Once the fire is burning, hold the Alternate Placement modifier and press Use while looking at the kiuas.
3. **Sit and share.** One throw opens a 45-second window for everyone in a wood sauna. The other heaters have different windows. Spend 20 continuous seconds on a bench during that window. If you’re alone, throw first and then sit. With friends, one person can throw while the others are seated.
4. **Read the bench feedback and adjust.** The game reports whether your toes reach the warm layer and gives the seat-to-ceiling height. Try raising the bench or placing the stove lower to improve toe height. Add or adjust the ceiling above the seats to improve the second measurement.

### Reading the two measurements

![Sauna section showing löyly rising from the stones and spreading below the ceiling, reaching the face and toes. Toes at the stone line add 5 minutes Rested, and 100–120 cm of seat-to-ceiling clearance adds 3.](docs/images/sauna-section.svg)

A lower bench can still put your face in the löyly and earn a useful rest. Raise the bench and foot platform or lower the kiuas to bring your toes up to the stone line. Bring the ceiling to within 100–120 cm of the sitting surface. Either change earns a longer rest, and the two bonuses add together. Neighbouring seats can fare differently under a sloping ceiling.

| Sauna | How it plays | Steam window | Rested |
| --- | --- | ---: | ---: |
| **Sweat lodge** | The small wood fire needs just 5 seconds to heat. Either layout improvement earns the full bonus for this heater. | 30 s | 9–12 min |
| **Wood sauna** | Heat the kiuas with wood for 15 seconds. Toes at or above the stones add 5 minutes, and the low ceiling adds 3. | 45 s | 10–18 min |
| **Savusauna** | Add at least three wood. Heat the stones for at least 24 seconds, let the fuel burn out, then use Alternate Use to start 12 seconds of airing. Throw löyly on stored heat once the room is ready. | 45 s | 11–22 min |
| **Mistlands sauna** | The Mistlands kiuas burns refined eitr. It heats up in 12 seconds and throws blue mist with twice the wood sauna’s session window. | 90 s | 12–20 min |

Ordinary rest or a campfire still gives 8 minutes. The layout checks must hold throughout the session to earn both bonuses. The savusauna earns three extra minutes when both checks pass. An existing longer Rested effect is preserved. These durations are game balance choices. Rested still uses the game’s regeneration and skill experience modifiers.

The plume fades after a few seconds. The section illustrates how warmth spreads in a sauna. In this build, the mod measures the seat and toe heights while the steam particles give a visible cue that water has hit the stones. The steam window gives everyone time to take their seats, and another pour can refresh it after a short cooldown. The savusauna uses the hearth’s native smoke while firing and a timed airing step before the stored heat can be used. The Mistlands kiuas is fictional and uses the same bench and ceiling checks as the wood sauna.

## If you’re new to Valheim

Valheim is a survival and building game set in a world inspired by Norse mythology. You can play alone or with friends. A typical trip starts at a base you built. You prepare food and equipment, go exploring for resources, then come home to craft, repair and prepare again. [Valheim on Steam](https://store.steampowered.com/app/892970/Valheim/).

The game calls the temporary benefit of resting **Rested**. While it lasts, your character recovers health and stamina faster and earns skill experience faster. In the base game, the comfort of your surroundings determines how long that benefit lasts. This mod keeps the familiar effect and makes sauna design the way to extend it. An ordinary campfire still gives you a short rest when you’re away from the base. [Valheim Wiki, Rested](https://valheim.weirdgloop.org/w/Rested).

## If you’re new to Finnish sauna

A Finnish sauna is a heated room with benches. A **kiuas** is the heater that heats a bed of stones. Bathers sit on the benches and throw water on the hot stones. The burst of steam and the wave of warmth it brings are called **löyly**. You can sit for a while, step out to cool off and come back for another round. In a shared sauna, ask the others before adding more water. [Finnish sauna basics](https://saunologia.fi/in-english/) · [Finnish sauna culture and practices](https://saunologia.fi/in-english/finnish-sauna-essentials-part-1/).

Heat tends to collect high in the room. You can feel warm at head height while your toes stay cold. **Löylyn laki**, the law of löyly, puts the foot bench above the top of the stones so the bathers’ feet are in the warm layer. The sitting bench goes higher still. Keeping the ceiling close to the sitting bench puts bathers in the warm upper part of the room. These relationships are what you’ll experiment with in the game. [The law of löyly](https://saunologia.fi/why-sauna-designers-should-care-about-the-law-of-loyly/) · [Sauna bench dimensions](https://saunologia.fi/critical-sauna-bench-dimensions-for-comfort-and-better-loyly/).

## How the mod translates sauna design

- **Feet in the warm layer.** Pälsi’s law of löyly puts the feet above the stones. The mod compares the lower of the two animated toe bones to the kiuas’s stone line. If the rig lacks toe transforms, the prototype estimates their height at 45 cm below the seat. A lower kiuas and a higher bench can both improve the result. [The law of löyly](https://saunologia.fi/why-sauna-designers-should-care-about-the-law-of-loyly/) · [Bench dimensions](https://saunologia.fi/critical-sauna-bench-dimensions-for-comfort-and-better-loyly/)
- **Ceiling close to the bench.** The 100–120 cm dimension is from the top of the seat to the ceiling. The game samples it vertically at each seat, so sloped ceilings and mixed bench heights can earn different results within one room. It awards the full bonus for meeting the two measured relationships, with no fixed room footprint. [Finnish sauna interior design](https://saunologia.fi/in-english/finnish-sauna-essentials-part-6/) · [Finnish Sauna Society, Finnish sauna characteristics, p. 17](https://sauna.fi/wp-content/uploads/2023/06/Sauna-lehti_2-2023_VERKKOON.pdf#page=17)
- **Fresh air and smoke.** Valheim’s hearth smoke, shelter check and a direct path for the steam are the game’s proxies. Real ventilation depends on the heater and system. VTT’s experiments on vent placement used mechanical exhaust and found that air mixing mattered for vertical temperature distribution. The mod does not model airflow, temperature or air quality. [Ventilation and air quality](https://saunologia.fi/in-english/finnish-sauna-essentials-part-5/) · [VTT, temperature and ventilation of the Finnish sauna](https://cris.vtt.fi/en/publications/saunan-l%C3%A4mp%C3%B6tilat-ja-ilmanvaihto/)

## What could come next

A *telttasauna*, or tent sauna, could become the starter sauna. The plan is one Hammer placement using wood, stone and leather scraps, with a low fire ring and a ready-made hide shelter.

A *vihta*, also called a *vasta*, is a whisk made from leafy birch twigs. A later update could make it an optional part of a shared session. [Finnish Sauna Society, vihta](https://sauna.fi/saunatietoa/saunavihta-ja-vihdonta/saunavihdan-laatuohje/).

The implemented savusauna cycle draws on the heating and stored-heat distinction in traditional smoke saunas. Its timings and airing interaction are deliberately simplified for Valheim. [Finnish Sauna Society, sauna heaters](https://sauna.fi/en/sauna-knowledge/sauna-heater/) · [Finnish Sauna Society, a good smoke sauna](https://sauna.fi/saunatietoa/saunan-rakentaminen-ja-kaytto/hyva-savusauna/).

## Playtest

1. Check that the BepInEx log reports four heaters and the bench. Place each heater in a test world, add fuel and confirm that the hover text changes as it heats.
2. Check for about 8 minutes Rested at a campfire. On the wood sauna, change one dimension at a time and check for 10, 13, 15 and 18 minutes with a fresh timer. Try an early pour at the savusauna, then repeat after the fire runs out and the airing finishes. Check that the Mistlands kiuas accepts refined eitr and shows blue steam.
3. With two players, check that both see steam from one pour and both can earn Rested. Try standing up before 20 seconds, blocking the path with a wall, removing the roof, and running out of fuel. Those interruptions should prevent finishing a session until the conditions hold again.
4. Save, reload and repeat the two-player check on a dedicated test server. Inspect the BepInEx logs on both clients and the server.

## Build from source

Use the .NET 8 SDK and local copies of the game and dependency assemblies.

```bash
./build.sh /path/to/valheim_Data/Managed /path/to/BepInEx/core /path/to/Jotunn.dll
dotnet run --project tests
```

The build produces `dist/ValheimSauna.dll`. The 24 console cases exercise layout bonuses, ceiling boundaries, tier balance and heater phases. The staged screenshot verifies the wood steam rendering path. A local playtest in the prototype world confirmed a visible wood-sauna pour and 18 minutes Rested. The other heater interactions and dedicated-server synchronization still need a playtest.
