# Meitou Alt Overview

Hold Alt to see your whole base at a glance: which crops are growing, which are ready, and which machines are stuck and why.

<!-- screenshot: images/overview.png (a base with Alt held, farms outlined and labels showing) -->

| | |
|---|---|
| **Tested on** | Meitou 0.39.1 (code-mod API 10) |
| **License** | [PolyForm Noncommercial 1.0.0](LICENSE.md) |

An unofficial community mod for [Meitou](https://github.com/VlcekM/MeitouClient), the open-source Kenshi client. The Meitou team didn't make it and doesn't endorse it.

## Install

1. Build it with `.\build.ps1` (needs the .NET 11 SDK). It copies the mod to Kenshi's `mods\AltOverview`.
2. Enable **AltOverview** in the Meitou launcher's mod list.
3. Start with **Play** and load your save. **Continue** loads the mods the save was made with, so a newly enabled mod won't load.

## How to use it

Hold **Alt**. Let go and it's gone.

Green means fine, yellow means it wants attention soon, red means something's wrong.

## What you see

**Farms are outlined** so you can find them, in the colour of their state.

<!-- screenshot: images/farms.png (close-up of outlined farms with growth labels) -->

**Labels** float over every farm, machine, generator and battery near the camera.

| Building | Label |
|---|---|
| Farm | Growing 45%, Harvesting 5/12, Ready to harvest 5/12 |
| Farm, red | No water, Farm storage full |
| Machine | Working 60% 1/2, Researching, No worker, Idle |
| Machine, red | Empty: Raw Iron, Output full, No power, Broken |
| Generator | Power 80/100, Switched off |
| Generator, red | No fuel, No wind |
| Battery | Charge 70%, yellow under 20%, red when empty |

Machines with a problem get a red outline too. Lights and storage get nothing.

<!-- screenshot: images/machines.png (machines with a red "Empty" label and a working one) -->

## Good to know

- It only shows things. It changes nothing in your game.
- Labels only show near where the camera is looking, so the screen stays readable. Outlines show on every farm.
- While Alt is held the labels redraw every frame so they follow the camera. When Alt isn't held, the mod does almost nothing.

Want your people to fix what the labels show? Try [Meitou Work Manager](https://github.com/sivert-io/meitou-work-manager).

## License

[PolyForm Noncommercial 1.0.0](LICENSE.md). Free to use, share and change for anything noncommercial. Commercial use isn't allowed.
