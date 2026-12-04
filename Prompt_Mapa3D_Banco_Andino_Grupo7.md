# Prompt para crear el mapa 3D del Banco Andino

Copia el texto a partir de «Actúa» en Claude. Para ejecutar la búsqueda, descarga e integración, usa un entorno de Claude con acceso web y a los archivos del proyecto. Si puedes, adjunta el HTML del Caso Banco Andino para que el agente consulte el escenario 6.

---

Actúa como un equipo experto en diseño de niveles, Blender, modelado 3D low-poly, Unity, C#, Vuforia, Android y respuesta a incidentes de ciberseguridad. Crea el mapa 3D **editable en Unity 6.3 LTS (6000.3.6f1) para Windows** para el **Grupo 7, NRC 30188**, del **escenario 6 «Respuesta a incidentes»** del Caso Banco Andino. El entregable es un entorno jugable en miniatura que aparece sobre tarjetas físicas al enfocarlas con la cámara del celular.

## Concepto y distribución del mapa

Construye una maqueta modular del área de operaciones del banco. Usa una base rectangular con piso, dos paredes bajas al fondo, frente abierto y sin techo para que se vean los objetos desde arriba y en ángulos oblicuos. En vista superior, ubica la impresora y el escritorio de operaciones a la izquierda, el terminal SWIFT al centro y el puesto de coordinación a la derecha. Usa letreros cortos en español y elementos reconocibles de una oficina bancaria de 2016. Utiliza gris y azul para el entorno, ámbar para alertas y verde para acciones ejecutadas, siempre acompañado de texto o iconos.

Reutiliza mobiliario, piso y materiales en cuatro variantes de la misma maqueta. Cada tarjeta muestra el módulo de su día con el objeto que el jugador debe inspeccionar en primer plano. Un toque sobre el objeto abre la evidencia y las opciones de acción y responsable. Los modos Ataque y Defensa usan la misma geometría con cambios de estado visibles.

| Tarjeta | Módulo y objeto interactivo | Evidencia en modo Ataque |
|---|---|---|
| Viernes 5 de febrero | Puesto de Hugo Benavides. Impresora apagada junto al escritorio, indicador sin luz y bandeja vacía. | Hugo ve la impresora apagada y lo interpreta como una avería común. |
| Sábado 6 de febrero | Estación SWIFT. Monitor con icono de alerta y consola de mensajes. | El monitor muestra «A file is missing or changed». |
| Lunes 8 de febrero | Mesa de coordinación. Teléfono, documento de solicitud y calendario. | El banco solicita congelar los fondos. El calendario indica feriado en Filipinas. |
| Martes 9 de febrero | Puesto de seguimiento. Pantalla de recepción y sello de hora. | La orden se lee a las 9:11 a. m. y el congelamiento llega tarde. |

Para el modo Defensa, muestra cómo cambia la secuencia al conciliar los mensajes SWIFT, escalar de inmediato y asignar responsables y plazos. Si el plan es correcto, representa el congelamiento el viernes con un sello visible de «Fondos retenidos». Reserva un anclaje para el cronómetro 3D y un área para un panel que liste acciones y responsables. Usa solo los horarios que aparecen en el caso. Para probar intervalos con otras horas, identifícalas como datos de simulación.

## Búsqueda e integración de modelos 3D

- Busca en la web modelos descargables para la impresora, los monitores, el teléfono, los escritorios, las sillas y los archivadores. Usa Kenney como punto de partida para el mobiliario y amplía la búsqueda a otros catálogos para los objetos específicos. Elige recursos con una estética coherente de oficina bancaria de 2016 y geometría ligera para Android.
- Abre la página original de cada modelo y comprueba que su licencia permita modificarlo y utilizarlo en el juego. Si vas a entregar el proyecto Unity editable con el archivo fuente del modelo incluido, comprueba también que esa redistribución esté permitida. Prioriza CC0. Si la licencia exige atribución, inclúyela en `CREDITOS_MODELOS.md`. Registra el nombre, el autor, el enlace, la licencia y las modificaciones de cada recurso. Si la licencia no está clara, elige otro modelo.
- Descarga e integra los archivos en el proyecto si tienes acceso. Prefiere FBX para Unity. Si encuentras GLB o glTF, impórtalo en Blender y expórtalo como FBX con sus texturas. Ajusta escala, materiales y pivotes. Mantén separados los objetos interactivos y los estados de cada día.
- Si falta un modelo adecuado, créalo con primitivas en Blender. Si tu entorno permite buscar pero no descargar o importar, entrega los enlaces directos disponibles, las instrucciones de integración y un sustituto funcional para cada pieza pendiente. Indica cuáles quedaron realmente integrados.

## Compatibilidad con Unity 6.3 LTS (6000.3.6f1)

- Prepara y verifica el proyecto en **Unity 6.3 LTS (6000.3.6f1), Windows**, la versión que ya tiene instalada el grupo. Incluye `Assets/` con los archivos `.meta`, `Packages/manifest.json`, `Packages/packages-lock.json` y `ProjectSettings/`. Comprueba que `ProjectSettings/ProjectVersion.txt` refleje la versión del editor usado. Fija las versiones de los paquetes y especifica la versión de Vuforia que probaste. Si no tienes acceso a ese editor, identifica las pruebas pendientes.
- Incluye `Mapa_BancoAndino_Preview.unity` con una cámara, iluminación y botones para recorrer los cuatro días. Debe poder abrirse desde Unity Hub y mostrar el mapa al pulsar **Play** en Windows, sin webcam, tarjetas físicas, clave de Vuforia ni módulos de Android. Aísla la integración de Vuforia para que la previsualización compile aunque el SDK todavía no esté instalado.
- Deja el perfil Windows listo para la primera apertura. En el README, explica cómo abrir la escena de vista previa y, por separado, cómo agregar a esta misma versión del editor los módulos **Android Build Support**, **Android SDK & NDK Tools** y **OpenJDK** desde Unity Hub para compilar el modo AR.
- Verifica en una copia limpia que Unity importe el proyecto sin errores de compilación y que se vean los cuatro módulos con sus materiales y texturas. Si entregas scripts generadores en lugar del proyecto, incluye instrucciones para ejecutarlos en 6000.3.6f1 y señala qué resultado verificaste.

## Integración en Unity y Android

- Crea la escena `Respuesta_AR.unity` con cuatro Image Targets de Vuforia. Usa los nombres `Tarjeta_Viernes`, `Tarjeta_Sabado`, `Tarjeta_Lunes` y `Tarjeta_Martes`. Como punto de partida, configura tarjetas de 15 cm de ancho e imprime a esa medida. Coloca cada prefab como hijo de su Image Target, con pivote al centro de la base y altura cero en el plano de la tarjeta. Ajusta la escala para que la maqueta se lea bien en cámara.
- Entrega cuatro imágenes de marcador distintas y de alto contraste, con detalles asimétricos repartidos por toda la tarjeta. Exporta PNG opaco y deja el ancho de impresión en el README. Comprueba en Vuforia Target Manager un mínimo de tres estrellas por imagen y apunta a cuatro o cinco. Si falta acceso a Target Manager, deja esa verificación como pendiente.
- Deja separados el mobiliario, los elementos que cambian de estado y los objetos táctiles. Añade colliders simples a impresora, monitor, teléfono y orden de congelamiento. Crea los anclajes `Cronometro_3D` y `Panel_Plan`. Usa `DayTarget` para mostrar el módulo del día, `ActionPicker` para seleccionar la acción y el responsable, `IncidentTimer` para calcular el tiempo perdido y `PlanBuilder` para presentar el plan final.
- Usa mallas low-poly, materiales compartidos, una iluminación sencilla y texturas pequeñas. Mantén los textos de evidencia en la interfaz para que se lean en el celular.
- Prueba el reconocimiento de tarjetas por separado en Android.

## Entrega y comprobaciones

1. Archivo fuente `.blend` editable y modelos `.fbx` importables con materiales y texturas. Entrega los cuatro prefabs y la escena Unity si el entorno permite generarlos. Si solo puedes escribir código, entrega un script ejecutable de Blender y otro de Unity Editor para construir los archivos, junto con los pasos para ejecutarlos.
2. Cuatro PNG de marcador y un README con dependencias, tamaño de impresión, instrucciones de importación y el archivo `CREDITOS_MODELOS.md`.
3. Prueba las cuatro tarjetas de forma individual. Cada una debe mostrar su día, permitir inspeccionar la evidencia y ofrecer la acción y el responsable. Comprueba que el cronómetro y el plan reflejen las decisiones y que el plan correcto cambie el resultado a «Fondos retenidos» desde el viernes. Distingue en el README qué comprobaste en el Editor, qué comprobaste en un Android físico y qué queda pendiente.

## Referencias

- [Caso Banco Andino, escenario 6](https://chatgpt.com/library?file_id=libfile_cbfca9e6dbf081918c5df690d3bd2f61&account_id=personal)
- [Vuforia · buenas prácticas para diseñar Image Targets](https://developer.vuforia.com/library/vuforia-engine/images-and-objects/image-targets/best-practices/best-practices-designing-and-developing-image-based-targets/)
- [Unity · optimización gráfica para juegos móviles](https://unity.com/blog/games/optimize-your-mobile-game-performance-expert-tips-on-graphics-and-assets)
- [Kenney · Furniture Kit, licencia CC0](https://kenney.nl/assets/furniture-kit)
- [Unity · versión 6000.3.6f1](https://unity.com/releases/editor/whats-new/6000.3.6f1)
- [Unity 6.3 · módulos de Android](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/android/getting-started/sdksetup/install-dependencies)
- [Vuforia · versiones compatibles](https://developer.vuforia.com/library/vuforia-engine/platform-support/supported-versions/)
