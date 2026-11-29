# Felucca Britain whole-building redraw

## Inventory

- [ ] Survey every permanent footprint with the Felucca map, Britain decoration file and vendor placements. Use Distribution/Data/Locations/felucca.json and Distribution/Data/Decoration/Britannia/britain.cfg.
- [ ] Record one row per site with district, name or coordinate, bounds, elevation, doors, roof groups, status and commit. Include unnamed buildings and separate locations of the same trade.
- [ ] Reconcile the footprints against map previews and account for any exclusions.

## Work order

- [ ] West Britain bank pilot. Concept drawn. Fit the shell at X 1423–1441, Y 1680–1692; keep the two-tile entrance at X 1438–1439 open for the live doors.
- [ ] West market. Fit the existing smithy concept to the surveyed forge. Continue with armorer, weaponsmith, provisioner and neighboring shops.
- [ ] Civic center and shop streets around 1475, 1645. Survey all banks, mint, healer, guild halls, guard posts, trades and other storefronts.
- [ ] Inns, taverns, bakeries, butcher shops and kitchens.
- [ ] Stables, docks and harbor. Include shipwrights, warehouses and waterfront outbuildings.
- [ ] Housing and workshops throughout town and the eastern suburbs near 1662, 1572.
- [ ] Farms near 1228, 1705, park near 1614, 1641 and cemetery near 1384, 1497.
- [ ] British Castle and approach near 1323, 1624 and 1401, 1625.
- [ ] Blackthorn Castle and approach near 1533, 1415 and 1523, 1456.
- [ ] Sweep the map and reconcile every surveyed footprint with a finished site or a recorded blocker.

## Repeat for each site

- [ ] Draw one complete exterior using the bank and smithy as style references. Keep silhouettes and signs distinct.
- [ ] Fit the artwork to the surveyed footprint, door tiles and elevations. Export separately anchored roof, façade and entrance layers so players can enter and the roof can hide.
- [ ] Record exact static placements to override in this location. Preserve doors, collision, interiors and shared graphics elsewhere. Fall back to existing art if the replacement is unavailable.
- [ ] Preview on the actual map. Test both door states, walking in front of and behind walls, roof visibility and access to NPCs and furniture.
- [ ] Commit original art under tools/worldart/buildings/<site>/ and record check results. Keep previews containing original client artwork local. Track client integration through the existing patch request workflow.

Use the bank to verify client integration before marking any building ready in game. If client testing is blocked, record it and continue artwork for the next surveyed site.
