# Models from a Scenario 3D model (the Dragon, 1 Dec 2026)

1. Scenario: design picture (GPT Image 2.5, our style sheet as reference), then **Idol Max Turbo** with
   `rig: true, animations: [walk, idle]` (25 credits) -> rigged GLB. The Dragon's is in
   `OneDrive\Documents\UO Shard Art\Dragon and Drake 2026-12-01\dragon-rigged.glb`.
2. `setup_from_glb.py` (Blender, background): loads `../model-template.blend`, swaps the placeholder for the GLB,
   scales it (2.7 for the Dragon), feet on the floor, idle -> `stand`; saves a scene.
       blender-launcher.exe -b ../model-template.blend --python setup_from_glb.py -- <log> <glb> <outdir> 2.7 -45
3. `dragon_actions.py` (Blender, on that scene): turns it to face the camera (glTF objects use quaternions: the
   script switches to XYZ first), builds attack1 / cast / gethit1 / die1 by posing the neck, wing and root bones
   from the idle pose, and with `full` renders every action in the 5 directions.
       blender-launcher.exe -b <outdir>/dragon-scene.blend --python dragon_actions.py -- <log> <render dir> full
   Bone names are the Dragon's (bone_3-7 neck, 19-21 / 26-28 wings, bone_0 root): check them for another model.
4. `../../pixel_finish.py <render dir> ../../models/<folder> --name .. --body .. --anchor 128 176`
   (hard edges, 1 px outline, one 64-colour palette). The Drake: renders shrunk to 50% first, then
   `../../recolour_model.py` (red -> bronze-green, belly and horns kept).
5. `animforge.py build` as usual.

Blender prints nothing to the console here: each script writes its log file (first argument).
