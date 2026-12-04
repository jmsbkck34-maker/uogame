# Round 4 item layers

| Body | Model folder | Item mapping |
| --- | --- | --- |
| 2028 | preclass-drawn-staff-male | Quarter Staff and caster staves |
| 2030 | preclass-drawn-bow-male | Bow |
| 2032 | preclass-drawn-axe-male | Double Axe |
| 2034 | preclass-drawn-blade-male | Dagger and Kryss |

Each layer matches the 1,020 male pose slots, with transparent frames for unsupported actions. All canvases are 144 x 112 with anchor [72, 82]. Use the same layers for the male plain figure, armor sets and robe.

The older 2D grip coordinates cover common armed movements and the one-hand attack. Two-handed, bow, hit and riding grips use estimates from the original poses. In the client, check both hands, rear facings, mounted attacks and whether any old weapon pixels are baked into the underlying body. Some guide poses include rough weapon art. This art drop does not change body or item mappings.
