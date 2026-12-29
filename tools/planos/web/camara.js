// Realidad aumentada en el celular sin instalar nada: la maqueta flota sobre la imagen de la camara, donde la persona apunta.
// Sigue la punteria hasta tocar "Fijar aqui"; desde ahi el giroscopio la mantiene en esa direccion. No mide desplazamientos: al caminar, la maqueta acompana.
import * as T from 'three';
const FOV = 66 * Math.PI / 180, ALTO = .6, INCL = 34 * Math.PI / 180, rad = Math.PI / 180;      // vision del lado largo de la camara; altura del celular sobre la mesa; inclinacion minima para que siempre se vea el interior
export function camaraRA({ r, cam, maq, video, decir, alCambiar, alFijar }) {
  const est = { activa: false, fija: false, sensor: false }, qDisp = new T.Quaternion(), e = new T.Euler(), qx = new T.Quaternion(-Math.SQRT1_2, 0, 0, Math.SQRT1_2), Z = new T.Vector3(0, 0, 1), Y = new T.Vector3(0, 1, 0), X = new T.Vector3(1, 0, 0), qs = new T.Quaternion(), qa = new T.Quaternion();
  const metaP = new T.Vector3(), metaQ = new T.Quaternion(), d = new T.Vector3(); let rumbo = 0, giro = .42, zoom = 1, base = .008, flujo = null, dist = 1, pedido = false;
  const orient = ev => { if (ev.beta === null || ev.alpha === null) return; const primera = !est.sensor; est.sensor = true; e.set(ev.beta * rad, ev.alpha * rad, -ev.gamma * rad, 'YXZ'); qDisp.setFromEuler(e).multiply(qx).multiply(qs.setFromAxisAngle(Z, -((screen.orientation && screen.orientation.angle) || window.orientation || 0) * rad));
    if (primera) { cam.quaternion.copy(qDisp); apuntar(); maq.position.copy(metaP); maq.quaternion.copy(metaQ).multiply(qa.setFromAxisAngle(Y, giro)); } };      // el sensor puede llegar despues de fijarla (iPhone): se vuelve a poner al centro
  const pideSensor = () => { const D = window.DeviceOrientationEvent; if (pedido || est.sensor || !D || !D.requestPermission) return; pedido = true; D.requestPermission().then(p => { if (p !== 'granted') return; removeEventListener('deviceorientation', orient); addEventListener('deviceorientation', orient); }).catch(() => { pedido = false; }); };      // iPhone: solo se puede pedir despues de un toque
  function apuntar() {
    d.copy(Z).negate().applyQuaternion(cam.quaternion); const baja = Math.asin(T.MathUtils.clamp(-d.y, -1, 1)), h = Math.hypot(d.x, d.z);
    dist = T.MathUtils.clamp(ALTO / Math.max(.01, -d.y), .75, 1.2); metaP.copy(d).multiplyScalar(dist);
    if (h > .2) rumbo = Math.atan2(-d.x, -d.z); else { d.copy(Y).applyQuaternion(cam.quaternion); rumbo = Math.atan2(-d.x, -d.z); }      // mirando casi derecho hacia abajo, manda el borde superior del celular
    metaQ.setFromAxisAngle(Y, rumbo).multiply(qa.setFromAxisAngle(X, Math.max(0, INCL - baja)));
  }
  function medidas() { const vw = video.videoWidth, vh = video.videoHeight; if (!vw) return; const s = Math.max(innerWidth / vw, innerHeight / vh), foco = .5 * Math.max(vw, vh) / Math.tan(FOV / 2); cam.fov = 2 * Math.atan(innerHeight / s / 2 / foco) / rad; cam.aspect = innerWidth / innerHeight; cam.near = .01; cam.updateProjectionMatrix(); r.setSize(innerWidth, innerHeight); }
  const talla = () => .92 * 2 * dist * Math.tan(cam.fov * rad / 2) * Math.min(cam.aspect, 1.5) / 52;      // entra completa a lo ancho de la pantalla
  const dedos = new Map(); let d0 = 0, z0 = 1; const lejos = () => { const [a, b] = [...dedos.values()]; return Math.hypot(a[0] - b[0], a[1] - b[1]); };
  const baja = ev => { dedos.set(ev.pointerId, [ev.clientX, ev.clientY]); if (dedos.size === 2) { d0 = lejos(); z0 = zoom; } };
  const mueve = ev => { const a = dedos.get(ev.pointerId); if (!a) return; if (dedos.size === 1) giro += (ev.clientX - a[0]) * .009; dedos.set(ev.pointerId, [ev.clientX, ev.clientY]); if (dedos.size === 2 && d0) zoom = T.MathUtils.clamp(z0 * lejos() / d0, .4, 6); }, sube = ev => { dedos.delete(ev.pointerId); d0 = 0; };
  const EV = [['pointermove', mueve], ['pointerup', sube], ['pointercancel', sube], ['resize', medidas], ['click', pideSensor]];
  function fijar(v = !est.fija) { est.fija = v; alFijar(v); decir(v ? 'Maqueta fija. Arrastra para girarla, dos dedos para agrandarla.' : 'Apunta donde quieras ver la maqueta.'); clearTimeout(fijar.t); fijar.t = setTimeout(() => decir(''), 3500); }
  async function abrir() {
    if (est.activa) return true; decir('Permite usar la cámara para ver la maqueta frente a ti.');
    try { flujo = await navigator.mediaDevices.getUserMedia({ audio: false, video: { facingMode: { ideal: 'environment' }, width: { ideal: 1280 }, height: { ideal: 720 } } }); }
    catch (x) { decir(x.name === 'NotAllowedError' ? 'Sin permiso de cámara. Toca “Ver en realidad aumentada” para intentarlo otra vez; si no aparece la pregunta, actívala en los ajustes del navegador.' : 'No se pudo abrir la cámara. Puedes ver la maqueta en 3D aquí mismo.'); return false; }
    video.srcObject = flujo; video.hidden = false; await video.play().catch(() => {}); if (!video.videoWidth) await new Promise(f => video.addEventListener('loadedmetadata', f, { once: true }));
    est.activa = true; giro = .42; zoom = 1; cam.position.set(0, 0, 0); qDisp.setFromEuler(e.set(-.6, 0, 0, 'YXZ')); cam.quaternion.copy(qDisp); medidas(); apuntar(); maq.position.copy(metaP); maq.quaternion.copy(metaQ); maq.scale.setScalar(base = talla());
    addEventListener('deviceorientation', orient); r.domElement.addEventListener('pointerdown', baja); EV.forEach(a => addEventListener(...a)); alCambiar(true); fijar(false); return true;
  }
  function cerrar() { est.activa = false; flujo.getTracks().forEach(t => t.stop()); video.hidden = true; video.srcObject = null; removeEventListener('deviceorientation', orient); est.sensor = pedido = false; r.domElement.removeEventListener('pointerdown', baja); EV.forEach(a => removeEventListener(...a)); dedos.clear(); clearTimeout(fijar.t); decir(''); alCambiar(false); }
  function cuadro() { cam.quaternion.slerp(qDisp, .5); if (!est.fija) { apuntar(); base = talla(); } maq.position.lerp(metaP, .35); maq.quaternion.slerp(qs.copy(metaQ).multiply(qa.setFromAxisAngle(Y, giro)), .4); maq.scale.setScalar(T.MathUtils.lerp(maq.scale.x, base * zoom, .3)); }
  return { est, abrir, cerrar, cuadro, fijar };
}
