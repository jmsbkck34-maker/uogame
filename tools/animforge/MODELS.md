# Shard models: how to add art

This folder (`tools/animforge/models/`) holds every custom model as PNG frames. Push new or updated models here. The shard owner's Claude session pulls them, builds them with AnimForge and deploys them.

## Adding a model

1. Make one folder per model: `tools/animforge/models/<model-name>/`.
2. Put a `model.json` in it, with a **body number from the table below that isn't taken**:
   ```json
   { "name": "Bard", "body": 1003, "kind": "monster", "anchor": [72, 82] }
   ```
3. Put the frames in `<action>/<direction>/01.png, 02.png ...`. The directions are `down`, `downleft`, `left`, `upleft` and `up`.
4. Check the model before pushing (from `tools/animforge`):
   `..\.venv\Scripts\python.exe animforge.py check --models models`
5. Commit only the model folder, then push. Don't commit the built files (`Distribution/ClientArt`); those are made at deploy.
6. To change a model, edit its frames in place and keep its body number.

The art rules (view, sizes, colours, transparency, actions for each kind) are in `README.md` here and in the owner's *Custom Models* guide.

## Rules

- **Original or licensed art only.** Never commit frames exported from Ultima Online (`animforge.py export` writes to `templates/`, which git ignores). Never commit art from another shard.
- **One body number per model.** Add every new model to the table below in the same commit.
- **Kinds:**
  - **`monster`:** creatures and NPCs.
  - **`animal`:** creatures with run, eat and similar actions.
  - **`people`:** a full player body, 35 actions including mounted ones. Worn equipment doesn't show on custom bodies.

## Body numbers

Only use numbers this table lists as free or reserved for your model. `animforge.py check` refuses the numbers the official client already uses.

| Body | Model folder | Kind | Used for |
|---|---|---|---|
| 1000 | gloom-wisp | monster | Test creature (`[add GloomWisp`) |
| 1001 | lantern-summoner | monster | Lantern Summoner creature; future Summoner mentor |
| 1002 | shapeshifter | monster | Future Shapeshifter mentor |
| 1003 | bard | monster | Future Bard mentor |
| 1004 | crafter | monster | Tobias, the Guild Artisan |
| 1005 | beastmaster | monster | Future Beastmaster mentor |
| 1006 | cleric | monster | Future Cleric mentor |
| 1010–1012 | (planned) | animal | Shapeshifter forms: moss wolf, bark bear, thorn drake |
| 1020–1024 | (planned) | monster | Mentors for Archmage, Bulwark, Warlord, Hunter, Assassin |
| 1026–1071 | **taken by the official client** (gargoyle weapons, armor, wings) | | **Never use**, except the free 1031, 1052, 1059–1061, which are kept spare |
| 1072 | preclass-human | people | Player body before choosing a class (live) |
| 1073 | lantern-summoner-people | people | Summoner player body prototype |
| 1076 | blacksmith-a | monster | Britain blacksmith vendor palette |
| 1077 | blacksmith-b | monster | Britain blacksmith vendor palette |
| 1078 | blacksmith-c | monster | Britain blacksmith vendor palette |
| 1079 | mage-a | monster | Britain mage vendor palette |
| 1080 | mage-b | monster | Britain mage vendor palette |
| 1081 | mage-c | monster | Britain mage vendor palette |
| 1082 | tailor-a | monster | Britain tailor vendor palette |
| 1083 | tailor-b | monster | Britain tailor vendor palette |
| 1084 | tailor-c | monster | Britain tailor vendor palette |
| 1085 | alchemist-a | monster | Britain alchemist vendor palette |
| 1086 | alchemist-b | monster | Britain alchemist vendor palette |
| 1087 | alchemist-c | monster | Britain alchemist vendor palette |
| Free | 1007–1009, 1013–1019, 1025, 1074–1075, 1088–1099 | | Use these for new models |
| up to 1099 | | | Highest allowed body number |
