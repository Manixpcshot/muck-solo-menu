# Muck Field Kit

A single-player sandbox menu for Muck on Windows, with free crafting, a virtual wallet, custom kit profiles, and world controls.

[Download the latest release](https://github.com/Manixpcshot/muck-solo-menu/releases/latest) · [راهنمای فارسی](README.fa.md)

## Install or update

1. Close Muck.
2. Run [Install-MuckFieldKit-Online.cmd](https://github.com/Manixpcshot/muck-solo-menu/releases/latest/download/Install-MuckFieldKit-Online.cmd). It finds the Steam game folder, downloads the latest stable DLL from GitHub, checks its SHA-256 digest, and installs BepInEx 5 and MuckSaveGame if needed. Run the same file again to update. If detection fails, paste the directory Steam shows under **Muck → Manage → Browse local files**.
3. Open Muck through Steam, host a lobby by yourself, and start the game. Press **F5** after spawning. **F5** or **Esc** closes the menu.

Use **Reduce motion** in the sidebar for instant transitions. The setting is saved between sessions.

For manual installation, install [BepInExPack for Muck](https://thunderstore.io/c/muck/p/BepInEx/BepInExPack_Muck/), then place the release's `MuckSoloMenu.dll` in `Muck/BepInEx/plugins/`. To remove the mod, close Muck and delete that DLL.

## Menu

| Tab | Controls |
| --- | --- |
| Items | Search by name or #ID, filter by type, or show favorites. The star on the selected item saves it between sessions. Choose a quantity or a full **Stack**. The menu shows how much fits before adding it. |
| Money | Add or set your virtual wallet without using inventory space, edit physical coin stacks, or turn on unlimited coins. Quick add includes **+99,999**. Paid purchases spend wallet credits first. Wallet credits apply to the current world. |
| Powerups | Search, favorite, and apply a custom quantity. **Batch grant** adds 1–100 per type to all powerups or the current search results. **Top up to target** fills shortfalls. |
| Skin | Choose a preset or set separate RGB colors for the body and hair. See the avatar in the inventory preview. |
| Player | Toggle God Mode, infinite stamina, infinite food, or protection from drowning. Adjust movement and jump up to 4×, refill stats, set midday or midnight, or hold daylight while the day counter advances. F6–F8 toggle the original survival options while the menu is open. |
| Supply kits | Browse starter kits, gear sets, and ore, bar, and coal bundles. Tier presets cover iron, gold, mithril, adamantite, obamium, and chunkium. Kits add missing quantities and report when space runs out. |
| Workshop | **Easy Craft** reveals all recipes at the current station and crafts them without ingredients. Enable reusable building pieces, free repairs, or ship supply assist separately. |
| Adventure | Name up to 24 dry waypoints, see them on the map, and return to a selected point. Tune tool speed and save your world. |
| Storage | Search loaded world containers by item name. Results show the matching quantity and distance. **Show on map** opens the map at the selected container. |
| Achievements | Browse Muck's Steam achievements, search by name or description, and filter locked entries. Unlock a selected achievement for the active Steam profile, or confirm a batch request for all locked entries. |

### Saving and resuming a world

1. Open **F5 → Adventure → Save world** to make a checkpoint. **Save on exit** is on by default and saves the active solo world when you leave it normally.
2. Launch Muck, host a solo lobby, select **Load Save**, pick the file and press **Start Game**.

Saves live in the game's `Saves` directory. They include player position, building pieces, storage contents and named waypoints. The save engine regenerates resources such as harvested trees when loading the island. Saving requires a living player on the island. [MuckSaveGame 0.9.1 by MichMcb](https://thunderstore.io/c/muck/p/MichMcb/MuckSaveGame/)

For a manual setup, install MuckSaveGame alongside Field Kit to enable this feature. The installer skips MuckSaveGame if it detects the conflicting SaveUtility plugin. Back up the `Saves` folder before switching save mods.

### Repairing the ship with supply assist

Turn on **Workshop → Ship supply assist** and aim at a damaged part. The interaction prompt shows the exact supplies you still need. Press your normal interact key to collect the missing quantities, then press it again to fit the parts. If you already have enough, the first interaction fits them. The mod equips the first supplied item when a hotbar slot is available. If your bag is full, the prompt shows what you need to make room for.

### Personal kit profiles

1. Open **Supply kits → My kit profiles**, type a name, and choose **Create new**.
2. Use **Merge bag** to bring in the items you carry, or use **Pick items**. From the Items catalog, choose a quantity and select **Set target in active kit**.
3. Use **Load kit** to top up those supplies. You can also **Save current options** and **Apply saved options** separately.

Profiles are stored in the mod's local BepInEx configuration and can be used in other solo worlds.

## Build from source

On Windows, use Windows PowerShell or PowerShell 7, a local Steam installation of Muck, and the Muck BepInEx 5 package. The build references assemblies from your own game installation and fetches the verified MuckSaveGame 0.9.1 assembly. To build with an already downloaded copy, pass its DLL path with `-MuckSaveGamePath`.

```powershell
.\scripts\Build.ps1 -GamePath 'D:\SteamLibrary\steamapps\common\Muck'
```

By default the build looks for BepInEx in the game folder. To compile with an extracted BepInEx pack instead, pass the path to its `BepInEx` directory using `-BepInExPath`. The DLL, bundled installer, and online installer are written to `dist/`. Use `.\scripts\Build.ps1 -OnlineOnly` to generate only the online installer without a local game installation.

The mod source and installer scripts use the [MIT license](LICENSE). Muck and BepInEx are distributed separately.
