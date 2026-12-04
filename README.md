# Banco Andino · Contrarreloj — Escenario 6 «Respuesta a incidentes»

**Grupo 7 · NRC 30188 · Unity 6.3 LTS (6000.3.23f1) · AR con Vuforia + exploración 3D.**

Juego educativo en 3D. Eres analista de seguridad y reconstruyes lo que ocurrió del **viernes 5 al martes 9 de febrero de 2016** en el Banco Andino (banco ficticio). Recorres el banco en primera persona, encuentras evidencias, hablas con el equipo y decides cómo debió responderse. Al final se comparan dos desenlaces: el del caso real (**modo ataque**: la orden se lee el martes a las 9:11 a. m. y el dinero sale) y el de tu plan (**modo defensa**: con un plan correcto, los fondos se congelan el viernes).

Es **una sola experiencia continua**: menú → **Jugar** → cinemática narrada (se puede omitir) → tutorial narrado e interactivo → investigación de los cuatro días → desenlace. Un mismo locutor (voz neural en español latinoamericano, con subtítulos) guía cada paso.

- **Banco 3D:** el banco a escala real, recorrible con el ratón o el dedo y con puntos de navegación.
- **Tarjetas AR (dentro de la historia):** cuatro tarjetas físicas (viernes, sábado, lunes y martes) con Vuforia. Se abren desde la **tableta del mostrador de recepción**, la pausa o los resultados, y «◄ Volver» regresa al mismo punto del banco. Comparten evidencias, decisiones y resultado con el banco 3D.

## Contenido de la entrega

| Ruta | Qué es |
|---|---|
| `BancoAndino_G7_Unity/` | Proyecto Unity editable (`Assets/`, `Packages/`, `ProjectSettings/`) |
| `BancoAndino_G7_Unity/REGISTRO_PRUEBAS.md` | **Pruebas realizadas y limitaciones** |
| `…/Escenas/MainMenu.unity` | Menú principal (escena 0) |
| `…/Escenas/Banco_Exploracion3D.unity` | Exploración 3D: los cuatro capítulos |
| `…/Escenas/Respuesta_AR.unity` | Escena AR con `Tarjeta_Viernes`, `Tarjeta_Sabado`, `Tarjeta_Lunes` y `Tarjeta_Martes` |
| `…/Escenas/Mapa_BancoAndino_Preview.unity` | Vista previa de los dioramas en Windows (de la versión anterior) |
| `…/Datos/Escenario6_RespuestaIncidentes.asset` | Datos del caso (ScriptableObject `EscenarioData`): textos, opciones y horarios |
| `…/Modelos/Personajes/*.glb` | Personajes Quaternius (CC0) |
| `…/Resources/Narracion/*.wav` | Narración (voz neural es-MX, −16 LUFS) incluida en la app |
| `…/Modelos/PolyHaven/`, `…/Modelos/Texturas/PBR/` | Modelos y texturas PBR CC0 de Poly Haven |
| `Herramientas/*.py` | Narración (`generar_narracion.py`), video (`generar_voz_video.py`, `montar_video.py`), presentación (`capturas_codigo.py`, `generar_ppt.py`) y marcadores |
| `Marcadores/Marcador_*.png` | Las cuatro tarjetas para imprimir |
| `Blender/` | `.blend`, FBX y script de las piezas del diorama |
| `CREDITOS_MODELOS.md` | Autor, enlace, licencia y modificaciones de cada recurso (también dentro de la app) |
| `Capturas/` | Capturas de control de los dioramas AR |
| `README_version_anterior.md` | README de la entrega del 10 de noviembre (diorama AR) |

## 1. Abrir y jugar en PC (desde el editor)

1. Unity Hub → **Add → Add project from disk** → `BancoAndino_G7_Unity`. Ábrelo con **6000.3.23f1**. La primera importación tarda unos minutos.
2. Abre `Assets/BancoAndino/Escenas/MainMenu.unity` y pulsa **Play**.
3. **Jugar** empieza o continúa la historia (la partida nueva empieza con la cinemática; **Omitir**, Esc o Espacio la saltan). **Capítulos** permite repetir un capítulo desbloqueado. La exploración libre se ofrece al terminar la historia, en los resultados.

**Narración y guía:** el narrador explica cada objetivo cuando pasa a ser el actual y confirma lo que haces (por ejemplo, «Muy bien. Ahora toca el punto iluminado…»). «► Repetir instrucción» la vuelve a decir. La música baja mientras habla. En Ajustes: volumen del narrador, subtítulos del narrador y guía narrada. Los audios están en `Assets/BancoAndino/Resources/Narracion/` (funcionan sin conexión) y se regeneran con `Herramientas/generar_narracion.py`.

### Controles

| Acción | PC | Android |
|---|---|---|
| Mirar alrededor | Clic izquierdo sostenido y arrastre | Arrastrar un dedo |
| Moverse | Clic corto en un círculo del suelo | Toque corto en un círculo |
| Inspeccionar / hablar | Clic corto en un objeto o persona con rombo | Toque corto |
| Zoom de inspección | Rueda del ratón | Pinza con dos dedos |
| Volver / cerrar | Esc o botón «◄ Volver» / «Cerrar» | Botón de la interfaz |

El círculo que va hacia el objetivo actual brilla en **ámbar**; el objeto objetivo tiene un rombo ámbar. En **Pausa → Ajustes** se encuentran el volumen por canal, el silencio, la sensibilidad, la inversión vertical, el tipo de transición (suave o fundido, para quien se marea) y los subtítulos de sonidos.

### Historia (8–15 min)

| Capítulo | Hecho del caso | Lo que haces |
|---|---|---|
| Prólogo · El encargo | — | Recepción: hablas con Carmen (jefa de Seguridad), revisas el expediente y aprendes los controles |
| 1 · Viernes 5 | Hugo Benavides encuentra la impresora apagada y supone que es una avería | Operaciones: hablas con Hugo, inspeccionas la impresora y el registro (ficticio) y **decides** cómo reportarlo |
| 2 · Sábado 6 | Aparece «A file is missing or changed» | Monitoreo: inspeccionas la terminal, hablas con el operador, revisas la carpeta, **ordenas las tarjetas** (detectar → registrar → escalar → coordinar) y decides |
| 3 · Lunes 8 | Se pide congelar fondos, pero en Filipinas es feriado | Sala de crisis: solicitud, calendario y teléfono que suena; **asignas responsables y orden**; eliges el canal |
| 4 · Martes 9 | La orden se lee a las 9:11 a. m. | Centro de monitoreo: reloj y orden; defines el seguimiento y construyes el **plan final** en el muro de cronología |

Cada decisión elige **acción, responsable y plazo**. Si es correcta, el tiempo perdido baja y el escenario cambia: la impresora se enciende, la estación queda aislada, la solicitud se confirma. Si es incorrecta, la secuencia del caso se mantiene; puedes reconsiderar o seguir y ver la consecuencia. El final compara ataque y defensa, puntúa evidencias, decisiones y coordinación (**no la rapidez**) y ofrece repetir el capítulo con fallos.

**Horarios:** la única hora del caso es la lectura del martes a las 9:11 a. m. El inicio (viernes, 08:30) y los congelamientos a las 11:00 son **datos de simulación**, rotulados así en el juego y editables en el asset. Diálogos, personajes de apoyo y registros son **dramatización educativa**; Hugo Benavides proviene del material del caso. Todo es una simulación local, sin red ni sistemas reales.

## 2. Modo AR y compilación Android

### 2.1 Módulos del editor (ya instalados en este equipo)
Unity Hub → **Installs** → engranaje de **6000.3.23f1** → **Add modules**: **Android Build Support** + **OpenJDK** + **Android SDK & NDK Tools**. Guía oficial: <https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/android/getting-started/sdksetup/install-dependencies>

### 2.2 Vuforia Engine (requiere cuenta)
1. Descarga el paquete para Unity (`com.ptc.vuforia.engine-*.tgz`) en <https://developer.vuforia.com/downloads/sdk>. Usa la versión compatible con Unity 6.3 que indique la documentación de Vuforia.
2. **Window → Package Manager → + → Install package from tarball…**
3. **Window → Vuforia Configuration**: pega la *App License Key* (licencia Basic) y, en Android, configura ARCore como `OPTIONAL` o `DONT_USE`.
4. No hace falta tocar la escena: `ARSceneController` añade `VuforiaBehaviour` a la cámara y cada `ARTargetBinder` crea su Image Target `Tarjeta_*` desde el PNG (15 cm de ancho), con `DefaultObserverEventHandler`. Al detectar una tarjeta, el diorama aparece con una animación en C#, se registra la evidencia del día (sin duplicados) y las decisiones se guardan.
5. Sube los cuatro PNG a **Target Manager** y confirma **al menos 3 estrellas** (pendiente).

### 2.3 Compilar el APK
Con el módulo instalado: menú **Banco Andino → 3. Compilar APK Android**, o bien
```
Unity.exe -batchmode -projectPath BancoAndino_G7_Unity -executeMethod BancoAndino.EditorTools.CompilacionAndroid.CompilarBatch -logFile build_android.log
```
La configuración ya está preparada: IL2CPP, ARM64, Android 10 (API 29) como mínimo, orientación horizontal, `com.grupo7.bancoandino` y APK (no AAB). Escenas: MainMenu, Banco_Exploracion3D y Respuesta_AR. Salida: `BancoAndino_G7_Unity/Builds/Android/BancoAndino_Contrarreloj.apk`. Solo se pide permiso de cámara en el modo AR.

## 3. Tarjetas (marcadores)
`Marcadores/Marcador_*.png`: 1772 × 1181 px a 300 ppp. **Imprímelas a 15 cm × 10 cm**, al 100 % y en papel mate. Si cambias el tamaño, ajusta `anchoImpresoMetros` en cada `ARTargetBinder`.

## 4. Arquitectura

| Script (Assets/BancoAndino/Scripts/Runtime) | Responsabilidad |
|---|---|
| `Juego/GameManager.cs` | Estado, modo, progreso, guardado local (PlayerPrefs), resultado. API común: `RegisterEvidence(id)`, `ApplyDefense(id)`, `EndScenario()` |
| `EscenarioData.cs` | Datos de los cuatro días (cumple la función de *ScenarioData*: ScriptableObject) |
| `SesionIncidente.cs` | Decisiones y modo compartidos entre AR y 3D |
| `DayTarget.cs` | Diorama de cada tarjeta; estados de consecuencia (también se reutiliza en las salas 3D) |
| `ActionPicker.cs` | Selección de acción, responsable y plazo en AR |
| `IncidentTimer.cs` / `CronometroDisplay.cs` | Tiempo narrativo perdido y `Cronometro_3D` |
| `PlanBuilder.cs` / `PanelPlanDisplay.cs` | Plan final y `Panel_Plan` |
| `Juego/CameraController.cs` | Ratón y tacto: mirar, toque frente a arrastre, inspección con zoom, interfaz ignorada |
| `Juego/HotspotNavigation.cs` / `HotspotNode.cs` | Grafo de puntos, validación de obstáculos, transiciones, volver |
| `Juego/InteractableObject.cs` | Contrato común de interacción |
| `Juego/StoryManager.cs` / `Guion.cs` | Capítulos, objetivos, desbloqueos y consecuencias; guion y minijuegos |
| `Juego/DialogueManager.cs` / `NPCController.cs` | Diálogos con subtítulos y opciones; personajes animados |
| `Juego/EvidenceManager.cs` | Catálogo y registro sin duplicados |
| `Juego/UIManager.cs` | HUD, paneles, decisiones, minijuegos, ajustes y resultados |
| `Juego/AudioManager.cs` | Ambiente, música de suspenso tecnológico y efectos sintetizados; baja la música mientras habla el narrador |
| `Juego/ResultsManager.cs` | Comparación ataque frente a defensa y explicación |
| `Juego/Narrador.cs` / `NarracionGuion.cs` | Locutor único: audio incluido, subtítulos sincronizados, sin superponer líneas (`NarracionGuion.cs` es generado) |
| `Juego/CadenaAtaque.cs` / `UIManager.Ataque.cs` | Modo ataque: fases de la Kill Chain, controles y funciones del NIST CSF 2.0 |
| `Juego/GuiaNarrada.cs` | Tutorial interactivo (mirar → mover → hablar → inspeccionar) y voz de cada objetivo; «Repetir instrucción» |
| `Juego/CinematicaIntro.cs` | Cinemática inicial en Unity: 6 planos, título, narración, música y «Omitir» |
| `Juego/DemoAutomatica.cs` | Partida automática para grabar el video (solo con el argumento `-demo`) |

Constructores del editor (reconstruyen todo de forma reproducible): **Banco Andino → 1. Construir todo** (dioramas y escena AR) y **2. Construir juego** (menú y exploración 3D). En batch: `BancoAndino.EditorTools.BancoExploracionBuilder.BuildJuegoBatch`.

## 5. Estado de la verificación
Resumen. El detalle está en `BancoAndino_G7_Unity/REGISTRO_PRUEBAS.md`.
- **Versión 2.2 (3 dic 2026):** modo ataque jugable (Kill Chain y NIST CSF 2.0), reinicio desde los resultados y narrador que reacciona a cada decisión. EditMode 5/5 y PlayMode 26/26. APK compilado, sin probar todavía en el teléfono.
- **Correcciones del profesor (25 nov 2026):** se reprodujo y corrigió el bug que impedía avanzar (los colliders de los muebles tapaban objetos obligatorios: formulario, terminal SWIFT, carpeta y orden). Una prueba nueva recorre toda la historia con toques reales sin bloqueos. Se añadieron narración neural con subtítulos, cinemática, tutorial narrado, flujo único con AR integrada y gráficos PBR. EditMode 5/5 y PlayMode 24/24. APK 2.1 compilado (45,5 MB, sin probar todavía en el teléfono). Video de 2:56 con gameplay real y PPTX de 12 diapositivas en `Desktop\Proyecto_Banco_Andino\Capturas_Exposicion`.
- **No validado de oído:** la calidad de la voz debe escucharla el grupo (ver `REGISTRO_PRUEBAS.md`).

Estado anterior (24 nov 2026):
- **Comprobado en el editor (Unity 6000.3.23f1, Windows, 24 nov 2026):** compila sin errores. 5/5 pruebas EditMode y 18/18 PlayMode: cámara, navegación, evidencias, recorrido completo de los cuatro capítulos con resultado «fondos retenidos el viernes», decisión incorrecta, persistencia entre AR y 3D. 0 excepciones en consola. Revisión visual con 22 capturas automáticas.
- **APK compilado:** `BancoAndino_Contrarreloj.apk` (30,4 MB, ARM64, Android 10+, firmado para pruebas), sin errores. Todavía sin Vuforia: el modo AR del APK funciona en modo simulado.
- **Probado en un teléfono (24 nov 2026):** el grupo instaló el APK en un Samsung Galaxy A32 e informa que se abre y funciona correctamente.
- **No comprobado:** FPS medidos en Android y Vuforia con cámara real. Faltan el paquete y la licencia de Vuforia.
