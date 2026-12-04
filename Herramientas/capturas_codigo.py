"""
Capturas legibles del código real del proyecto para la presentación.
Extrae cada método completo del archivo fuente (con sus números de línea reales)
y lo dibuja con resaltado de sintaxis.
Uso: python capturas_codigo.py <carpeta_salida>
Requiere: pip install pygments pillow
"""
import os, re, sys
from pygments import highlight
from pygments.lexers import CSharpLexer
from pygments.formatters import ImageFormatter

AQUI = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(AQUI, "..", "BancoAndino_G7_Unity", "Assets", "BancoAndino", "Scripts", "Runtime")

CAPTURAS = [
    ("01_Camara_Mouse_Tacto", "Juego/CameraController.cs", ["void Mover(Vector2 pos)", "void Terminar(Vector2 pos)"]),
    ("02_Navegacion_Hotspots", "Juego/HotspotNavigation.cs", ["public bool MoverA(HotspotNode destino"]),
    ("03_AR_Vuforia_ImageTarget", "ARTargetBinder.cs", [("var target = metodo.Invoke", "Image Target creado")]),
    ("04_Decisiones_Consecuencias", "Juego/UIManager.cs", ["public void ConfirmarDecision()"]),
    ("05_Bug_Toque_Muebles", "Juego/CameraController.cs", ["public static bool ResolverRayo("]),
    ("06_Guia_Narrada", "Juego/GuiaNarrada.cs", ["void Update()", "public void NarrarObjetivo()"]),
]


def metodo(lineas, firma):
    if isinstance(firma, tuple):   # tramo explícito (desde, hasta)
        a = next(i for i, l in enumerate(lineas) if firma[0] in l)
        b = next(i for i, l in enumerate(lineas) if i > a and firma[1] in l)
        return a, b
    ini = next(i for i, l in enumerate(lineas) if firma in l)
    # incluye los comentarios /// inmediatamente anteriores
    while ini > 0 and lineas[ini - 1].strip().startswith("///"):
        ini -= 1
    prof, abierto = 0, False
    for j in range(ini, len(lineas)):
        prof += lineas[j].count("{") - lineas[j].count("}")
        if "{" in lineas[j]:
            abierto = True
        if abierto and prof == 0:
            return ini, j
    raise ValueError(firma)


def main():
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    for nombre, archivo, firmas in CAPTURAS:
        ruta = os.path.join(SRC, archivo)
        lineas = open(ruta, encoding="utf-8").read().splitlines()
        bloques = [metodo(lineas, f) for f in firmas]
        ini = min(b[0] for b in bloques)
        fin = max(b[1] for b in bloques)
        sangria = min(len(l) - len(l.lstrip()) for l in lineas[ini:fin + 1] if l.strip())
        texto = "\n".join(l[sangria:] for l in lineas[ini:fin + 1])
        fmt = ImageFormatter(style="monokai", font_name="Consolas", font_size=22, line_numbers=True,
                             line_number_start=ini + 1, line_number_pad=16, line_pad=4, image_pad=18,
                             line_number_bg="#1e1f1c", line_number_fg="#8f908a")
        png = highlight(texto, CSharpLexer(), fmt)
        destino = os.path.join(out, nombre + ".png")
        open(destino, "wb").write(png)
        print(nombre, f"{archivo}:{ini + 1}-{fin + 1}")


if __name__ == "__main__":
    main()
