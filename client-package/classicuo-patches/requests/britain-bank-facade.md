# West Britain bank exterior pilot

The concept uses a slate roof, warm cut stone, tall leaded windows and a brass coin crest. Fit the design to the West Britain bank as a single architectural composition before producing its in-game layers.

## Map placement

Felucca preview command coordinates are `1420 1680 24`. The main building's brick and window statics span X 1423–1441 and Y 1680–1692, with an inset at the north end. The south wall is at Y 1692. It has windows at X 1427 and 1434 and a two-tile opening at X 1438–1439. The east wall has windows at Y 1686 and 1689. Confirm door entities and their states in the decoration data or a test client before aligning the doorway art.

ClassicUO projects one tile step as 22 pixels horizontally and 22 pixels vertically. Elevation contributes four vertical pixels per Z. Use this projection and the real footprint to lay out a roof, two visible façades and a detached entrance surround. Keep the opening clear for the live doors. The concept establishes the design palette and architectural details. Its perspective, centered doors and proportions need to be adapted to the map.

## Client integration

Use a map-scoped visual override keyed to the bank's actual static placements. Keep the server statics and collision geometry active. Collect an exact placement allowlist of the shell pieces to suppress when the replacement layers are available, using facet, X, Y, Z and static graphic. A graphic ID can also be used elsewhere in town, so a global art-ID substitution would affect other buildings.

Give the roof its own visibility group and each façade the appropriate depth anchors. Test actors walking in front of and behind both walls, opening either door leaf and entering and leaving the bank. Preserve the interior floor, furniture and vendor positions. When the roof hides, verify that the entrance and counter remain readable. If the new art is unavailable, render the existing shell.

Store the finished exterior layers next to the concept once the dimensions, cut lines and anchors are verified. Build the client patch from source per the repository's patch workflow.
