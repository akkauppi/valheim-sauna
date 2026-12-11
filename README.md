# Valheim Sauna

An unofficial Valheim mod that makes building and bathing in a Finnish sauna part of getting ready for an expedition. Heat the stones, share a round of steam with friends, and head out with a longer **Rested** effect. A simple sauna works. A compact ceiling and a bench that brings your feet into the warm layer make it better.

**First public playtest.** The current build has a wood-fired stove, a sauna bench and a shared steam session. The smoke sauna and birch whisk are planned for later versions. [Download the test build](https://github.com/akkauppi/valheim-sauna/releases).

![Valheim cutaway showing a stone kiuas on the floor, a wood bench on a raised platform, and a low ceiling over the bench.](docs/images/sauna-cutaway.png)

*Staged cutaway captured in Valheim. The raised platform brings bathers’ feet up toward the level of the stones, and the low ceiling keeps the bench in the warm upper layer.*

## From fire to Rested

```mermaid
flowchart LR
    A["Build and light the kiuas"] --> B["Throw löyly<br/>45 seconds of shared steam"]
    B --> C["Stay seated for 20 seconds"]
    C --> D["10–18 minutes Rested"]
```

[Install the test build](#install-the-test-build) · [Build your first sauna](#your-first-sauna-in-the-game) · [Read the sauna research](#how-the-mod-translates-sauna-design)

## Install the test build

1. Download `ValheimSauna-0.1.0.zip` from [Releases](https://github.com/akkauppi/valheim-sauna/releases).
2. Install [BepInExPack for Valheim 5.4.2333](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/) and [Jötunn 2.30.3](https://thunderstore.io/c/valheim/p/ValheimModding/Jotunn/) in your test profile.
3. Extract the ZIP into the Valheim install or profile directory containing `BepInEx`. The plugin belongs at `BepInEx/plugins/ValheimSauna/ValheimSauna.dll`.
4. For multiplayer, install the same mod version and dependencies on the dedicated server and each client. Start with a new test world and test characters.

The DLL was compiled against the local Steam build **27032906**. The game loaded the released DLL through BepInEx and registered both build pieces in an isolated Windows test copy. See the playtest below for the remaining placement, interaction and multiplayer checks.

## Your first sauna in the game

1. **Build a room and furnish it.** Equip the Hammer and look under Furniture for **Kiuas** (15 stone) and **Sauna bench** (6 wood). Put the bench within four metres of the stones. Give the bench shelter and leave an open path within the room for the steam to reach it. Provide an outlet for the stove’s smoke using Valheim’s usual building pieces.
2. **Heat the stones and throw löyly.** Carry wood and use the kiuas to fuel it. Once the fire is burning, hold the Alternate Placement modifier and press Use while looking at the kiuas.
3. **Sit and share.** One throw opens a 45-second window for everyone. Spend 20 continuous seconds on a bench during that window. If you’re alone, throw first and then sit. With friends, one person can throw while the others are seated.
4. **Read the bench feedback and adjust.** The game reports whether your toes reach the warm layer and gives the seat-to-ceiling height. Try raising the bench or placing the stove lower to improve toe height. Add or adjust the ceiling above the seats to improve the second measurement.

### Reading the two measurements

![Sauna section showing a seated bather with toes just above the stones for +5 minutes Rested, and a 100–120 cm seat-to-ceiling dimension for +3 minutes.](docs/images/sauna-section.svg)

Start with a bench and a hot kiuas. Raise the bench and foot platform or lower the kiuas to bring your toes up to the stone line. Bring the ceiling to within 100–120 cm of the sitting surface. Either change earns a longer rest, and the two bonuses add together. Neighbouring seats can fare differently under a sloping ceiling.

| Layout | Rested duration |
| --- | ---: |
| Ordinary rest or campfire | 8 min |
| Basic sauna | 10 min |
| Basic sauna with the ceiling 100–120 cm above the seat | 13 min |
| Basic sauna with toes at or above the top of the stones | 15 min |
| Both sauna layout checks | 18 min |

The two layout checks must hold throughout the session to earn both bonuses. If you already have more time on your Rested timer, the session preserves it. The durations and ranges are test-build balance choices. Rested still uses the game’s regeneration and skill experience modifiers. Furniture comfort no longer extends its timer in this mod.

## If you’re new to Valheim

Valheim is a survival and building game set in a world inspired by Norse mythology. You can play alone or with friends. A typical trip starts at a base you built. You prepare food and equipment, go exploring for resources, then come home to craft, repair and prepare again. [Valheim on Steam](https://store.steampowered.com/app/892970/Valheim/).

The game calls the temporary benefit of resting **Rested**. While it lasts, your character recovers health and stamina faster and earns skill experience faster. In the base game, the comfort of your surroundings determines how long that benefit lasts. This mod keeps the familiar effect and makes sauna design the way to extend it. An ordinary campfire still gives you a short rest when you’re away from the base. [Valheim Wiki, Rested](https://valheim.weirdgloop.org/w/Rested).

## If you’re new to Finnish sauna

A Finnish sauna is a heated room with benches. A **kiuas** is the heater that heats a bed of stones. Bathers sit on the benches and throw water on the hot stones. The burst of steam and the wave of warmth it brings are called **löyly**. You can sit for a while, step out to cool off and come back for another round. In a shared sauna, ask the others before adding more water. [Saunologia, Finnish sauna basics](https://saunologia.fi/in-english/) · [Saunologia, Finnish sauna culture and practices](https://saunologia.fi/in-english/finnish-sauna-essentials-part-1/).

Heat tends to collect high in the room. You can feel warm at head height while your toes stay cold. **Löylyn laki**, the law of löyly, puts the foot bench above the top of the stones so the bathers’ feet are in the warm layer. The sitting bench goes higher still. Keeping the ceiling close to the sitting bench puts bathers in the warm upper part of the room. These relationships are what you’ll experiment with in the game. [Saunologia, Law of Löyly](https://saunologia.fi/why-sauna-designers-should-care-about-the-law-of-loyly/) · [Saunologia, sauna bench dimensions](https://saunologia.fi/critical-sauna-bench-dimensions-for-comfort-and-better-loyly/).

## How the mod translates sauna design

- **Feet in the warm layer.** Pälsi’s law of löyly puts the feet above the stones. The mod compares the lower of the two animated toe bones to the kiuas’s stone line. If the rig lacks toe transforms, the prototype estimates their height at 45 cm below the seat. A lower kiuas and a higher bench can both improve the result. [Saunologia, Law of Löyly](https://saunologia.fi/why-sauna-designers-should-care-about-the-law-of-loyly/) · [Saunologia, bench dimensions](https://saunologia.fi/critical-sauna-bench-dimensions-for-comfort-and-better-loyly/)
- **Ceiling close to the bench.** The 100–120 cm dimension is from the top of the seat to the ceiling. The game samples it vertically at each seat, so sloped ceilings and mixed bench heights can earn different results within one room. It awards the full bonus for meeting the two measured relationships, with no fixed room footprint. [Saunologia, interior design](https://saunologia.fi/in-english/finnish-sauna-essentials-part-6/) · [Finnish Sauna Society, Finnish sauna characteristics, p. 17](https://sauna.fi/wp-content/uploads/2023/06/Sauna-lehti_2-2023_VERKKOON.pdf#page=17)
- **Fresh air and smoke.** Valheim’s hearth smoke, shelter check and a direct path for the steam are the game’s proxies. Real ventilation depends on the heater and system. VTT’s experiments on vent placement used mechanical exhaust and found that air mixing mattered for vertical temperature distribution. The mod does not model airflow, temperature or air quality. [Saunologia, air quality](https://saunologia.fi/in-english/finnish-sauna-essentials-part-5/) · [VTT, temperature and ventilation of the Finnish sauna](https://cris.vtt.fi/en/publications/saunan-l%C3%A4mp%C3%B6tilat-ja-ilmanvaihto/)

## Where the progression could go

- **Wood-fired sauna.** The first version uses a continuously burning wood fire and a short shared bathing session. This is the buildable starting point.
- **Vihta.** A vihta, also called a *vasta*, is a whisk made from leafy birch twigs. A later version could let players make and use one while bathing. It would add an optional part of the ritual while leaving the room’s geometry to do its own work. [Finnish Sauna Society, vihta](https://sauna.fi/saunatietoa/saunavihta-ja-vihdonta/saunavihdan-laatuohje/).
- **Savusauna.** In a Finnish smoke sauna, smoke from the chimneyless stove enters the room during heating. Bathing happens later using the heat stored in the stones, once the fire is out and the room has been cleared. In Valheim this could give a group something to prepare before setting out, with a longer window to bathe together on their return. [Finnish Sauna Society, sauna heaters](https://sauna.fi/en/sauna-knowledge/sauna-heater/) · [Finnish Sauna Society, a good smoke sauna](https://sauna.fi/saunatietoa/saunan-rakentaminen-ja-kaytto/hyva-savusauna/).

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

The build produces `dist/ValheimSauna.dll`. The console tests exercise the layout bonuses and ceiling boundaries. The test game still needs to verify player interaction and synchronization.
