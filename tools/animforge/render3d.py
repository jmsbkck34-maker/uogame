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
OUTLINE = (26, 16, 18, 255)

PAGE = r"""<!doctype html><html><head><meta charset="utf-8">
<script type="importmap">{"imports": {"three": "/sc/vendor/three/three.module.js", "three/addons/": "/sc/vendor/three/addons/"}}</script>
</head><body style="margin:0"><script type="module">
import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { FBXLoader } from 'three/addons/loaders/FBXLoader.js';
let R, scene, model, mixer, clips = {}, heightM = 1.75;
const load = async (url) => url.endsWith('.fbx') ? await new FBXLoader().loadAsync(url) : (await new GLTFLoader().loadAsync(url)).scene;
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
    model.traverse((m) => { if (m.isMesh) { m.material = new THREE.MeshStandardMaterial({ map, roughness: 0.9, metalness: 0.0 });
      if (m.isSkinnedMesh) m.material.skinning = true; } });
  } else {
    model.traverse((m) => { if (m.isMesh) { const mm = m.material; m.material = new THREE.MeshStandardMaterial({ map: mm.map || null,
      color: mm.map ? 0xffffff : (mm.color || 0xcccccc), roughness: 0.9, metalness: 0.0 }); } });
  }
  scene.add(model);
  model.updateMatrixWorld(true);
  const box = new THREE.Box3().setFromObject(model);
  const s = 1.75 / (box.max.y - box.min.y);         // stand the model 1.75 m tall, feet on the ground at the origin
  model.scale.multiplyScalar(s); model.updateMatrixWorld(true);
  const b2 = new THREE.Box3().setFromObject(model), c = b2.getCenter(new THREE.Vector3());
  model.position.x -= c.x; model.position.z -= c.z; model.position.y -= b2.min.y;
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
  return true;
};
// One frame: clip at time t, the body turned to facing yaw, an orthographic camera at pitch; returns a PNG data URL.
window.frame = (o) => {
  mixer.stopAllAction();
  if (o.clip) { const a = mixer.clipAction(clips[o.clip]); a.reset(); a.play(); mixer.setTime(o.t); }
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
  return R.domElement.toDataURL('image/png');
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


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("spec")
    ap.add_argument("--only")
    ap.add_argument("--preview")
    a = ap.parse_args()
    spec_path = Path(a.spec).resolve()
    spec = json.loads(spec_path.read_text())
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

    tmp = tempfile.mkdtemp()
    Path(tmp, "index.html").write_text(PAGE, encoding="utf-8")
    srv = http.server.ThreadingHTTPServer(("127.0.0.1", 0), Handler)
    srv.tmp, srv.files = tmp, files
    threading.Thread(target=srv.serve_forever, daemon=True).start()
    url = lambda i, name: f"/f/{i}/{Path(name).name}"

    from playwright.sync_api import sync_playwright
    previews = []
    with sync_playwright() as pw:
        b = BROWSER.launch(pw)
        page = b.new_page()
        page.goto(f"http://127.0.0.1:{srv.server_port}/index.html")
        page.wait_for_function("window.setup !== undefined")
        ci = 2 if spec.get("texture_from") else 1
        page.evaluate("(o) => window.setup(o)", {
            "w": W * scale, "h": H * scale,
            "character": url(0, spec["character"]),
            "texture_from": url(1, spec["texture_from"]) if spec.get("texture_from") else None,
            "clips": {c: url(ci + i, c) for i, c in enumerate(clip_names)}})
        ppm = height_px * scale / 1.75 / (1 if pitch == 0 else 1)
        for action, cfg in actions.items():
            n = cfg.get("frames", 1)
            t0, t1 = cfg.get("t0", 0.0), cfg.get("t1")
            dur = cfg.get("duration")
            for d, dirname in enumerate(DIRS):
                # UO's "down" faces the viewer; each next facing turns 45 degrees toward the viewer's left
                yaw = -45 * d
                for i in range(n):
                    t = t0 + ((t1 if t1 is not None else (dur or 1.0)) - t0) * i / max(1, n)
                    data = page.evaluate("(o) => window.frame(o)", {
                        "clip": cfg.get("clip"), "t": t, "yaw": yaw, "pitch": pitch, "ppm": ppm,
                        "w": W * scale, "h": H * scale, "ax": AX * scale, "ay": AY * scale})
                    from io import BytesIO
                    img = Image.open(BytesIO(base64.b64decode(data.split(",", 1)[1]))).convert("RGBA")
                    fr = finish(img, scale)
                    if layer_of:
                        under = Image.open(layer_of / action / dirname / f"{i + 1:02d}.png").convert("RGBA")
                        fp, up = fr.load(), under.load()
                        for y in range(H):
                            for x in range(W):
                                c, u = fp[x, y], up[x, y]
                                if u[3] and abs(c[0] - u[0]) + abs(c[1] - u[1]) + abs(c[2] - u[2]) < 24:
                                    fp[x, y] = (0, 0, 0, 0)
                    o = out / action / dirname
                    o.mkdir(parents=True, exist_ok=True)
                    fr.save(o / f"{i + 1:02d}.png")
                    previews.append((action, dirname, i, fr))
        b.close()
    srv.shutdown()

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
