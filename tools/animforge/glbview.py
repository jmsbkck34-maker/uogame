"""Renders 3D models (GLB) to PNG with SpriteCast's headless browser and three.js - a quick look at a model.

    C:/Users/jmsbl/.cache/spritecast/venv/Scripts/python.exe tools/animforge/glbview.py out.png model.glb [more.glb ...]

Each model is drawn from the front, three-quarter and side, on a grey ground, one row per model.
"""
import http.server, sys, threading
from functools import partial
from pathlib import Path

SC = Path.home() / ".claude/plugins/cache/spritecast/spritecast/0.34.8/skills/spritecast/scripts"
sys.path.insert(0, str(SC))
import browser as BROWSER  # noqa: E402

PAGE = r"""<!doctype html><html><head><meta charset="utf-8">
<script type="importmap">{"imports": {"three": "/sc/vendor/three/three.module.js", "three/addons/": "/sc/vendor/three/addons/"}}</script>
</head><body style="margin:0"><script type="module">
import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
window.shoot = async (urls) => {
  const W = 300, H = 420, views = [0, 45, 90];
  const r = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
  r.setSize(W * views.length, H * urls.length); document.body.appendChild(r.domElement);
  r.setScissorTest(true); r.outputColorSpace = THREE.SRGBColorSpace;
  for (let i = 0; i < urls.length; i++) {
    const g = await new GLTFLoader().loadAsync(urls[i]);
    const scene = new THREE.Scene(); scene.background = new THREE.Color(0x9a9a9a);
    scene.add(new THREE.HemisphereLight(0xffffff, 0x666666, 2.2));
    const sun = new THREE.DirectionalLight(0xffffff, 1.6); sun.position.set(2, 4, 3); scene.add(sun);
    scene.add(g.scene);
    const box = new THREE.Box3().setFromObject(g.scene), size = box.getSize(new THREE.Vector3()), c = box.getCenter(new THREE.Vector3());
    for (let v = 0; v < views.length; v++) {
      const a = views[v] * Math.PI / 180, d = size.y * 2.2;
      const cam = new THREE.PerspectiveCamera(30, W / H, 0.01, 100);
      cam.position.set(c.x + Math.sin(a) * d, c.y + size.y * 0.1, c.z + Math.cos(a) * d); cam.lookAt(c);
      const y = (urls.length - 1 - i) * H;
      r.setViewport(v * W, y, W, H); r.setScissor(v * W, y, W, H); r.render(scene, cam);
    }
  }
  return r.domElement.toDataURL('image/png');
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
            return str(Path(self.server.files[int(path[3:].split("/")[0])]))
        return str(Path(self.server.tmp) / path.lstrip("/"))


def main():
    out, models = sys.argv[1], sys.argv[2:]
    import tempfile, base64
    tmp = tempfile.mkdtemp()
    Path(tmp, "index.html").write_text(PAGE, encoding="utf-8")
    srv = http.server.ThreadingHTTPServer(("127.0.0.1", 0), Handler)
    srv.tmp, srv.files = tmp, [str(Path(m).resolve()) for m in models]
    threading.Thread(target=srv.serve_forever, daemon=True).start()
    from playwright.sync_api import sync_playwright
    with sync_playwright() as pw:
        b = BROWSER.launch(pw)
        p = b.new_page()
        p.goto(f"http://127.0.0.1:{srv.server_port}/index.html")
        p.wait_for_function("window.shoot !== undefined")
        data = p.evaluate("(u) => window.shoot(u)", [f"/f/{i}/m.glb" for i in range(len(models))])
        b.close()
    Path(out).write_bytes(base64.b64decode(data.split(",", 1)[1]))
    srv.shutdown()
    print("wrote", out)


if __name__ == "__main__":
    main()
