# Gear art list: the shard's own weapons, armour and shields

The game now has 12 weapons, 4 armour types (leather, studded leather, chainmail, plate) and 3 shields
(see `tools/design/WEAPON-SET.md` and `ARMOR-SET.md`). This list replaces the weapon and armour parts of
**0 of 168 pictures to draw** (168 already done).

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
| broadsword (`Broadsword`) | 0x0F5E done, 0x0F5F done | 0xC5BA (50618) done | 0xECCA (60618) done |
| double axe (`DoubleAxe`) | 0x0F4B done, 0x0F4C done | 0xC5CA (50634) done | 0xECDA (60634) done |

## Weapons: Macing

| Piece | Ground / pack (both facings) | Paperdoll male | Paperdoll female |
|---|---|---|---|
| quarter staff (`QuarterStaff`) | 0x0E89 done, 0x0E8A done | 0xC5D8 (50648) done | 0xECE8 (60648) done |
| mace (`Mace`) | 0x0F5C done, 0x0F5D done | 0xC5C7 (50631) done | 0xECD7 (60631) done |
| war hammer (`WarHammer`) | 0x1439 done, 0x1438 done | 0xC5D6 (50646) done | 0xECE6 (60646) done |

## Weapons: Fencing

| Piece | Ground / pack (both facings) | Paperdoll male | Paperdoll female |
|---|---|---|---|
| dagger (`Dagger`) | 0x0F52 done, 0x0F51 done | 0xC5BE (50622) done | 0xECCE (60622) done |
| kryss (`Kryss`) | 0x1401 done, 0x1400 done | 0xC5C6 (50630) done | 0xECD6 (60630) done |
| spear (`Spear`) | 0x0F62 done, 0x0F63 done | 0xC5D1 (50641) done | 0xECE1 (60641) done |

## Weapons: Archery

| Piece | Ground / pack (both facings) | Paperdoll male | Paperdoll female |
|---|---|---|---|
| bow (`Bow`) | 0x13B2 done, 0x13B1 done | 0xC5D9 (50649) done | 0xECE9 (60649) done |
| crossbow (`Crossbow`) | 0x0F50 done, 0x0F4F done | 0xC5DB (50651) done | 0xECEB (60651) done |
| heavy crossbow (`HeavyCrossbow`) | 0x13FD done, 0x13FC done | 0xC5B8 (50616) done | 0xECC8 (60616) done |

## Armour: Leather

| Piece | Ground / pack (both facings) | Paperdoll male | Paperdoll female |
|---|---|---|---|
| leather cap (`LeatherCap`) | 0x1DB9 done, 0x1DBA done | 0xC580 (50560) done | 0xEC90 (60560) done |
| leather gorget (`LeatherGorget`) | 0x13C7 done | 0xC572 (50546) done | 0xEC82 (60546) done |
| leather gloves (`LeatherGloves`) | 0x13C6 done | 0xC571 (50545) done | 0xEC81 (60545) done |
| leather arms (`LeatherArms`) | 0x13CD done, 0x13C5 done | 0xC570 (50544) done | 0xEC80 (60544) done |
| leather legs (`LeatherLegs`) | 0x13CB done, 0x13D2 done | 0xC56F (50543) done | 0xEC7F (60543) done |
| leather chest (`LeatherChest`) | 0x13CC done, 0x13D3 done | 0xC56E (50542) done | 0xEC7E (60542) done |
| female leather chest (`FemaleLeatherChest`) | 0x1C06 done, 0x1C07 done | 0xC6EB (50923) done | 0xEDFB (60923) done |
| leather bustier arms (`LeatherBustierArms`) | 0x1C0A done, 0x1C0B done | 0xC6EC (50924) done | 0xEDFC (60924) done |
| leather shorts (`LeatherShorts`) | 0x1C00 done, 0x1C01 done | 0xC6EF (50927) done | 0xEDFF (60927) done |
| leather skirt (`LeatherSkirt`) | 0x1C08 done, 0x1C09 done | 0xC6EE (50926) done | 0xEDFE (60926) done |

## Armour: Studded leather

| Piece | Ground / pack (both facings) | Paperdoll male | Paperdoll female |
|---|---|---|---|
| studded gorget (`StuddedGorget`) | 0x13D6 done | 0xC55D (50525) done | 0xEC6D (60525) done |
| studded gloves (`StuddedGloves`) | 0x13D5 done, 0x13DD done | 0xC55C (50524) done | 0xEC6C (60524) done |
| studded arms (`StuddedArms`) | 0x13DC done, 0x13D4 done | 0xC55B (50523) done | 0xEC6B (60523) done |
| studded legs (`StuddedLegs`) | 0x13DA done, 0x13E1 done | 0xC55A (50522) done | 0xEC6A (60522) done |
| studded chest (`StuddedChest`) | 0x13DB done, 0x13E2 done | 0xC559 (50521) done | 0xEC69 (60521) done |
| female studded chest (`FemaleStuddedChest`) | 0x1C02 done, 0x1C03 done | 0xC6E9 (50921) done | 0xEDF9 (60921) done |
| studded bustier arms (`StuddedBustierArms`) | 0x1C0C done, 0x1C0D done | 0xC6ED (50925) done | 0xEDFD (60925) done |

## Armour: Chainmail

| Piece | Ground / pack (both facings) | Paperdoll male | Paperdoll female |
|---|---|---|---|
| chain coif (`ChainCoif`) | 0x13BB done, 0x13C0 done | 0xC581 (50561) done | 0xEC91 (60561) done |
| chainmail gloves (`RingmailGloves`) | 0x13EB done, 0x13F2 done | 0xC571 (50545) done | 0xEC81 (60545) done |
| chainmail sleeves (`RingmailArms`) | 0x13EE done, 0x13EF done | 0xC576 (50550) done | 0xEC86 (60550) done |
| chain legs (`ChainLegs`) | 0x13BE done, 0x13C3 done | 0xC56C (50540) done | 0xEC7C (60540) done |
| chain chest (`ChainChest`) | 0x13BF done, 0x13C4 done | 0xC56A (50538) done | 0xEC7A (60538) done |

## Armour: Plate

| Piece | Ground / pack (both facings) | Paperdoll male | Paperdoll female |
|---|---|---|---|
| plate helm (`PlateHelm`) | 0x1412 done | 0xC583 (50563) done | 0xEC93 (60563) done |
| plate gorget (`PlateGorget`) | 0x1413 done | 0xC563 (50531) done | 0xEC73 (60531) done |
| plate gloves (`PlateGloves`) | 0x1414 done, 0x1418 done | 0xC562 (50530) done | 0xEC72 (60530) done |
| plate arms (`PlateArms`) | 0x1410 done, 0x1417 done | 0xC560 (50528) done | 0xEC70 (60528) done |
| plate legs (`PlateLegs`) | 0x1411 done, 0x141A done | 0xC561 (50529) done | 0xEC71 (60529) done |
| plate chest (`PlateChest`) | 0x1415 done, 0x1416 done | 0xC55F (50527) done | 0xEC6F (60527) done |
| female plate chest (`FemalePlateChest`) | 0x1C04 done, 0x1C05 done | 0xC6EA (50922) done | 0xEDFA (60922) done |

## Shields

| Piece | Ground / pack (both facings) | Paperdoll male | Paperdoll female |
|---|---|---|---|
| buckler (`Buckler`) | 0x1B73 done | 0xC593 (50579) done | 0xECA3 (60579) done |
| metal kite shield (`MetalKiteShield`) | 0x1B74 done | 0xC595 (50581) done | 0xECA5 (60581) done |
| heater shield (`HeaterShield`) | 0x1B76 done | 0xC596 (50582) done | 0xECA6 (60582) done |

