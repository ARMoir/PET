# PET

A lightweight, Tamagotchi-inspired terminal pet written in C#. Originally a hand-written Windows Forms project; the unchanged original lives on [archive/pre-ai](https://github.com/ARMoir/PET/tree/archive/pre-ai).

## PET 2.0 — first console iteration

- Cross-platform .NET 10; no third-party packages or graphical assets.
- Printable ASCII animals, movement, blinking, feeding, playing, sleeping and illness animations.
- Egg, baby, teen, adult and death stages.
- Care-dependent teenage temperaments, nine common adult species, two rare species, and a persistent discovery journal.
- Hunger, happiness, health, waste, medicine, overfeeding and local-clock sleep.
- Real-time simulation, including elapsed time while closed. Automatic JSON saves after actions and simulation updates.

## Original PET mechanics

The original WinForms source remains archived, but the active console engine now uses the original Count, Full (starting at 650), Poop, Sick, ChanceCheck and Hunger concepts. Feeding adds 50 fullness and one poop, cleaning clears poop and reduces sickness by five, medicine resets sickness, and fullness above 1050 or at zero is fatal. The original hunger descriptions, 0–9 random event table, 10/20 poop thresholds, 100 sickness threshold, four-phase movement and egg animations are retained or adapted for the console. Waste is visible from the first point as a full-size ASCII pile with animated stink marks, grows at 11, and adds a second pile at 21; cleaning removes both. The original sickness thresholds are unchanged. Simulation and animation run on separate clocks; the original per-tick penalties are intentionally slowed for real-time play.

First-console-version JSON saves are automatically migrated to the restored counter scales (age and discoveries retained). New saves use version 2.

## Run

Install the .NET 10 SDK and open an interactive terminal (at least 60 columns by 23 rows recommended).

```sh
dotnet run --project PET
```

For a fast, temporary preview (10 game minutes per real second, no save changes):

```sh
dotnet run --project PET -- --demo
```

Run the dependency-free checks:

```sh
dotnet run --project PET -- --self-test
```

| Key | Action |
| --- | --- |
| F | Feed |
| C | Clean |
| M | Medicine |
| P | Play |
| E | Discovery journal |
| Q | Save and quit |
| N | New egg after death |

A normal egg hatches after two minutes, becomes a teen after two hours, and reaches adulthood after one day. The maximum lifespan is 30 game days. Species differ in metabolism or sleep behavior where applicable; evolution combines care history and a per-pet random seed. Be careful not to overfeed. Nocturnal adults sleep during the day.

Save data lives in the PET subdirectory of your operating system's local application data directory (pet.json). A new egg retains previous species discoveries. Demo mode is ephemeral. Closing the application does not pause the normal pet's clock.

## Next steps

Balance real-time care, add richer species-specific animations and behaviors, expand rare evolutions, and introduce mini-games. This first iteration intentionally favors simplicity over a full terminal UI framework.
