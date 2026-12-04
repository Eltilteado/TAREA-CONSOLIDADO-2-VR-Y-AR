"""
Monta el video de demostración (MP4 1080p30, de 3 a 5 minutos) a partir de la grabación REAL
del juego (gameplay.mkv, partida automática con -demo) y del editor de Unity
(editor.mkv). Usa el registro de eventos del juego para elegir los tramos.

Audio: narración real del juego (los mismos WAV del juego, en los instantes en
que sonó), locución del video (misma voz) en portada, Unity, AR y cierre, y la
música del juego con «ducking» bajo la voz. Subtítulos: los del juego ya están
en la imagen; la locución del video lleva subtítulos dibujados.

Uso: python montar_video.py <carpeta_grabacion> <salida.mp4>
"""
import json, os, re, subprocess, sys, wave
from datetime import datetime
import numpy as np
import imageio_ffmpeg

FF = imageio_ffmpeg.get_ffmpeg_exe()
AQUI = os.path.dirname(os.path.abspath(__file__))
NARR = os.path.join(AQUI, "..", "BancoAndino_G7_Unity", "Assets", "BancoAndino", "Resources", "Narracion")
FUENTE = "C\\:/Windows/Fonts/segoeui.ttf"
FUENTE_B = "C\\:/Windows/Fonts/segoeuib.ttf"
SR = 48000
FPS = 30

sys.path.insert(0, AQUI)
from generar_voz_video import SUBTITULOS  # noqa: E402


def ff(*args):
    subprocess.run([FF, "-y", "-loglevel", "error", *args], check=True)


CACHE = [None]   # carpeta de archivos temporales (nunca dentro del proyecto Unity: Resources entra en el APK)


def leer_wav(ruta):
    os.makedirs(CACHE[0], exist_ok=True)
    tmp = os.path.join(CACHE[0], os.path.basename(os.path.dirname(ruta)) + "_" + os.path.basename(ruta) + ".48k.wav")
    if not os.path.exists(tmp) or os.path.getmtime(tmp) < os.path.getmtime(ruta):
        ff("-i", ruta, "-ac", "1", "-ar", str(SR), "-sample_fmt", "s16", tmp)
    with wave.open(tmp) as w:
        return np.frombuffer(w.readframes(w.getnframes()), dtype=np.int16).astype(np.float32) / 32768.0


def esc(t):
    return t.replace("\\", "\\\\").replace(":", "\\:").replace("'", "’").replace("%", "\\%").replace(",", "\\,")


def partir(texto, n=62):
    palabras, lineas, actual = texto.split(), [], ""
    for p in palabras:
        if len(actual) + len(p) + 1 > n:
            lineas.append(actual); actual = p
        else:
            actual = (actual + " " + p).strip()
    lineas.append(actual)
    return lineas


def main():
    base, salida = sys.argv[1], sys.argv[2]
    tmp = os.path.join(base, "montaje")
    os.makedirs(tmp, exist_ok=True)
    CACHE[0] = os.path.join(tmp, "cache_audio")

    # --- sincronía y eventos ---
    sinc = open(os.path.join(base, "sincronia.txt"), encoding="utf-8-sig").read()
    t_ff = datetime.strptime(re.search(r"ffmpeg_inicio\t(\S+)", sinc).group(1), "%H:%M:%S.%f")
    eventos = []
    for l in open(os.path.join(base, "eventos.txt"), encoding="utf-8"):
        p = l.rstrip("\n").split("\t")
        if len(p) >= 2:
            eventos.append((float(p[0].replace(",", ".")), p[1], p[2] if len(p) > 2 else ""))
    t_ini = datetime.strptime(next(e[2] for e in eventos if e[1] == "inicio"), "%H:%M:%S.%f")
    off = (t_ini - t_ff).total_seconds()

    def T(nombre, arg=None, n=0):
        hits = [e[0] for e in eventos if e[1] == nombre and (arg is None or e[2] == arg)]
        return off + hits[n]

    voces = [(off + e[0], e[2]) for e in eventos if e[1] == "voz"]

    # --- guion del montaje: (tipo, a, b, rótulo, locución, voz_del_juego) ---
    S = []
    S.append(("tarjeta", 0, 0, "BANCO ANDINO: CONTRARRELOJ|Grupo 7 · NRC 30188 · Escenario 6 «Respuesta a incidentes»|Unity 6.3 LTS · C# · Android", "vo_intro", False))
    if os.path.exists(os.path.join(base, "editor.mkv")):
        S.append(("editor", 0, 0, "Apertura y ejecución en Unity 6.3 LTS", "vo_unity", False))
    S.append(("juego", T("menu") + 0.4, T("menu") + 5.2, "Menú principal · un solo flujo", "vo_juego", False))
    S.append(("juego", T("cinematica") - 0.2, T("voz", "intro_4") - 0.25, "Cinemática inicial (narrada, se puede omitir)", None, True))
    S.append(("juego", T("voz", "intro_6") - 0.3, T("tutorial") + 0.2, None, None, True))
    S.append(("juego", T("tutorial") + 0.3, T("hotspot") + 9.0, "Tutorial narrado: mirar → punto iluminado", None, True))
    S.append(("juego", T("toque", "npc_carmen") - 0.6, T("toque", "npc_carmen") + 6.5, "Diálogos con personajes", None, True))
    S.append(("juego", T("toque", "expediente") - 0.6, T("toque", "expediente") + 9.3, "Inspección: girar y acercar · evidencias", None, True))
    S.append(("juego", T("ataque") - 0.2, T("fase", "1") + 7.2, "Modo ataque · Kill Chain fase por fase", None, True))
    S.append(("juego", T("fase", "6") - 0.2, T("ataque_fin") + 8.4, "Sin controles, el dinero sale → empieza el modo defensa", None, True))
    S.append(("juego", T("capitulo", "1") - 0.3, T("capitulo", "1") + 8.6, "Capítulo 1 · viernes 5", None, True))
    S.append(("juego", T("toque", "formulario") - 0.4, T("decision", "0") + 7.7, "Modo defensa · acción, responsable y plazo", None, True))
    S.append(("juego", T("minijuego") - 1.0, T("minijuego") + 8.0, "Capítulo 2 · minijuego del protocolo", None, True))
    S.append(("juego", T("decision", "1") - 1.5, T("decision", "1") + 7.6, "El narrador reacciona a cada decisión", None, True))
    S.append(("juego", T("toque", "calendario") - 0.6, T("toque", "calendario") + 5.0, "Capítulo 3 · feriado en Filipinas", None, True))
    S.append(("juego", T("toque", "muro_cronologia") - 0.6, T("resultados") + 13.8, "Panel de resultados · ataque frente a defensa", None, True))
    S.append(("juego", T("marco") - 0.2, T("marco") + 11.0, "Kill Chain, NIST y control de cada día · reinicio", None, False))
    S.append(("juego", T("ar") - 0.1, T("fin") + 0.5, "Tarjetas AR dentro de la historia (modo simulado: falta la licencia de Vuforia)", None, True))
    S.append(("tarjeta", 0, 0, "DETECTAR · REGISTRAR · ESCALAR · COORDINAR|Banco Andino: Contrarreloj · Grupo 7 · NRC 30188|Gameplay real grabado en Windows · Unity 6.3 LTS (6000.3.23f1)", "vo_cierre", False))

    vo_dir = os.path.join(base, "vo")
    dur_vo = {k: len(leer_wav(os.path.join(vo_dir, k + ".wav"))) / SR for k in SUBTITULOS}

    # duración del clip del editor
    def duracion(ruta):
        out = subprocess.run([FF, "-i", ruta], capture_output=True, text=True).stderr
        h, m, s = re.search(r"Duration: (\d+):(\d+):([\d.]+)", out).groups()
        return int(h) * 3600 + int(m) * 60 + float(s)

    segs, t_final = [], 0.0
    pista_voz = np.zeros(SR * 600, dtype=np.float32)
    subt = []   # (inicio, fin, texto) en la línea de tiempo final
    for i, (tipo, a, b, rotulo, vo, voz_juego) in enumerate(S):
        out = os.path.join(tmp, f"seg_{i:02d}.mp4")
        vf = []
        if tipo == "tarjeta":
            dur = max(6.0, dur_vo.get(vo, 0) + 1.2)
            l1, l2, l3 = rotulo.split("|")
            fondo = os.path.join(tmp, "fondo.png")
            if not os.path.exists(fondo):
                ff("-ss", f"{T('voz', 'intro_1') + 3:.2f}", "-i", os.path.join(base, "gameplay.mkv"), "-frames:v", "1", fondo)
            vf = [f"scale=1920:1080,boxblur=12:2,eq=brightness=-0.25:saturation=0.8",
                  f"drawbox=x=0:y=0:w=iw:h=ih:color=0x0E3440@0.55:t=fill",
                  f"drawtext=fontfile='{FUENTE_B}':text='{esc(l1)}':fontsize={min(92, int(3000 / max(1, len(l1))))}:fontcolor=white:x=(w-tw)/2:y=h*0.36",
                  f"drawbox=x=(iw-260)/2:y=ih*0.36+120:w=260:h=6:color=0xF2A900:t=fill",
                  f"drawtext=fontfile='{FUENTE}':text='{esc(l2)}':fontsize=40:fontcolor=0x38D6E6:x=(w-tw)/2:y=h*0.36+160",
                  f"drawtext=fontfile='{FUENTE}':text='{esc(l3)}':fontsize=32:fontcolor=0xC9CED6:x=(w-tw)/2:y=h*0.36+225"]
            entrada = ["-loop", "1", "-t", f"{dur:.2f}", "-i", fondo]
        elif tipo == "editor":
            ruta = os.path.join(base, "editor.mkv")
            d = duracion(ruta)
            a = max(0.0, d - 24.0); b = d - 1.0
            dur = b - a
            vf = ["scale=1920:1080:force_original_aspect_ratio=decrease", "pad=1920:1080:(ow-iw)/2:(oh-ih)/2:color=0x0E3440"]
            entrada = ["-ss", f"{a:.2f}", "-t", f"{dur:.2f}", "-i", ruta]
        else:
            dur = b - a
            vf = ["scale=1920:1080"]
            entrada = ["-ss", f"{a:.2f}", "-t", f"{dur:.2f}", "-i", os.path.join(base, "gameplay.mkv")]
        if rotulo and tipo != "tarjeta":
            vf.append(f"drawtext=fontfile='{FUENTE_B}':text='{esc(rotulo)}':fontsize=34:fontcolor=white:box=1:boxcolor=0x0E3440@0.85:boxborderw=18:x=40:y=40:enable='lt(t,4.5)'")
        if vo:
            lineas = partir(SUBTITULOS[vo])
            for k, ln in enumerate(lineas):
                y = f"h-{70 + (len(lineas) - 1 - k) * 52}-60"
                vf.append(f"drawtext=fontfile='{FUENTE}':text='{esc(ln)}':fontsize=40:fontcolor=white:box=1:boxcolor=black@0.6:boxborderw=12:x=(w-tw)/2:y={y}:enable='between(t,0.4,{0.4 + dur_vo[vo]:.2f})'")
        vf.append(f"fade=t=in:st=0:d=0.35,fade=t=out:st={max(0, dur - 0.35):.2f}:d=0.35")
        vf.append(f"fps={FPS},format=yuv420p")
        ff(*entrada, "-vf", ",".join(vf), "-an", "-c:v", "libx264", "-preset", "medium", "-crf", "18", "-t", f"{dur:.2f}", out)
        segs.append(out)

        # voz en la línea de tiempo final
        def poner(muestras, t):
            i0 = int(t * SR)
            fin = min(len(pista_voz), i0 + len(muestras))
            pista_voz[i0:fin] += muestras[: fin - i0]

        if vo:
            poner(leer_wav(os.path.join(vo_dir, vo + ".wav")), t_final + 0.4)
            subt.append((t_final + 0.4, t_final + 0.4 + dur_vo[vo], SUBTITULOS[vo]))
        if voz_juego:
            for (tv, idv) in voces:
                ruta = os.path.join(NARR, idv + ".wav")
                if not os.path.exists(ruta):
                    continue
                m = leer_wav(ruta)
                ini = tv - a                       # instante dentro del tramo
                if ini >= dur - 0.3 or ini + len(m) / SR <= 0.05:
                    continue
                if ini < 0:
                    if ini < -0.6:
                        continue                   # la línea empezó antes del corte: no se recorta a media frase
                    m = m[int(-ini * SR):]; ini = 0
                m = m[: int((dur - ini) * SR)].copy()
                cola = min(len(m), int(0.25 * SR))
                m[-cola:] *= np.linspace(1, 0, cola)
                poner(m, t_final + ini)
        t_final += dur

    total = t_final
    voz = pista_voz[: int(total * SR)]
    # música del juego en bucle, con ducking bajo la voz
    mus = leer_wav(os.path.join(base, "musica.wav"))
    mus = mus / max(1e-6, np.abs(mus).max()) * 0.32
    reps = int(np.ceil(len(voz) / len(mus)))
    mus = np.tile(mus, reps)[: len(voz)]
    env = np.abs(voz)
    ventana = int(0.05 * SR)
    env = np.convolve(env, np.ones(ventana) / ventana, mode="same")
    activo = (env > 0.01).astype(np.float32)
    g = np.empty_like(activo)
    nivel = 0.0
    a_k, r_k = 1 - np.exp(-1 / (0.08 * SR)), 1 - np.exp(-1 / (0.6 * SR))
    for i in range(0, len(activo), 240):   # envolvente por bloques de 5 ms
        objetivo = activo[i]
        k = a_k if objetivo > nivel else r_k
        nivel += (objetivo - nivel) * (1 - (1 - k) ** 240)
        g[i:i + 240] = nivel
    ganancia = 1.0 - 0.75 * g
    fade = np.ones_like(ganancia)
    nf = int(1.5 * SR)
    fade[:nf] = np.linspace(0, 1, nf); fade[-nf:] = np.linspace(1, 0, nf)
    mezcla = voz * 0.95 + mus * ganancia * fade
    mezcla = np.clip(mezcla, -0.99, 0.99)
    wav_final = os.path.join(tmp, "audio.wav")
    with wave.open(wav_final, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((mezcla * 32767).astype(np.int16).tobytes())

    lista = os.path.join(tmp, "lista.txt")
    with open(lista, "w", encoding="utf-8") as f:
        for s in segs:
            f.write(f"file '{s.replace(os.sep, '/')}'\n")
    video = os.path.join(tmp, "video.mp4")
    ff("-f", "concat", "-safe", "0", "-i", lista, "-c", "copy", video)
    ff("-i", video, "-i", wav_final, "-map", "0:v", "-map", "1:a", "-c:v", "copy", "-c:a", "aac", "-b:a", "192k",
       "-af", "loudnorm=I=-16:TP=-1.5:LRA=11", "-ar", str(SR), "-shortest", "-movflags", "+faststart", salida)
    # subtítulos de la locución en un .srt aparte (además de dibujados)
    def tc(t):
        h, r = divmod(t, 3600); m, s = divmod(r, 60)
        return f"{int(h):02d}:{int(m):02d}:{s:06.3f}".replace(".", ",")
    with open(os.path.splitext(salida)[0] + "_locucion.srt", "w", encoding="utf-8") as f:
        for k, (a, b, t) in enumerate(subt, 1):
            f.write(f"{k}\n{tc(a)} --> {tc(b)}\n{t}\n\n")
    print(f"Video: {salida} · {total:.1f} s · {len(segs)} tramos")
    json.dump({"duracion": total, "tramos": [(s[0], s[3]) for s in S]}, open(os.path.join(tmp, "resumen.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
