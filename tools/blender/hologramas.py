# Figuras de los hologramas interactivos (sala 1, Galería holográfica, y sala 5, cofre de la Bahía pirata).
#
#   blender -b --factory-startup --python tools/blender/hologramas.py -- <carpeta del proyecto>
#
# Salida: Assets/_Project/Art/Models/Hologramas/holo_<nombre>.fbx (una malla, un material, normales suaves para que el
# borde brille con el shader Inmersivo/Brillo en modo fantasma). Convención igual que la utilería: metros, origen a los
# pies, frente hacia -Y (en Unity, +Z: el holograma gira para mirar al visitante).

import os, sys

os.environ["UTILERIA_COMO_MODULO"] = "1"
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import utileria as u  # noqa: E402

ROOT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.getcwd()
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "Hologramas")
M = "Gris"   # un solo material: Unity lo pinta con el shader de holograma


def piernas(cadera):
    for s in (-1, 1):
        u.seg((s * 0.06, 0.0, 0.02), (s * 0.06, 0.0, cadera), 0.042, M, r1=0.05)                   # pierna
        u.blob(s * 0.06, -0.03, 0.035, 0.045, 0.075, 0.035, M, sub=1, jitter=0.0)                    # bota/zapato


def drake():
    """Francis Drake: botas, calzas, jubón con cinturón, gorguera, barba en punta, sombrero con pluma y espada en alto."""
    piernas(0.45)
    u.seg((0, 0, 0.36), (0, 0, 0.66), 0.17, M, r1=0.12, n=16)                                     # jubón y faldón
    u.blob(0, 0, 0.62, 0.135, 0.095, 0.13, M, sub=2, jitter=0.0)                                   # pecho
    u.cyl(0, 0, 0.14, 0.48, 0.51, M, seg=16)                                                       # cinturón
    u.seg((0, 0.07, 0.74), (0, 0.13, 0.26), 0.12, M, r1=0.17, n=12)                                # capa a la espalda
    u.cyl(0, 0, 0.10, 0.735, 0.765, M, seg=18)                                                     # gorguera
    u.blob(0, 0, 0.83, 0.07, 0.075, 0.085, M, sub=2, jitter=0.0)                                   # cabeza
    u.seg((0, -0.05, 0.80), (0, -0.075, 0.73), 0.035, M, r1=0.005, n=8)                            # barba en punta
    u.cyl(0, 0.0, 0.12, 0.895, 0.905, M, seg=20)                                                   # ala del sombrero
    u.cyl(0, 0.0, 0.065, 0.90, 0.96, M, seg=14, r2=0.055)                                          # copa
    u.seg((0.04, 0.03, 0.94), (0.13, 0.07, 1.02), 0.012, M, r1=0.004, n=6)                         # pluma
    # brazo izquierdo a la cintura; derecho en alto con la espada
    u.seg((-0.15, 0, 0.72), (-0.19, -0.02, 0.56), 0.038, M)
    u.seg((-0.19, -0.02, 0.56), (-0.12, -0.06, 0.50), 0.034, M)
    u.seg((0.15, 0, 0.72), (0.25, -0.08, 0.84), 0.038, M)
    u.seg((0.25, -0.08, 0.84), (0.30, -0.14, 0.97), 0.034, M)
    u.blob(0.30, -0.14, 0.97, 0.03, 0.03, 0.03, M, sub=1, jitter=0.0)
    u.seg((0.30, -0.14, 0.95), (0.33, -0.22, 1.30), 0.012, M, r1=0.004, n=6)                       # hoja de la espada
    u.seg((0.27, -0.14, 0.99), (0.34, -0.14, 0.96), 0.01, M, n=6)                                   # guarda


def guia():
    """Guía del centro: zapatillas, pantalón, polerón, pelo tomado; saluda con una mano y sostiene una tablet."""
    piernas(0.47)
    u.blob(0, 0, 0.47, 0.12, 0.085, 0.06, M, sub=2, jitter=0.0)                                    # cadera
    u.seg((0, 0, 0.46), (0, 0, 0.74), 0.13, M, r1=0.12, n=16)                                     # polerón
    u.blob(0, 0, 0.72, 0.15, 0.09, 0.06, M, sub=2, jitter=0.0)                                     # hombros
    u.seg((0, 0.06, 0.74), (0, 0.08, 0.80), 0.07, M, n=12)                                         # capucha
    u.cyl(0, 0, 0.035, 0.76, 0.80, M, seg=10)                                                      # cuello
    u.blob(0, 0, 0.86, 0.068, 0.072, 0.082, M, sub=2, jitter=0.0)                                  # cabeza
    u.blob(0, 0.015, 0.895, 0.075, 0.075, 0.06, M, sub=2, jitter=0.0)                              # pelo
    u.blob(0, 0.09, 0.86, 0.035, 0.035, 0.05, M, sub=1, jitter=0.0)                                # moño
    u.seg((0.15, 0, 0.73), (0.24, -0.02, 0.86), 0.036, M)                                           # brazo que saluda
    u.seg((0.24, -0.02, 0.86), (0.25, -0.04, 1.01), 0.032, M)
    u.blob(0.25, -0.04, 1.04, 0.03, 0.015, 0.04, M, sub=1, jitter=0.0)
    u.seg((-0.15, 0, 0.73), (-0.18, -0.03, 0.57), 0.036, M)                                         # brazo con la tablet
    u.seg((-0.18, -0.03, 0.57), (-0.10, -0.13, 0.55), 0.032, M)
    u.box(-0.17, -0.01, -0.17, -0.15, 0.50, 0.62, M)                                               # tablet


def galeon():
    """El Golden Hind de Drake: casco, castillo de popa, tres mástiles con velas hinchadas y bandera."""
    L = 0.70
    u.blob(0, 0, 0.10, 0.09, L / 2, 0.08, M, sub=2, jitter=0.0)                                    # casco
    u.box(-0.085, 0.085, -L * 0.42, L * 0.42, 0.10, 0.15, M)                                       # cubierta
    u.box(-0.08, 0.08, L * 0.20, L * 0.46, 0.15, 0.24, M)                                          # castillo de popa
    u.box(-0.07, 0.07, -L * 0.42, -L * 0.28, 0.15, 0.20, M)                                        # castillo de proa
    u.seg((0, -L * 0.42, 0.16), (0, -L * 0.62, 0.26), 0.008, M, n=6)                               # bauprés
    for y, alto in ((-L * 0.22, 0.48), (0.0, 0.58), (L * 0.26, 0.42)):
        u.cyl(0, y, 0.009, 0.15, 0.15 + alto, M, seg=6)
        for k, z in enumerate((0.22, 0.22 + alto * 0.42)):
            ancho = 0.15 - 0.03 * k
            u.blob(0, y - 0.01, z + 0.07, ancho, 0.02, 0.065, M, sub=1, jitter=0.0)               # vela hinchada
            u.seg((-ancho, y, z + 0.14), (ancho, y, z + 0.14), 0.005, M, n=5)                     # verga
    u.box(0, 0.10, -0.002, 0.002, 0.68, 0.73, M)                                                   # bandera


def main():
    os.makedirs(OUT, exist_ok=True)
    u.limpiar()
    for nom, fn in (("holo_drake", drake), ("holo_guia", guia), ("holo_galeon", galeon)):
        fn()
        tris = u.exportar(nom, OUT)
        print("[Hologramas] %-12s %5d triángulos" % (nom, tris))
    print("[Hologramas] LISTO")


main()
