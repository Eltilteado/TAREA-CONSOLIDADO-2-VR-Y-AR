"""
Genera la presentación editable (PPTX) de la exposición con capturas reales
del juego (fotogramas de la grabación de gameplay), capturas del código real,
el video MP4 incrustado y notas del presentador.

Uso: python generar_ppt.py <carpeta_grabacion> <carpeta_capturas_codigo> <salida.pptx> <video.mp4>
Requiere: pip install python-pptx pillow imageio-ffmpeg
"""
import os, re, subprocess, sys
from datetime import datetime
import imageio_ffmpeg
from PIL import Image
from pptx import Presentation
from pptx.util import Inches, Pt, Emu
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.enum.shapes import MSO_SHAPE

FF = imageio_ffmpeg.get_ffmpeg_exe()
PETROLEO = RGBColor(0x0E, 0x34, 0x40)
OSCURO = RGBColor(0x08, 0x1E, 0x26)
CIAN = RGBColor(0x38, 0xD6, 0xE6)
AMBAR = RGBColor(0xF2, 0xA9, 0x00)
BLANCO = RGBColor(0xF4, 0xF7, 0xF9)
GRIS = RGBColor(0xC9, 0xCE, 0xD6)
VERDE = RGBColor(0x2E, 0x9E, 0x4F)
FUENTE = "Segoe UI"
GUIA = []          # (título, qué decir, preguntas) para Guia_Exposicion.md
_TITULO = ["Portada"]


def fotogramas(base, destino):
    """Extrae fotogramas de la grabación real en momentos clave (según el registro de eventos)."""
    os.makedirs(destino, exist_ok=True)
    sinc = open(os.path.join(base, "sincronia.txt"), encoding="utf-8-sig").read()
    t_ff = datetime.strptime(re.search(r"ffmpeg_inicio\t(\S+)", sinc).group(1), "%H:%M:%S.%f")
    ev = []
    for l in open(os.path.join(base, "eventos.txt"), encoding="utf-8"):
        p = l.rstrip("\n").split("\t")
        if len(p) >= 2:
            ev.append((float(p[0].replace(",", ".")), p[1], p[2] if len(p) > 2 else ""))
    t_ini = datetime.strptime(next(e[2] for e in ev if e[1] == "inicio"), "%H:%M:%S.%f")
    off = (t_ini - t_ff).total_seconds()

    def T(n, a=None):
        return off + next(e[0] for e in ev if e[1] == n and (a is None or e[2] == a))
    momentos = {
        "cine_titulo": T("voz", "intro_1") + 3.0,
        "cine_impresora": T("voz", "intro_2") + 3.5,
        "cine_swift": T("voz", "intro_3") + 3.5,
        "cine_crisis": T("voz", "intro_4") + 4.0,
        "tutorial": T("voz", "tut_mover") + 2.5,
        "dialogo": T("toque", "npc_carmen") + 2.0,
        "inspeccion": T("toque", "expediente") + 3.5,
        "capitulo1": T("capitulo", "1") + 2.0,
        "decision": T("decision", "0") + 1.8,
        "minijuego": T("minijuego") + 5.5,
        "resultados": T("resultados") + 4.0,
        "ar": T("fin") - 1.0,
        "ataque": T("fase", "1") + 4.5,
        "ataque_fin": T("ataque_fin") + 2.0,
        "marco": T("marco") + 6.0,
        "menu": T("menu") + 2.0,
    }
    rutas = {}
    for k, t in momentos.items():
        r = os.path.join(destino, k + ".jpg")
        subprocess.run([FF, "-y", "-loglevel", "error", "-ss", f"{t:.2f}", "-i", os.path.join(base, "gameplay.mkv"),
                        "-frames:v", "1", "-q:v", "2", r], check=True)
        rutas[k] = r
    return rutas


def fondo(slide, color=PETROLEO):
    f = slide.background.fill
    f.solid()
    f.fore_color.rgb = color


def caja(slide, x, y, w, h, color, transparencia=None):
    s = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, x, y, w, h)
    s.fill.solid(); s.fill.fore_color.rgb = color
    s.line.fill.background()
    s.shadow.inherit = False
    return s


def texto(slide, x, y, w, h, parrafos, tam=20, color=BLANCO, negrita=False, alinear=PP_ALIGN.LEFT, anclar=MSO_ANCHOR.TOP):
    tb = slide.shapes.add_textbox(x, y, w, h)
    tf = tb.text_frame
    tf.word_wrap = True
    tf.vertical_anchor = anclar
    tf.margin_left = tf.margin_right = Inches(0.05)
    for i, p in enumerate(parrafos):
        if isinstance(p, str):
            p = {"t": p}
        par = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        par.alignment = alinear
        par.space_after = Pt(p.get("esp", 8))
        r = par.add_run()
        r.text = p["t"]
        r.font.name = FUENTE
        r.font.size = Pt(p.get("tam", tam))
        r.font.bold = p.get("b", negrita)
        r.font.color.rgb = p.get("c", color)
    return tb


def titulo(slide, t, sub=None):
    _TITULO[0] = t
    caja(slide, 0, 0, Inches(13.333), Inches(1.15), OSCURO)
    caja(slide, Inches(0.55), Inches(1.08), Inches(1.6), Inches(0.07), AMBAR)
    texto(slide, Inches(0.55), Inches(0.2), Inches(12), Inches(0.8), [{"t": t, "tam": 34, "b": True}])
    if sub:
        texto(slide, Inches(7.5), Inches(0.36), Inches(5.3), Inches(0.6), [{"t": sub, "tam": 16, "c": CIAN}], alinear=PP_ALIGN.RIGHT)


def imagen(slide, ruta, x, y, w=None, h=None, borde=True):
    pic = slide.shapes.add_picture(ruta, x, y, w, h)
    if borde:
        pic.line.color.rgb = CIAN
        pic.line.width = Pt(1.5)
    return pic


def imagen_ajustada(slide, ruta, x, y, wmax, hmax):
    im = Image.open(ruta)
    r = min(wmax / im.width, hmax / im.height)
    w, h = int(im.width * r), int(im.height * r)
    return imagen(slide, ruta, x + (wmax - w) // 2, y, Emu(w), Emu(h))


def notas(slide, decir, preguntas=None):
    tf = slide.notes_slide.notes_text_frame
    t = "QUÉ DECIR\n" + decir
    if preguntas:
        t += "\n\nPOSIBLES PREGUNTAS DEL PROFESOR\n" + "\n".join(f"• {q}\n  → {a}" for q, a in preguntas)
    tf.text = t
    GUIA.append((_TITULO[0], decir, preguntas or []))


def viñetas(slide, x, y, w, h, items, tam=20):
    return texto(slide, x, y, w, h, [{"t": "▸ " + i, "tam": tam, "esp": 10} for i in items])


def main():
    base, cod, salida, video = sys.argv[1:5]
    fotos = fotogramas(base, os.path.join(os.path.dirname(salida), "_fotogramas"))
    inf = subprocess.run([FF, "-i", video], capture_output=True, text=True, encoding="utf-8", errors="replace").stderr
    hh, mm, ss = re.search(r"Duration: (\d+):(\d+):(\d+)", inf).groups()
    DUR = f"{int(hh) * 60 + int(mm)}:{ss}"
    prs = Presentation()
    prs.slide_width, prs.slide_height = Inches(13.333), Inches(7.5)
    vacio = prs.slide_layouts[6]
    W, H = prs.slide_width, prs.slide_height

    # 1 · Portada
    s = prs.slides.add_slide(vacio)
    s.shapes.add_picture(fotos["cine_crisis"], 0, 0, W, H)
    caja(s, 0, 0, Inches(6.6), H, OSCURO)
    texto(s, Inches(0.6), Inches(1.3), Inches(5.8), Inches(1.2), [{"t": "BANCO ANDINO", "tam": 48, "b": True}])
    texto(s, Inches(0.6), Inches(2.2), Inches(5.8), Inches(0.8), [{"t": "CONTRARRELOJ", "tam": 32, "b": True, "c": CIAN}])
    caja(s, Inches(0.65), Inches(3.05), Inches(1.8), Inches(0.08), AMBAR)
    texto(s, Inches(0.6), Inches(3.3), Inches(5.8), Inches(2.4), [
        {"t": "Juego educativo 3D + realidad aumentada sobre respuesta a incidentes", "tam": 20},
        {"t": "Escenario 6 «Respuesta a incidentes»", "tam": 18, "c": GRIS},
        {"t": "NRC 30188 · Grupo 7", "tam": 22, "b": True, "c": AMBAR},
        {"t": "Unity 6.3 LTS (6000.3.23f1) · Android", "tam": 16, "c": GRIS}])
    notas(s, "«Buenos días. Somos el grupo 7, NRC 30188. Les presentamos Banco Andino: Contrarreloj, un juego educativo hecho en Unity 6.3 LTS sobre el escenario 6, respuesta a incidentes. La idea es que el jugador entienda por qué una alerta ignorada termina en una pérdida, y practique quién debe actuar, qué debe hacer y en qué plazo.» (≈30 s)",
          [("¿Por qué Unity 6.3 LTS?", "Es la versión de soporte largo que pide el curso; compila a Android y admite Vuforia para la parte AR.")])

    # 2 · Contexto y objetivo
    s = prs.slides.add_slide(vacio); fondo(s)
    titulo(s, "Contexto y objetivo", "Caso real · 5 al 9 de febrero de 2016")
    dias = [("Viernes 5", "La impresora de confirmaciones amanece apagada: se toma como avería."),
            ("Sábado 6", "Aparece «A file is missing or changed» y nadie lo escala."),
            ("Lunes 8", "Se pide congelar fondos, pero en Filipinas es feriado."),
            ("Martes 9", "La orden se lee a las 9:11 a. m.: demasiado tarde.")]
    for i, (d, t) in enumerate(dias):
        y = Inches(1.55 + i * 1.2)
        caja(s, Inches(0.6), y, Inches(1.9), Inches(0.95), AMBAR if i == 3 else RGBColor(0x1C, 0x56, 0x66))
        texto(s, Inches(0.6), y, Inches(1.9), Inches(0.95), [{"t": d, "tam": 20, "b": True, "c": OSCURO if i == 3 else BLANCO}], alinear=PP_ALIGN.CENTER, anclar=MSO_ANCHOR.MIDDLE)
        texto(s, Inches(2.65), y, Inches(4.6), Inches(0.95), [{"t": t, "tam": 18}], anclar=MSO_ANCHOR.MIDDLE)
    caja(s, Inches(7.6), Inches(1.55), Inches(5.2), Inches(2.3), OSCURO)
    texto(s, Inches(7.8), Inches(1.65), Inches(4.9), Inches(2.2), [
        {"t": "OBJETIVO", "tam": 16, "b": True, "c": CIAN},
        {"t": "Detectar, registrar, escalar y coordinar a tiempo: decidir acción, responsable y plazo en cada día del caso.", "tam": 19}])
    imagen_ajustada(s, fotos["capitulo1"], int(Inches(7.6)), int(Inches(4.1)), int(Inches(5.2)), int(Inches(3.0)))
    notas(s, "«El juego se basa en un caso real de febrero de 2016. El viernes la impresora amanece apagada y se piensa que es una avería. El sábado aparece el mensaje “A file is missing or changed” y nadie lo escala. El lunes se pide congelar los fondos, pero en Filipinas es feriado. La orden se lee recién el martes a las 9:11. El banco, los diálogos y los personajes de apoyo son una dramatización educativa, y el juego lo indica en pantalla.» (≈40 s)",
          [("¿Qué es real y qué es ficción?", "Las cuatro fechas, el mensaje del sábado, el feriado y la hora 9:11 son hechos del caso; el banco, los diálogos y los nombres de apoyo son ficticios y se rotulan como dramatización."),
           ("¿Por qué el cronómetro marca 4 d 00 h 41 min?", "Es el tiempo narrativo perdido desde la primera señal hasta la lectura de la orden (martes 9:11). No mide cuánto tarda el jugador.")])

    # 3 · Historia y cinemática
    s = prs.slides.add_slide(vacio); fondo(s)
    titulo(s, "Historia y cinemática", "Prólogo + 4 capítulos")
    imagen_ajustada(s, fotos["cine_impresora"], int(Inches(0.6)), int(Inches(1.5)), int(Inches(6.0)), int(Inches(3.4)))
    imagen_ajustada(s, fotos["cine_swift"], int(Inches(6.75)), int(Inches(1.5)), int(Inches(6.0)), int(Inches(3.4)))
    viñetas(s, Inches(0.6), Inches(5.1), Inches(12.2), Inches(2.3), [
        "Cinemática hecha en Unity (≈40 s): 6 planos con cámara suave, título, narración y música; botón «Omitir».",
        "Locutor neural en español latinoamericano (es-MX-JorgeNeural) con subtítulos sincronizados; la música baja sola cuando habla.",
        "Un día por capítulo: explorar → pista → inspeccionar → hablar → decidir → consecuencia."], 18)
    notas(s, "«Al pulsar Jugar empieza una cinemática hecha dentro de Unity, sin video: seis planos del banco con movimientos suaves de cámara, el título y un narrador que cuenta el contexto. Se puede omitir y no bloquea el tutorial. La voz es una voz neural en español latinoamericano, siempre la misma, con subtítulos sincronizados, y la música baja automáticamente mientras habla.» (≈35 s)",
          [("¿La voz es grabada?", "Es una voz neural de Microsoft (es-MX-JorgeNeural) generada con edge-tts; los audios van dentro de la app y funcionan sin conexión. Se normalizaron a -16 LUFS y se recortaron las pausas largas."),
           ("¿Cómo evitan que se superpongan audios?", "La clase Narrador tiene una sola fuente de voz: una línea nueva interrumpe o se encola; durante los diálogos el narrador calla.")])

    # 4 · Tutorial y jugabilidad
    s = prs.slides.add_slide(vacio); fondo(s)
    titulo(s, "Tutorial narrado y jugabilidad", "PC y celular")
    imagen_ajustada(s, fotos["tutorial"], int(Inches(0.6)), int(Inches(1.45)), int(Inches(6.0)), int(Inches(3.4)))
    imagen_ajustada(s, fotos["decision"], int(Inches(6.75)), int(Inches(1.45)), int(Inches(6.0)), int(Inches(3.4)))
    viñetas(s, Inches(0.6), Inches(5.05), Inches(6.1), Inches(2.4), [
        "Guía paso a paso: mirar → confirmar giro → tocar el punto iluminado → hablar → inspeccionar.",
        "Avanza solo cuando el jugador hace la acción; «Repetir instrucción».",
        "PC: arrastrar para mirar, clic corto para moverse. Móvil: un dedo / toque."], 16)
    viñetas(s, Inches(6.75), Inches(5.05), Inches(6.1), Inches(2.4), [
        "Cada día: acción + responsable + plazo; cambia el cronómetro.",
        "Dos minijuegos (orden del protocolo y asignación de responsables).",
        "Desenlace: ataque (4 d 00 h 41 min) vs. defensa (fondos retenidos)."], 16)
    notas(s, "«El mismo narrador guía al jugador: primero le pide arrastrar para mirar y confirma el giro; luego le pide tocar el punto iluminado del suelo, hablar con Carmen e inspeccionar el expediente. La guía solo avanza cuando el jugador hace la acción, y siempre se puede repetir la instrucción. En cada día el jugador decide acción, responsable y plazo, y ve la consecuencia en el cronómetro del caso.» (≈40 s)",
          [("¿Cómo distinguen arrastrar de tocar?", "Por un umbral de 2,5 mm físicos (según los DPI de la pantalla) y 0,7 s de duración; un gesto que empieza sobre la interfaz no mueve la cámara."),
           ("¿Qué pasa si el jugador se equivoca?", "Ve la consecuencia (el tiempo no baja), puede reconsiderar en el momento o repetir el capítulo desde la pausa o los resultados.")])

    # Modo ataque y modo defensa
    s = prs.slides.add_slide(vacio); fondo(s)
    titulo(s, "Modo ataque y modo defensa", "Kill Chain · NIST CSF 2.0")
    imagen_ajustada(s, fotos["ataque"], int(Inches(0.6)), int(Inches(1.45)), int(Inches(6.0)), int(Inches(3.4)))
    imagen_ajustada(s, fotos["resultados"], int(Inches(6.75)), int(Inches(1.45)), int(Inches(6.0)), int(Inches(3.4)))
    viñetas(s, Inches(0.6), Inches(5.05), Inches(6.1), Inches(2.4), [
        "Ataque: las siete fases de la Kill Chain, una por una.",
        "En cada fase se elige el control que la habría cortado.",
        "Si nadie responde, la orden se lee el martes a las 9:11 y el dinero sale."], 16)
    viñetas(s, Inches(6.75), Inches(5.05), Inches(6.1), Inches(2.4), [
        "Defensa: cada día se decide acción, responsable y plazo.",
        "Con el plan correcto, los fondos se congelan el viernes.",
        "Los resultados relacionan cada día con su fase, NIST y control."], 16)
    notas(s, "«El juego tiene dos modos dentro de la misma historia. Al cerrar el expediente empieza el modo ataque: se ven las siete fases de la Kill Chain y el jugador señala qué control habría cortado cada una. Después juega en modo defensa, donde sus decisiones cambian el final. Los resultados comparan los dos modos y relacionan cada día con la Kill Chain, el NIST y un control concreto.» (≈40 s)",
          [("¿Cuál es la fase clave del caso?", "La 7, acciones sobre el objetivo: se envían órdenes falsas y la impresora apagada oculta las confirmaciones. La corta la conciliación de los mensajes SWIFT."),
           ("¿Qué versión del NIST usan?", "El Cybersecurity Framework 2.0. Por ejemplo, el viernes corresponde a Detectar (DE.AE) y Responder (RS.MA)."),
           ("¿Las siete fases son hechos del caso?", "No todas. Las fases 1 a 4 y 6 son reconstrucción educativa; los hechos del caso están en la 5 y la 7.")])

    # 5 · Tecnologías
    s = prs.slides.add_slide(vacio); fondo(s)
    titulo(s, "Tecnologías utilizadas")
    techs = [("Unity 6.3 LTS", "6000.3.23f1 · pipeline Built-in · C#"),
             ("Input System", "Mouse + EnhancedTouch (un dedo, toque, pinza)"),
             ("uGUI por código", "Interfaz que escala y respeta la zona segura"),
             ("Vuforia Engine", "Image Targets (cuatro tarjetas); modo simulado sin licencia"),
             ("glTFast", "Personajes Quaternius y modelos Poly Haven (CC0)"),
             ("Texturas PBR", "Poly Haven CC0: mármol, baldosa, laminado, yeso"),
             ("Voz neural", "es-MX-JorgeNeural (edge-tts) + FFmpeg loudnorm"),
             ("Test Framework", "EditMode 5/5 · PlayMode 26/26 (incluye toques reales)")]
    for i, (a, b) in enumerate(techs):
        col, fila = i % 4, i // 4
        x, y = Inches(0.6 + col * 3.1), Inches(1.6 + fila * 2.75)
        caja(s, x, y, Inches(2.9), Inches(2.45), OSCURO)
        caja(s, x, y, Inches(2.9), Inches(0.09), CIAN if fila == 0 else AMBAR)
        texto(s, x + Inches(0.15), y + Inches(0.3), Inches(2.6), Inches(2.0), [{"t": a, "tam": 22, "b": True}, {"t": b, "tam": 16, "c": GRIS}])
    notas(s, "«Usamos Unity 6.3 LTS con el pipeline Built-in y C#. El Input System maneja mouse y pantalla táctil. La interfaz se construye por código con uGUI. Vuforia Engine se usa para las tarjetas AR; el proyecto compila sin Vuforia y en ese caso el modo AR es simulado. Los personajes y los modelos nuevos son CC0, importados con glTFast. Además tenemos pruebas automáticas en EditMode y PlayMode.» (≈35 s)",
          [("¿Por qué el APK no tiene AR con cámara?", "Vuforia necesita la cuenta del grupo y una clave de licencia Basic; el código está detrás de la directiva VUFORIA_ENGINE_PRESENT y se activa al instalar el paquete."),
           ("¿Qué prueban los tests?", "Cálculo del cronómetro, grafo de hotspots sin cruzar paredes, cámara (arrastre vs. toque), recorrido completo con toques reales, narración/subtítulos, cinemática, AR compartido y menú.")])

    # Arquitectura
    s = prs.slides.add_slide(vacio); fondo(s)
    titulo(s, "Arquitectura")
    bloques = [("ESCENAS", ["MainMenu", "Banco_Exploracion3D", "Respuesta_AR"], CIAN),
               ("HISTORIA E INTERFAZ", ["StoryManager · capítulos", "UIManager · paneles y modos", "Narrador · voz y subtítulos"], CIAN),
               ("ESTADO COMPARTIDO", ["GameManager · guardado", "SesionIncidente · decisiones", "EvidenceManager · pistas"], AMBAR),
               ("DATOS DEL CASO", ["EscenarioData · cuatro días", "Guion · capítulos y diálogos", "CadenaAtaque · Kill Chain y NIST"], VERDE)]
    for i, (t, items, col) in enumerate(bloques):
        x = Inches(0.6 + i * 3.1)
        caja(s, x, Inches(1.8), Inches(2.8), Inches(3.5), OSCURO)
        caja(s, x, Inches(1.8), Inches(2.8), Inches(0.09), col)
        texto(s, x + Inches(0.1), Inches(2.05), Inches(2.6), Inches(3.2), [{"t": t, "tam": 17, "b": True, "c": col, "esp": 14}] + [{"t": k, "tam": 16, "esp": 14} for k in items])
        if i < 3:
            texto(s, x + Inches(2.75), Inches(3.2), Inches(0.4), Inches(0.6), [{"t": "►", "tam": 18, "c": GRIS}], alinear=PP_ALIGN.CENTER)
    texto(s, Inches(0.6), Inches(5.7), Inches(12.1), Inches(1.4), [
        {"t": "Las escenas se construyen por código y los datos del caso están separados de la lógica.", "tam": 19},
        {"t": "El banco 3D y las tarjetas AR comparten evidencias, decisiones y resultado.", "tam": 19}])
    notas(s, "«Las escenas muestran el juego. StoryManager lleva los capítulos, UIManager los paneles y Narrador la voz. GameManager guarda la partida y comparte evidencias y decisiones entre el banco 3D y las tarjetas AR. Los datos del caso están aparte, así se pueden cambiar sin tocar la lógica.» (≈35 s)",
          [("¿Por qué separar los datos?", "Para corregir textos, opciones u horas del caso sin modificar la lógica del juego.")])

    def diapo_codigo(tit, archivo_png, pie, decir, preguntas):
        s = prs.slides.add_slide(vacio); fondo(s)
        titulo(s, tit, "Captura del código real")
        imagen_ajustada(s, os.path.join(cod, archivo_png), int(Inches(0.45)), int(Inches(1.4)), int(Inches(12.45)), int(Inches(5.15)))
        texto(s, Inches(0.5), Inches(6.7), Inches(12.3), Inches(0.7), [{"t": pie, "tam": 17, "c": GRIS}], alinear=PP_ALIGN.CENTER)
        notas(s, decir, preguntas)

    # 6–9 · Código (una captura legible por diapositiva)
    diapo_codigo("Código · cámara (mouse y tacto)", "01_Camara_Mouse_Tacto.png",
                 "CameraController.cs · el arrastre gira la vista; el toque corto (sin arrastre ni interfaz debajo) actúa.",
                 "«En CameraController, Mover acumula el desplazamiento del dedo o del mouse: si supera un umbral de 2,5 mm se considera arrastre y gira la cámara. Terminar solo dispara un toque si no hubo arrastre, no empezó sobre la interfaz y duró poco. Así un mismo gesto no mueve la cámara y activa un objeto a la vez.» (≈30 s)",
                 [("¿Cómo distinguen arrastrar de tocar?", "Umbral de 2,5 mm físicos según los DPI y 0,7 s como máximo; si el gesto empieza sobre un botón no gira ni toca."),
                  ("¿Y el giro vertical?", "Está limitado entre −55° y 60°; el horizontal es libre (360°).")])
    diapo_codigo("Código · navegación por hotspots", "02_Navegacion_Hotspots.png",
                 "HotspotNavigation.cs · solo vecinos desbloqueados por la historia; guarda el historial para «Volver».",
                 "«MoverA solo deja ir a un punto vecino y desbloqueado por el capítulo; si no, explica el motivo, por ejemplo que la sala de crisis se abre el lunes. Guarda el historial para el botón Volver y hace la transición suave o con fundido.» (≈25 s)",
                 [("¿Cómo evitan atravesar paredes?", "Cada tramo entre puntos se valida con raycasts a tres alturas y un spherecast; si algo lo cruza, la transición usa un fundido. El constructor verifica 0 rutas con obstáculos.")])
    diapo_codigo("Código · realidad aumentada (Vuforia)", "03_AR_Vuforia_ImageTarget.png",
                 "ARTargetBinder.cs · crea el Image Target de cada tarjeta y conecta OnTargetFound / OnTargetLost con el día del caso.",
                 "«ARTargetBinder crea en ejecución el Image Target de cada tarjeta con la fábrica de Vuforia, mueve el contenido del día como hijo del target y conecta los eventos de encontrado y perdido. Al encontrar la tarjeta se muestra el diorama y se registra la evidencia, sin duplicados.» (≈30 s)",
                 [("¿Por qué usan reflexión?", "Para que el proyecto compile aunque el paquete de Vuforia no esté instalado; con el paquete y la licencia Basic se activa sin tocar el código."),
                  ("¿El AR comparte progreso con el 3D?", "Sí: GameManager y EvidenceManager comparten evidencias y decisiones; la tableta de recepción abre las tarjetas y «Volver» regresa al mismo punto.")])
    diapo_codigo("Código · decisiones y consecuencias", "04_Decisiones_Consecuencias.png",
                 "UIManager.cs · ConfirmarDecision evalúa acción, responsable y plazo, registra la defensa y muestra el cambio del cronómetro.",
                 "«ConfirmarDecision revisa los tres elementos, guarda si se acertó al primer intento, registra la defensa y calcula cuánto cambia el tiempo perdido. El narrador confirma si la decisión fue buena o no cambia lo que pasó.» (≈25 s)",
                 [("¿Qué pasa con una decisión incorrecta?", "El tiempo no baja, se explica qué falló (acción, responsable o plazo) y se puede reconsiderar o repetir el capítulo.")])

    # 8 · Corrección del bug y pruebas
    s = prs.slides.add_slide(vacio); fondo(s)
    titulo(s, "Errores resueltos", "Correcciones del profesor")
    imagen_ajustada(s, os.path.join(cod, "05_Bug_Toque_Muebles.png"), int(Inches(0.35)), int(Inches(1.35)), int(Inches(8.3)), int(Inches(5.95)))
    viñetas(s, Inches(8.8), Inches(1.45), Inches(4.25), Inches(5.9), [
        "Causa: la caja de colisión del escritorio y la silla tapaba el formulario del viernes, la terminal SWIFT, la carpeta y la orden: con un toque real no se podían usar y la historia no avanzaba.",
        "Corrección: capa «Mueble»; el toque atraviesa muebles (nunca paredes) y ayuda táctil al objeto más cercano.",
        "Nueva prueba: recorre la historia completa con toques reales en pantalla. Resultado: sin bloqueos.",
        "Pruebas actuales: EditMode 5/5 y PlayMode 26/26."], 15)
    notas(s, "«El bug que impedía avanzar era real: el collider de los escritorios tapaba objetos obligatorios. La prueba anterior llamaba directamente a la interacción y por eso no lo detectaba. Escribimos una prueba que juega con toques reales en pantalla, reprodujimos el bloqueo y lo corregimos con una capa de muebles: el toque puede alcanzar lo que está sobre un mueble, pero nunca atraviesa paredes. No se desbloqueó nada artificialmente.» (≈40 s)",
          [("¿Cómo saben que está corregido?", "La prueba PruebasToqueReal recorre los cinco capítulos tocando en pantalla y falla si algún objeto obligatorio queda tapado; pasa sin bloqueos."),
           ("¿No se puede tocar algo a través de una pared ahora?", "No: paredes, puertas y estructuras siguen deteniendo el rayo; solo los muebles se atraviesan, y hasta 1,8 m.")])

    # Uso de IA
    s = prs.slides.add_slide(vacio); fondo(s)
    titulo(s, "Uso de inteligencia artificial")
    ia = [("Claude Code", "Código C#, pruebas automáticas, documentación, montaje de los videos y esta presentación."),
          ("Voz neural", "El narrador es es-MX-JorgeNeural, de Microsoft, generada con edge-tts."),
          ("Cómo se comprobó", "31 pruebas automáticas, capturas de pantalla revisadas e instalación en un Samsung Galaxy A32 (versión 2.0)."),
          ("Sin IA", "Los modelos 3D de terceros son CC0, de Kenney, Quaternius, CreativeTrio y Poly Haven.")]
    for i, (a, b) in enumerate(ia):
        y = Inches(1.55 + i * 1.4)
        caja(s, Inches(0.6), y, Inches(3.2), Inches(1.15), AMBAR if i == 2 else RGBColor(0x1C, 0x56, 0x66))
        texto(s, Inches(0.6), y, Inches(3.2), Inches(1.15), [{"t": a, "tam": 21, "b": True, "c": OSCURO if i == 2 else BLANCO}], alinear=PP_ALIGN.CENTER, anclar=MSO_ANCHOR.MIDDLE)
        texto(s, Inches(4.0), y, Inches(8.8), Inches(1.15), [{"t": b, "tam": 20}], anclar=MSO_ANCHOR.MIDDLE)
    notas(s, "«Usamos inteligencia artificial y lo declaramos. Claude Code ayudó con el código, las pruebas, la documentación y los videos. La voz del narrador es neural. Para no confiar a ciegas, el proyecto tiene pruebas automáticas y el juego se instaló en un teléfono real.» (≈30 s)",
          [("¿Qué error cometió la IA?", "La primera prueba de la historia activaba los objetos directamente y no detectó que los muebles los tapaban. Se corrigió con una prueba que toca la pantalla como un jugador.")])

    # 9 · Video
    s = prs.slides.add_slide(vacio); fondo(s, OSCURO)
    titulo(s, "Video: gameplay real", f"MP4 1080p · {DUR}")
    poster = fotos["menu"]
    mov = s.shapes.add_movie(video, Inches(1.4), Inches(1.45), Inches(10.5), Inches(5.9), poster_frame_image=poster, mime_type="video/mp4")
    texto(s, Inches(1.4), Inches(7.0), Inches(10.5), Inches(0.4), [{"t": "Si el video no se reproduce: abrir «Video_Banco_Andino.mp4» (está junto a esta presentación).", "tam": 13, "c": GRIS}], alinear=PP_ALIGN.CENTER)
    notas(s, f"Reproducir el video ({DUR}). Al terminar: «Lo que vieron es gameplay real grabado del juego: la cinemática, el tutorial narrado, los modos ataque y defensa, las decisiones y el desenlace; al final, las tarjetas AR en modo simulado.»",
          [("¿El video es real o editado?", "Es gameplay real grabado de la versión de Windows con una partida automática; solo se cortaron tramos y se añadieron títulos, música y locución.")])

    # 10 · Conclusiones
    s = prs.slides.add_slide(vacio); fondo(s)
    titulo(s, "Conclusiones")
    imagen_ajustada(s, fotos["resultados"], int(Inches(7.4)), int(Inches(1.5)), int(Inches(5.4)), int(Inches(3.1)))
    imagen_ajustada(s, fotos["minijuego"], int(Inches(7.4)), int(Inches(4.75)), int(Inches(5.4)), int(Inches(2.6)))
    viñetas(s, Inches(0.6), Inches(1.5), Inches(6.6), Inches(5.8), [
        "Una alerta ignorada cuesta días: con la decisión correcta el viernes, los fondos quedan retenidos.",
        "Un plan de respuesta necesita responsables, canales alternos, feriados previstos y acuse de recibo.",
        "Experiencia única: menú → cinemática → tutorial narrado → investigación → desenlace (AR dentro de la historia).",
        "Pendiente honesto: AR con cámara requiere la licencia Basic de Vuforia del grupo."], 19)
    notas(s, "«Como conclusión: una señal ignorada el viernes se convierte en cuatro días de ventaja para los atacantes. Si se detecta, registra, escala y coordina a tiempo, los fondos quedan retenidos desde el viernes. El juego es una sola experiencia continua y deja claro qué falta: activar la AR con cámara con la licencia del grupo. Gracias, ¿preguntas?» (≈35 s)",
          [("¿Qué mejorarían?", "Activar Vuforia con la licencia del grupo, medir FPS en el teléfono con depuración USB y grabar voces humanas para los personajes."),
           ("¿Cuánto dura una partida?", "Entre 10 y 15 minutos; el cronómetro del caso no penaliza leer ni explorar.")])

    prs.save(salida)
    print("PPTX:", salida, "·", len(prs.slides), "diapositivas")
    md = ["# Guía de exposición · Banco Andino: Contrarreloj", "",
          "Grupo 7 · NRC 30188 · Escenario 6 «Respuesta a incidentes» · Unity 6.3 LTS (6000.3.23f1)", "",
          f"**Material:** [{os.path.basename(salida)}]({os.path.basename(salida)}) ({len(prs.slides)} diapositivas, notas del orador incluidas) y "
          f"[{os.path.basename(video)}]({os.path.basename(video)}) (gameplay real, incrustado en la presentación). "
          "Las capturas de código están en esta carpeta (`0*_*.png`).", ""]
    for i, (t, d, qs) in enumerate(GUIA, 1):
        md += [f"## Diapositiva {i} · {t}", "", d, ""]
        if qs:
            md += ["**Posibles preguntas del profesor**", ""] + [f"- **{q}** {a}" for q, a in qs] + [""]
    open(os.path.join(os.path.dirname(salida), "Guia_Exposicion.md"), "w", encoding="utf-8").write(chr(10).join(md))


if __name__ == "__main__":
    main()
