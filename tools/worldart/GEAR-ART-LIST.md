# Gear art list: the shard's own weapons, armour and shields

The game now has 12 weapons, 4 armour types (leather, studded leather, chainmail, plate) and 3 shields
(see `tools/design/WEAPON-SET.md` and `ARMOR-SET.md`). This list replaces the weapon and armour parts of
**102 of 168 pictures to draw** (66 already done).

round 14 in GAME-ART-LIST.md: **only these pieces need drawing**; everything else turns into one of them.

For each piece:
- **Ground / pack**: object art in `tools/worldart/static/0xNNNN.png`, one per facing (the item turned
  the other way). Same size as the original, hard alpha, the shard's palette.
- **Paperdoll**: interface art in `tools/shardpack/gumps/0xNNNN.png`: how it looks worn on the paperdoll,
  male and female versions. Draw them with the ground picture so they match.
- A whole set (all leather pieces, all plate) should read as one set: same colours, trim and rivets.
- Weapons are also shown in the character's hand in the world (held-weapon animation); that comes later,
  with the class models.

## Weapons: Swords

| Piece | Ground / pack (both facings) | Paperdoll male | Paperdoll female |
|---|---|---|---|
| katana (`Katana`) | 0x13FF done, 0x13FE done | 0xC5C3 (50627) done | 0xECD3 (60627) done |
| broadsword (`Broadsword`) | 0x0F5E done, 0x0F5F done | 0xC5BA (50618) | 0xECCA (60618) |
| double axe (`DoubleAxe`) | 0x0F4B done, 0x0F4C done | 0xC5CA (50634) | 0xECDA (60634) |

## Weapons: Macing

| Piece | Ground / pack (both facings) | Paperdoll male | Paperdoll female |
|---|---|---|---|
| quarter staff (`QuarterStaff`) | 0x0E89 done, 0x0E8A done | 0xC5D8 (50648) | 0xECE8 (60648) |
| mace (`Mace`) | 0x0F5C done, 0x0F5D done | 0xC5C7 (50631) | 0xECD7 (60631) |
| war hammer (`WarHammer`) | 0x1439 done, 0x1438 done | 0xC5D6 (50646) | 0xECE6 (60646) |

## Weapons: Fencing

| Piece | Ground / pack (both facings) | Paperdoll male | Paperdoll female |
|---|---|---|---|
| dagger (`Dagger`) | 0x0F52 done, 0x0F51 done | 0xC5BE (50622) | 0xECCE (60622) |
| kryss (`Kryss`) | 0x1401 done, 0x1400 done | 0xC5C6 (50630) | 0xECD6 (60630) |
| spear (`Spear`) | 0x0F62 done, 0x0F63 done | 0xC5D1 (50641) | 0xECE1 (60641) |

## Weapons: Archery

| Piece | Ground / pack (both facings) | Paperdoll male | Paperdoll female |
|---|---|---|---|
| bow (`Bow`) | 0x13B2 done, 0x13B1 done | 0xC5D9 (50649) | 0xECE9 (60649) |
| crossbow (`Crossbow`) | 0x0F50 done, 0x0F4F done | 0xC5DB (50651) | 0xECEB (60651) |
| heavy crossbow (`HeavyCrossbow`) | 0x13FD done, 0x13FC done | 0xC5B8 (50616) | 0xECC8 (60616) |

## Armour: Leather

| Piece | Ground / pack (both facings) | Paperdoll male | Paperdoll female |
|---|---|---|---|
| leather cap (`LeatherCap`) | 0x1DB9 done, 0x1DBA done | 0xC580 (50560) | 0xEC90 (60560) |
| leather gorget (`LeatherGorget`) | 0x13C7 done | 0xC572 (50546) | 0xEC82 (60546) |
| leather gloves (`LeatherGloves`) | 0x13C6 done | 0xC571 (50545) | 0xEC81 (60545) |
| leather arms (`LeatherArms`) | 0x13CD done, 0x13C5 done | 0xC570 (50544) | 0xEC80 (60544) |
| leather legs (`LeatherLegs`) | 0x13CB done, 0x13D2 done | 0xC56F (50543) | 0xEC7F (60543) |
| leather chest (`LeatherChest`) | 0x13CC done, 0x13D3 done | 0xC56E (50542) | 0xEC7E (60542) |
| female leather chest (`FemaleLeatherChest`) | 0x1C06, 0x1C07 | 0xC6EB (50923) | 0xEDFB (60923) |
| leather bustier arms (`LeatherBustierArms`) | 0x1C0A, 0x1C0B | 0xC6EC (50924) | 0xEDFC (60924) |
| leather shorts (`LeatherShorts`) | 0x1C00, 0x1C01 | 0xC6EF (50927) | 0xEDFF (60927) |
| leather skirt (`LeatherSkirt`) | 0x1C08, 0x1C09 | 0xC6EE (50926) | 0xEDFE (60926) |

## Armour: Studded leather

| Piece | Ground / pack (both facings) | Paperdoll male | Paperdoll female |
|---|---|---|---|
| studded gorget (`StuddedGorget`) | 0x13D6 done | 0xC55D (50525) | 0xEC6D (60525) |
| studded gloves (`StuddedGloves`) | 0x13D5 done, 0x13DD done | 0xC55C (50524) | 0xEC6C (60524) |
| studded arms (`StuddedArms`) | 0x13DC done, 0x13D4 done | 0xC55B (50523) | 0xEC6B (60523) |
| studded legs (`StuddedLegs`) | 0x13DA, 0x13E1 done | 0xC55A (50522) | 0xEC6A (60522) |
| studded chest (`StuddedChest`) | 0x13DB done, 0x13E2 done | 0xC559 (50521) | 0xEC69 (60521) |
| female studded chest (`FemaleStuddedChest`) | 0x1C02, 0x1C03 | 0xC6E9 (50921) | 0xEDF9 (60921) |
| studded bustier arms (`StuddedBustierArms`) | 0x1C0C, 0x1C0D | 0xC6ED (50925) | 0xEDFD (60925) |

## Armour: Chainmail

| Piece | Ground / pack (both facings) | Paperdoll male | Paperdoll female |
|---|---|---|---|
| chain coif (`ChainCoif`) | 0x13BB done, 0x13C0 done | 0xC581 (50561) | 0xEC91 (60561) |
| chainmail gloves (`RingmailGloves`) | 0x13EB done, 0x13F2 done | 0xC571 (50545) | 0xEC81 (60545) |
| chainmail sleeves (`RingmailArms`) | 0x13EE done, 0x13EF done | 0xC576 (50550) | 0xEC86 (60550) |
| chain legs (`ChainLegs`) | 0x13BE done, 0x13C3 done | 0xC56C (50540) | 0xEC7C (60540) |
| chain chest (`ChainChest`) | 0x13BF done, 0x13C4 done | 0xC56A (50538) | 0xEC7A (60538) |

## Armour: Plate

| Piece | Ground / pack (both facings) | Paperdoll male | Paperdoll female |
|---|---|---|---|
| plate helm (`PlateHelm`) | 0x1412 done | 0xC583 (50563) | 0xEC93 (60563) |
| plate gorget (`PlateGorget`) | 0x1413 done | 0xC563 (50531) | 0xEC73 (60531) |
| plate gloves (`PlateGloves`) | 0x1414 done, 0x1418 done | 0xC562 (50530) | 0xEC72 (60530) |
| plate arms (`PlateArms`) | 0x1410 done, 0x1417 done | 0xC560 (50528) | 0xEC70 (60528) |
| plate legs (`PlateLegs`) | 0x1411 done, 0x141A done | 0xC561 (50529) | 0xEC71 (60529) |
| plate chest (`PlateChest`) | 0x1415 done, 0x1416 done | 0xC55F (50527) | 0xEC6F (60527) |
| female plate chest (`FemalePlateChest`) | 0x1C04, 0x1C05 | 0xC6EA (50922) | 0xEDFA (60922) |

## Shields

| Piece | Ground / pack (both facings) | Paperdoll male | Paperdoll female |
|---|---|---|---|
| buckler (`Buckler`) | 0x1B73 done | 0xC593 (50579) | 0xECA3 (60579) |
| metal kite shield (`MetalKiteShield`) | 0x1B74 done | 0xC595 (50581) | 0xECA5 (60581) |
| heater shield (`HeaterShield`) | 0x1B76 | 0xC596 (50582) | 0xECA6 (60582) |

