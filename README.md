![Meitou Alt Overview](images/banner.jpg)

# Meitou Alt Overview

Hold Alt to see your whole base at a glance: which crops are growing, which are ready, and which machines are stuck and why.

![A base with Alt held](images/overview.jpg)

| | |
|---|---|
| **Website** | [mods.sivert.io/alt-overview](https://mods.sivert.io/alt-overview) |
| **Tested on** | Meitou 0.59.2 |
| **License** | [PolyForm Noncommercial 1.0.0](LICENSE.md) |

An unofficial community mod for [Meitou](https://github.com/VlcekM/MeitouClient), the open-source Kenshi client. The Meitou team didn't make it and doesn't endorse it.

## Install

1. [Subscribe on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3859914152).
2. Enable **AltOverview** in the Meitou launcher's mod list.
3. Click **Main menu** in the launcher and load your save from there. Don't use **Continue** the first time. It loads the mods your save was made with, so this one won't be on.

![Main menu in the Meitou launcher, next to Continue](images/launcher.jpg)

Steam keeps it up to date.

<details>
<summary><b>Install without Steam</b></summary>

1. Download **AltOverview.zip** from the [latest release](https://github.com/sivert-io/meitou-alt-overview/releases/latest).
2. Unzip it into Kenshi's `mods` folder, so you get `Kenshi\mods\AltOverview\AltOverview.dll`. With Steam that's usually `C:\Program Files (x86)\Steam\steamapps\common\Kenshi\mods`.
3. Enable it and start with **Main menu**, as above.

To update, close the game and unzip the new release over the old folder. The game locks the mod while it runs.

</details>

<details>
<summary><b>Build from source</b></summary>

Needs the .NET 11 SDK. Run `.\build.ps1`. It builds the mod and copies it to Kenshi's `mods\AltOverview`. Set `KENSHI_PATH` or pass `-KenshiPath` if Kenshi isn't in Steam's default folder.

</details>

## How to use it

Hold **Alt**. Let go and it's gone.

Want another key? Open **Settings > Controls > Key bindings**, scroll down to **Show the overview** and pick one. Alt then stops showing it. Unbind the key to get Alt back.

Green means fine, yellow means it wants attention soon, red means something's wrong.

## What you see

**Farms are outlined** so you can find them, in the colour of their state.

![Outlined farms and machines with their labels](images/close.jpg)

**Labels** float over every farm, machine, generator and battery near the camera.

| Building | Label |
|---|---|
| Farm | Growing 45%, Harvesting 5/12, Ready to harvest 5/12 |
| Farm, red | No water, Farm storage full |
| Machine | Working 60% 1/2, No worker, Idle |
| Bench | Making Fragment Axe 62%, Researching Hydroponics 40% |
| Machine, red | Empty: Raw Iron, Output full, No power, Broken |
| Generator | Power 80/100, Switched off |
| Generator, red | No fuel, No wind |
| Battery | Charge 70%, yellow under 20%, red when empty |
| Prisoner in your cage | Loyalty 12%  Despair 64%, yellow for Ready to join, red when passed out |

A **progress bar** sits under the label: the item on the bench, the research, a machine's next unit, a crop's growth or harvest, a battery's charge, or how close a prisoner is to joining.

![A weapon bench with its progress bar](images/progress.jpg)

Prisoner labels need [Meitou Recruit](https://github.com/sivert-io/meitou-recruit).

![Prisoners with their Loyalty and Despair](images/prisoners.jpg)

Machines with a problem get a red outline too. Lights and storage get nothing.

## Good to know

- It only shows things. It changes nothing in your game.
- Labels only show near where the camera is looking, so the screen stays readable. Outlines show on every farm.
- While you hold the key the labels redraw every frame so they follow the camera. When you don't, the mod does almost nothing.

To have your people fix what the labels show, try [Meitou Work Manager](https://github.com/sivert-io/meitou-work-manager).

## Something not working?

- Check that the mod is on in the launcher, and that you started with **Main menu**, not **Continue**.
- No label on something? Move the camera closer. Lights and storage never get one.
- Still stuck? [Open an issue](https://github.com/sivert-io/meitou-alt-overview/issues) with your Meitou version and what you see. A screenshot helps a lot.

<details>
<summary><b>Releasing (for maintainers)</b></summary>

- **GitHub:** push a tag like `v0.2.0`. GitHub Actions builds the mod and attaches the zip to a release.
- **Steam Workshop:** run `.\publish.ps1 -Note "What changed"` on Windows. It uploads through the Steam that's running, so there's nothing to sign in to. You need Kenshi installed. The first run creates a private item and saves its id in `workshop/id.txt` (commit it). Add `-Public` to make it public. An optional `workshop/preview.png` (under 1 MB) becomes the Workshop picture.

</details>

## License

[PolyForm Noncommercial 1.0.0](LICENSE.md). Free to use, share and change for anything noncommercial. Commercial use isn't allowed.

## My other mods

Each mod works on its own. [Get them all in one collection.](https://steamcommunity.com/sharedfiles/filedetails/?id=3861093187) Or see them all at [mods.sivert.io](https://mods.sivert.io).

[![Meitou Work Manager](https://raw.githubusercontent.com/sivert-io/meitou-work-manager/main/images/banner.jpg)](https://github.com/sivert-io/meitou-work-manager)

**[Meitou Work Manager](https://github.com/sivert-io/meitou-work-manager)**: Puts everyone in your base on the job they're best at.

[![Meitou Recruit](https://raw.githubusercontent.com/sivert-io/meitou-recruit/main/images/banner.jpg)](https://github.com/sivert-io/meitou-recruit)

**[Meitou Recruit](https://github.com/sivert-io/meitou-recruit)**: Pay people to join, or turn your prisoners into recruits.

[![Meitou Item Finder](https://raw.githubusercontent.com/sivert-io/meitou-item-finder/main/images/banner.jpg)](https://github.com/sivert-io/meitou-item-finder)

**[Meitou Item Finder](https://github.com/sivert-io/meitou-item-finder)**: Type a name, and every chest, machine and person that has it lights up.

[![Meitou Alarm Bell](https://raw.githubusercontent.com/sivert-io/meitou-alarm-bell/main/images/banner.jpg)](https://github.com/sivert-io/meitou-alarm-bell)

**[Meitou Alarm Bell](https://github.com/sivert-io/meitou-alarm-bell)**: Ring a bell when raiders come. Fighters take their posts, everyone else hides.

[![Meitou Raid Warning](https://raw.githubusercontent.com/sivert-io/meitou-raid-warning/main/images/banner.jpg)](https://github.com/sivert-io/meitou-raid-warning)

**[Meitou Raid Warning](https://github.com/sivert-io/meitou-raid-warning)**: See who's coming to your base, how many they are and when they get there.

[![Meitou Auto Equip](https://raw.githubusercontent.com/sivert-io/meitou-auto-equip/main/images/banner.jpg)](https://github.com/sivert-io/meitou-auto-equip)

**[Meitou Auto Equip](https://github.com/sivert-io/meitou-auto-equip)**: One click, and everyone puts on the best gear you own.

[![Meitou Shop](https://raw.githubusercontent.com/sivert-io/meitou-shop/main/images/banner.jpg)](https://github.com/sivert-io/meitou-shop)

**[Meitou Shop](https://github.com/sivert-io/meitou-shop)**: People from the towns near you come to your base and buy your stuff.

[![Meitou Rescuer](https://raw.githubusercontent.com/sivert-io/meitou-rescuer/main/images/banner.jpg)](https://github.com/sivert-io/meitou-rescuer)

**[Meitou Rescuer](https://github.com/sivert-io/meitou-rescuer)**: Your wounded get carried to a bed.

[![Meitou Stock Warning](https://raw.githubusercontent.com/sivert-io/meitou-stock-warning/main/images/banner.jpg)](https://github.com/sivert-io/meitou-stock-warning)

**[Meitou Stock Warning](https://github.com/sivert-io/meitou-stock-warning)**: Tells you before the food runs out.

[![Meitou Unload](https://raw.githubusercontent.com/sivert-io/meitou-unload/main/images/banner.jpg)](https://github.com/sivert-io/meitou-unload)

**[Meitou Unload](https://github.com/sivert-io/meitou-unload)**: Everyone empties their bags into the right chests.

[![Meitou Sell Junk](https://raw.githubusercontent.com/sivert-io/meitou-sell-junk/main/images/banner.jpg)](https://github.com/sivert-io/meitou-sell-junk)

**[Meitou Sell Junk](https://github.com/sivert-io/meitou-sell-junk)**: Sell all your rusted swords with one click.
