"""Renders a rigged 3D character into pre-class people frames (tools/animforge/models/<model>/<action>/<dir>/NN.png).

    C:/Users/jmsbl/.cache/spritecast/venv/Scripts/python.exe tools/animforge/render3d.py SPEC.json [--only action,...] [--preview out.png]

SPEC (JSON):
  "character": the rigged model - a Mixamo "With Skin" FBX, or a GLB (a model without bones renders as a statue)
  "texture_from": optional GLB whose base-colour texture goes on the character (Mixamo drops it)
  "out": the model folder to write (tools/animforge/models/...)
  "layer": optional - write only the pixels that differ from this other rendered model folder (an armour layer)
  "actions": {"walk_unarmed": {"clip": "walk.fbx", "frames": 8, "t0": 0, "t1": null}, "stand": {"clip": null, "frames": 1}, ...}
  "height_px": figure height in pixels (60), "pitch": camera degrees down (30), "scale": supersampling (4)

The camera is UO's: orthographic, looking down at "pitch", five facings (down = toward the viewer's lower right, then
downleft, left, upleft, up; the client mirrors the rest). Feet on (72, 82) of a 144 x 112 frame. Each frame is rendered at
"scale" times the size, shrunk by averaging, its alpha made hard and a 1 px dark outline added (the shard's sprite look).
Mixamo files stay out of git (see .gitignore): only the rendered frames are kept.
"""
import argparse, base64, http.server, json, sys, tempfile, threading
from pathlib import Path

from PIL import Image

SC = Path.home() / ".claude/plugins/cache/spritecast/spritecast/0.34.8/skills/spritecast/scripts"
sys.path.insert(0, str(SC))
import browser as BROWSER  # noqa: E402

HERE = Path(__file__).resolve().parent
DIRS = ["down", "downleft", "left", "upleft", "up"]
W, H, AX, AY = 144, 112, 72, 82
FIG = 71  # figure height in px (pixel thresholds below are for this size)
OUTLINE = (26, 16, 18, 255)

PAGE = r"""<!doctype html><html><head><meta charset="utf-8">
<script type="importmap">{"imports": {"three": "/sc/vendor/three/three.module.js", "three/addons/": "/sc/vendor/three/addons/"}}</script>
</head><body style="margin:0"><script type="module">
import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { FBXLoader } from 'three/addons/loaders/FBXLoader.js';
let R, scene, model, mixer, clips = {}, heightM = 1.75; const bones = {}; let morph = null; const rest = [];
const load = async (url) => url.endsWith('.fbx') ? await new FBXLoader().loadAsync(url) : (await new GLTFLoader().loadAsync(url)).scene;
// an armoured model sized by the plain body's skeleton, not its own outline (a helmet crest made it taller, so it was
// shrunk and the body showed through); then its surface pushed out a little, so armour sits on top of the body
const boneAt = (root, re) => { let p = null; root.updateMatrixWorld(true);
  root.traverse((b) => { if (!p && b.isBone && re.test(b.name)) p = b.getWorldPosition(new THREE.Vector3()); }); return p; };
async function fitTo(url, h, inflate, headInflate) {
  const ref = await load(url); ref.updateMatrixWorld(true);
  const rb = new THREE.Box3().setFromObject(ref); ref.scale.multiplyScalar(h / (rb.max.y - rb.min.y)); ref.updateMatrixWorld(true);
  const rb2 = new THREE.Box3().setFromObject(ref), rc = rb2.getCenter(new THREE.Vector3());
  ref.position.set(-rc.x, -rb2.min.y, -rc.z); ref.updateMatrixWorld(true);
  const HEAD = /HeadTop_End$/, HIPS = /Hips$/;
  const rh = boneAt(ref, HEAD), rp = boneAt(ref, HIPS), mh = boneAt(model, HEAD), mp = boneAt(model, HIPS);
  if (!rh || !rp || !mh || !mp) { console.log('fit: bones missing'); return; }
  model.scale.multiplyScalar((rh.y - rp.y) / (mh.y - mp.y)); model.updateMatrixWorld(true);
  model.position.add(rp.clone().sub(boneAt(model, HIPS))); model.updateMatrixWorld(true);
  if (inflate) {
    const ws = model.getWorldScale(new THREE.Vector3()).x;
    model.traverse((m) => { if (!m.isMesh) return; const g = m.geometry; if (!g.attributes.normal) g.computeVertexNormals();
      const pos = g.attributes.position, nor = g.attributes.normal, ws1 = m.getWorldScale(new THREE.Vector3()).x;
      // the helmet further: the plain body's hair stands well above the head, and showed over every helm
      const si = g.attributes.skinIndex, sw = g.attributes.skinWeight, bones = m.skeleton ? m.skeleton.bones : null;
      const onHead = (i) => { if (!si || !bones) return false; let best = 0, bw = -1;
        for (let k = 0; k < 4; k++) { const w = sw.getComponent(i, k); if (w > bw) { bw = w; best = si.getComponent(i, k); } }
        return /Head/.test(bones[best].name); };
      // one direction per point: vertices split along seams share their normals, or the seams crack open
      const key = (i) => `${pos.getX(i).toFixed(4)},${pos.getY(i).toFixed(4)},${pos.getZ(i).toFixed(4)}`, sum = new Map();
      for (let i = 0; i < pos.count; i++) { const k = key(i), v = sum.get(k) || [0, 0, 0];
        v[0] += nor.getX(i); v[1] += nor.getY(i); v[2] += nor.getZ(i); sum.set(k, v); }
      const ks = []; for (let i = 0; i < pos.count; i++) ks.push(key(i));
      for (let i = 0; i < pos.count; i++) { const v = sum.get(ks[i]), l = Math.hypot(v[0], v[1], v[2]) || 1;
        const d = ((headInflate && onHead(i)) ? headInflate : inflate) / ws1;
        pos.setXYZ(i, pos.getX(i) + v[0] / l * d, pos.getY(i) + v[1] / l * d, pos.getZ(i) + v[2] / l * d); }
      pos.needsUpdate = true; });
  }
}
window.setup = async (o) => {
  R = new THREE.WebGLRenderer({ antialias: false, alpha: true, preserveDrawingBuffer: true });
  R.setSize(o.w, o.h); R.outputColorSpace = THREE.SRGBColorSpace; R.setClearColor(0x000000, 0);
  document.body.appendChild(R.domElement);
  scene = new THREE.Scene();
  scene.add(new THREE.HemisphereLight(0xfff4e8, 0x40362e, 1.3));
  const sun = new THREE.DirectionalLight(0xfff0dc, 2.6); sun.position.set(-2, 4, 3); scene.add(sun);
  model = await load(o.character);
  if (o.texture_from) {
    const src = (await new GLTFLoader().loadAsync(o.texture_from)).scene; let map = null;
    src.traverse((m) => { if (m.isMesh && m.material.map && !map) map = m.material.map; });
    // a GLB's texture is stored for glTF's UVs (not flipped); an FBX's UVs expect it flipped
    if (map && o.character.endsWith('.fbx')) { map = map.clone(); map.flipY = true; map.needsUpdate = true; }
    if (map) map.colorSpace = THREE.SRGBColorSpace;
    model.traverse((m) => { if (m.isMesh) { m.material = new THREE.MeshStandardMaterial({ map, roughness: 0.9, metalness: 0.0 });
      if (m.isSkinnedMesh) m.material.skinning = true; } });
  } else {
    // a plain lit material per part, keeping its colour texture (several per mesh, and only real textures: some FBX
    // files list texture slots that aren't, which crashed the draw)
    const plain = (mm) => { const map = mm && mm.map && mm.map.isTexture ? mm.map : null;
      return new THREE.MeshStandardMaterial({ map, color: map ? 0xffffff : (mm && mm.color ? mm.color : 0xcccccc),
        roughness: 0.9, metalness: 0.0, skinning: true }); };
    model.traverse((m) => { if (m.isMesh) m.material = Array.isArray(m.material) ? m.material.map(plain) : plain(m.material); });
  }
  if (o.texture) {
    // a new skin painted for this model's own UVs (Scenario retexture); loaded as a plain image so it orients as the FBX's own
    const tex = await new THREE.TextureLoader().loadAsync(o.texture); tex.colorSpace = THREE.SRGBColorSpace;
    model.traverse((m) => { if (m.isMesh) { const ms = Array.isArray(m.material) ? m.material : [m.material];
      ms.forEach((mm) => { mm.map = tex; mm.needsUpdate = true; }); } });
  }
  scene.add(model);
  model.updateMatrixWorld(true);
  const box = new THREE.Box3().setFromObject(model);
  const s = (o.height_m || 1.75) / (box.max.y - box.min.y);   // stand the model its height tall, feet on the ground at the origin
  model.scale.multiplyScalar(s); model.updateMatrixWorld(true);
  const b2 = new THREE.Box3().setFromObject(model), c = b2.getCenter(new THREE.Vector3());
  model.position.x -= c.x; model.position.z -= c.z; model.position.y -= b2.min.y;
  if (o.fit_ref) await fitTo(o.fit_ref, o.height_m || 1.75, o.inflate || 0, o.inflate_head || 0);
  mixer = new THREE.AnimationMixer(model);
  for (const [name, url] of Object.entries(o.clips)) {
    const f = await new FBXLoader().loadAsync(url);
    const clip = f.animations.sort((a, b) => b.duration - a.duration)[0];
    // keep the hips in place over the ground (In Place downloads already are): drop their x/z travel
    for (const t of clip.tracks) if (/Hips\.position$/.test(t.name)) {
      const v = t.values; for (let i = 0; i < v.length; i += 3) { v[i] = v[0]; v[i + 2] = v[2]; }
    }
    clips[name] = clip;
  }
  // the slot pass: every vertex coloured by the body part of the bone that moves it most
  const SLOT = { head: [1, 0, 1], chest: [0, 1, 0], arms: [0, 0, 1], hands: [1, 1, 0], legs: [1, 0, 0] };
  const slotOf = (n) => /Head|Neck/.test(n) ? 'head' : /Hand/.test(n) ? 'hands' : /Arm/.test(n) ? 'arms'
    : /Leg|Foot|Toe/.test(n) ? 'legs' : 'chest';
  model.traverse((m) => {
    if (!m.isSkinnedMesh) return;
    const g = m.geometry, si = g.attributes.skinIndex, sw = g.attributes.skinWeight, n = si.count, col = new Float32Array(n * 3);
    for (let i = 0; i < n; i++) {
      let best = 0, bw = -1;
      for (let k = 0; k < 4; k++) { const w = sw.getComponent(i, k); if (w > bw) { bw = w; best = si.getComponent(i, k); } }
      const c = SLOT[slotOf(m.skeleton.bones[best].name)];
      col[i * 3] = c[0]; col[i * 3 + 1] = c[1]; col[i * 3 + 2] = c[2];
    }
    g.setAttribute('color', new THREE.BufferAttribute(col, 3));
    m.userData.look = m.material;
    m.userData.slots = new THREE.MeshBasicMaterial({ vertexColors: true });
  });
  model.traverse((b) => { if (b.isBone) { const k = b.name.replace(/^mixamorig[0-9]*:?/, ''); if (!bones[k]) bones[k] = b; } });
  // a reshaped body (the female build from the male rig): shoulders in, hips out, a chest shape on the plain body
  morph = o.morph || null;
  if (morph) {
    for (const [name, f] of [['LeftShoulder', morph.shoulder], ['RightShoulder', morph.shoulder],
                             ['LeftArm', morph.shoulder], ['RightArm', morph.shoulder],
                             ['LeftUpLeg', morph.hip], ['RightUpLeg', morph.hip]]) {
      const b = bones[name]; if (b && f) rest.push([b, b.position.clone(), f]);
    }
    if (morph.chest) model.traverse((m) => {
      if (!m.isSkinnedMesh) return;
      const g = m.geometry, pos = g.attributes.position, si = g.attributes.skinIndex, sw = g.attributes.skinWeight;
      // the mesh's own axes: up is its longest side (Y in a GLB, Z in Mixamo's FBX); its front is +Z for Y-up, -Y for Z-up
      g.computeBoundingBox(); const bb = g.boundingBox;
      const zUp = (bb.max.z - bb.min.z) > (bb.max.y - bb.min.y);
      const up = (i) => zUp ? pos.getZ(i) : pos.getY(i);
      const fwd = (i) => zUp ? -pos.getY(i) : pos.getZ(i);
      const setFwd = (i, v) => zUp ? pos.setY(i, -v) : pos.setZ(i, v);
      const lo = zUp ? bb.min.z : bb.min.y, H = zUp ? bb.max.z - bb.min.z : bb.max.y - bb.min.y, cx = (bb.min.x + bb.max.x) / 2;
      let zFront = -1e9; const chest = [];
      for (let i = 0; i < pos.count; i++) {
        let best = 0, bw = -1; for (let k = 0; k < 4; k++) { const w = sw.getComponent(i, k); if (w > bw) { bw = w; best = si.getComponent(i, k); } }
        if (/Spine2|Spine1/.test(m.skeleton.bones[best].name)) { chest.push(i); zFront = Math.max(zFront, fwd(i)); }
      }
      const yc = lo + 0.735 * H, dx = 0.052 * H, r = 0.045 * H, amp = morph.chest * H;
      for (const i of chest) {
        const x = pos.getX(i), y = up(i), z = fwd(i);
        if (z < zFront - 0.09 * H) continue;               // the back stays as it is
        let bump = 0;
        for (const sx of [cx - dx, cx + dx]) { const d2 = ((x - sx) ** 2 + ((y - yc) * 1.2) ** 2) / (r * r); bump += Math.exp(-d2 * 1.5); }
        setFwd(i, z + amp * Math.min(1, bump));
      }
      pos.needsUpdate = true; g.computeVertexNormals();
      window.morphInfo = { chest: chest.length, H, zFront, yc, cx, bb: [bb.min.toArray(), bb.max.toArray()] };
    });
  }
  if (o.weapon) (Array.isArray(o.weapon) ? o.weapon : [o.weapon]).forEach(attachWeapon);
  const dur = {}; for (const [k, c] of Object.entries(clips)) dur[k] = c.duration;
  return dur;
};
// One frame: clip at time t, the body turned to facing yaw, an orthographic camera at pitch; returns a PNG data URL.
// ---- 3D weapons: simple shapes on the hand bone, rendered as their own layer (the body hides what's behind it)
const mat = (c, metal) => new THREE.MeshStandardMaterial({ color: c, roughness: metal ? 0.35 : 0.85, metalness: metal ? 0.6 : 0 });
const STEEL = 0xc9ced8, DARK = 0x5a5f68, WOOD = 0x6b4a2b, LEATHER = 0x3b2a20, GOLD = 0xb8923a;
function part(geo, m, x, y, z) { const me = new THREE.Mesh(geo, m); me.position.set(x, y, z); return me; }
function blade(len, w, tip, m) {
  // a flat blade along +Y from 0 to len, pointed
  const sh = new THREE.Shape(); sh.moveTo(-w / 2, 0); sh.lineTo(w / 2, 0); sh.lineTo(w / 2, len - tip); sh.lineTo(0, len);
  sh.lineTo(-w / 2, len - tip); sh.lineTo(-w / 2, 0);
  const g = new THREE.ExtrudeGeometry(sh, { depth: 0.008, bevelEnabled: true, bevelThickness: 0.004, bevelSize: 0.003, bevelSegments: 1 });
  g.translate(0, 0, -0.004); return new THREE.Mesh(g, m);
}
const WEAPONS = {
  // each: a group whose origin is the middle of the grip and whose +Y runs from the hand toward the tip
  sword: (L = 0.9, W = 0.075) => { const g = new THREE.Group();
    g.add(part(new THREE.CylinderGeometry(0.016, 0.016, 0.2, 8), mat(LEATHER), 0, 0, 0));
    g.add(part(new THREE.BoxGeometry(0.2, 0.03, 0.04), mat(GOLD, 1), 0, 0.11, 0));
    g.add(part(new THREE.SphereGeometry(0.028, 8, 6), mat(GOLD, 1), 0, -0.11, 0));
    const b = blade(L, W, 0.12, mat(STEEL, 1)); b.position.y = 0.125; g.add(b); return g; },
  dagger: () => WEAPONS.sword(0.36, 0.06),
  katana: () => { const g = WEAPONS.sword(0.85, 0.055); return g; },
  axe: (two) => { const g = new THREE.Group(), L = two ? 1.0 : 0.7;
    g.add(part(new THREE.CylinderGeometry(0.018, 0.02, L, 8), mat(WOOD), 0, L / 2 - 0.15, 0));
    const head = new THREE.Shape(); head.moveTo(0, -0.09); head.quadraticCurveTo(0.22, -0.14, 0.24, 0); head.quadraticCurveTo(0.22, 0.14, 0, 0.09);
    const hg = new THREE.ExtrudeGeometry(head, { depth: 0.02, bevelEnabled: false }); hg.translate(0, 0, -0.01);
    const h1 = new THREE.Mesh(hg, mat(STEEL, 1)); h1.position.set(0.01, L - 0.25, 0); g.add(h1);
    if (two) { const h2 = h1.clone(); h2.rotation.y = Math.PI; h2.position.x = -0.01; g.add(h2); } return g; },
  mace: () => { const g = new THREE.Group();
    g.add(part(new THREE.CylinderGeometry(0.018, 0.018, 0.6, 8), mat(WOOD), 0, 0.15, 0));
    g.add(part(new THREE.DodecahedronGeometry(0.09), mat(DARK, 1), 0, 0.5, 0)); return g; },
  hammer: () => { const g = new THREE.Group();
    g.add(part(new THREE.CylinderGeometry(0.02, 0.02, 1.0, 8), mat(WOOD), 0, 0.35, 0));
    g.add(part(new THREE.BoxGeometry(0.28, 0.13, 0.13), mat(DARK, 1), 0, 0.82, 0)); return g; },
  staff: () => { const g = new THREE.Group();
    g.add(part(new THREE.CylinderGeometry(0.02, 0.024, 1.7, 8), mat(WOOD), 0, 0.25, 0)); return g; },
  spear: () => { const g = new THREE.Group();
    g.add(part(new THREE.CylinderGeometry(0.018, 0.018, 1.8, 8), mat(WOOD), 0, 0.45, 0));
    const b = blade(0.26, 0.06, 0.13, mat(STEEL, 1)); b.position.y = 1.35; g.add(b); return g; },
  bow: () => { const g = new THREE.Group(), pts = [];
    for (let i = 0; i <= 16; i++) { const t = i / 16 - 0.5; pts.push(new THREE.Vector3(-0.12 * Math.cos(t * Math.PI) + 0.12, t * 1.3, 0)); }
    g.add(new THREE.Mesh(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(pts), 24, 0.016, 6), mat(WOOD)));
    g.add(part(new THREE.CylinderGeometry(0.003, 0.003, 1.3, 4), mat(0xdddddd), 0.0, 0, 0)); g.rotation.x = 0; return g; },
  crossbow: () => { const g = new THREE.Group();
    g.add(part(new THREE.BoxGeometry(0.05, 0.6, 0.05), mat(WOOD), 0, 0.2, 0));
    g.add(part(new THREE.BoxGeometry(0.6, 0.04, 0.04), mat(DARK, 1), 0, 0.45, 0)); return g; },
  shield_round: () => { const g = new THREE.Group();
    g.add(part(new THREE.CylinderGeometry(0.26, 0.26, 0.03, 20), mat(WOOD), 0, 0, 0));
    g.add(part(new THREE.CylinderGeometry(0.07, 0.07, 0.05, 12), mat(STEEL, 1), 0, 0.02, 0)); g.children.forEach((c) => c.rotation.x = Math.PI / 2); return g; },
  shield_kite: () => { const g = new THREE.Group();
    const kite = (k) => { const sh = new THREE.Shape();
      sh.moveTo(-0.24 * k, 0.3 * k); sh.lineTo(0.24 * k, 0.3 * k); sh.lineTo(0.22 * k, -0.05 * k);
      sh.quadraticCurveTo(0.1 * k, -0.35 * k, 0, -0.45 * k); sh.quadraticCurveTo(-0.1 * k, -0.35 * k, -0.22 * k, -0.05 * k); return sh; };
    // a steel rim, a painted face standing proud of it, a gold cross and a boss: reads as a shield from any side
    const rim = new THREE.Mesh(new THREE.ExtrudeGeometry(kite(1), { depth: 0.045, bevelEnabled: false }), mat(DARK, 1)); rim.position.z = -0.03; g.add(rim);
    const face = new THREE.Mesh(new THREE.ExtrudeGeometry(kite(0.86), { depth: 0.02, bevelEnabled: false }), mat(0x8a1f1f)); face.position.set(0, -0.01, 0.012); g.add(face);
    g.add(part(new THREE.BoxGeometry(0.05, 0.56, 0.02), mat(GOLD, 1), 0, -0.06, 0.035));
    g.add(part(new THREE.BoxGeometry(0.34, 0.05, 0.02), mat(GOLD, 1), 0, 0.1, 0.035));
    return g; },
};
let weapon = null;
function attachWeapon(w) {
  const bone = bones[w.hand === 'left' ? 'LeftHand' : 'RightHand']; if (!bone) return;
  const [kind, arg] = w.kind.split(':');
  weapon = WEAPONS[kind](arg === '2' ? true : undefined);
  model.updateMatrixWorld(true);
  const ws = bone.getWorldScale(new THREE.Vector3());
  weapon.scale.setScalar((w.scale || 1.15) / ws.x);
  const r = (w.rot || [0, 0, 0]).map((d) => d * Math.PI / 180);
  const holder = new THREE.Group(); holder.rotation.set(r[0], r[1], r[2], 'XYZ');
  const off = w.offset || [0, 0.08, 0]; holder.position.set(off[0] / ws.x, off[1] / ws.x, off[2] / ws.x);
  holder.add(weapon); bone.add(holder);
  if (w.only) {
    // the weapon's own layer: the body draws only into depth, so it hides the parts of the weapon behind it
    model.traverse((m) => { if (m.isMesh && !weapon.getObjectById(m.id)) {
      let inWeapon = false; m.traverseAncestors((a) => { if (a === holder) inWeapon = true; });
      if (!inWeapon) { m.material = new THREE.MeshBasicMaterial({ colorWrite: false }); m.renderOrder = -1; } } });
  }
}
window.frame = (o) => {
  mixer.stopAllAction();
  if (o.clip) {
    // played once and held at its end (a looping action wrapped the last frame of a death back to its first)
    const a = mixer.clipAction(clips[o.clip]); a.reset(); a.setLoop(THREE.LoopOnce, 1); a.clampWhenFinished = true; a.play();
    mixer.setTime(Math.min(o.t, clips[o.clip].duration - 0.001));
  }
  // the reshaped joints: their rest offsets scaled sideways (after the clip, which doesn't move these bones' positions)
  for (const [b, p0, f] of rest) { b.position.set(p0.x * f, p0.y, p0.z); }
  model.rotation.y = o.yaw * Math.PI / 180;
  model.updateMatrixWorld(true);
  const ppm = o.ppm;                                    // pixels per metre (on the supersampled frame)
  const cam = new THREE.OrthographicCamera(-o.w / 2 / ppm, o.w / 2 / ppm, o.h / 2 / ppm, -o.h / 2 / ppm, -50, 50);
  const p = o.pitch * Math.PI / 180;
  cam.position.set(0, Math.sin(p) * 10, Math.cos(p) * 10); cam.lookAt(0, 0, 0);
  // the feet (origin) at (ax, ay) of the frame
  cam.updateMatrixWorld(true);
  const dx = (o.ax - o.w / 2) / ppm, dy = (o.h / 2 - o.ay) / ppm;
  cam.left -= dx; cam.right -= dx; cam.top -= dy; cam.bottom -= dy; cam.updateProjectionMatrix();
  R.render(scene, cam);
  const out = { img: R.domElement.toDataURL('image/png') };
  if (o.slots) {
    model.traverse((m) => { if (m.userData.slots) m.material = m.userData.slots; });
    R.render(scene, cam);
    out.slots = R.domElement.toDataURL('image/png');
    model.traverse((m) => { if (m.userData.look) m.material = m.userData.look; });
  }
  // the right hand on the frame: its bone and its fingers' bases (supersampled pixels; z for in front / behind)
  const px = (b) => { if (!b) return null; const v = b.getWorldPosition(new THREE.Vector3()).project(cam);
    return [(v.x + 1) / 2 * o.w, (1 - v.y) / 2 * o.h, v.z]; };
  out.hand = { hand: px(bones.RightHand), finger: px(bones.RightHandMiddle1), thumb: px(bones.RightHandThumb1),
               index: px(bones.RightHandIndex1), pinky: px(bones.RightHandPinky1), fore: px(bones.RightForeArm),
               lhand: px(bones.LeftHand), lfinger: px(bones.LeftHandMiddle1), spine: px(bones.Spine1) };
  return out;
};
</script></body></html>"""


class Handler(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *a):
        pass

    def translate_path(self, path):
        path = path.split("?")[0]
        if path.startswith("/sc/"):
            return str(SC / path[4:])
        if path.startswith("/f/"):
            return self.server.files[int(path[3:].split("/")[0])]
        return str(Path(self.server.tmp) / path.lstrip("/"))


def finish(img, scale):
    """Supersampled RGBA -> frame size: average, hard alpha, dark outline."""
    small = img.resize((W, H), Image.BOX)
    # a little more contrast and colour, toward the painted sprites
    from PIL import ImageEnhance
    alpha = small.getchannel("A")
    rgb = ImageEnhance.Color(ImageEnhance.Contrast(small.convert("RGB")).enhance(1.35)).enhance(1.15)
    small = rgb.convert("RGBA"); small.putalpha(alpha)
    a = small.getchannel("A").point(lambda v: 255 if v >= 128 else 0)
    small.putalpha(a)
    px = small.load()
    edge = [(x, y) for y in range(H) for x in range(W) if px[x, y][3] == 0 and any(
        0 <= x + dx < W and 0 <= y + dy < H and px[x + dx, y + dy][3] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
    for p in edge:
        px[p] = OUTLINE
    return small


SLOT_COLOURS = {"head": (255, 0, 255), "chest": (0, 255, 0), "arms": (0, 0, 255), "hands": (255, 255, 0), "legs": (255, 0, 0)}


def armour_layer(fr, under, slots=None):
    """The armoured frame minus what matches the plain body under it; small holes inside the armour filled back in."""
    fp, up = fr.load(), under.load()
    keep = [[False] * H for _ in range(W)]
    for y in range(H):
        for x in range(W):
            c, u = fp[x, y], up[x, y]
            keep[x][y] = c[3] > 0 and not (u[3] and abs(c[0] - u[0]) + abs(c[1] - u[1]) + abs(c[2] - u[2]) < 24)
    for _ in range(max(3, 3 * FIG // 71)):  # close holes: a dropped pixel mostly surrounded by armour is armour (same-coloured leggings)
        add = []
        for y in range(1, H - 1):
            for x in range(1, W - 1):
                if not keep[x][y] and fp[x, y][3]:
                    n = sum(keep[x + dx][y + dy] for dx in (-1, 0, 1) for dy in (-1, 0, 1) if dx or dy)
                    if n >= 5:
                        add.append((x, y))
        for x, y in add:
            keep[x][y] = True
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    op = out.load()
    for y in range(H):
        for x in range(W):
            if keep[x][y]:
                op[x, y] = fp[x, y]
    if slots is not None:
        own_face(op, up, keep, slots.load())
        cover_hair(op, up, keep, slots.load())
    return out


def skin(c):
    r, g, b = c[0], c[1], c[2]
    return c[3] and r > 150 and r > g > b and r - b > 45 and g - b > 12


def own_face(op, up, keep, sp):
    """The armoured model's own face, pushed out with the helmet, no longer matched the body's and showed bloated under
    every cap and coif: in the head slot, wherever both show skin, the body's face stays (the armour pixel goes)."""
    head = SLOT_COLOURS["head"]
    for y in range(H):
        for x in range(W):
            c = sp[x, y]
            if keep[x][y] and c[3] and sum(abs(c[i] - head[i]) for i in range(3)) < 60 and skin(op[x, y]) and skin(up[x, y]):
                keep[x][y] = False
                op[x, y] = (0, 0, 0, 0)


def cover_hair(op, up, keep, sp):
    """Under a helmet, the hair (the body's, and the armoured model's own, which pokes through its helm and matches
    the body so it was dropped) showed above it: paint it over as the top of the helm, with the dark outline on top."""
    head = SLOT_COLOURS["head"]
    is_head = lambda x, y: sp[x, y][3] and sum(abs(sp[x, y][i] - head[i]) for i in range(3)) < 60
    # the shoulders: a few pixels of tunic over the pauldrons (any set): close short gaps above the armour
    for x in range(W):
        y0 = next((y for y in range(H) if keep[x][y]), None)
        ub = next((y for y in range(H) if up[x, y][3]), None)
        if y0 is None or ub is None or ub >= y0 or y0 - ub > 4 * FIG // 71 or is_head(x, y0):
            continue
        fill = op[x, y0 + 1] if y0 + 1 < H and keep[x][y0 + 1] else op[x, y0]
        for y in range(ub, y0 + 1):
            op[x, y] = fill
        op[x, ub] = (24, 20, 18, 255)
    if sum(1 for y in range(H) for x in range(W) if keep[x][y] and is_head(x, y)) < 25:
        return  # no headgear in this set
    for x in range(W):
        y0 = next((y for y in range(H) if keep[x][y] and is_head(x, y)), None)
        if y0 is None:
            continue
        ub = next((y for y in range(H) if up[x, y][3]), None)
        if ub is None or ub >= y0 or y0 - ub > 12 * FIG // 71:
            continue
        fill = op[x, y0 + 1] if y0 + 1 < H and keep[x][y0 + 1] else op[x, y0]
        for y in range(ub, y0 + 1):
            op[x, y] = fill
        op[x, ub] = (24, 20, 18, 255)


def _lum(c):
    return 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2]


def tuck_shirt(cp, up):
    """The body's shirt hung out below a chest piece: in the chest layer, the shirt below its hem (body pixels lighter
    than the trousers and not skin) is painted in the trousers' colour from further down, so it reads as tucked in."""
    reach = max(4, 16 * FIG // 71)
    for x in range(W):
        ys = [y for y in range(H) if cp[x, y][3]]
        if not ys:
            continue
        hem = ys[-1]
        run = []
        for y in range(hem + 1, min(H, hem + 1 + reach)):
            c = up[x, y]
            if not c[3]:
                break
            if _lum(c) > 85 and not skin(c):
                run.append(y)
            else:
                break
        if not run:
            continue
        below = next((up[x, y] for y in range(run[-1] + 1, min(H, run[-1] + 1 + reach)) if up[x, y][3] and _lum(up[x, y]) <= 85), None)
        fill = below if below is not None else (58, 44, 34, 255)
        for y in run:
            cp[x, y] = fill


def fill_gaps(lp, up):
    """Body showing through a small opening in an armour piece (armour on both sides in the row): armour colour."""
    reach = max(3, 6 * FIG // 71)
    for y in range(H):
        xs = [x for x in range(W) if lp[x, y][3]]
        if len(xs) < 2:
            continue
        for x in range(xs[0] + 1, xs[-1]):
            if lp[x, y][3] or not up[x, y][3] or _lum(up[x, y]) <= 85 or skin(up[x, y]):
                continue
            left = next((lp[xx, y] for xx in range(x - 1, max(-1, x - reach), -1) if lp[xx, y][3]), None)
            right = any(lp[xx, y][3] for xx in range(x + 1, min(W, x + reach)))
            if left is not None and right:
                lp[x, y] = left


def split_slots(layer, slots, folder, n, under=None):
    """One PNG per body slot (NN-head.png ...): each armour pixel goes to the slot its body part has on the slot pass
    (outline and edge pixels the pass misses: the nearest slot within 3 px)."""
    lp, sp = layer.load(), slots.load()
    parts = {k: Image.new("RGBA", (W, H), (0, 0, 0, 0)) for k in SLOT_COLOURS}
    pp = {k: v.load() for k, v in parts.items()}

    def slot_at(x, y):
        c = sp[x, y]
        if c[3] > 0:
            return min(SLOT_COLOURS, key=lambda k: sum(abs(c[i] - SLOT_COLOURS[k][i]) for i in range(3)))
        return None

    for y in range(H):
        for x in range(W):
            if not lp[x, y][3]:
                continue
            k = slot_at(x, y)
            r = 1
            while k is None and r <= 3:
                for yy in range(max(0, y - r), min(H, y + r + 1)):
                    for xx in range(max(0, x - r), min(W, x + r + 1)):
                        k = k or slot_at(xx, yy)
                r += 1
            pp[k or "chest"][x, y] = lp[x, y]
    folder.mkdir(parents=True, exist_ok=True)
    if under is not None:
        tuck_shirt(pp["chest"], under.load())
        fill_gaps(pp["chest"], under.load())
        fill_gaps(pp["legs"], under.load())
    for k, im in parts.items():
        im.save(folder / f"{n:02d}-{k}.png")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("spec")
    ap.add_argument("--only")
    ap.add_argument("--preview")
    a = ap.parse_args()
    spec_path = Path(a.spec).resolve()
    spec = json.loads(spec_path.read_text())
    global W, H, AX, AY, FIG
    FIG = spec.get("height_px", 62)
    if spec.get("canvas"):  # another frame size (the paperdoll renders): [w, h, anchor x, anchor y]
        W, H, AX, AY = spec["canvas"]
    base = spec_path.parent
    rel = lambda p: str((base / p).resolve())
    scale, height_px, pitch = spec.get("scale", 4), spec.get("height_px", 62), spec.get("pitch", 30)
    actions = spec["actions"]
    if a.only:
        actions = {k: v for k, v in actions.items() if k in a.only.split(",")}
    out = (base / spec["out"]).resolve()
    layer_of = (base / spec["layer"]).resolve() if spec.get("layer") else None

    files = [rel(spec["character"])]
    if spec.get("texture_from"):
        files.append(rel(spec["texture_from"]))
    clip_names = sorted({v["clip"] for v in actions.values() if v.get("clip")})
    files += [rel(c) for c in clip_names]
    if spec.get("texture"):
        files.append(rel(spec["texture"]))
    if spec.get("fit_ref"):
        files.append(rel(spec["fit_ref"]))

    tmp = tempfile.mkdtemp()
    Path(tmp, "index.html").write_text(PAGE, encoding="utf-8")
    srv = http.server.ThreadingHTTPServer(("127.0.0.1", 0), Handler)
    srv.tmp, srv.files = tmp, files
    threading.Thread(target=srv.serve_forever, daemon=True).start()
    url = lambda i, name: f"/f/{i}/{Path(name).name}"

    from playwright.sync_api import sync_playwright
    previews = []
    hands = {}
    with sync_playwright() as pw:
        b = BROWSER.launch(pw)
        page = b.new_page()
        page.goto(f"http://127.0.0.1:{srv.server_port}/index.html")
        page.wait_for_function("window.setup !== undefined")
        ci = 2 if spec.get("texture_from") else 1
        durations = page.evaluate("(o) => window.setup(o)", {
            "w": W * scale, "h": H * scale, "height_m": spec.get("height_m", 1.75), "morph": spec.get("morph"),
            "weapon": spec.get("weapon"),
            "texture": url(files.index(rel(spec["texture"])), spec["texture"]) if spec.get("texture") else None,
            "fit_ref": url(len(files) - 1, spec["fit_ref"]) if spec.get("fit_ref") else None, "inflate": spec.get("inflate", 0), "inflate_head": spec.get("inflate_head", 0),
            "character": url(0, spec["character"]),
            "texture_from": url(1, spec["texture_from"]) if spec.get("texture_from") else None,
            "clips": {c: url(ci + i, c) for i, c in enumerate(clip_names)}})
        if spec.get("morph"):
            print("morph:", page.evaluate("() => window.morphInfo || null"))
        ppm = height_px * scale / 1.75 / (1 if pitch == 0 else 1)
        for action, cfg in actions.items():
            n = cfg.get("frames", 1)
            t0, t1 = cfg.get("t0", 0.0), cfg.get("t1")
            dur = cfg.get("duration") or (durations.get(cfg["clip"]) if cfg.get("clip") else None)
            for d, dirname in enumerate(DIRS):
                # UO's "down" faces the viewer; each next facing turns 45 degrees toward the viewer's left
                yaw = -45 * d
                for i in range(n):
                    t = t0 + ((t1 if t1 is not None else (dur or 1.0)) - t0) * i / max(1, (n - 1) if cfg.get("end") else n)
                    res = page.evaluate("(o) => window.frame(o)", {
                        "clip": cfg.get("clip"), "t": t, "yaw": yaw, "pitch": pitch, "ppm": ppm, "slots": bool(layer_of),
                        "w": W * scale, "h": H * scale, "ax": AX * scale, "ay": AY * scale})
                    from io import BytesIO
                    png = lambda d: Image.open(BytesIO(base64.b64decode(d.split(",", 1)[1]))).convert("RGBA")
                    fr = finish(png(res["img"]), scale)
                    hands.setdefault(action, {}).setdefault(dirname, []).append(
                        {k: (None if v is None else [round(v[0] / scale, 1), round(v[1] / scale, 1), round(v[2], 4)])
                         for k, v in res["hand"].items()})
                    if layer_of:
                        under = Image.open(layer_of / action / dirname / f"{i + 1:02d}.png").convert("RGBA")
                        slots = png(res["slots"]).resize((W, H), Image.NEAREST)
                        fr = armour_layer(fr, under, slots)
                        split_slots(fr, slots, out / action / dirname, i + 1, under)
                    o = out / action / dirname
                    o.mkdir(parents=True, exist_ok=True)
                    fr.save(o / f"{i + 1:02d}.png")
                    previews.append((action, dirname, i, fr))
        b.close()
    srv.shutdown()

    out.mkdir(parents=True, exist_ok=True)
    (out / "hands.json").write_text(json.dumps(hands))
    if a.preview:
        rows = {}
        for action, dirname, i, fr in previews:
            rows.setdefault((action, dirname), []).append(fr)
        cols = max(len(r) for r in rows.values())
        S = 2
        pv = Image.new("RGBA", (W * S * cols, H * S * len(rows)), (150, 150, 150, 255))
        for j, r in enumerate(rows.values()):
            for i, fr in enumerate(r):
                pv.alpha_composite(fr.resize((W * S, H * S), Image.NEAREST), (i * W * S, j * H * S))
        pv.save(a.preview)
    print(f"{len(previews)} frames to {out}")


if __name__ == "__main__":
    main()
