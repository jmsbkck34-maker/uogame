# ClassicUO patches (shard client build)

The shard can ship its own build of ClassicUO's `cuo.dll` with these patches. ClassicUO is BSD 2-Clause:
keep its LICENSE.md with any client we distribute.

| Patch | What it does | Status |
|---|---|---|
| `classicuo-shard.patch` | Shows saddle horse body 1229 under shard player models when its animation is available. Mounted melee uses actions 26 and 29 for one-handed and two-handed attacks. | Client rebuild required |
| `classicuo-preclass-standing-equipment.patch` | Draws the equipped one- and two-handed items (weapon, shield) on the pre-class body 1072 while it stands. Walking, running, combat and mounted frames are unchanged (they have weapons drawn in). | Test build only, not shipped |
| (in `classicuo-shard.patch`) Bulwark held equipment pilot | Body 1075 standing: the helper's clean frames plus held weapon and shield sprites at per-facing grips (`ShardHeldEquipment.cs`, art from `requests/bulwark-equipment`, loaded from `ClassicUO/Data/Client/bulwark-equipment`). Other actions and bodies unchanged. | Test build: in the local test client, waiting for an in-game check |
| (in `classicuo-shard.patch`) Creation-screen picture | Human characters on the appearance screen show the large pre-class figure (`ShardCreationDoll.cs`, pictures from `tools/predoll`, loaded from `ClassicUO/Data/Client/creation-doll`) instead of the paperdoll body. The hidden paperdoll still takes the hair and colour choices. | Test build: waiting for a look in game |
| (in `classicuo-shard.patch`) Front-end screens | Our own sign-in, world list, character list, one-page character creation and message boxes (`ShardUi.cs`, `ShardLoginScreens.cs`, `ShardCharCreateGump.cs`, shard branch in `LoadingGump.cs`, hooks in `LoginScene.cs`). Pieces from `tools/loginui`, loaded from `ClassicUO/Data/Client/shard-ui`; without that folder the original screens show. | Local test client (30 Nov 23:24) and the installer |

ShardPack includes a world map and minimap palette derived from shard terrain and nature art, plus the shared in-game panel and button sprites. Rebuild the pack and the client to load both. The world map cache uses the palette content to pick the matching cached map.

## Rebuild

ClassicUO source revision: `ee79d7ebc1cc0e53ff84fe6cae17d389e2737f93` (the version in the client package, 1.1.0.347).
Needs the .NET 10 SDK and Visual Studio with the C++ tools.

```powershell
git clone --recursive https://github.com/ClassicUO/ClassicUO.git classicuo-src
cd classicuo-src
git checkout ee79d7ebc1cc0e53ff84fe6cae17d389e2737f93
git submodule update --init --recursive
git apply ..\uo-shard\client-package\classicuo-patches\*.patch
$env:PATH = "C:\Program Files (x86)\Microsoft Visual Studio\Installer;" + $env:PATH   # NativeAOT needs vswhere
dotnet publish src/ClassicUO.Client -c Release -p:NativeLib=Shared -p:OutputType=Library -r win-x64 -o ..\classicuo-build
```

Replace `ClassicUO\cuo.dll` in a client with `classicuo-build\cuo.dll`. The local test copy is
`uo-shard-client\My Shard Equipment Test`.
