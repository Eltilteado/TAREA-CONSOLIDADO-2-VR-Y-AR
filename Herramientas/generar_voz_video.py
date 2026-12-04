"""
Locución del video de exposición (misma voz que el narrador del juego).
Las partes de gameplay usan la narración real del juego; estas líneas cubren
la portada, la apertura en Unity, el modo AR y el cierre.
Uso: python generar_voz_video.py <carpeta_salida>
"""
import asyncio, os, subprocess, sys
import edge_tts, imageio_ffmpeg

VOZ = "es-MX-JorgeNeural"
FFMPEG = imageio_ffmpeg.get_ffmpeg_exe()
LINEAS = {
    "vo_intro": ("Banco Andino Contrarreloj es un juego educativo, hecho en Unity seis punto tres, sobre respuesta a incidentes. Grupo siete, NRC tres cero uno ocho ocho.", "-4%"),
    "vo_unity": ("Abrimos el proyecto en Unity seis punto tres LTS y lo ejecutamos desde el menú principal.", "-4%"),
    "vo_juego": ("Un solo flujo: menú, cinemática, tutorial narrado, investigación y desenlace.", "-4%"),
    "vo_ar": ("Las tarjetas de realidad aumentada son parte de la misma historia. Sin la licencia de Vuforia, este modo funciona simulado.", "-4%"),
    "vo_cierre": ("Detectar, registrar, escalar y coordinar a tiempo: ese es el plan que retiene los fondos. Gracias.", "-5%"),
}
# Texto para subtítulos (como se lee en pantalla)
SUBTITULOS = {
    "vo_intro": "Banco Andino: Contrarreloj es un juego educativo, hecho en Unity 6.3, sobre respuesta a incidentes. Grupo 7, NRC 30188.",
    "vo_unity": "Abrimos el proyecto en Unity 6.3 LTS y lo ejecutamos desde el menú principal.",
    "vo_juego": "Un solo flujo: menú, cinemática, tutorial narrado, investigación y desenlace.",
    "vo_ar": "Las tarjetas de realidad aumentada son parte de la misma historia. Sin la licencia de Vuforia, este modo funciona simulado.",
    "vo_cierre": "Detectar, registrar, escalar y coordinar a tiempo: ese es el plan que retiene los fondos. Gracias.",
}


async def sintetizar(texto, vel, mp3):
    await edge_tts.Communicate(texto, VOZ, rate=vel).save(mp3)


def main():
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    for id_, (texto, vel) in LINEAS.items():
        mp3 = os.path.join(out, id_ + ".mp3")
        wav = os.path.join(out, id_ + ".wav")
        asyncio.run(sintetizar(texto, vel, mp3))
        subprocess.run([FFMPEG, "-y", "-loglevel", "error", "-i", mp3, "-af",
                        "silenceremove=start_periods=1:start_threshold=-40dB:start_silence=0.05:stop_periods=-1:stop_duration=0.4:stop_threshold=-40dB:stop_silence=0.32,loudnorm=I=-16:TP=-1.5:LRA=7",
                        "-ac", "1", "-ar", "48000", wav], check=True)
        print("ok", id_)


if __name__ == "__main__":
    main()
