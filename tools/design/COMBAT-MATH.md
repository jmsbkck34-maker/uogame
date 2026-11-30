# Combat maths: how long fights take

Settings tried: player damage 100%, monster damage 100%, swing speed 100%, hit chance 0-100%. Made by `combat_math.py`.

**Seconds for a GM fighter (100 Str/Dex, GM skill, Tactics, Anatomy) to kill the creature** with each weapon,
counting misses and armour. Then how much damage per second the creature does to that player in decent
armour, and the seconds it needs to kill a 100-hit-point player who doesn't heal. Spells are not counted
(creatures marked *casts* hit harder than shown).

| Creature | HP | Armour | Katana | Broadsword | DoubleAxe | QuarterStaff | Mace | WarHammer | Dagger | Kryss | Spear | Bow | Crossbow | HeavyCrossbow | Its DPS | Kills you in | |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Orc | 65 | 28 | 4 | 5 | 4 | 5 | 5 | 4 | 6 | 5 | 4 | 6 | 6 | 6 | 0.7 | 137 s |  |
| Lizardman | 65 | 28 | 4 | 5 | 4 | 5 | 5 | 4 | 6 | 5 | 4 | 6 | 6 | 6 | 0.7 | 135 s |  |
| Troll | 114 | 40 | 8 | 8 | 8 | 8 | 9 | 8 | 13 | 9 | 8 | 11 | 11 | 11 | 1.1 | 88 s |  |
| Ettin | 90 | 38 | 6 | 6 | 6 | 6 | 6 | 6 | 9 | 7 | 6 | 8 | 8 | 8 | 1.1 | 88 s |  |
| Ogre Lord | 514 | 50 | 50 | 50 | 46 | 50 | 50 | 45 | 78 | 55 | 49 | 64 | 64 | 62 | 7.8 | 13 s |  |
| Lich | 112 | 50 | 5 | 5 | 5 | 5 | 5 | 5 | 9 | 6 | 5 | 7 | 7 | 7 | 1.3 | 74 s | casts |
| Wyvern | 133 | 40 | 11 | 11 | 10 | 11 | 11 | 10 | 16 | 12 | 10 | 14 | 14 | 14 | 3.0 | 34 s |  |
| Dragon | 486 | 60 | 48 | 47 | 43 | 47 | 47 | 42 | 78 | 53 | 46 | 60 | 59 | 57 | 6.9 | 14 s |  |
| Balron | 652 | 90 | 42 | 39 | 34 | 40 | 39 | 33 | 84 | 46 | 38 | 47 | 46 | 43 | 10.1 | 10 s | casts |
| Ancient Wyrm | 684 | 70 | 38 | 37 | 33 | 37 | 37 | 32 | 66 | 42 | 36 | 46 | 45 | 43 | 12.1 | 8 s | casts |
