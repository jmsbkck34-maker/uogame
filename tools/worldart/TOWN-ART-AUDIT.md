# Felucca town art audit

Map samples cover a 48×48 area around each configured landmark. Decoration counts cover matching repository configuration files. Counts are placements, including repeated uses of an ID. The check excludes named no-draw markers and static ID zero. An absent override may be intentional. Map samples can miss buildings outside the landmark areas.

| Town | Ground outside pack | Visible map statics outside pack | Decoration placements outside pack | Most frequent map gaps |
|---|---:|---:|---:|---|
| Britain | 12 | 0 | 0 | None |
| Buccaneers Den | 10 | 0 | 0 | None |
| Cove | 0 | 0 | 0 | None |
| Jhelom | 42 | 0 | 0 | None |
| Magincia | 0 | 0 | 3 | None |
| Minoc | 0 | 32 | 0 | unnamed 0x2F53 (6), unnamed 0x2F55 (6), unnamed 0x31B7 (4), unnamed 0x31B3 (3) |
| Moonglow | 0 | 0 | 0 | None |
| Nujel'm | 1 | 0 | 0 | None |
| Ocllo | 0 | 0 | 0 | None |
| Serpents Hold | 0 | 0 | 0 | None |
| Skara Brae | 0 | 0 | 0 | None |
| Trinsic | 8 | 0 | 0 | None |
| Vesper | 0 | 0 | 0 | None |
| Wind | 5 | 0 | 0 | None |
| Yew | 4 | 0 | 0 | None |
| Delucia | 0 | 0 | 0 | None |
| Papua | 0 | 0 | 0 | None |

## Magincia at 3681, 2205

The open area and surviving columns are in the base map. The Britannia and Felucca Magincia decoration configurations supply additional furnishings and ruins. Dirt patches and grass bands are separate visual blending work, independent of missing static IDs.

## Audit follow-up

The wider audit added 30 visible static overrides, bringing Round 9 to 186. Uncovered ground placements in these samples use 0x0002 (NODRAW). The remaining static IDs are excluded below.

| Static ID | Reason |
|---|---|
| 0x4000 | Wearable, outside the town art scope |
| 0x1014 | Source sprite is entirely transparent |
| 0x1018 | Invisible marker |
| 0x2F53 | Source sprite is entirely transparent |
| 0x31B3 | Source sprite is entirely transparent |
| 0x31B7 | Source sprite is entirely transparent |
| 0x31B8 | Source sprite is entirely transparent |
| 0x2F55 | Source sprite is entirely transparent |
| 0x31B6 | Source sprite is entirely transparent |
| 0x2F50 | Source sprite is entirely transparent |
| 0x31B4 | Source sprite is entirely transparent |
| 0x31B9 | Source sprite is entirely transparent |
| 0x3B63 | Source sprite is entirely transparent |
| 0x2F54 | Source sprite is entirely transparent |
| 0x31B5 | Source sprite is entirely transparent |
| 0x3B66 | Source sprite is entirely transparent |
| 0x3B65 | Source sprite is entirely transparent |
