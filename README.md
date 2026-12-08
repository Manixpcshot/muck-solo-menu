# Muck Field Kit

A single-player sandbox menu for Muck on Windows, with free crafting, a virtual wallet, custom kit profiles, and world controls.

[Download the latest release](https://github.com/Manixpcshot/muck-solo-menu/releases/latest) · [راهنمای فارسی](README.fa.md)

## Install or update

1. Close Muck.
2. Run [Install-MuckFieldKit-Online.cmd](https://github.com/Manixpcshot/muck-solo-menu/releases/latest/download/Install-MuckFieldKit-Online.cmd). It finds the Steam game folder, downloads the latest stable DLL from GitHub, checks its SHA-256 digest, and installs BepInEx 5 if needed. Run the same file again to update. If detection fails, paste the directory Steam shows under **Muck → Manage → Browse local files**.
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
| Adventure | Save and return to one dry waypoint in your current world. Tune chopping and mining strength, action speed, and furnace and cauldron speed from 1× to 4×. |
| Achievements | Browse Muck's Steam achievements, search by name or description, and filter locked entries. Unlock a selected achievement for the active Steam profile, or confirm a batch request for all locked entries. |

### Repairing the ship with supply assist

Turn on **Workshop → Ship supply assist** and aim at a damaged part. The interaction prompt shows the exact supplies you still need. Press your normal interact key to collect the missing quantities, then press it again to fit the parts. If you already have enough, the first interaction fits them. The mod equips the first supplied item when a hotbar slot is available. If your bag is full, the prompt shows what you need to make room for.

### Personal kit profiles

1. Open **Supply kits → My kit profiles**, type a name, and choose **Create new**.
2. Use **Merge bag** to bring in the items you carry, or use **Pick items**. From the Items catalog, choose a quantity and select **Set target in active kit**.
3. Use **Load kit** to top up those supplies. You can also **Save current options** and **Apply saved options** separately.

Profiles are stored in the mod's local BepInEx configuration and can be used in other solo worlds.

## Build from source

On Windows, use Windows PowerShell or PowerShell 7, a local Steam installation of Muck, and the Muck BepInEx 5 package. The build references assemblies from your own game installation.

```powershell
.\scripts\Build.ps1 -GamePath 'D:\SteamLibrary\steamapps\common\Muck'
```

By default the build looks for BepInEx in the game folder. To compile with an extracted BepInEx pack instead, pass the path to its `BepInEx` directory using `-BepInExPath`. The DLL, bundled installer, and online installer are written to `dist/`. Use `.\scripts\Build.ps1 -OnlineOnly` to generate only the online installer without a local game installation.

The mod source and installer scripts use the [MIT license](LICENSE). Muck and BepInEx are distributed separately.
