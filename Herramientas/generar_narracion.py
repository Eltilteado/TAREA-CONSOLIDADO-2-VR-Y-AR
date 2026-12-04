"""
Genera la narración del juego «Banco Andino · Contrarreloj».

- Voz neural en español latinoamericano (es-MX-JorgeNeural) mediante edge-tts.
- Normaliza el volumen (loudnorm, -16 LUFS) con FFmpeg y guarda WAV mono
  en Assets/BancoAndino/Resources/Narracion/<id>.wav (funcionan sin conexión).
- Escribe Assets/BancoAndino/Scripts/Runtime/Juego/NarracionGuion.cs con el
  texto, la duración y los subtítulos sincronizados de cada línea.
- Informe objetivo de calidad: duración, palabras por minuto, pico y
  silencios internos largos (no sustituye escuchar los audios).

Uso:  python generar_narracion.py            (todo)
      python generar_narracion.py intro_1    (solo algunas líneas)
Requiere: pip install edge-tts imageio-ffmpeg numpy
"""
import asyncio, json, os, re, subprocess, sys, wave
import numpy as np
import edge_tts, imageio_ffmpeg

VOZ = "es-MX-JorgeNeural"
AQUI = os.path.dirname(os.path.abspath(__file__))
PROY = os.path.join(AQUI, "..", "BancoAndino_G7_Unity")
DIR_AUDIO = os.path.join(PROY, "Assets", "BancoAndino", "Resources", "Narracion")
CS = os.path.join(PROY, "Assets", "BancoAndino", "Scripts", "Runtime", "Juego", "NarracionGuion.cs")
FFMPEG = imageio_ffmpeg.get_ffmpeg_exe()

# Palabras que la voz debe pronunciar distinto de como se escriben en el subtítulo.
PRONUNCIACION = {"SWIFT": "Suift", "Swift": "Suift"}

# id: (texto del subtítulo, velocidad)
#  · intro_*: cinemática (ritmo pausado, intriga)
#  · tut_*:   tutorial (claro y calmado)
#  · cap_*:   inicio de cada día del caso
#  · obj_*:   instrucción de cada objetivo (se repite con «Repetir instrucción»)
LINEAS = {
    "intro_1": ("Febrero de dos mil dieciséis. En el Banco Andino, el fin de semana empieza como cualquier otro.", "-6%"),
    "intro_2": ("Viernes. En Operaciones, una impresora amanece apagada. Nadie le da importancia.", "-6%"),
    "intro_3": ("El sábado, la estación SWIFT muestra una alerta: falta un archivo, o fue modificado.", "-6%"),
    "intro_4": ("El lunes llega la urgencia: hay que congelar los fondos. Pero en Filipinas es feriado.", "-6%"),
    "intro_5": ("El martes, a las nueve y once de la mañana, la orden por fin se lee. Demasiado tarde.", "-6%"),
    "intro_6": ("Hoy, tú eres el analista. Reconstruye lo que pasó y descubre cómo se debió responder a tiempo.", "-6%"),

    "tut_mirar": ("Empecemos. Arrastra el mouse, o desliza un dedo por la pantalla, para mirar a tu alrededor.", "-5%"),
    "tut_mover": ("Muy bien. Ahora toca el punto iluminado del suelo que dice Recepción para acercarte.", "-5%"),
    "tut_hablar": ("Perfecto. Carmen, la jefa de Seguridad, te está esperando. Tócala para hablar con ella.", "-5%"),
    "tut_expediente": ("Ahora inspecciona el expediente del caso, sobre el mostrador. El rombo de color ámbar marca tu objetivo.", "-5%"),
    "tut_inspeccion": ("Arrastra para girar alrededor del objeto, y acércate con la rueda o con dos dedos. Cuando termines, pulsa Cerrar.", "-5%"),

    "obj_ir_operaciones": ("Evidencia registrada. Sigue los puntos ámbar del suelo hasta la oficina de Operaciones. Ahí empezó todo.", "-4%"),

    "cap_1": ("Viernes cinco de febrero. Hugo Benavides encontró la impresora apagada y cree que es la avería de siempre. Habla con él.", "-5%"),
    "obj_inspeccionar_impresora": ("Acércate a la impresora y revísala con calma.", "-4%"),
    "obj_revisar_registro": ("Ahora mira el registro de eventos en el monitor del escritorio.", "-4%"),
    "obj_decidir_viernes": ("Ya tienes las pistas. Vuelve al escritorio de Hugo y usa el formulario de reporte: decide qué hacer, quién lo hace y en qué plazo.", "-4%"),

    "cap_2": ("Sábado seis de febrero. En la sala de monitoreo apareció una alerta. Entra y averigua qué pasó.", "-5%"),
    "obj_inspeccionar_alerta": ("Inspecciona la terminal SWIFT. Ahí está la alerta.", "-4%"),
    "obj_hablar_operador": ("Pregúntale a Raúl, el operador de turno, qué vio esta mañana.", "-4%"),
    "obj_revisar_bitacora": ("Revisa la carpeta de evidencias que está sobre la mesa.", "-4%"),
    "obj_ordenar_respuesta": ("Ve al panel de responsables, en la pared, y ordena las tarjetas de respuesta paso a paso.", "-4%"),
    "obj_decidir_sabado": ("Ahora decide en la consola de incidentes quién atiende la alerta, y en qué plazo.", "-4%"),

    "cap_3": ("Lunes ocho de febrero. Hay que congelar los fondos, pero en Filipinas es feriado. Ve a la sala de crisis.", "-5%"),
    "obj_hablar_gerente": ("Escucha a Andrés, de la Jefatura de Operaciones.", "-4%"),
    "obj_revisar_solicitud": ("Revisa la solicitud de congelamiento que está sobre la mesa.", "-4%"),
    "obj_revisar_calendario": ("Mira el calendario de la pared. Fíjate bien en la fecha.", "-4%"),
    "obj_atender_telefono": ("El teléfono está sonando. Atiéndelo.", "-4%"),
    "obj_asignar_responsables": ("Organiza el panel de coordinación: asigna un responsable a cada tarea y después ordénalas.", "-4%"),
    "obj_decidir_lunes": ("Por último, elige en la laptop el canal de escalamiento.", "-4%"),

    "cap_4": ("Martes nueve de febrero. La orden de congelamiento por fin llega. Revisa el reloj de recepción de órdenes.", "-5%"),
    "obj_revisar_orden": ("Inspecciona la orden de congelamiento.", "-4%"),
    "obj_decidir_martes": ("Define en el monitor cómo se debe dar seguimiento a la orden.", "-4%"),
    "obj_construir_plan": ("Último paso. Vuelve a la entrada de la sala y construye el plan final en el muro de cronología.", "-4%"),

    "cap_completo": ("Capítulo completado.", "-4%"),
    "atk_intro": ("Modo ataque. Vas a ver cómo entraron, fase por fase. En cada una, elige el control que los habría detenido.", "-5%"),
    "atk_ok": ("Correcto. Ese control habría cortado el ataque aquí.", "-4%"),
    "atk_mal": ("Eso no lo detiene. Mira cuál era el control, y sigue.", "-4%"),
    "atk_fin": ("Nadie aplicó esos controles, y el dinero salió. Ahora te toca a ti: empieza el modo defensa.", "-5%"),

    "dec_ok_0": ("Buena decisión. Al conciliar los mensajes el mismo viernes, descubres las órdenes falsas a tiempo.", "-4%"),
    "dec_ok_1": ("Bien hecho. Aislaste la estación y guardaste la evidencia. El atacante pierde el control.", "-4%"),
    "dec_ok_2": ("Así se hace. Confirmaste por teléfono, y el feriado ya no frena el congelamiento.", "-4%"),
    "dec_ok_3": ("Muy bien. Cada orden tiene ahora un responsable, y alguien confirma que se leyó.", "-4%"),
    "dec_mal_0": ("Así, las órdenes falsas siguen ocultas todo el fin de semana. Puedes reconsiderar tu decisión.", "-4%"),
    "dec_mal_1": ("Así, el atacante sigue dentro de la estación. Puedes reconsiderar tu decisión.", "-4%"),
    "dec_mal_2": ("Así, nadie atiende la solicitud por el feriado. Puedes reconsiderar tu decisión.", "-4%"),
    "dec_mal_3": ("Así, la orden se vuelve a leer tarde. Puedes reconsiderar tu decisión.", "-4%"),
    "final_ok": ("Lo lograste. Con tu plan, los fondos quedan retenidos desde el viernes. La lección: una señal ignorada cuesta días. Detecta, registra, escala y coordina a tiempo.", "-5%"),
    "final_mal": ("La investigación termina, pero tu plan todavía tiene vacíos. La lección: sin responsables ni plazos, cada señal ignorada le da ventaja al atacante. Repite el capítulo que falló.", "-5%"),
    "ar_intro": ("Estas son las tarjetas del caso. Apunta la cámara a una tarjeta impresa para ver ese día en realidad aumentada.", "-5%"),
}


def voz_de(texto):
    for k, v in PRONUNCIACION.items():
        texto = re.sub(r"\b%s\b" % re.escape(k), v, texto)
    return texto


def oraciones(texto):
    partes = re.split(r"(?<=[.!?])\s+", texto.strip())
    return [p for p in partes if p]


def trozos(oracion, maximo=78):
    """Divide una oración larga en trozos legibles, cortando en comas o dos puntos."""
    if len(oracion) <= maximo:
        return [oracion]
    piezas = re.split(r"(?<=[,:;])\s+", oracion)
    salida, actual = [], ""
    for p in piezas:
        if actual and len(actual) + 1 + len(p) > maximo:
            salida.append(actual)
            actual = p
        else:
            actual = (actual + " " + p).strip()
    if actual:
        salida.append(actual)
    return salida


async def sintetizar(id_, texto, velocidad, mp3):
    com = edge_tts.Communicate(voz_de(texto), VOZ, rate=velocidad, boundary="SentenceBoundary")
    limites = []
    with open(mp3, "wb") as f:
        async for ch in com.stream():
            if ch["type"] == "audio":
                f.write(ch["data"])
            elif ch["type"] in ("SentenceBoundary", "WordBoundary"):
                limites.append((ch["offset"] / 1e7, (ch["offset"] + ch["duration"]) / 1e7))
    return limites


def normalizar(mp3, wav):
    subprocess.run([FFMPEG, "-y", "-loglevel", "error", "-i", mp3,
                    "-af", "silenceremove=start_periods=1:start_threshold=-40dB:start_silence=0.05:"
                           "stop_periods=-1:stop_duration=0.4:stop_threshold=-40dB:stop_silence=0.32,"
                           "loudnorm=I=-16:TP=-1.5:LRA=7,aresample=24000",
                    "-ac", "1", "-ar", "24000", "-sample_fmt", "s16", wav], check=True)


def analizar(wav):
    with wave.open(wav) as w:
        sr = w.getframerate()
        x = np.frombuffer(w.readframes(w.getnframes()), dtype=np.int16).astype(np.float32) / 32768.0
    dur = len(x) / sr
    ventana = int(sr * 0.05)
    n = len(x) // ventana
    rms = np.sqrt(np.mean(x[: n * ventana].reshape(n, ventana) ** 2, axis=1) + 1e-12)
    voz = rms > 0.01
    idx = np.where(voz)[0]
    silencio_max = 0.0
    if len(idx) > 1:
        saltos = np.diff(idx) * 0.05
        silencio_max = float(saltos.max())
    return dur, float(np.abs(x).max()), silencio_max


def segmentos_voz(wav, n):
    """Tiempos (inicio, fin) de n tramos de voz, cortando en los n-1 silencios más largos."""
    with wave.open(wav) as w:
        sr = w.getframerate()
        x = np.frombuffer(w.readframes(w.getnframes()), dtype=np.int16).astype(np.float32) / 32768.0
    paso = 0.02
    v = int(sr * paso)
    m = len(x) // v
    rms = np.sqrt(np.mean(x[: m * v].reshape(m, v) ** 2, axis=1) + 1e-12)
    voz = np.where(rms > 0.012)[0]
    if len(voz) == 0:
        return None
    huecos = [(voz[i + 1] - voz[i], i) for i in range(len(voz) - 1) if voz[i + 1] - voz[i] > int(0.18 / paso)]
    huecos = sorted(sorted(huecos, reverse=True)[: n - 1], key=lambda h: h[1])
    if len(huecos) != n - 1:
        return None
    cortes = [voz[0]] + sum([[voz[i], voz[i + 1]] for _, i in huecos], []) + [voz[-1] + 1]
    return [(cortes[2 * k] * paso, cortes[2 * k + 1] * paso) for k in range(n)]


def cues_de(texto, limites, dur, wav=None):
    sents = oraciones(texto)
    reales = segmentos_voz(wav, len(sents)) if wav else None
    if reales:
        limites = reales
    if len(limites) != len(sents):
        # Si no coinciden, reparte el tiempo total según la longitud del texto.
        limites = []
        total = sum(len(s) for s in sents)
        t = 0.1
        for s in sents:
            d = (dur - 0.2) * len(s) / max(1, total)
            limites.append((t, t + d))
            t += d
    cues = []
    for s, (a, b) in zip(sents, limites):
        ts = trozos(s)
        total = sum(len(p) for p in ts)
        t = a
        for p in ts:
            d = (b - a) * len(p) / max(1, total)
            cues.append((round(t, 2), round(t + d, 2), p))
            t += d
    return cues


def cs_str(s):
    return '"' + s.replace("\\", "\\\\").replace('"', '\\"') + '"'


def main():
    os.makedirs(DIR_AUDIO, exist_ok=True)
    solo = set(sys.argv[1:])
    tmp = os.path.join(AQUI, "_tmp_narracion")
    os.makedirs(tmp, exist_ok=True)
    cache = os.path.join(tmp, "datos.json")
    datos = json.load(open(cache, encoding="utf-8")) if os.path.exists(cache) else {}
    print(f"{'id':28} {'dur':>5} {'ppm':>4} {'pico':>5} {'sil.max':>7}")
    for id_, (texto, vel) in LINEAS.items():
        wav = os.path.join(DIR_AUDIO, id_ + ".wav")
        rehacer = (not solo or id_ in solo) and (solo or not os.path.exists(wav) or datos.get(id_, {}).get("texto") != texto)
        if rehacer:
            mp3 = os.path.join(tmp, id_ + ".mp3")
            limites = asyncio.run(sintetizar(id_, texto, vel, mp3))
            normalizar(mp3, wav)
            datos[id_] = {"texto": texto, "limites": limites}
        dur, pico, sil = analizar(wav)
        palabras = len(texto.split())
        ppm = palabras / max(0.1, dur) * 60
        aviso = "  <-- revisar" if sil > 1.2 or ppm > 185 or ppm < 110 else ""
        print(f"{id_:28} {dur:5.1f} {ppm:4.0f} {pico:5.2f} {sil:7.2f}{aviso}")
        datos[id_]["dur"] = dur
    json.dump(datos, open(cache, "w", encoding="utf-8"), ensure_ascii=False, indent=1)

    with open(CS, "w", encoding="utf-8") as f:
        f.write("// Archivo generado por Proyecto_Banco_Andino_3d/Herramientas/generar_narracion.py. No editar a mano.\n")
        f.write("using System.Collections.Generic;\n\nnamespace BancoAndino\n{\n")
        f.write("    /// <summary>Líneas del narrador: texto, duración (s) y subtítulos sincronizados. Voz: " + VOZ + " (edge-tts), normalizada a -16 LUFS.</summary>\n")
        f.write("    public static class NarracionGuion\n    {\n")
        f.write("        public const string Voz = " + cs_str(VOZ) + ";\n\n")
        f.write("        public static readonly Dictionary<string, LineaNarracion> Lineas = new Dictionary<string, LineaNarracion>\n        {\n")
        for id_, (texto, _) in LINEAS.items():
            d = datos[id_]
            cues = cues_de(texto, d["limites"], d["dur"], os.path.join(DIR_AUDIO, id_ + ".wav"))
            cs = ", ".join(f"new CueNarracion({a:.2f}f, {b:.2f}f, {cs_str(t)})" for a, b, t in cues)
            f.write(f"            [{cs_str(id_)}] = new LineaNarracion({cs_str(id_)}, {cs_str(texto)}, {d['dur']:.2f}f, new[] {{ {cs} }}),\n")
        f.write("        };\n    }\n}\n")
    print("Escrito", CS)


if __name__ == "__main__":
    main()
