# Fix a world with missing MWL locations

Hey friends, this guide is for worlds where More World Locations (MWL) locations went missing. It happens a lot after a Valheim update breaks the mod for a while.

## Why it happens

Your world save keeps a list of every location in the world, including the ones you haven't found yet. If you load your world while MWL is broken (or not installed), the game can't find the MWL locations, so it drops them from that list. When the world saves, they are gone for good.

After that, even when MWL works again:

- MWL buildings you already found are still standing, but their map icons are gone. Ports are the easy ones to spot.
- New exploration has no new MWL locations, because they are no longer in the list.

Fixing MWL does not bring them back by itself. You need the Upgrade World mod for that.

## Is my world affected?

Your world is likely affected if:

- MWL map icons for places you already found are missing.
- You explore new land and find no new MWL locations, but you do find vanilla ones.
- You remember a Valheim update or a mod problem around the time it started.

## Step 1: make sure MWL loads

Fix the mod first. If you run the commands below while MWL is still broken, they do nothing useful.

1. Update MWL, Jotunn and BepInEx to the latest versions. After a Valheim update, wait for the Jotunn and MWL updates that support it.
2. Start the game and load to the main menu.
3. Open `BepInEx/LogOutput.log` in your profile folder. In r2modman or the Thunderstore Mod Manager use Settings > Browse profile folder.
4. Search for `Injecting`. A working setup has a line like this:

```
[Info   :Jotunn.Managers.ZoneManager] Injecting 194 custom locations
```

MWL 5.2.x adds 194 locations on its own. The number is higher if other mods add locations too. If the line is missing, or the number is much lower, MWL did not load its locations. Search the log for `More_World_Locations_AIO` and `Exception` to find the error, and fix that first. If you can't work it out, post the log in my Discord.

## Step 2: back up your world

Do this every time before you run world commands.

1. Close the game (or stop the server).
2. Go to your worlds folder:
   - Single player on Windows: `%USERPROFILE%\AppData\LocalLow\IronGate\Valheim\worlds_local`
   - Dedicated server: the `worlds_local` folder inside the server's save folder (`-savedir`)
3. Copy your world to a safe place. On current Valheim versions each world is a folder with the world's name. Older saves are two files, `<YourWorld>.db` and `<YourWorld>.fwl`, copy both.

If you have a backup from before MWL broke (Valheim also keeps its own `_backup_auto` copies in that folder), restoring it is the cleanest fix. You lose what you did since then, but you skip everything below.

## Step 3: install Upgrade World

Install [Upgrade World](https://thunderstore.io/c/valheim/p/JereKuusela/Upgrade_World/) by JereKuusela. It needs Server Devcommands, the mod manager installs that with it.

- Single player: install it in your own profile.
- Dedicated server: install it on the server **and** on your own client, and make sure your Steam ID is in the server's `adminlist.txt`.

You need the game console. Add `-console` to Valheim's launch options in Steam (right click Valheim > Properties > Launch options). In game, press F5 to open it.

## Step 4: run the commands

Load into your world and open the console with F5. Type `devcommands` and press Enter. It needs to say `Authorized to use devcommands`. If it says `Devcommands: False` it was already on and you just turned it off, so type it again.

On a dedicated server you type everything in your own client console. Upgrade World sends the commands to the server for you.

### Command 1: give back the map icons for locations you already found

```
locations_fix
```

This finds every location building that is still standing in your world and puts it back in the location list. It runs right away and prints how many it fixed, for example `6 locations fixed.` The map icons come back straight away. It does not build or remove anything.

Run this one first, always. The next commands look for empty spots in the location list. Without this step they can put a new location on top of one that is already there.

### Command 2: pick one of these

Option A is safe. It only adds MWL locations to land nobody has explored yet:

```
locations_add MWL_*,BFD_Exterior,CD_Exterior1 explored=false start
```

Nothing changes in the areas you already explored. New MWL locations appear as you explore new land.

Option B also fills in land you already explored:

```
locations_add MWL_*,BFD_Exterior,CD_Exterior1 start
```

This does option A, and also builds missing MWL locations in areas that are already explored. Upgrade World skips the area around player builds (workbenches, fires, beds, portals, chests and so on), so your bases are protected by default. Locations clear the trees and rocks where they spawn, and some flatten the ground around them, so look around your explored world afterwards. If you don't like the result, restore your backup.

`MWL_*` means every MWL location. `BFD_Exterior` and `CD_Exterior1` are the two MWL dungeons.

This takes a while. On a laptop it took about 12 minutes for a new world, and you can keep playing while it runs. Type `uw_check` to see if it's still going. When it says `No operations queued` it's done.

If you leave out `start`, Upgrade World only prints what it will do. Type `start` after that to run it.

Don't use the `mwl_allbiomes`, `mwl_ports` and other `mwl_` biome commands for this. With Upgrade World installed they run option B for that group without the `locations_fix` step.

### Command 3: save

- Single player: log out to the main menu. The game saves the world.
- Dedicated server: type `save` in the console.

## Step 5: check it worked

- `locations_count MWL_*` prints how many MWL locations your world has. A broken world shows `Total: 0` or close to it. A full world has around 2,100.
- `locations_list MWL_Port*` lists every port with its position.
- Ports you already found show their icon on the map again.
- Explore somewhere new and you should start finding MWL locations again.

You can remove Upgrade World when you are done.

## Quick version

1. Fix MWL and check for the `Injecting ... custom locations` line in `LogOutput.log`.
2. Back up your world.
3. Install Upgrade World, load the world, press F5, type `devcommands` until it says Authorized.
4. `locations_fix`
5. `locations_add MWL_*,BFD_Exterior,CD_Exterior1 explored=false start` (unexplored land only), or drop `explored=false` to fill in explored land too. Wait for `uw_check` to say `No operations queued`.
6. Save, then check with `locations_count MWL_*`.
