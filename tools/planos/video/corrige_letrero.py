"""Rehace el letrero 'CENTRO DE INNOVACION' que el editor externo deformo en la toma de recepcion. python corrige_letrero.py ENTRADA SALIDA"""
import sys, os, subprocess, cv2, numpy as np
from PIL import Image, ImageDraw, ImageFont
ent, sal = sys.argv[1:3]; c = cv2.VideoCapture(ent); F = []
while True:
    r, f = c.read()
    if not r: break
    F.append(f)
REF = min(167, len(F) - 1); P = lambda x, y: (1300 + x * 4 / 3, 100 + y * 4 / 3)
L1 = np.array([P(258, 193), P(329, 167), P(329, 202), P(258, 226)], np.float32); L2 = np.array([P(250, 238), P(352, 220), P(352, 258), P(250, 276)], np.float32)      # cuadros del texto en el cuadro REF
panel = np.array([P(222, 150), P(400, 40), P(400, 420), P(222, 420)], np.float32); gr = [cv2.cvtColor(f, cv2.COLOR_BGR2GRAY) for f in F]
def paso(a, b, H):      # homografia del panel entre dos cuadros vecinos
    m = np.zeros_like(gr[a]); cv2.fillConvexPoly(m, cv2.perspectiveTransform(panel[None], H)[0].astype(int), 255); p = cv2.goodFeaturesToTrack(gr[a], 400, .01, 6, mask=m); q, s, _ = cv2.calcOpticalFlowPyrLK(gr[a], gr[b], p, None, winSize=(31, 31), maxLevel=4); z, s2, _ = cv2.calcOpticalFlowPyrLK(gr[b], gr[a], q, None, winSize=(31, 31), maxLevel=4)
    k = (s[:, 0] == 1) & (np.linalg.norm((p - z)[:, 0], axis=1) < .7); D, _ = cv2.findHomography(p[k], q[k], cv2.RANSAC, 1.2); return D @ H
HS = {REF: np.eye(3)}
for i in range(REF, 0, -1): HS[i - 1] = paso(i, i - 1, HS[i])
for i in range(REF, len(F) - 1): HS[i + 1] = paso(i, i + 1, HS[i])
def texto(t):
    f = ImageFont.truetype(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/_Project/Fonts/Roboto-Bold.ttf'), 160); b = f.getbbox(t); im = Image.new('L', (b[2] - b[0] + 8, b[3] - b[1] + 8)); ImageDraw.Draw(im).text((4 - b[0], 4 - b[1]), t, 255, f); return np.asarray(im)
TX = [(texto('CENTRO DE'), L1), (texto('INNOVACIÓN'), L2)]; h, w = F[0].shape[:2]
ff = subprocess.Popen(f'ffmpeg -y -loglevel error -f rawvideo -pix_fmt bgr24 -s {w}x{h} -r 24 -i - -c:v libx264 -preset medium -crf 13 -pix_fmt yuv420p {sal}'.split(), stdin=subprocess.PIPE)
for i, f in enumerate(F):
    H = HS[i]; zona = np.zeros((h, w), np.uint8)
    for _, q in TX: g = q + (q - q.mean(0)) * [.16, .22]; cv2.fillConvexPoly(zona, cv2.perspectiveTransform(g[None].astype(np.float32), H)[0].astype(int), 255)
    x, y, a, b = cv2.boundingRect(zona); x0, y0, x1, y1 = max(0, x - 30), max(0, y - 30), min(w, x + a + 30), min(h, y + b + 30); R = f[y0:y1, x0:x1].copy(); Z = zona[y0:y1, x0:x1]
    med = cv2.morphologyEx(cv2.cvtColor(R, cv2.COLOR_BGR2GRAY), cv2.MORPH_CLOSE, np.ones((25, 25), np.uint8)); lum = cv2.cvtColor(R, cv2.COLOR_BGR2GRAY); M = ((lum < med * .55) & (Z > 0)).astype(np.uint8) * 255; M = cv2.dilate(M, np.ones((7, 7), np.uint8)); R = cv2.inpaint(R, M, 5, cv2.INPAINT_TELEA)
    al = np.zeros(R.shape[:2], np.float32); T = np.array([[1, 0, -x0], [0, 1, -y0], [0, 0, 1.]])
    for t, q in TX: s = np.array([(0, 0), (t.shape[1], 0), (t.shape[1], t.shape[0]), (0, t.shape[0])], np.float32); G = T @ H @ cv2.getPerspectiveTransform(s, q.astype(np.float32)); al = np.maximum(al, cv2.warpPerspective(t, G, (R.shape[1], R.shape[0]), flags=cv2.INTER_AREA).astype(np.float32) / 255)
    al = cv2.GaussianBlur(al, (3, 3), 0)[..., None]; som = cv2.GaussianBlur(np.roll(al[..., 0], (3, 3), (0, 1)), (7, 7), 0)[..., None] * .35; R = R * (1 - som); R = R * (1 - al) + np.array([26, 28, 32.]) * al; f = f.copy(); f[y0:y1, x0:x1] = np.clip(R, 0, 255).astype(np.uint8); ff.stdin.write(f.tobytes())
ff.stdin.close(); ff.wait(); print('LISTO', len(F))
