# AnimForge

Packs drawn PNG frames into new creature and NPC models for the shard (`anim7.idx` / `anim7.mul` plus a Bodyconv addition and the server's body table entries). No Ultima Online file is changed or shipped.

- `animmul.py`: reads and writes the UO animation format.
- `animforge.py`: the `export`, `build` and `check` commands.
- `placeholder_wisp.py`: draws the Gloom Wisp test model (body 1000).
- `models/`: one folder per model; this folder is the source of truth.

The artist guide (frame rules, folder layout, actions) is in `Custom Models.md` in the shard docs folder. Running the tool needs Pillow: `tools\.venv\Scripts\python.exe` has it.

Build:

```
..\.venv\Scripts\python.exe animforge.py build --models models --out ..\..\Distribution\ClientArt --bodytable ..\..\Distribution\Data\bodyTable.cfg
```

After building, restart the server (body table) and rebuild the client package (`client-package\build-client.ps1`), which copies `Distribution\ClientArt`.
