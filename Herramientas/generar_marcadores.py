# -*- coding: utf-8 -*-
"""
Genera los cuatro marcadores (Image Targets) del Banco Andino · Grupo 7.
PNG opaco, 1772 x 1181 px = 15 x 10 cm a 300 ppp. Alto contraste, detalles
asimétricos repartidos por toda la tarjeta, sin patrones repetidos.

Uso:  python Herramientas/generar_marcadores.py
Requiere: Pillow, numpy
Salida: Marcadores/Marcador_<Dia>.png  (y copia en Assets/BancoAndino/Marcadores)
        Marcadores/analisis_marcadores.txt  (indicador local de esquinas; NO sustituye
        la calificación de estrellas de Vuforia Target Manager)
"""
import math
import os
import random
import shutil

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUT = os.path.join(ROOT, "Marcadores")
UNITY = os.path.join(ROOT, "BancoAndino_G7_Unity", "Assets", "BancoAndino", "Marcadores")
W, H = 1772, 1181  # 15 x 10 cm @ 300 ppp

FONT_B = "C:/Windows/Fonts/arialbd.ttf"
FONT_R = "C:/Windows/Fonts/arial.ttf"

NEGRO = (20, 22, 26)
AZUL = (24, 64, 125)
AMBAR = (232, 152, 0)
GRIS = (110, 118, 128)
BLANCO = (255, 255, 255)

DIAS = [
    ("Viernes", "VIERNES 5 FEB", "Puesto de Hugo Benavides", 501),
    ("Sabado", "SÁBADO 6 FEB", "Estación SWIFT", 602),
    ("Lunes", "LUNES 8 FEB", "Mesa de coordinación", 803),
    ("Martes", "MARTES 9 FEB", "Puesto de seguimiento", 904),
]


def font(path, size):
    try:
        return ImageFont.truetype(path, size)
    except OSError:
        return ImageFont.load_default()


def poly_random(rng, cx, cy, r):
    n = rng.choice([3, 3, 4, 5])
    a0 = rng.uniform(0, math.tau)
    pts = []
    for k in range(n):
        a = a0 + k * math.tau / n + rng.uniform(-0.45, 0.45)
        rr = r * rng.uniform(0.55, 1.0)
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    return pts


def icono(d, dia, x, y, s):
    """Icono grande y asimétrico del objeto del día (zona superior izquierda)."""
    lw = max(6, s // 28)
    if dia == "Viernes":  # impresora
        d.rectangle([x, y + s * 0.35, x + s, y + s * 0.8], fill=NEGRO)
        d.polygon([(x + s * 0.18, y + s * 0.35), (x + s * 0.25, y), (x + s * 0.8, y), (x + s * 0.82, y + s * 0.35)], fill=BLANCO, outline=NEGRO, width=lw)
        d.rectangle([x + s * 0.12, y + s * 0.8, x + s * 0.9, y + s * 0.98], fill=GRIS)
        d.ellipse([x + s * 0.82, y + s * 0.45, x + s * 0.92, y + s * 0.55], fill=AMBAR)
    elif dia == "Sabado":  # monitor con alerta
        d.rectangle([x, y, x + s, y + s * 0.66], fill=NEGRO)
        d.rectangle([x + s * 0.06, y + s * 0.06, x + s * 0.94, y + s * 0.58], fill=AMBAR)
        d.polygon([(x + s * 0.5, y + s * 0.1), (x + s * 0.72, y + s * 0.52), (x + s * 0.28, y + s * 0.52)], fill=NEGRO)
        d.rectangle([x + s * 0.47, y + s * 0.22, x + s * 0.53, y + s * 0.4], fill=AMBAR)
        d.rectangle([x + s * 0.44, y + s * 0.66, x + s * 0.56, y + s * 0.82], fill=NEGRO)
        d.rectangle([x + s * 0.25, y + s * 0.82, x + s * 0.8, y + s * 0.9], fill=NEGRO)
    elif dia == "Lunes":  # teléfono + calendario
        d.polygon([(x, y + s * 0.95), (x + s * 0.62, y + s * 0.95), (x + s * 0.62, y + s * 0.55), (x, y + s * 0.7)], fill=NEGRO)
        d.rounded_rectangle([x - s * 0.05, y + s * 0.38, x + s * 0.3, y + s * 0.56], radius=s // 12, fill=NEGRO)
        for i in range(3):
            for j in range(3):
                d.rectangle([x + s * (0.3 + i * 0.09), y + s * (0.66 + j * 0.08), x + s * (0.36 + i * 0.09), y + s * (0.71 + j * 0.08)], fill=BLANCO)
        d.rectangle([x + s * 0.7, y, x + s * 1.05, y + s * 0.42], fill=BLANCO, outline=NEGRO, width=lw)
        d.rectangle([x + s * 0.7, y, x + s * 1.05, y + s * 0.12], fill=(192, 57, 43))
        d.text((x + s * 0.76, y + s * 0.15), "8", font=font(FONT_B, int(s * 0.25)), fill=NEGRO)
    else:  # reloj / sello de hora + orden
        d.rectangle([x, y + s * 0.1, x + s * 0.72, y + s * 0.95], fill=BLANCO, outline=NEGRO, width=lw)
        for k in range(5):
            d.rectangle([x + s * 0.08, y + s * (0.3 + k * 0.11), x + s * (0.6 - (k % 2) * 0.15), y + s * (0.34 + k * 0.11)], fill=GRIS)
        d.rectangle([x + s * 0.05, y + s * 0.12, x + s * 0.68, y + s * 0.26], fill=(192, 57, 43))
        d.rectangle([x + s * 0.38, y, x + s * 1.1, y + s * 0.3], fill=NEGRO)
        d.text((x + s * 0.44, y + s * 0.02), "9:11", font=font(FONT_B, int(s * 0.22)), fill=AMBAR)


def generar(dia, titulo, subtitulo, seed):
    rng = random.Random(seed)
    img = Image.new("RGB", (W, H), BLANCO)
    d = ImageDraw.Draw(img)

    # Borde grueso con muescas asimétricas (posiciones distintas por día)
    b = 36
    d.rectangle([0, 0, W - 1, H - 1], outline=NEGRO, width=b)
    for _ in range(9):
        lado = rng.randrange(4)
        L = rng.randint(40, 160)
        if lado == 0:
            x = rng.randint(80, W - 240); d.rectangle([x, 0, x + L, b + rng.randint(20, 60)], fill=NEGRO)
        elif lado == 1:
            x = rng.randint(80, W - 240); d.rectangle([x, H - b - rng.randint(20, 60), x + L, H], fill=NEGRO)
        elif lado == 2:
            y = rng.randint(80, H - 240); d.rectangle([0, y, b + rng.randint(20, 60), y + L], fill=NEGRO)
        else:
            y = rng.randint(80, H - 240); d.rectangle([W - b - rng.randint(20, 60), y, W, y + L], fill=NEGRO)

    # Zonas reservadas: icono (arriba izq.) y texto (abajo)
    icon_box = (90, 90, 90 + 420, 90 + 400)
    text_box = (70, H - 330, W - 70, H - 70)

    def libre(x, y, r):
        for (x0, y0, x1, y1) in (icon_box, text_box):
            if x0 - r < x < x1 + r and y0 - r < y < y1 + r:
                return False
        return True

    # Formas dispersas en una rejilla con jitter: cubren toda la tarjeta sin repetir
    paso = 66
    colores = [NEGRO, NEGRO, NEGRO, AZUL, AZUL, GRIS, AMBAR]
    for gy in range(int(b + 20), H - b, paso):
        for gx in range(int(b + 20), W - b, paso):
            if rng.random() < 0.06:
                continue
            cx = gx + rng.uniform(0, paso * 0.8)
            cy = gy + rng.uniform(0, paso * 0.8)
            r = rng.uniform(12, 42)
            if not libre(cx, cy, r):
                continue
            c = rng.choice(colores)
            t = rng.random()
            if t < 0.55:
                d.polygon(poly_random(rng, cx, cy, r), fill=c)
            elif t < 0.75:
                w2, h2 = r * rng.uniform(0.5, 1.4), r * rng.uniform(0.2, 0.7)
                d.rectangle([cx - w2, cy - h2, cx + w2, cy + h2], fill=c)
            elif t < 0.9:
                d.line([(cx - r, cy + rng.uniform(-r, r)), (cx + r, cy + rng.uniform(-r, r))], fill=c, width=rng.randint(8, 18))
            else:
                d.ellipse([cx - r * 0.6, cy - r * 0.6, cx + r * 0.6, cy + r * 0.6], outline=c, width=10)

    icono(d, dia, icon_box[0] + 10, icon_box[1] + 10, 380)

    # Texto del día (asimétrico: alineado a la izquierda con bloque azul a la derecha)
    d.rectangle(text_box, fill=BLANCO)
    d.text((text_box[0] + 20, text_box[1] + 8), titulo, font=font(FONT_B, 150), fill=NEGRO)
    d.text((text_box[0] + 24, text_box[1] + 175), subtitulo + "  ·  Banco Andino · G7 · NRC 30188", font=font(FONT_R, 50), fill=AZUL)
    bx = text_box[2] - 260 - rng.randint(0, 120)
    d.rectangle([bx, text_box[1] + 20, bx + 200, text_box[1] + 150], fill=AZUL)
    d.polygon([(bx + 20, text_box[1] + 130), (bx + 100, text_box[1] + 40), (bx + 180, text_box[1] + 130)], fill=AMBAR)
    d.text((W - 470, H - 92), f"Tarjeta_{dia} · 15 cm", font=font(FONT_R, 30), fill=GRIS)
    return img


def esquinas(img):
    """Indicador aproximado de riqueza de rasgos: esquinas Shi-Tomasi por celda (4x4)."""
    g = np.asarray(img.convert("L").resize((W // 4, H // 4)), dtype=np.float32) / 255.0
    gx = np.zeros_like(g); gy = np.zeros_like(g)
    gx[:, 1:-1] = (g[:, 2:] - g[:, :-2]) / 2
    gy[1:-1, :] = (g[2:, :] - g[:-2, :]) / 2
    def box(a, k=2):
        out = np.zeros_like(a)
        c = np.cumsum(np.cumsum(np.pad(a, ((1, 0), (1, 0))), 0), 1)
        n = 2 * k + 1
        out[k:-k, k:-k] = (c[n:, n:] - c[:-n, n:] - c[n:, :-n] + c[:-n, :-n])[: out.shape[0] - 2 * k, : out.shape[1] - 2 * k]
        return out
    sxx, syy, sxy = box(gx * gx), box(gy * gy), box(gx * gy)
    tr = sxx + syy
    det = sxx * syy - sxy * sxy
    lam = tr / 2 - np.sqrt(np.maximum(tr * tr / 4 - det, 0))
    thr = 0.02
    m = lam > thr
    # supresión de no máximos 5x5 aproximada
    pk = m.copy()
    for dy in range(-2, 3):
        for dx in range(-2, 3):
            if dx == 0 and dy == 0:
                continue
            pk &= lam >= np.roll(np.roll(lam, dy, 0), dx, 1)
    ys, xs = np.nonzero(pk)
    hgt, wid = g.shape
    celdas = np.zeros((4, 4), int)
    for y, x in zip(ys, xs):
        celdas[min(3, y * 4 // hgt), min(3, x * 4 // wid)] += 1
    return len(xs), celdas


def main():
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(UNITY, exist_ok=True)
    lineas = ["Indicador local de esquinas (Shi-Tomasi). NO es la calificación de Vuforia.",
              "La verificación de estrellas en Vuforia Target Manager queda PENDIENTE.", ""]
    for dia, titulo, sub, seed in DIAS:
        img = generar(dia, titulo, sub, seed)
        ruta = os.path.join(OUT, f"Marcador_{dia}.png")
        img.save(ruta, "PNG", dpi=(300, 300), optimize=True)
        shutil.copy2(ruta, UNITY)
        total, celdas = esquinas(img)
        vacias = int((celdas < 5).sum())
        lineas.append(f"Marcador_{dia}.png  {W}x{H}px  esquinas={total}  celdas 4x4 con <5 esquinas={vacias}")
        lineas.append("   " + " | ".join(" ".join(f"{v:3d}" for v in row) for row in celdas))
        print(lineas[-2])
    with open(os.path.join(OUT, "analisis_marcadores.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(lineas) + "\n")


if __name__ == "__main__":
    main()
