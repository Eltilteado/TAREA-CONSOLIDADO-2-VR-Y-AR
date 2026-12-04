# Créditos de modelos 3D — Banco Andino · Grupo 7 (NRC 30188)

Revisé cada recurso en su página original el 10 de noviembre de 2026. Solo usé modelos con licencia **CC0 1.0 (dominio público)**. Esta licencia permite modificarlos, usarlos en el juego y redistribuirlos dentro del proyecto Unity editable y del `.blend`, sin exigir atribución. Aun así, damos el crédito a los autores.

| Pieza en el proyecto | Recurso original | Autor | Enlace | Licencia | Modificaciones |
|---|---|---|---|---|---|
| `Escritorio` | desk (Furniture Kit 2.0) | Kenney | <https://kenney.nl/assets/furniture-kit> | CC0 1.0 | Pivote al centro de la base, recoloreado con la paleta compartida (UV a textura de 64×64), exportado a FBX |
| `Mesa_Coordinacion` | table | Kenney | ídem | CC0 1.0 | ídem |
| `Silla` | chairDesk | Kenney | ídem | CC0 1.0 | ídem |
| `Monitor_Generico` | computerScreen | Kenney | ídem | CC0 1.0 | ídem |
| `Teclado` | computerKeyboard | Kenney | ídem | CC0 1.0 | ídem |
| `Mouse` | computerMouse | Kenney | ídem | CC0 1.0 | ídem |
| `Archivador_Alto` | bookcaseClosedDoors | Kenney | ídem | CC0 1.0 | ídem; se usa como archivador |
| `Archivador_Bajo` | sideTableDrawers | Kenney | ídem | CC0 1.0 | ídem; sirve como mueble de la impresora |
| `Papelera` | trashcan | Kenney | ídem | CC0 1.0 | ídem |
| `Planta` | pottedPlant | Kenney | ídem | CC0 1.0 | ídem |
| `Carpetas` | books | Kenney | ídem | CC0 1.0 | ídem |
| `Caja_Archivo` | cardboardBoxClosed | Kenney | ídem | CC0 1.0 | ídem |
| `Lampara` | lampSquareTable | Kenney | ídem | CC0 1.0 | ídem |
| `Impresora` e `Impresora_Papel` | Printer | CreativeTrio (vía Poly Pizza) | <https://poly.pizza/m/77K2TCL5Lz> | CC0 1.0 | Colores tomados de su textura y llevados a la paleta. El papel de la bandeja de salida se separó como objeto de estado (bandeja vacía en Ataque). Pivote centrado, exportado a FBX |

La licencia de Kenney está en `Blender/Fuentes/Kenney_FurnitureKit/License.txt`. Los archivos originales (`.glb`) están en `Blender/Fuentes/`.

## Piezas creadas por el Grupo 7 con primitivas en Blender

No encontré recursos CC0 adecuados para estos objetos de una oficina bancaria de 2016, así que los modelé en `Blender/scripts/build_maqueta.py`. Se distribuyen con el proyecto bajo CC0.

`Teléfono` de escritorio y `Telefono_Luz`, `Documento_Solicitud`, `Orden_Congelamiento` y `Orden_Sello`, `Calendario` y `Calendario_Hoja`, `Monitor_Plano` y `Monitor_Pantalla`, `Icono_Alerta`, `Icono_OK`, `Consola_SWIFT` y `Consola_LED`, `Reloj_Sello` y `Reloj_Pantalla`, `Sello_Goma` y `Sello_Marca` («Fondos retenidos»), `Reportes_Impresos`, `Impresora_Indicador`, `Base_Piso`, `Pared_Fondo`, `Pared_Lateral`, `Letrero`, `Panel_Plan_Tablero`, `Base_Cronometro` y `Anillo_Foco`.

## Candidatos descartados

| Recurso | Autor | Licencia | Motivo |
|---|---|---|---|
| Office Phone (<https://poly.pizza/m/YxfMuchpUF>) | dook | CC-BY 3.0 | 5.216 triángulos, demasiado pesado para Android. Preferimos CC0 |
| Phone (<https://poly.pizza/m/k2kgBepoMU>) | Quaternius | CC0 1.0 | Es un smartphone, no un teléfono de escritorio de 2016 |
| Office Printer / Copier (<https://poly.pizza/m/bgNnmejxBa->) | Bruno Oliveira | CC-BY 3.0 | Elegimos una alternativa CC0 más ligera (182 triángulos) |

## Herramientas

- Blender 4.5.9 LTS (GPL; el contenido creado pertenece a sus autores).
- Unity 6.3 LTS y la fuente integrada LegacyRuntime (Arial) de Unity, para los textos.

## Personajes y recursos añadidos para «Banco Andino · Contrarreloj» (23–24 nov 2026)

Revisados en su página original (Poly Pizza) el 23 de noviembre de 2026. Todos con licencia **CC0 1.0 / Public Domain**. Importados como `.glb` con el paquete oficial de Unity **glTFast 6.21.0**, animaciones *Legacy*.

| Uso en el juego | Recurso original | Autor | Enlace | Licencia | Modificaciones |
|---|---|---|---|---|---|
| Hugo Benavides (Operaciones) | Business Man | Quaternius | <https://poly.pizza/m/JFrLIKqvCH> | CC0 1.0 | Escala a 1,74 m, animaciones Idle / Wave / Interact por código (`NPCController`) |
| Raúl (operador, cap. 2) y Andrés (Jefatura de Operaciones, cap. 3) | Man in Suit | Quaternius | <https://poly.pizza/m/mQnGoME1ez> | CC0 1.0 | Escala a 1,74 m; los dos personajes nunca aparecen a la vez |
| Carmen (jefa de Seguridad) | Woman | Quaternius | <https://poly.pizza/m/AQsd9ngvKU> | CC0 1.0 | Escala a 1,74 m |
| Lucía (Legal) y empleada de Operaciones | Animated Woman | Quaternius | <https://poly.pizza/m/9kF7eTDbhO> | CC0 1.0 | Escala a 1,74 m |

Los archivos están en `BancoAndino_G7_Unity/Assets/BancoAndino/Modelos/Personajes/`. El mobiliario Kenney y la impresora se reutilizan a escala real (×1,977) en la exploración 3D.

**Creado por el Grupo 7 (CC0):** paredes, suelos, techos, puertas, racks de servidores, pantallas, pizarras, calendario, muro de cronología y texturas procedurales (`Modelos/Texturas/Generadas/`, generadas por `BancoExploracionBuilder.cs`).

**Sonido y música:** sintetizados por código en `AudioManager.cs` (ambiente de oficina, ventilación de servidores, música instrumental, timbre de teléfono, notificaciones). No se usan archivos de audio de terceros.

**Descartados:** «Cube Woman Character» (Quaternius, CC0), por su estilo de bloques, que no encaja con el resto; «mixed rack» (Silverstone78), por su licencia CC-BY 3.0: se prefirió modelar racks propios.

Los créditos también aparecen dentro de la aplicación (menú principal → Créditos y pausa → Créditos).

## Correcciones del profesor (25 nov 2026): modelos, texturas, voz y música

Revisados en la API pública de Poly Haven (<https://polyhaven.com/license>) el 25 de noviembre de 2026. Todos **CC0 1.0**. Modelos importados como glTF 1k con glTFast; texturas 1k reducidas a 512 px en Android.

| Uso en el juego | Recurso | Autor / sitio | Licencia | Modificaciones |
|---|---|---|---|---|
| Plantas grandes de la recepción (2) | `potted_plant_02` | Poly Haven | CC0 1.0 | Escala a 1,35 m; solo 2 copias por su peso (≈70 000 triángulos) |
| Suculenta del mostrador | `potted_plant_04` | Poly Haven | CC0 1.0 | Escala a 0,22 m, sin sombra |
| Extintores (recepción, Operaciones, pasillo) | `korean_fire_extinguisher_01` | Poly Haven | CC0 1.0 | Escala a 0,55 m, sin sombra |
| Cuadros (recepción, Operaciones, sala de crisis) | `hanging_picture_frame_01`, `hanging_picture_frame_02` | Poly Haven | CC0 1.0 | Escala a 0,7–0,8 m |
| Suelos y paredes PBR | `marble_01`, `floor_tiles_06`, `laminate_floor_02`, `rubber_tiles`, `plastered_wall_04` | Poly Haven | CC0 1.0 | Color + normal (OpenGL); la rugosidad se convirtió a mapa de suavidad de Unity (`*_ms.png`) |

Archivos: `Assets/BancoAndino/Modelos/PolyHaven/` y `Assets/BancoAndino/Modelos/Texturas/PBR/`. El frente de los racks (`T_Rack`) es una textura procedural nueva del Grupo 7.

**Narración:** voz neural **es-MX-JorgeNeural** de Microsoft, generada con `edge-tts` (`Herramientas/generar_narracion.py`) para uso educativo. 39 líneas en `Assets/BancoAndino/Resources/Narracion/`, normalizadas a −16 LUFS con FFmpeg; funcionan sin conexión.

**Música:** nueva pista instrumental de suspenso tecnológico (la menor, 96 BPM, 32 s en bucle) sintetizada por código en `AudioManager.Musica()`. Sin archivos de terceros.

**Descartado:** reemplazar el mobiliario Kenney por modelos fotorrealistas de Poly Haven: no hay escritorios, sillas de oficina, monitores ni impresoras modernas en CC0 con ese estilo, y mezclar estilos rompería la coherencia visual.
