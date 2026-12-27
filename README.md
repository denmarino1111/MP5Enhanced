# MP5 Enhanced

**SPT 5.0.0** · **Mod 2.0.2** · **Client + server** · **English / Русский**

Build a suppressed MP5K, pair a full-size MP5 with an integrated flashlight, or add a foregrip to the MP5SD. Peacekeeper sells all **11 parts individually at loyalty level 2**. The weapons in these screenshots are example builds.

![In-game view of a suppressed MP5K with a triangular stock, low-profile optic mount and vertical foregrip](docs/screenshots/mp5k.webp)

## Parts by platform

| Platform | New parts |
| --- | --- |
| MP5K | HK and B&T BT-20151-2-US stocks, 1913 adapter, B&T BT-21573, Midwest MI-SP89M and HKP VFG handguards, low-profile micro optic mount |
| MP5 | Black UTG PRO Extended M-LOK and SureFire 328LMF handguards |
| MP5SD | B&T Tri-Rail handguard with two side slots for tactical devices and a bottom slot for a foregrip |
| MP5, MP5K and MP5SD | HKP-40 straight 40-round magazine for 9×19 ammunition |

The MP5K also gains a muzzle slot and accepts the standard A2 and A3 stocks. The new stocks do not add a folding animation.

## Two ways to set up the MP5

### UTG PRO Extended

![In-game MP5 with the extended UTG handguard, straight HKP-40 magazine and suppressor](docs/screenshots/mp5-utg.webp)

The black UTG handguard has seven slots. Remove the separate receiver optic mount first, then attach the optic directly to the top rail. The straight magazine shown here is sold separately as **HKP-40**.

### SureFire 328LMF

![In-game MP5 with a fixed stock and a SureFire 328LMF handguard with its light below the muzzle](docs/screenshots/mp5-surefire.webp)

The light is built into the handguard. Use the game's tactical device toggle to switch it on or off. No separate light or mounting adapter is required.

## Install

1. Close the game and server. Back up your profile.
2. If upgrading, move both old `Denmarino.MP5K` folders outside SPT.
3. Extract the full release ZIP into the SPT folder containing `EscapeFromTarkov.exe`. Allow `BepInEx` and `SPT_Runtime` to merge with the existing directories.
4. Start the server and game. Open Peacekeeper at loyalty level 2 and look for the individual parts.

The **MP5K** folder names and internal plugin ID are intentional. They keep the updated name compatible with previous installations. GitHub's automatic source archives do not contain the game-ready bundles or compiled plugins.

No other third-party mods are required. Fika support is unverified. Mods that replace the same attachment slots or trader offers may conflict.

## Removing the mod

Restore a backup made before using this mod if possible. Custom items can persist in profiles and presets. With the server and game closed, remove only these folders.

- `BepInEx/plugins/Denmarino.MP5K`
- `SPT_Runtime/user/mods/Denmarino.MP5K`

## Building the binaries

This repository contains the source for both executable components. The 11 Unity bundles are data files in the distribution. No game files, profiles, SPT binaries or private keys are stored here.

Use .NET SDK 10.0.405 and the two package feeds in NuGet.config. Run from this directory with the checked-in package locks.

```sh
dotnet restore Server --locked-mode --configfile NuGet.config
dotnet restore Client --locked-mode --configfile NuGet.config
dotnet build Server -c Release --no-restore
dotnet build Client -c Release --no-restore
```

The outputs are `Server/bin/Release/net10.0/Denmarino.MP5K.Server.dll` and `Client/bin/Release/net10.0/Denmarino.MP5K.Client.dll`. To verify the binaries, compare their SHA-256 values with SHA256SUMS.txt. To test your build in game, replace just the two corresponding files in a private copy of the release. Do not copy the dependency DLLs from the build output.

## Development tests

The server test programs require local SPT 5.0.0 database files. Set `DB` to the database folder with templates/items.json, templates/handbook.json, templates/prices.json and the Peacekeeper trader assortment. Copy the 11 matching release bundles into `Assets/bundles` before building Integration. The following examples use Bash, Python 3 and .NET 10.

```sh
python3 ClientTests/prepare.py
dotnet run -c Release --project ClientTests
dotnet run -c Release --project LightTests
dotnet run -c Release --project Tests -- "$DB/templates/items.json" Assets/bundles.json
dotnet run -c Release --project Integration -- "$DB"
python3 Integration/negative.py dotnet Integration/bin/Release/net10.0 "$DB"
```

The client tests simulate Unity object lifecycles. The integration suite uses SPT item services and a subset of the database. Test in a clean game installation before publishing. Report the exact game and mod versions and any relevant error lines, with personal information removed.

## License and credits

The [MIT License](LICENSE) covers the MP5 Enhanced code, tests, build scripts and accompanying software documentation. Copyright (c) 2026 Denmarino.

The MIT grant excludes the game assets, Unity bundles, screenshots and artwork. Denmarino reserves all rights to the original models and textures. See [THIRD_PARTY.md](THIRD_PARTY.md) for asset origins and scope.

Development included AI assistance for implementation, porting, testing and documentation.
