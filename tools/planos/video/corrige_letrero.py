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
    H = HS[i]; u = L2[1] - L2[0]; arr = L1[0] - L2[3]; e = np.array([L2[0] + (L1[0] - L2[0]) * [0, 1] - u * .11 + arr * .26, L2[1] + (L1[1] - L2[1]) * [0, 1] + u * .12 + arr * .26, L2[2] + u * .12 - arr * .05, L2[3] - u * .11 - arr * .05], np.float32)
    g = cv2.perspectiveTransform(e[None], H)[0]; zona = np.zeros((h, w), np.uint8); cv2.fillConvexPoly(zona, np.round(g).astype(int), 255); x, y, a, b = cv2.boundingRect(zona); x0, y0, x1, y1 = max(0, x - 30), max(0, y - 30), min(w, x + a + 30), min(h, y + b + 30)
    R = f[y0:y1, x0:x1].astype(np.float32); Z = zona[y0:y1, x0:x1] > 0; O = R.copy()
    for cx in np.nonzero(Z.any(0))[0]:      # los listones son verticales: cada columna se interpola entre lo que hay encima y debajo del texto
        r = np.nonzero(Z[:, cx])[0]; r0, r1 = r[0], r[-1]; ar, ab = R[max(0, r0 - 8):r0, cx].mean(0), R[r1 + 1:r1 + 7, cx].mean(0); k = ((r - r0) / max(1, r1 - r0))[:, None]; O[r, cx] = ar * (1 - k) + ab * k
    m = cv2.GaussianBlur(Z.astype(np.float32), (5, 5), 0)[..., None]; R = R * (1 - m) + (O + np.random.default_rng(i).normal(0, 1.5, O.shape)) * m
    al = np.zeros(R.shape[:2], np.float32); T = np.array([[1, 0, -x0], [0, 1, -y0], [0, 0, 1.]])
    for t, q in TX: s = np.array([(0, 0), (t.shape[1], 0), (t.shape[1], t.shape[0]), (0, t.shape[0])], np.float32); G = T @ H @ cv2.getPerspectiveTransform(s, q.astype(np.float32)); al = np.maximum(al, cv2.warpPerspective(t, G, (R.shape[1], R.shape[0]), flags=cv2.INTER_AREA).astype(np.float32) / 255)
    al = cv2.GaussianBlur(al, (3, 3), 0)[..., None]; som = cv2.GaussianBlur(np.roll(al[..., 0], (3, 3), (0, 1)), (7, 7), 0)[..., None] * .35; R = R * (1 - som); R = R * (1 - al) + np.array([26, 28, 32.]) * al; f = f.copy(); f[y0:y1, x0:x1] = np.clip(R, 0, 255).astype(np.uint8); ff.stdin.write(f.tobytes())
ff.stdin.close(); ff.wait(); print('LISTO', len(F))
