"""
Monta el video técnico: caso, arquitectura, código, interacción, modos, errores
resueltos y uso de IA. Combina las diapositivas (exportadas a PNG) con tramos de
la grabación real del juego.

Genera dos archivos: uno con locución neural y otro «_sin_voz» (misma duración y
subtítulos) para que cada integrante grabe su parte encima.

Uso: python montar_video_tecnico.py <carpeta_grabacion> <carpeta_diapositivas> <salida.mp4>
     Las diapositivas se llaman 01.png, 02.png, … en el orden de la presentación.
"""
import asyncio, os, re, subprocess, sys
from datetime import datetime
import edge_tts
from montar_video import FF, FUENTE, FUENTE_B, FPS, esc, ff, partir

VOZ = "es-MX-JorgeNeural"
# (tema, visual, texto). Visual: número de diapositiva o (evento, argumento, desplazamiento) de la grabación.
GUION = [
    ("Presentación", 1, "Este es el video técnico de Banco Andino Contrarreloj, del grupo 7. Es un juego educativo para Android sobre respuesta a incidentes."),
    ("El caso", 2, "El caso ocurre en febrero de 2016. El viernes, la impresora de confirmaciones amanece apagada. El sábado aparece una alerta de archivos modificados. El lunes se pide congelar los fondos, pero en Filipinas es feriado. La orden se lee el martes, demasiado tarde."),
    ("Tecnologías", 6, "Está hecho en Unity 6.3 con C#. La interfaz se construye por código, y se adapta a cada pantalla. El narrador y la música van dentro de la aplicación, así que funciona sin conexión."),
    ("Arquitectura", 7, "La arquitectura separa los datos de la lógica. StoryManager lleva los capítulos. UIManager muestra los paneles. GameManager guarda la partida, y comparte las decisiones entre el banco en 3D y las tarjetas de realidad aumentada."),
    ("Código · cámara", 8, "En la cámara, un arrastre gira la vista y un toque corto activa un objeto. El código los distingue por la distancia que recorre el dedo y por el tiempo."),
    ("Código · navegación", 9, "Para moverse, el código solo permite ir a un punto vecino que la historia ya desbloqueó. Si no se puede, explica el motivo. También guarda el camino para poder volver."),
    ("Código · decisiones", 11, "Cada decisión revisa tres cosas: la acción, el responsable y el plazo. Si las tres son correctas, se registra la defensa y baja el tiempo perdido."),
    ("Interacción", ("hotspot", None, 0.0), "El jugador mira a su alrededor, se mueve tocando los círculos del suelo, conversa con los personajes e inspecciona los objetos."),
    ("Modo ataque", ("fase", "4", 0.0), "En el modo ataque se recorren las siete fases de la Kill Chain. En cada una, el jugador elige el control que la habría cortado."),
    ("Modo defensa", ("decision", "0", -4.0), "En el modo defensa, el jugador decide cada día. El narrador reacciona, y el panel muestra la fase, la función del NIST y el control."),
    ("Resultados", ("resultados", None, 1.0), "El panel de resultados compara los dos modos. Sin respuesta, el dinero sale. Con el plan correcto, los fondos se congelan el viernes."),
    ("Errores resueltos", 12, "El error más grave impedía avanzar. Los muebles tapaban objetos obligatorios. Ahora el toque atraviesa los muebles, pero nunca las paredes. Una prueba automática recorre toda la historia tocando la pantalla como un jugador."),
    ("Uso de inteligencia artificial", 13, "Usamos Claude Code para el código, las pruebas, la documentación y los videos. La voz del narrador también es neural. Lo comprobamos con pruebas automáticas y con una instalación en un teléfono real."),
    ("Cierre", 15, "La lección del caso es simple. Una señal ignorada cuesta días. Hay que detectar, registrar, escalar y coordinar a tiempo."),
]


def duracion(ruta):
    t = subprocess.run([FF, "-i", ruta], capture_output=True, text=True, encoding="utf-8", errors="replace").stderr
    h, m, s = re.search(r"Duration: (\d+):(\d+):([\d.]+)", t).groups()
    return int(h) * 3600 + int(m) * 60 + float(s)


def main():
    base, diapos, salida = sys.argv[1:4]
    tmp = os.path.join(base, "tecnico")
    os.makedirs(tmp, exist_ok=True)
    sinc = open(os.path.join(base, "sincronia.txt"), encoding="utf-8-sig").read()
    t_ff = datetime.strptime(re.search(r"ffmpeg_inicio\t(\S+)", sinc).group(1), "%H:%M:%S.%f")
    ev = []
    for l in open(os.path.join(base, "eventos.txt"), encoding="utf-8"):
        p = l.rstrip("\n").split("\t")
        if len(p) >= 2 or p[0]:
            ev.append((float(p[0].replace(",", ".")), p[1], p[2] if len(p) > 2 else ""))
    off = (datetime.strptime(next(e[2] for e in ev if e[1] == "inicio"), "%H:%M:%S.%f") - t_ff).total_seconds()

    segs, srt, t = [], [], 0.0
    musica = os.path.join(base, "musica.wav")
    for i, (tema, visual, texto) in enumerate(GUION):
        mp3, wav = os.path.join(tmp, f"v{i:02d}.mp3"), os.path.join(tmp, f"v{i:02d}.wav")
        hablado = re.sub(r"\bKill Chain\b", "Kil Chein", texto)
        asyncio.run(edge_tts.Communicate(hablado, VOZ, rate="-3%").save(mp3))
        ff("-i", mp3, "-af", "silenceremove=start_periods=1:start_threshold=-40dB:stop_periods=-1:stop_duration=0.5:stop_threshold=-40dB:stop_silence=0.4,loudnorm=I=-16:TP=-1.5:LRA=7", "-ac", "1", "-ar", "48000", wav)
        dv = duracion(wav)
        dur = dv + 1.4
        if isinstance(visual, int):
            entrada = ["-loop", "1", "-t", f"{dur:.2f}", "-i", os.path.join(diapos, f"{visual:02d}.png")]
        else:
            ini = off + next(e[0] for e in ev if e[1] == visual[0] and (visual[1] is None or e[2] == visual[1])) + visual[2]
            entrada = ["-ss", f"{ini:.2f}", "-t", f"{dur:.2f}", "-i", os.path.join(base, "gameplay.mkv")]
        # La imagen ocupa la parte alta y los subtítulos una franja propia: no tapan el contenido.
        vf = ["scale=1664:936", "pad=1920:1080:128:0:color=0x081E26"]
        if not isinstance(visual, int):
            vf.append(f"drawtext=fontfile='{FUENTE_B}':text='{esc(tema)}':fontsize=32:fontcolor=white:box=1:boxcolor=0x0E3440@0.9:boxborderw=14:x=150:y=24:enable='lt(t,4)'")
        # subtítulos: grupos de dos líneas repartidos según su longitud
        lineas = partir(texto, 88)
        grupos = [lineas[k:k + 2] for k in range(0, len(lineas), 2)]
        total, a = sum(len("".join(g)) for g in grupos), 0.6
        for g in grupos:
            b = a + dv * len("".join(g)) / total
            for k, ln in enumerate(g):
                vf.append(f"drawtext=fontfile='{FUENTE}':text='{esc(ln)}':fontsize=38:fontcolor=white:x=(w-tw)/2:y={958 + k * 54}:enable='between(t,{a:.2f},{b:.2f})'")
            srt.append((t + a, t + b, " ".join(g)))
            a = b
        vf += [f"fade=t=in:st=0:d=0.3,fade=t=out:st={dur - 0.3:.2f}:d=0.3", f"fps={FPS},format=yuv420p"]
        seg = os.path.join(tmp, f"s{i:02d}.mkv")
        ff(*entrada, "-i", wav, "-filter_complex", f"[0:v]{','.join(vf)}[v];[1:a]adelay=600,apad,atrim=0:{dur:.3f}[a]",
           "-map", "[v]", "-map", "[a]", "-c:v", "libx264", "-preset", "medium", "-crf", "19", "-c:a", "pcm_s16le", "-ar", "48000", "-t", f"{dur:.3f}", seg)
        segs.append(seg)
        t += duracion(seg)
    lista = os.path.join(tmp, "lista.txt")
    open(lista, "w", encoding="utf-8").write("".join(f"file '{s.replace(os.sep, '/')}'\n" for s in segs))
    union = os.path.join(tmp, "union.mkv")
    ff("-f", "concat", "-safe", "0", "-i", lista, "-c", "copy", union)
    ff("-i", union, "-stream_loop", "-1", "-i", musica, "-filter_complex",
       "[0:a]asplit[v1][v2];[1:a]aresample=48000,loudnorm=I=-30,aresample=48000[m];[m][v2]sidechaincompress=threshold=0.02:ratio=6:release=500[d];[v1][d]amix=inputs=2:duration=first:normalize=0,loudnorm=I=-16:TP=-1.5:LRA=11,aresample=48000[a]",
       "-map", "0:v", "-map", "[a]", "-c:v", "copy", "-c:a", "aac", "-b:a", "192k", "-t", f"{t:.2f}", "-movflags", "+faststart", salida)
    ff("-i", union, "-stream_loop", "-1", "-i", musica, "-map", "0:v", "-map", "1:a", "-af", "loudnorm=I=-32,aresample=48000",
       "-c:v", "copy", "-c:a", "aac", "-b:a", "160k", "-t", f"{t:.2f}", "-movflags", "+faststart", os.path.splitext(salida)[0] + "_sin_voz.mp4")
    print(f"{salida} · {t:.1f} s")


if __name__ == "__main__":
    main()
