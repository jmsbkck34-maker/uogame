# Felucca town art audit

The map pass covers configured Felucca town regions and their direct child rectangles, plus 72×72 landmark areas. Decoration counts cover matching repository configuration files. Counts are placements, including repeated uses of an ID. The check excludes named no-draw markers and static ID zero. An absent override may be intentional. Streets outside these configured areas are outside this count.

| Town | Ground outside pack | Visible map statics outside pack | Decoration placements outside pack | Most frequent map gaps |
|---|---:|---:|---:|---|
| Britain | 87 | 0 | 0 | None |
| Buccaneers Den | 10 | 0 | 0 | None |
| Cove | 4 | 0 | 0 | None |
| Jhelom | 68 | 0 | 0 | None |
| Magincia | 0 | 0 | 3 | None |
| Minoc | 0 | 67 | 0 | unnamed 0x2F53 (13), unnamed 0x2F55 (8), unnamed 0x31B7 (5), unnamed 0x31B3 (4) |
| Moonglow | 68 | 0 | 0 | None |
| Nujel'm | 30 | 0 | 0 | None |
| Ocllo | 0 | 0 | 0 | None |
| Serpents Hold | 0 | 0 | 0 | None |
| Skara Brae | 0 | 0 | 0 | None |
| Trinsic | 8 | 0 | 0 | None |
| Vesper | 38 | 0 | 0 | None |
| Wind | 19 | 0 | 0 | None |
| Yew | 7 | 0 | 0 | None |
| Delucia | 0 | 33 | 0 | unnamed 0x3BAA (1), unnamed 0x3BA5 (1), unnamed 0x3B92 (1), unnamed 0x3B91 (1) |
| Papua | 0 | 0 | 0 | None |

## Magincia at 3681, 2205

The open area and surviving columns are in the base map. The Britannia and Felucca Magincia decoration configurations supply additional furnishings and ruins. Dirt patches and grass bands are separate visual blending work, independent of missing static IDs.

## Audit follow-up

Round 9 covers 204 visible IDs from the town audit. The town-region sweep added 12 pieces. The remaining static IDs are excluded below.

| Static ID | Reason |
|---|---|
| 0x4000 | Wearable, outside the town art scope |
| 0x1014 | Source sprite is entirely transparent |
| 0x1018 | Invisible marker |
| 0x2F53 | Source sprite is entirely transparent |
| 0x2F55 | Source sprite is entirely transparent |
| 0x2F54 | Source sprite is entirely transparent |
| 0x2F4C | Source sprite is entirely transparent |
| 0x2F4B | Source sprite is entirely transparent |
| 0x31BA | Source sprite is entirely transparent |
| 0x31B2 | Source sprite is entirely transparent |
| 0x31B0 | Source sprite is entirely transparent |
| 0x31B1 | Source sprite is entirely transparent |
| 0x31BB | Source sprite is entirely transparent |
| 0x31BC | Source sprite is entirely transparent |
| 0x3B63 | Source sprite is entirely transparent |
| 0x2F4E | Source sprite is entirely transparent |
| 0x31B5 | Source sprite is entirely transparent |
| 0x31B4 | Source sprite is entirely transparent |
| 0x2F51 | Source sprite is entirely transparent |
| 0x2F50 | Source sprite is entirely transparent |
| 0x31B3 | Source sprite is entirely transparent |
| 0x31B7 | Source sprite is entirely transparent |
| 0x31B6 | Source sprite is entirely transparent |
| 0x31B9 | Source sprite is entirely transparent |
| 0x2F4A | Source sprite is entirely transparent |
| 0x2F49 | Source sprite is entirely transparent |
| 0x2F48 | Source sprite is entirely transparent |
| 0x31B8 | Source sprite is entirely transparent |
| 0x2F52 | Source sprite is entirely transparent |
| 0x3B66 | Source sprite is entirely transparent |
| 0x3B65 | Source sprite is entirely transparent |
| 0x3BAA | Source sprite is entirely transparent |
| 0x3BA5 | Source sprite is entirely transparent |
| 0x3B92 | Source sprite is entirely transparent |
| 0x3B91 | Source sprite is entirely transparent |
| 0x3B90 | Source sprite is entirely transparent |
| 0x3B8F | Source sprite is entirely transparent |
| 0x3B8D | Source sprite is entirely transparent |
| 0x3B8C | Source sprite is entirely transparent |
| 0x3B8B | Source sprite is entirely transparent |
| 0x3B8A | Source sprite is entirely transparent |
| 0x3B88 | Source sprite is entirely transparent |
| 0x3B87 | Source sprite is entirely transparent |
| 0x3B86 | Source sprite is entirely transparent |
| 0x3B85 | Source sprite is entirely transparent |
| 0x3B8E | Source sprite is entirely transparent |
| 0x3B89 | Source sprite is entirely transparent |
| 0x3B84 | Source sprite is entirely transparent |
| 0x3BAD | Source sprite is entirely transparent |
| 0x3BAC | Source sprite is entirely transparent |
| 0x3BAB | Source sprite is entirely transparent |
| 0x3BA9 | Source sprite is entirely transparent |
| 0x3BA8 | Source sprite is entirely transparent |
| 0x3BA7 | Source sprite is entirely transparent |
| 0x3BA6 | Source sprite is entirely transparent |
| 0x3BA4 | Source sprite is entirely transparent |
| 0x3BA3 | Source sprite is entirely transparent |
| 0x3BA2 | Source sprite is entirely transparent |
| 0x3BA1 | Source sprite is entirely transparent |
| 0x3BA0 | Source sprite is entirely transparent |
| 0x3B96 | Source sprite is entirely transparent |
| 0x3B95 | Source sprite is entirely transparent |
| 0x3B94 | Source sprite is entirely transparent |
| 0x3B93 | Source sprite is entirely transparent |

## Ground coverage follow-up

Six road shoulder IDs in Britain, Nujel'm and Yew received original paving-to-soil transitions. Their client slope textures contained a placeholder and they had no flat sprite. The NODRAW marker 0x0002 remains excluded.
