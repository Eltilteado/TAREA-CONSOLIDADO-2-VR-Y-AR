# Mapa 3D Banco Andino · Escenario 6 «Respuesta a incidentes»

**Grupo 7 · NRC 30188.** Maqueta 3D low-poly del área de operaciones del banco. En AR aparece sobre cuatro tarjetas físicas (viernes, sábado, lunes y martes) al enfocarlas con la cámara del celular. Tiene dos modos: **Ataque** (la secuencia del caso) y **Defensa** (el jugador asigna acción, responsable y plazo). Si el plan es correcto, el resultado cambia a **«Fondos retenidos»** desde el viernes.

## Contenido de la entrega

| Ruta | Qué es |
|---|---|
| `BancoAndino_G7_Unity/` | Proyecto Unity editable: `Assets/` con sus `.meta`, `Packages/manifest.json`, `Packages/packages-lock.json` y `ProjectSettings/` |
| `BancoAndino_G7_Unity/Assets/BancoAndino/Escenas/Mapa_BancoAndino_Preview.unity` | Vista previa para Windows (sin cámara, tarjetas ni Vuforia) |
| `BancoAndino_G7_Unity/Assets/BancoAndino/Escenas/Respuesta_AR.unity` | Escena AR con `Tarjeta_Viernes`, `Tarjeta_Sabado`, `Tarjeta_Lunes` y `Tarjeta_Martes` |
| `BancoAndino_G7_Unity/Assets/BancoAndino/Prefabs/Modulo_*.prefab` | Los cuatro prefabs de módulo |
| `BancoAndino_G7_Unity/Assets/BancoAndino/Datos/Escenario6_RespuestaIncidentes.asset` | Textos, opciones y horarios editables desde el Inspector |
| `Blender/BancoAndino_Maqueta.blend` | Archivo fuente editable con las 41 piezas y la maqueta de referencia de los 4 módulos (textura empaquetada) |
| `Blender/FBX/*.fbx` + `Paleta_BancoAndino.png` | Un FBX por pieza, con material y textura |
| `Blender/scripts/build_maqueta.py` | Script de Blender que reconstruye todas las piezas, el `.blend` y los FBX |
| `Blender/layout_maqueta.json` | Distribución de la maqueta. Es la fuente única que usan Blender y Unity |
| `Marcadores/Marcador_*.png` | Los cuatro marcadores para imprimir |
| `Herramientas/generar_marcadores.py` | Genera los marcadores |
| `Capturas/` | Capturas de control tomadas en modo Play |
| `CREDITOS_MODELOS.md` | Autor, enlace, licencia y modificaciones de cada modelo |

## Versiones y dependencias

| Componente | Versión |
|---|---|
| Unity Editor usado para generar y probar | **6000.3.23f1 (6.3 LTS)**, Windows. `ProjectSettings/ProjectVersion.txt` refleja esta versión |
| Pipeline de render | Built-in (shader Standard), espacio de color lineal |
| `com.unity.inputsystem` | 1.20.0 (Active Input Handling = Input System) |
| `com.unity.ugui` | 2.0.0 |
| `com.unity.test-framework` | 1.6.0 |
| `com.unity.ide.visualstudio` | 2.0.26 |
| Blender | 4.5.9 LTS |
| Vuforia Engine | **No instalado ni probado.** Se recomienda la 11.4.4 (exige Unity 6000.0.38f1+, Android 10+ y ARM64) |

> **Sobre la versión del editor.** El enunciado pide 6000.3.6f1, pero en esta máquina solo está instalada la **6000.3.23f1**, del mismo ciclo 6.3 LTS. El proyecto se generó y verificó con ella. Si el grupo lo abre con 6000.3.6f1, Unity Hub avisará que se creó con una versión más nueva del mismo ciclo. Lo recomendable es instalar 6000.3.23f1 desde Unity Hub. Abrirlo con 6000.3.6f1 queda **pendiente de prueba**.

## 1. Abrir la vista previa en Windows (sin webcam ni Vuforia)

1. En Unity Hub, elige **Add → Add project from disk** y selecciona `BancoAndino_G7_Unity`.
2. Ábrelo con **6000.3.23f1**. La primera importación tarda unos minutos.
3. En la ventana Project, abre `Assets/BancoAndino/Escenas/Mapa_BancoAndino_Preview.unity`. Es la escena 0 de *Build Profiles*.
4. Pulsa **Play**.
   - Barra inferior: **Viernes 5 / Sábado 6 / Lunes 8 / Martes 9 / Vista general**. También puedes usar las teclas 1 a 4 y 0.
   - Toca o haz clic en el objeto marcado con el **anillo ámbar** para abrir la evidencia y las opciones de **acción, responsable y plazo**.
   - **Modo: ATAQUE / DEFENSA** (botón superior). En Defensa, elige las tres opciones y pulsa **Asignar al plan**.
   - **Ver plan** muestra el plan final y el resultado. **Reiniciar** borra las decisiones.
   - Clic derecho y arrastrar para girar la cámara; rueda para acercar.

La escena `Respuesta_AR.unity` también funciona en Play sin Vuforia, en **modo simulado**: muestra las tarjetas sobre una mesa y los botones de día.

### Reconstruir el contenido (opcional)

- **Unity:** menú **Banco Andino → 1. Construir todo**. Regenera materiales, prefabs, las dos escenas y *Build Profiles*. El asset del escenario se conserva si ya existe.
- **Blender:** `blender -b --factory-startup -P Blender/scripts/build_maqueta.py`. Regenera el `.blend`, los FBX y los copia a Unity. Después, ejecuta el paso anterior en Unity.
- **Marcadores:** `python Herramientas/generar_marcadores.py`. Requiere Pillow y numpy.

## 2. Compilar el modo AR para Android

### 2.1 Módulos del editor (Unity Hub)
En **Unity Hub → Installs**, junto a **6000.3.23f1**, haz clic en el engranaje y elige **Add modules**. Marca:
- **Android Build Support**
  - **OpenJDK**
  - **Android SDK & NDK Tools**

Instálalos sobre esta misma versión del editor. Guía oficial: <https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/android/getting-started/sdksetup/install-dependencies>

### 2.2 Vuforia Engine
1. Descarga el paquete de Unity de Vuforia Engine (`com.ptc.vuforia.engine-11.4.4.tgz`) desde <https://developer.vuforia.com/downloads/sdk>. Necesitas una cuenta gratuita.
2. En Unity, abre **Window → Package Manager → + → Install package from tarball…** y elige el `.tgz`.
3. Ve a **Window → Vuforia Configuration** y pega la **App License Key** creada en el *License Manager* de Vuforia.
4. Abre `Respuesta_AR.unity`. No hace falta tocar nada más: al detectar Vuforia, `ARSceneController` agrega `VuforiaBehaviour` a la cámara principal. Cada `ARTargetBinder` crea en tiempo de ejecución el Image Target `Tarjeta_*` a partir de su PNG (ancho impreso 0,15 m), mueve el módulo como hijo del target y añade `DefaultObserverEventHandler`.
   - Alternativa clásica: sube los PNG a **Target Manager**, descarga la base de datos e instala los Image Targets con los mismos nombres. Luego coloca cada prefab como hijo con posición (0, 0, 0) y escala 0,0441.

### 2.3 Compilación
1. Abre **File → Build Profiles → Android → Switch Platform**.
2. Ya quedan configurados: IL2CPP, ARM64, Android 10 (API 29) como mínimo e identificador `com.grupo7.bancoandino`.
3. Marca solo `Respuesta_AR` en la lista de escenas, o muévela a la posición 0. Luego elige **Build And Run** con el teléfono conectado por USB y la depuración USB activada.

## 3. Tarjetas (marcadores)

- `Marcadores/Marcador_Viernes.png`, `Marcador_Sabado.png`, `Marcador_Lunes.png` y `Marcador_Martes.png`.
- **1772 × 1181 px, PNG opaco a 300 ppp.** **Imprímelos a 15 cm de ancho × 10 cm de alto**, al 100 % y sin «ajustar a la página». Mide la tarjeta impresa: si no mide 15 cm, cambia `anchoImpresoMetros` en cada `ARTargetBinder`.
- Cada uno tiene borde con muescas asimétricas, más de 750 esquinas repartidas por toda la tarjeta (ninguna celda de una cuadrícula 4×4 queda vacía, ver `Marcadores/analisis_marcadores.txt`), un icono y un texto distintos por día. Imprime en papel mate.
- **Pendiente:** subir los cuatro PNG a **Vuforia Target Manager** (tipo *Single Image*, ancho 0,15) y confirmar **al menos 3 estrellas** (meta: 4 o 5). El análisis local de esquinas **no reemplaza** esa calificación.

## 4. Cómo está construido

- **Maqueta:** base de 3,2 × 2,2 con piso de baldosas, dos paredes bajas (fondo y lateral izquierda), frente abierto y sin techo. A la izquierda están la impresora y el escritorio de operaciones (Hugo Benavides); al centro, la estación SWIFT; a la derecha, la mesa de coordinación (delante) y el puesto de seguimiento (al fondo). Los letreros están en español. Gris y azul para el entorno, **ámbar para alertas** y **verde para acciones ejecutadas**, siempre con texto.
- **Prefabs** `Modulo_Viernes/Sabado/Lunes/Martes`: comparten la misma geometría y separan `Mobiliario`, `Interactivos` (con collider y `InteractableEvidence`; solo los del día), `Estados`, `Anclajes` (`Cronometro_3D`, `Panel_Plan`) y `Letreros`. El pivote está al centro de la base, a altura 0. Un anillo ámbar pulsante marca el objeto a inspeccionar.
- **Colliders:** impresora (viernes); monitor y consola SWIFT (sábado); teléfono, documento y calendario (lunes); orden de congelamiento, monitor de recepción y reloj (martes).
- **Scripts** (`Assets/BancoAndino/Scripts/Runtime`):
  - `DayTarget`: muestra el módulo y aplica los estados según modo y decisión.
  - `ActionPicker`: evidencia y selección de acción, responsable y plazo.
  - `IncidentTimer`: calcula el tiempo perdido y alimenta `Cronometro_3D`.
  - `PlanBuilder`: plan final y anclaje `Panel_Plan`.
  - `IncidentDirector`: interfaz superior.
  - `PreviewController`: vista previa.
  - `ARTargetBinder` y `ARSceneController`: Vuforia aislado por reflexión. El proyecto compila sin el SDK.
- **Rendimiento:** 3.023 triángulos en las 41 piezas y unos 5.600 por módulo. Un único material de paleta (`M_Paleta`, textura de 64×64 con filtrado Point) para todo el mobiliario, materiales pequeños para los estados, una luz direccional y textos en la interfaz de pantalla para que se lean en el celular.

### Cambios de estado en Defensa

| Día | Ataque (caso) | Defensa con decisión correcta |
|---|---|---|
| Viernes | Impresora apagada: indicador sin luz y bandeja vacía | Indicador verde, papel y reportes conciliados. Con el plan completo aparecen el sello **«Fondos retenidos»** y el sello de goma |
| Sábado | Monitor ámbar «A file is missing or changed», icono de alerta y LED ámbar | Pantalla verde «Estación aislada · CSIRT activo», icono verde y LED verde |
| Lunes | Solicitud de congelamiento, calendario «8 FEB · Feriado Filipinas» y LED ámbar | «Enviada el viernes 5 con acuse» y LED verde |
| Martes | Reloj **09:11**, orden «LEÍDA 9:11» en ámbar | «CONFIRMADA» en verde |

### Horarios y regla del cronómetro

- **Único horario del caso usado:** martes 9 de febrero, **9:11 a. m.** (lectura de la orden).
- **Datos de simulación** (rotulados así en el juego y en el asset): inicio del incidente el viernes 5 a las 08:30 y congelamientos a las 11:00 del viernes, sábado o lunes. Se pueden cambiar en `Escenario6_RespuestaIncidentes.asset`.
- **Regla:** el congelamiento ocurre el primer día con decisión correcta (acción, responsable y plazo). En Ataque llega el martes a las 9:11, con 4 d 00 h 41 min perdidos. Los **fondos quedan retenidos solo si el plan completo es correcto** (4/4), lo que implica congelar el viernes (2 h 30 min, dato de simulación).
- Los nombres de responsables, salvo Hugo Benavides, son roles genéricos (Jefatura de Operaciones, CSIRT, Legal/Cumplimiento). **Revísalos con el HTML del caso**: el enlace de referencia no era accesible desde este entorno. Se editan en el asset sin tocar código.

## 5. Verificación

### Comprobado en el Editor (Unity 6000.3.23f1, Windows, 10 nov 2026)
- **Copia limpia** (solo `Assets/`, `Packages/` y `ProjectSettings/`, sin `Library/`): importa y compila con **0 errores**; los FBX se importan con material y textura.
- **Pruebas EditMode (5/5 superadas):** cálculo del cronómetro (Ataque 4 d 00 h 41 min con la hora 9:11 del caso; solo lunes correcto → lunes; plan completo → viernes; responsable incorrecto no cuenta).
- **Pruebas PlayMode (7/7 superadas)**, ejecutadas en el proyecto y en la copia limpia:
  - Los 4 módulos existen, cada uno con sus objetos táctiles con collider y los anclajes `Cronometro_3D` y `Panel_Plan`.
  - Cada tarjeta se prueba por separado: el botón del día activa su módulo y un **toque real** (raycast del EventSystem desde la cámara) sobre el objeto abre la evidencia con la frase del caso y las opciones de acción, responsable y plazo.
  - Modo Ataque: 4 d 00 h 41 min, sin sello y con la alerta SWIFT visible.
  - Plan correcto en Defensa (elegido desde el `ActionPicker`): **«Fondos retenidos»** desde el viernes, sello visible en el módulo del viernes, cronómetro 3D en «2 h 30 min», `Panel_Plan` con [OK] y panel de plan «FONDOS RETENIDOS desde el viernes».
  - Viernes incorrecto: congelamiento el sábado, sin sello y con [REVISAR] en el plan.
  - `Respuesta_AR` en modo simulado: los 4 `Tarjeta_*` con `ARTargetBinder`, ancho de 0,15 m, marcador legible, prefab hijo con altura 0 y toque funcional en cada tarjeta.
- **Capturas** en modo Play (`Capturas/`): los 4 módulos en Ataque y en Defensa, con el panel de evidencia, el plan y la vista general.
- **Herramientas:** Blender 4.5.9 genera el `.blend` y los 41 FBX sin errores. El generador de marcadores produce los 4 PNG.

### Comprobado en un Android físico
- **Nada.** Esta máquina no tiene el módulo Android, Vuforia ni un teléfono conectado.

### Pendiente
1. Instalar Vuforia Engine 11.4.4 y la clave de licencia, y probar la creación de los Image Targets en tiempo de ejecución (`ARTargetBinder` usa reflexión: `VuforiaBehaviour.Instance.ObserverFactory.CreateImageTarget(Texture2D, float, string)`).
2. Calificar los 4 marcadores en Vuforia Target Manager (mínimo 3 estrellas; meta 4–5).
3. Instalar Android Build Support, compilar y probar **cada tarjeta por separado** en un teléfono físico (detección, toque, evidencia, acción y responsable, cronómetro y plan) y ajustar la escala de la maqueta si hace falta (hoy es 0,0441).
4. Abrir el proyecto con 6000.3.6f1, si el grupo no instala la 6000.3.23f1.
5. Validar con el HTML del caso los nombres de los responsables y las opciones; las horas que no son del caso están marcadas como datos de simulación.

### Ejecutar las pruebas
En Unity, abre **Window → General → Test Runner** y ejecuta las pestañas EditMode y PlayMode. Por línea de comandos:
```
Unity.exe -batchmode -projectPath BancoAndino_G7_Unity -runTests -testPlatform PlayMode -testResults resultados.xml
```
La prueba `Capturas_VistasDeControl` (categoría «Capturas») regenera la carpeta `Capturas/`.
