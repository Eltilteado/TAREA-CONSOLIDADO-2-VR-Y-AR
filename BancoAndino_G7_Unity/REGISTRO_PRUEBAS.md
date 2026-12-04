# Registro de pruebas y limitaciones · Banco Andino · Contrarreloj

Grupo 7 · NRC 30188 · Escenario 6 «Respuesta a incidentes». Registro del 24 de noviembre de 2026, actualizado el **25 de noviembre de 2026** con las correcciones del profesor.

## Entregables y rúbrica (3 dic 2026, versión 2.2)

- **Modo ataque jugable:** las siete fases de la Kill Chain, con un control y una función del NIST CSF 2.0 en cada una. Se abre al cerrar el expediente, y también desde la pausa y los resultados.
- **Resultados:** relacionan cada día con la Kill Chain, el NIST y un control, y tienen «Reiniciar partida».
- **Narrador:** 49 líneas. Reacciona de forma distinta a cada decisión y cierra con la lección. **Nadie ha revisado de oído las líneas nuevas.**
- **Legibilidad:** las ventanas ya no son translúcidas. En Android se piden 60 FPS (antes, 30 por defecto); **no se midieron en un teléfono**.
- **Pruebas:** EditMode **5/5** y PlayMode **26/26** (dos nuevas: modo ataque completo, y resultados con reinicio). La prueba de toques reales también pasa por el modo ataque.
- **APK 2.2** (versionCode 4): 46 MB, ARM64, minSdk 29, 0 errores y 0 avisos. **No se instaló en un teléfono**: `adb devices` no muestra ninguno.
- **Videos:** demostración de 3:41 (gameplay real en Windows, partida automática) y técnico de 3:11. La rúbrica pide la demostración grabada en el celular y la participación de todos: eso está pendiente.

## Correcciones del profesor (25 nov 2026)

### Bug que impedía avanzar: reproducido y corregido

- **Cómo se reprodujo:** se escribió `PruebasToqueReal`, que recorre toda la historia como un jugador. Orienta la cámara, proyecta cada punto del suelo y cada objeto a la pantalla y llama a `CameraController.Tocar` (el mismo camino que un clic o un toque). La prueba anterior llamaba directamente a `Interactuar()` y no pasaba por los colliders.
- **Resultado antes de corregir (real):** 6 bloqueos. Con un toque real **no se podían usar** el formulario del viernes (lo tapaba el `Escritorio`), la terminal SWIFT (la `Silla`), la carpeta de evidencias y la orden de congelamiento (el `Escritorio`). Los capítulos 1, 2 y 4 no podían completarse.
- **Causa:** la caja de colisión de cada mueble envuelve todo su volumen, incluidos los objetos apoyados encima, y el primer impacto del rayo decidía el toque.
- **Corrección (sin saltar capítulos ni desbloquear nada):** nueva capa `Mueble` (11). `CameraController.ResolverRayo` recorre todos los impactos. Paredes, puertas y estructuras detienen el rayo; los muebles no, hasta 1,8 m de profundidad. Además, una ayuda táctil elige el objeto disponible más cercano al dedo (radio ≈ 7 % del alto de pantalla) si se ve desde la cámara.
- **También corregido:** cerrar con «Cerrar» o «Esc» una decisión ya confirmada, o un minijuego terminado, ahora cuenta como terminarlo. Antes se perdía el objetivo en silencio.
- **Resultado después:** `Historia_ConToquesReales_SinBloqueos` superada. Prólogo y capítulos 1 a 4 completos con toques reales, sin bloqueos.

### Pruebas ejecutadas (25 nov 2026, Unity 6000.3.23f1, batch con gráficos)

| Conjunto | Resultado |
|---|---|
| EditMode `PruebasCalculo` | **5/5** |
| PlayMode (todas, con `BA_CAPTURAS`) | **24/24**: `PruebasJuego` 11, `PruebasMapa` 6, `CapturasControl` 1, `PruebasNarracion` 5 (nuevas) y `PruebasToqueReal` 1 (nueva) |

Pruebas nuevas:
- **Narración:** cada objetivo obligatorio tiene su línea. Los 39 audios existen y su duración coincide con el guion (±0,15 s). Los subtítulos están ordenados, dentro del audio, cubren todo el texto y tienen 95 caracteres o menos.
- **Cinemática:** arranca en una partida nueva, oculta el HUD y bloquea la cámara, está narrada con subtítulos, la música baja y la cámara se mueve. «Omitir» la termina, devuelve el control en la entrada y corta la narración.
- **Tutorial:** empieza pidiendo mirar y no avanza sin girar; al girar pide ir al punto iluminado, luego hablar con Carmen (el narrador calla durante el diálogo) y después inspeccionar el expediente. «Repetir instrucción» funciona, la primera inspección se explica, hay una sola fuente de voz y al final el tutorial queda completado.
- **Decisión:** cerrar tras confirmar completa el objetivo y el narrador confirma la decisión.
- **AR dentro de la historia:** la tableta de recepción abre `Respuesta_AR`, el narrador explica el modo, «◄ Volver» regresa al banco en el mismo punto (`recepcion`) y no se repite la cinemática.
- **Menú:** tiene Jugar, Capítulos, Instrucciones, Ajustes y Créditos, y ya no ofrece «Modo AR (tarjetas)» ni «Explorar 3D (libre)».
- Consola: 0 excepciones (las 5 coincidencias de «Exception» en el log son nombres de funciones del Test Framework en trazas de pila). 0 scripts faltantes.
- Revisión visual: 22 capturas automáticas revisadas tras los cambios gráficos. Racks, suelos PBR, plantas y cuadros se ven correctamente.

### Voz y narración: lo que se comprobó y lo que no

- 39 líneas con la voz neural **es-MX-JorgeNeural** (edge-tts), normalizadas a −16 LUFS (pico −1,5 dBTP; pico medido 0,84 en todas). Pausas internas de 0,75 s o menos y ritmo de 120–170 palabras por minuto, medidos con `generar_narracion.py`.
- **No validado de oído:** quien hizo los cambios no puede escuchar audio. La calidad, la pronunciación y la naturalidad deben comprobarlas una persona del grupo. Si algo suena mal, se cambia el texto o la velocidad en `Herramientas/generar_narracion.py` y se regenera.
- La pronunciación de «SWIFT» se fuerza como «Suift». El mensaje en inglés «A file is missing or changed» no se lee en voz alta (se dice en español); sí aparece en pantalla.
- La música es una pista nueva de suspenso tecnológico sintetizada en `AudioManager`. Baja al 25 % mientras habla el narrador; el ambiente baja al 55 %.

### Flujo, cinemática, tutorial y gráficos

- **Flujo único:** menú (Jugar/Continuar, Capítulos, Instrucciones, Ajustes, Créditos, Reiniciar) → cinemática → título → tutorial narrado → capítulos → resultados. El modo AR quedó dentro de la historia: tableta de recepción, pausa y resultados, con «◄ Volver» al mismo punto. La exploración libre solo se ofrece al terminar la historia.
- **Cinemática:** 6 planos (vestíbulo, Operaciones, monitoreo, sala de crisis, reloj del martes, recepción), unos 42 s de narración. Tiene franjas de cine, título y rótulos, y se puede omitir con el botón, Esc o Espacio.
- **Gráficos:** suelos y paredes con texturas PBR CC0 (mármol, baldosa, laminado, caucho, yeso; color + normal + suavidad), sondas de reflejo horneadas (6/6), frente de rack procedural con LED y bahías de discos, y modelos CC0 de Poly Haven (2 plantas grandes, 1 suculenta, 3 extintores, 4 cuadros). El mobiliario Kenney se mantiene: no hay equivalentes CC0 modernos con estilo coherente.
- **Rendimiento:** la planta `potted_plant_02` tiene unos 70 000 triángulos; se limitó a 2 copias en la recepción y los objetos pequeños no proyectan sombra. **No se midieron FPS en Android**.

### APK (25 nov 2026)

- `Builds/Android/BancoAndino_Contrarreloj.apk`, **45,5 MB**. Compilación: Succeeded, 0 errores y 0 avisos.
- `aapt2`: `com.grupo7.bancoandino`, versión **2.1** (versionCode 3), minSdk 29, targetSdk 36, solo `arm64-v8a`. Permisos: `INTERNET` (lo añade Unity, el juego no lo usa) y uno interno de AndroidX. Firmado con el certificado de depuración (instalable para pruebas).
- **No se pudo instalar ni probar en el teléfono desde este equipo:** `adb devices` no muestra ningún dispositivo (sin depuración USB). Hay que copiar el APK al Galaxy A32 e instalarlo a mano, como el 24 de noviembre.
- Sigue **sin Vuforia**: el modo AR del APK funciona en modo simulado.

### Video y presentación (25 nov 2026)

- **Gameplay real:** `DemoAutomatica` (solo con `-demo`) jugó la historia completa en la versión de Windows en 7 min 04 s, usando los mismos caminos que un jugador (botones, `CameraController.Tocar` y gestos). Se grabó con FFmpeg (`gdigrab`, región del escritorio, 1080p30). También se grabó el editor de Unity 6.3 LTS abriendo el proyecto y entrando en modo Play.
- **Montaje** (`Herramientas/montar_video.py`): `Capturas_Exposicion/Video_Banco_Andino.mp4`, **2 min 56 s**, 1920×1080, 30 fps, H.264 + AAC. Incluye títulos, transiciones (fundidos), la narración real del juego en los instantes en que sonó, locución propia en la portada, en Unity y en el cierre (misma voz, con subtítulos dibujados) y la música del juego bajo la voz. Sonoridad final: −16 LUFS.
- **Limitación honesta del video:** el AR se muestra en **modo simulado** (rotulado así). La grabación se hizo justo antes de dos ajustes de interfaz (el borde inferior de los paneles sube al 12 % y el subtítulo de la escena AR sube), así que en algunos planos el subtítulo tapa el botón «Continuar» o la fila de días. El juego entregado ya tiene esos ajustes.
- **PPTX editable:** `Capturas_Exposicion/Presentacion_Banco_Andino.pptx`, 12 diapositivas. Tiene capturas reales del juego (fotogramas de la grabación), seis capturas del código real (cámara, hotspots, AR, decisiones, corrección del bug y guía), el MP4 incrustado y notas del orador con posibles preguntas. Se revisó exportando cada diapositiva a PNG con PowerPoint. La guía oral está en `Capturas_Exposicion/Guia_Exposicion.md`.

## Entorno real de prueba

- Windows 11 Pro, **Unity 6000.3.23f1 (6.3 LTS)** en modo batch, con gráficos (no `-nographics`).
- Paquetes: Input System 1.20.0 (Active Input Handling = Input System), uGUI 2.0.0, Test Framework 1.6.0 y **glTFast 6.21.0** (paquete oficial de Unity para importar los personajes `.glb`).
- Pipeline Built-in. No se cambió a URP: Vuforia admite Built-in y los materiales existentes ya funcionaban.

## Pruebas ejecutadas (todas superadas)

| Conjunto | Resultado | Qué comprueba |
|---|---|---|
| EditMode `PruebasCalculo` | **5/5** | Cronómetro del caso: ataque 4 d 00 h 41 min (hora del caso 9:11), congelamiento según la primera decisión correcta y responsable incorrecto que no cuenta |
| PlayMode `PruebasMapa` (anteriores) | **6/6** | Vista previa y escena `Respuesta_AR` en modo simulado: cuatro `Tarjeta_*`, toque real con el EventSystem, ataque y defensa |
| PlayMode `CapturasControl` | **1/1** | Capturas de los módulos AR |
| PlayMode `PruebasJuego` (nuevas) | **11/11** | Ver la lista siguiente |

Pruebas nuevas de la exploración 3D:

- **Grafo de hotspots:** 11 nodos con conexiones de ida y vuelta, todos alcanzables y sin tramos que crucen paredes, puertas o muebles (raycasts a 0,35 m, 0,9 m y 1,6 m, más un *spherecast*). Puertas, estados, muro, `Cronometro_3D` y `Panel_Plan` cargados en modo Play.
- **Cámara:** un arrastre gira la vista y no activa el hotspot que tiene debajo; un toque corto mueve al jugador. Un gesto que empieza sobre un botón no gira ni mueve la cámara. La inclinación vertical está limitada y el giro horizontal es libre (360°).
- **Navegación:** las salas bloqueadas por capítulo no se pueden visitar, tampoco los nodos no conectados. «Volver» regresa al punto anterior. Las puertas cerradas bloquean el paso.
- **Evidencias:** no se duplican.
- **Recorrido completo de los cuatro capítulos:** prólogo y capítulos 1 a 4 con requisitos, inspección y zoom, diálogos, dos minijuegos y cuatro decisiones. Resultado: **fondos retenidos el viernes**; el modo ataque conserva el martes a las 9:11. Puntuación 94/100, tres estrellas.
- **Decisión incorrecta:** no cambia el cronómetro, permite reconsiderar y «Repetir capítulo» borra la decisión.
- **AR ↔ 3D:** perder y recuperar una tarjeta no duplica la evidencia. La evidencia y la decisión tomadas en AR aparecen en la exploración.
- **Menú principal:** carga con todos los botones.
- **Consola:** 0 excepciones y 0 «scripts faltantes» en la última ejecución.
- **Revisión visual:** 22 capturas automáticas (menú, recepción, diálogo, inspección, operaciones, impresora, decisión, monitoreo, terminal SWIFT, muro de cronología, minijuego, servidores, sala de crisis, evidencias, resultados y pausa), revisadas una por una. Se corrigieron orientaciones de letreros, tamaños de texto, marcadores y solapes.

Ejecutar de nuevo: **Window → General → Test Runner** (EditMode y PlayMode), o bien
`Unity.exe -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults resultados.xml`.

## Lo que NO se pudo probar (y por qué)

| Elemento | Estado | Bloqueo concreto |
|---|---|---|
| **APK Android** | **Compilado** (24 nov 2026) | `Builds/Android/BancoAndino_Contrarreloj.apk`, 30,4 MB. Resultado: Succeeded · 0 errores · 0 avisos. `aapt2`: `com.grupo7.bancoandino` 2.0, minSdk 29, targetSdk 36, solo `arm64-v8a`, firmado con el certificado de depuración de Android (instalable para pruebas). Módulo Android instalado con Unity Hub (SDK, NDK r27c, OpenJDK 17, Gradle 9.1) |
| Instalación en un teléfono | **Probada por el grupo** (24 nov 2026) | Samsung Galaxy A32. El APK se copió por USB (MTP) a `Download` y se instaló desde el teléfono. El grupo informa que se instala, abre y funciona correctamente. Sin depuración USB no se capturó el registro (logcat) ni se midieron los FPS |
| **Vuforia / AR real** | No probado con cámara | El paquete de Vuforia Engine se descarga con cuenta en developer.vuforia.com y necesita una **clave de licencia Basic**, que debe crear el grupo. El proyecto compila sin Vuforia y la escena AR funciona en modo simulado |
| Calificación de estrellas de los marcadores | Pendiente | Se obtiene en Vuforia Target Manager (con cuenta) |
| ARCore `DONT_USE`/`OPTIONAL` | Pendiente | Es una opción de *Vuforia Configuration*: aparece al instalar el paquete |
| Tacto en un teléfono físico | Probado por el grupo, sin medición | En el Galaxy A32 el grupo informa que el juego funciona bien con el tacto. La lógica táctil (un dedo para mirar, toque, pinza) usa Input System + EnhancedTouch; en el editor solo se probó con gestos simulados, que no equivalen a una prueba física |
| 30/60 FPS en Android | Sin medir | Requiere un teléfono. Escena ligera: muebles low-poly, una sombra direccional, luces puntuales sin sombras y texturas de 256 px |
| HTML del profesor | No disponibles en el equipo | Los hechos del caso se tomaron del prompt y del resumen del escenario 6 que el grupo ya tenía (`Escenario6_AR_Respuesta_a_incidentes/PROMPT…md`). Conviene contrastar los nombres de responsables con el HTML |

## Para completar la entrega Android

1. Unity Hub → Installs → 6000.3.23f1 → ⚙ → **Add modules** → Android Build Support + **OpenJDK** + **Android SDK & NDK Tools**.
2. Instalar Vuforia Engine (tarball `.tgz`) por Package Manager y pegar la clave en **Window → Vuforia Configuration**.
3. Menú **Banco Andino → 3. Compilar APK Android**. Sale en `Builds/Android/BancoAndino_Contrarreloj.apk`.

## Compilación del APK (24 nov 2026)

- Antes de compilar se quitaron del proyecto los paquetes de plantilla que no se usan: `com.unity.purchasing` (IAP 4, obsoleto), `com.unity.analytics` y el módulo `unityanalytics`. Añadían al APK los permisos de facturación de Google Play y de estado de red. Ningún script los usaba, y tras quitarlos las pruebas siguen superadas (EditMode 5/5; PlayMode 17/17 más la prueba de capturas, que solo se ejecuta si se pide).
- Permisos que quedan: `INTERNET`, que Unity añade por defecto y el juego no usa, y uno interno de AndroidX que el usuario no ve. Al instalar Vuforia se añadirá el permiso de cámara para el modo AR.
- **Pendiente:** el APK actual no incluye Vuforia, así que su modo AR funciona en modo simulado. Cuando el grupo instale Vuforia con su licencia, hay que recompilar con **Banco Andino → 3. Compilar APK Android**.
- Para instalarlo en un teléfono con depuración USB: `adb install -r BancoAndino_Contrarreloj.apk` (adb está en `…\AndroidPlayer\SDK\platform-tools`), o bien copiar el archivo al teléfono y abrirlo, permitiendo «orígenes desconocidos».
