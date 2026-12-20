# Meitou Alt Overview

An unofficial community code mod for [Meitou](https://github.com/VlcekM/MeitouClient), the open-source Kenshi client. Not made or endorsed by the Meitou team.

Hold **Alt** to see your base at a glance.

- **Farms** are outlined: green while growing, yellow when ready to harvest, red when something's wrong.
- **Machines** with a problem are outlined red.
- **Labels** float over every farm, machine, generator and battery near the camera:
  - Farms: growth %, harvest progress, or in red "No water" or "Farm storage full".
  - Machines: "Working 60%", "Researching", workers, or in red "Empty: <input>", "Output full", "No power", "Broken".
  - Generators: power output, or "No fuel", "No wind", "Switched off".
  - Batteries: charge %.
- Lights get no label.

Display only: it changes nothing in the game.

## Build and install

Needs the .NET 11 SDK. `.\build.ps1` builds and copies the mod to Kenshi's `mods\AltOverview`. Enable **AltOverview** in the launcher, then start with **Play** and load your save (**Continue** skips newly enabled mods).

## License

[PolyForm Noncommercial 1.0.0](LICENSE.md): free to use, share and change for any noncommercial purpose. Commercial use isn't allowed.
