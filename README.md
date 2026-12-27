# MP5 Enhanced

SPT 5.0.0 · v2.0.2 · client and server

This mod adds 11 individual parts for the HK MP5 family to Peacekeeper at loyalty level 2. The MP5K gains muzzle attachment support and additional stock options. Item descriptions are provided in English and Russian.

| Platform | Parts |
| --- | --- |
| MP5K | HK and B&T stocks, 1913 adapter, B&T BT-21573, Midwest MI-SP89M and HKP VFG handguards, low-profile micro optic mount |
| MP5 | SureFire 328LMF with an integrated light and black UTG PRO Extended M-LOK handguard |
| MP5SD | B&T Tri-Rail with a foregrip slot below and tactical slots on both sides |
| MP5 family | HKP-40 straight 9×19 magazine |

The internal plugin ID and installation folders retain the MP5K identifier to keep upgrades compatible.

## Install

1. Close the game and server. Back up your profile.
2. If upgrading from a test build, move both old Denmarino.MP5K folders outside the game directory.
3. Extract the full release ZIP into the SPT 5.0.0 folder containing EscapeFromTarkov.exe. Both BepInEx and SPT_Runtime should merge with existing directories.
4. Start the server and game. Check Peacekeeper LL2 for the individual parts.

Use the game's tactical device toggle for the 328LMF. Its lamp is built in. Remove the separate receiver optic mount before installing the UTG and attach the optic to the handguard. The two stock models do not introduce a folding animation. No other third-party mods are required. Fika support is unverified.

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

## Credits

Development included AI assistance for implementation, porting, testing and documentation. See LICENSE and THIRD_PARTY.md for scope and asset provenance.
