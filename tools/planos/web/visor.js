// Maqueta del Centro de Innovacion: se gira en cualquier navegador y se pone sobre la mesa en Meta Quest (WebXR).
import * as T from 'three';
import { OrbitControls } from 'three/examples/jsm/controls/OrbitControls.js';
import { camaraRA } from './camara.js';
const D = window.MAQUETA, bytes = s => Uint8Array.from(atob(s), c => c.charCodeAt(0)), $ = q => document.querySelector(q);
const r = new T.WebGLRenderer({ antialias: true, alpha: true }); r.setPixelRatio(Math.min(devicePixelRatio, 2)); r.xr.enabled = true; r.xr.setReferenceSpaceType('local-floor'); $('#lienzo').append(r.domElement);
const esc = new T.Scene(), cam = new T.PerspectiveCamera(38, 1, .02, 300), maq = new T.Group(); esc.add(maq);
const o = new OrbitControls(cam, r.domElement); o.enableDamping = true; o.maxPolarAngle = 1.45; o.minDistance = 8; o.maxDistance = 190; o.autoRotateSpeed = .6;
const pisos = D.pisos.map(p => {
  const q = new Int16Array(bytes(p.v).buffer), v = new Float32Array(q.length); for (let i = 0; i < q.length; i++) v[i] = q[i] / 1000 * (i % 3 === 2 ? -1 : 1);   // Unity es zurdo: se invierte z
  const g = new T.BufferGeometry(); g.setAttribute('position', new T.BufferAttribute(v, 3)); g.setAttribute('color', new T.BufferAttribute(bytes(p.c), 3, true)); g.setIndex(new T.BufferAttribute(new Uint32Array(bytes(p.i).buffer), 1));
  const m = new T.Mesh(g, new T.ShaderMaterial({ side: T.DoubleSide, vertexColors: true, vertexShader: 'varying vec3 k;void main(){k=color;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}', fragmentShader: 'varying vec3 k;void main(){gl_FragColor=vec4(k,1.);}' }));
  const s = new T.Group(); s.add(m); for (const n of p.salas) { const e = letrero(n.nombre); e.position.set(n.x, n.y, -n.z); s.add(e); } maq.add(s); return s;
});
function letrero(t) {
  const c = document.createElement('canvas'), x = c.getContext('2d'), f = '600 44px system-ui, sans-serif'; x.font = f; const w = Math.ceil(x.measureText(t).width) + 44; c.width = w; c.height = 76; x.font = f; x.fillStyle = 'rgba(16,52,58,.92)'; x.beginPath(); x.roundRect(0, 0, w, 76, 14); x.fill(); x.fillStyle = '#fff'; x.textBaseline = 'middle'; x.fillText(t, 22, 40);
  const s = new T.Sprite(new T.SpriteMaterial({ map: new T.CanvasTexture(c), depthTest: false, toneMapped: false })); s.material.map.colorSpace = T.SRGBColorSpace; s.scale.set(w / 76 * .95, .95, 1); s.renderOrder = 9; s.name = 'letrero'; return s;
}
let piso = 0, letras = true, ra = null;
function ver(i) { piso = i; pisos.forEach((p, k) => p.visible = k === i); document.querySelectorAll('[data-piso]').forEach(b => b.setAttribute('aria-pressed', +b.dataset.piso === i)); }
function rotulos(v) { letras = v; maq.traverse(e => { if (e.name === 'letrero') e.visible = v; }); $('#letras').setAttribute('aria-pressed', v); }
document.querySelectorAll('[data-piso]').forEach(b => b.onclick = () => ver(+b.dataset.piso)); $('#letras').onclick = () => rotulos(!letras); $('#girar').onclick = () => { o.autoRotate = !o.autoRotate; $('#girar').setAttribute('aria-pressed', o.autoRotate); };
const inicio = () => { const a = innerWidth / innerHeight, k = Math.max(1.16, 1.95 / a); cam.position.set(-13 * k, 27 * k, 35 * k); o.target.set(0, 0, 0); };
const medir = () => { if (r.xr.isPresenting || (ra && ra.est.activa)) return; r.setSize(innerWidth, innerHeight); cam.aspect = innerWidth / innerHeight; cam.updateProjectionMatrix(); }; addEventListener('resize', medir); medir(); inicio(); ver(0); $('#girar').click();

// ---- visor: gatillo sostenido mueve y gira la maqueta, gatillo corto cambia de piso, dos gatillos cambian el tamano
const ESC = 1 / 40, ctrl = [0, 1].map(i => { const c = r.xr.getController(i); c.add(new T.Line(new T.BufferGeometry().setFromPoints([new T.Vector3(), new T.Vector3(0, 0, -1.2)]), new T.LineBasicMaterial({ color: 0x7fe3ea }))); c.addEventListener('selectstart', () => { c.t0 = performance.now(); c.toma = true; c.camino = 0; c.ant = null; }); c.addEventListener('selectend', () => { c.toma = false; if (performance.now() - c.t0 < 280 && c.camino < .03) ver(1 - piso); }); esc.add(c); return c; });
const P = new T.Vector3(), dir = new T.Vector3(); let dist0 = 0, esc0 = 1;
function manos() {
  const a = ctrl.filter(c => c.toma);
  if (a.length === 2) { const d = a[0].getWorldPosition(new T.Vector3()).distanceTo(a[1].getWorldPosition(P)); if (!dist0) { dist0 = d; esc0 = maq.scale.x; } maq.scale.setScalar(T.MathUtils.clamp(esc0 * d / dist0, 1 / 90, 1 / 12)); a.forEach(c => { c.ant = null; c.camino = 1; }); return; }
  dist0 = 0; if (a.length !== 1) return; const c = a[0]; c.getWorldPosition(P); c.getWorldDirection(dir); const g = Math.atan2(dir.x, dir.z);
  if (c.ant) { const m = P.clone().sub(c.ant.p); c.camino += m.length(); if (performance.now() - c.t0 > 200) { maq.position.addScaledVector(m, 1.6); maq.rotation.y += Math.atan2(Math.sin(g - c.ant.g), Math.cos(g - c.ant.g)) * 1.5; } } c.ant = { p: P.clone(), g };
}
let colocar = 0; r.xr.addEventListener('sessionstart', () => { maq.scale.setScalar(ESC); maq.rotation.set(0, 0, 0); colocar = 12; o.enabled = false; }); r.xr.addEventListener('sessionend', () => { maq.scale.setScalar(1); maq.position.set(0, 0, 0); maq.rotation.set(0, 0, 0); o.enabled = true; medir(); inicio(); });
r.setAnimationLoop(() => {
  if (r.xr.isPresenting) { if (colocar && !--colocar) { const c = r.xr.getCamera(); c.getWorldPosition(P); c.getWorldDirection(dir); dir.y = 0; dir.normalize(); maq.position.copy(P).addScaledVector(dir, .75); maq.position.y = Math.max(.55, P.y - .55); maq.rotation.y = Math.atan2(-dir.x, -dir.z); } manos(); } else if (ra && ra.est.activa) ra.cuadro(); else o.update();
  r.render(esc, cam);
});
const b = $('#ra'), aviso = $('#aviso'), decir = t => { aviso.textContent = t; }, visor = /OculusBrowser|Quest/i.test(navigator.userAgent);
ra = camaraRA({ r, cam, maq, video: $('#camara'), decir, alFijar: v => { $('#fijar').textContent = v ? 'Mover' : 'Fijar aquí'; }, alCambiar: v => {
  document.body.classList.toggle('ra', v); o.enabled = !v; o.autoRotate = false; $('#girar').setAttribute('aria-pressed', false); b.textContent = v ? 'Cerrar cámara' : 'Ver en realidad aumentada'; r.setPixelRatio(Math.min(devicePixelRatio, v ? 1.5 : 2));
  if (!v) { cam.near = .02; cam.fov = 38; cam.quaternion.identity(); maq.scale.setScalar(1); maq.position.set(0, 0, 0); maq.rotation.set(0, 0, 0); medir(); inicio(); }
} });
$('#fijar').onclick = () => ra.fijar();
(async () => {
  const movil = !visor && matchMedia('(pointer: coarse)').matches && isSecureContext && navigator.mediaDevices && navigator.mediaDevices.getUserMedia;
  if (movil) { b.hidden = false; b.textContent = 'Ver en realidad aumentada'; b.onclick = () => ra.est.activa ? ra.cerrar() : ra.abrir(); ra.abrir(); return; }      // al escanear el QR pide la camara sin tocar nada
  if (visor && navigator.xr && isSecureContext && await navigator.xr.isSessionSupported('immersive-ar').catch(() => false)) { b.hidden = false; b.onclick = async () => { try { await r.xr.setSession(await navigator.xr.requestSession('immersive-ar', { requiredFeatures: ['local-floor'] })); } catch (e) { aviso.textContent = 'No se pudo abrir en realidad aumentada: ' + e.message; } }; }
})(); window.LISTO = true; window.VISOR = { ver, cam, o, maq, ra };
