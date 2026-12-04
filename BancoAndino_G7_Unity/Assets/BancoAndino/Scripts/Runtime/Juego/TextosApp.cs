namespace BancoAndino
{
    /// <summary>Textos fijos de la aplicación: instrucciones y créditos (los créditos de recursos libres van dentro de la app).</summary>
    public static class TextosApp
    {
        public const string Titulo = "BANCO ANDINO · CONTRARRELOJ";
        public const string Subtitulo = "Escenario 6 · Respuesta a incidentes · Grupo 7 · NRC 30188";

        public const string Instrucciones =
            "<b>Tu papel</b>\nEres analista de seguridad. Reconstruye lo que ocurrió del viernes 5 al martes 9 de febrero de 2016 y decide cómo debió responderse.\n\n" +
            "<b>Narrador y guía</b>\nUn locutor te orienta en cada paso y muestra subtítulos. Si te pierdes, pulsa «► Repetir instrucción». La cinemática inicial se puede omitir.\n\n" +
            "<b>Mirar</b>\nPC: mantén pulsado el clic izquierdo y arrastra.  Móvil: arrastra un dedo.\n\n" +
            "<b>Moverte</b>\nToca o haz clic en los círculos del suelo. El que va hacia tu objetivo brilla en ámbar. «◄ Volver» regresa al punto anterior.\n\n" +
            "<b>Investigar</b>\nToca los objetos y personas con un rombo flotante. En la vista de inspección arrastra para girar, usa la rueda o la pinza para acercar y Esc o «Cerrar» para salir.\n\n" +
            "<b>Decidir</b>\nEn cada día eliges acción, responsable y plazo. Las decisiones cambian el cronómetro del caso y el desenlace. Puedes reconsiderar o repetir capítulos.\n\n" +
            "<b>Modo ataque y modo defensa</b>\nAl cerrar el expediente ves el ataque fase por fase (Kill Chain) y señalas qué control lo habría cortado. Después juegas en defensa, con tus decisiones. Puedes repetir el modo ataque desde la pausa o los resultados.\n\n" +
            "<b>Cronómetro</b>\nMide el tiempo perdido dentro del caso (tiempo narrativo), no el que tardas en jugar. Leer y explorar no penaliza.\n\n" +
            "<b>Tarjetas AR</b>\nDentro de la historia: toca la tableta del mostrador de recepción (o usa la pausa). Imprime las cuatro tarjetas (viernes, sábado, lunes y martes) y enfócalas con la cámara. Las evidencias y decisiones se comparten con el banco 3D; «◄ Volver» te regresa al mismo punto.";

        public const string Creditos =
            "<b>Banco Andino · Contrarreloj</b>\nGrupo 7 · NRC 30188 · Escenario 6 «Respuesta a incidentes».\nSimulación educativa, solo defensa. Banco Andino y los personajes de apoyo son ficticios; los diálogos son dramatización educativa. No accede a redes, sistemas bancarios ni datos reales.\n\n" +
            "<b>Hechos del caso</b>\nViernes 5: impresora apagada tomada como avería. Sábado 6: «A file is missing or changed». Lunes 8: solicitud de congelamiento con feriado en Filipinas. Martes 9: la orden se lee a las 9:11 a. m. Otras horas se rotulan como datos de simulación.\n\n" +
            "<b>Marcos de ciberseguridad</b>\nCyber Kill Chain (Lockheed Martin) y NIST Cybersecurity Framework 2.0. Las fases 1 a 4 y 6 del modo ataque son una reconstrucción educativa.\n\n" +
            "<b>Modelos 3D (CC0 1.0, dominio público)</b>\n" +
            "• Kenney · Furniture Kit (escritorio, mesa, silla, monitor, teclado, ratón, archivadores, papelera, planta, carpetas, caja, lámpara) · kenney.nl/assets/furniture-kit\n" +
            "• CreativeTrio · Printer (vía Poly Pizza) · poly.pizza/m/77K2TCL5Lz\n" +
            "• Quaternius · Business Man · poly.pizza/m/JFrLIKqvCH\n" +
            "• Quaternius · Man in Suit · poly.pizza/m/mQnGoME1ez\n" +
            "• Quaternius · Woman · poly.pizza/m/AQsd9ngvKU\n" +
            "• Quaternius · Animated Woman · poly.pizza/m/9kF7eTDbhO\n" +
            "Modificaciones: escala, pivote, materiales con la paleta del proyecto y animaciones Legacy.\n\n" +
            "<b>Modelos y texturas Poly Haven (CC0 1.0)</b>\n" +
            "• Plantas en maceta (potted_plant_02, potted_plant_04), extintor (korean_fire_extinguisher_01) y cuadros (hanging_picture_frame_01/02) · polyhaven.com\n" +
            "• Texturas PBR: marble_01, floor_tiles_06, laminate_floor_02, rubber_tiles, plastered_wall_04 · polyhaven.com\n\n" +
            "<b>Modelos propios del Grupo 7</b>\nTeléfono, documentos, calendario, consola, reloj, sellos, paredes, racks y señalización (Blender y primitivas de Unity), CC0.\n\n" +
            "<b>Sonido y música</b>\nEfectos y música instrumental de suspenso tecnológico sintetizados por código dentro de la app (AudioManager); sin archivos de terceros.\n\n" +
            "<b>Narración</b>\nVoz neural en español latinoamericano (Microsoft es-MX-JorgeNeural, generada con edge-tts) para uso educativo. Los audios van incluidos en la app y funcionan sin conexión.\n\n" +
            "<b>Herramientas</b>\nUnity 6.3 LTS (6000.3.23f1), glTFast (Unity), Input System, Blender 4.5 LTS. Vuforia Engine (licencia Basic) para el modo AR.";
    }
}
