# Muck Field Kit

A single-player sandbox menu for Muck on Windows. Muck Field Kit builds on Muck Solo Menu with saved favorites, supply kits, and world controls.

[Download the latest release](https://github.com/Manixpcshot/muck-solo-menu/releases/latest) · [راهنمای فارسی](README.fa.md)

## Install or update

1. Close Muck.
2. Run [Install-MuckFieldKit-Online.cmd](https://github.com/Manixpcshot/muck-solo-menu/releases/latest/download/Install-MuckFieldKit-Online.cmd). It finds the Steam game folder, downloads the latest stable DLL from GitHub, checks its SHA-256 digest, and installs BepInEx 5 if needed. Run the same file again to update. If detection fails, paste the directory Steam shows under **Muck → Manage → Browse local files**.
3. Open Muck through Steam, host a lobby by yourself, and start the game. Press **F5** after spawning. **F5** or **Esc** closes the menu.

For manual installation, install [BepInExPack for Muck](https://thunderstore.io/c/muck/p/BepInEx/BepInExPack_Muck/), then place the release's `MuckSoloMenu.dll` in `Muck/BepInEx/plugins/`. To remove the mod, close Muck and delete that DLL.

## Menu

| Tab | Controls |
| --- | --- |
| Items | Search by name or #ID, filter by type, or show favorites. The star on the selected item saves it between sessions. Choose a quantity or a full **Stack**. The menu shows how much fits before adding it. |
| Money | Add coins, set an exact inventory balance if space allows, or enable free purchases. |
| Powerups | Search, favorite, and apply powerups with a custom quantity. |
| Skin | Choose a preset or set separate RGB colors for the body and hair. See the avatar in the inventory preview. |
| Player | Toggle God Mode, infinite stamina, infinite food, or protection from drowning. Adjust movement and jump up to 4×, refill stats, set midday or midnight, or hold daylight while the day counter advances. F6–F8 toggle the original survival options while the menu is open. |
| Supply kits | Top up the Trailhead, Camp Builder, or Ranger kit. Items you already carry count toward the kit, and the menu reports if you run out of inventory space. |

## Build from source

On Windows, use Windows PowerShell or PowerShell 7, a local Steam installation of Muck, and the Muck BepInEx 5 package. The build references assemblies from your own game installation.

```powershell
.\scripts\Build.ps1 -GamePath 'D:\SteamLibrary\steamapps\common\Muck'
```

By default the build looks for BepInEx in the game folder. To compile with an extracted BepInEx pack instead, pass the path to its `BepInEx` directory using `-BepInExPath`. The DLL, bundled installer, and online installer are written to `dist/`. Use `.\scripts\Build.ps1 -OnlineOnly` to generate only the online installer without a local game installation.

The mod source and installer scripts use the [MIT license](LICENSE). Muck and BepInEx are distributed separately.
