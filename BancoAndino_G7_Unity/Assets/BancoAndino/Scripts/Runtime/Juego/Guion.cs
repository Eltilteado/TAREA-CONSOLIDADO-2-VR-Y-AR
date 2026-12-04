using System.Collections.Generic;

namespace BancoAndino
{
    public class Objetivo
    {
        public string id;
        public string texto;
        public string nodo;        // nodo donde se cumple o se encuentra el objetivo
        public bool opcional;
    }

    public class Capitulo
    {
        public int indice;
        public string titulo;
        public string subtitulo;
        public string fechaCaso;
        public string hechoDelCaso;    // texto literal del hecho (fuente: escenario 6)
        public string nodoInicio;
        public List<Objetivo> objetivos = new List<Objetivo>();
    }

    public class OpcionDialogo
    {
        public string texto;
        public string respuesta;
        public OpcionDialogo(string t, string r) { texto = t; respuesta = r; }
    }

    public class LineaDialogo
    {
        public string hablante;
        public string texto;
        public string gesto;       // "saludar", "senalar" o null
        public List<OpcionDialogo> opciones;
        public LineaDialogo(string h, string t, string g = null, List<OpcionDialogo> o = null) { hablante = h; texto = t; gesto = g; opciones = o; }
    }

    public class TarjetaOrden
    {
        public string titulo;
        public string detalle;
        public TarjetaOrden(string t, string d) { titulo = t; detalle = d; }
    }

    public class Minijuego
    {
        public string id;
        public string titulo;
        public string instruccion;
        public List<TarjetaOrden> ordenCorrecto = new List<TarjetaOrden>();
        // Asignación de responsables (opcional): tarea -> índice del responsable correcto
        public List<string> responsables = new List<string>();
        public List<int> responsableCorrecto = new List<int>();
        public string explicacion;
    }

    /// <summary>
    /// Guion del juego. Los hechos del caso (escenario 6) se citan tal como
    /// aparecen en la fuente. Diálogos, nombres de apoyo, registros y tareas
    /// adicionales son DRAMATIZACIÓN EDUCATIVA y se rotulan así en pantalla.
    /// </summary>
    public static class Guion
    {
        public const string AvisoDramatizacion = "Dramatización educativa: diálogos y personajes de apoyo ficticios.";

        // Hablantes (ficticios salvo Hugo Benavides, personaje del material del caso)
        public const string Carmen = "Carmen · Jefa de Seguridad de la Información";
        public const string Hugo = "Hugo Benavides · Operaciones";
        public const string Operador = "Raúl · Operador de turno";
        public const string Gerente = "Andrés · Jefatura de Operaciones";
        public const string Legal = "Lucía · Legal y Cumplimiento";
        public const string Analista = "Tú · Analista";

        public static readonly List<Capitulo> Capitulos = new List<Capitulo>
        {
            new Capitulo
            {
                indice = 0, titulo = "Prólogo", subtitulo = "El encargo", fechaCaso = "Hoy · investigación",
                hechoDelCaso = "Del 5 al 9 de febrero de 2016 las señales de alerta se ignoraron. Reconstruye qué pasó y cómo debió responderse.",
                nodoInicio = "entrada",
                objetivos =
                {
                    new Objetivo { id = "ir_recepcion", texto = "Entra al banco: toca el punto «Recepción» en el suelo", nodo = "recepcion" },
                    new Objetivo { id = "hablar_carmen", texto = "Habla con Carmen, la jefa de Seguridad", nodo = "recepcion" },
                    new Objetivo { id = "revisar_expediente", texto = "Inspecciona el expediente del caso en el mostrador", nodo = "recepcion" },
                    new Objetivo { id = "ir_operaciones", texto = "Ve a la oficina de Operaciones", nodo = "ops_escritorios" },
                }
            },
            new Capitulo
            {
                indice = 1, titulo = "Capítulo 1", subtitulo = "Viernes 5 de febrero · Una señal ignorada", fechaCaso = "Viernes 5 feb 2016",
                hechoDelCaso = "Hugo Benavides encuentra la impresora apagada y supone que es una avería habitual.",
                nodoInicio = "ops_escritorios",
                objetivos =
                {
                    new Objetivo { id = "hablar_hugo", texto = "Habla con Hugo Benavides", nodo = "ops_escritorios" },
                    new Objetivo { id = "inspeccionar_impresora", texto = "Inspecciona la impresora", nodo = "ops_impresora" },
                    new Objetivo { id = "revisar_registro", texto = "Revisa el registro de eventos en el monitor", nodo = "ops_impresora" },
                    new Objetivo { id = "decidir_viernes", texto = "Decide cómo reportar la anomalía (formulario de reporte)", nodo = "ops_escritorios" },
                    new Objetivo { id = "revisar_bandeja", texto = "Opcional: revisa la bandeja de confirmaciones", nodo = "ops_impresora", opcional = true },
                }
            },
            new Capitulo
            {
                indice = 2, titulo = "Capítulo 2", subtitulo = "Sábado 6 de febrero · La alerta", fechaCaso = "Sábado 6 feb 2016",
                hechoDelCaso = "Aparece el mensaje «A file is missing or changed».",
                nodoInicio = "pasillo_sur",
                objetivos =
                {
                    new Objetivo { id = "ir_monitoreo", texto = "Entra a la sala de monitoreo de seguridad", nodo = "mon_entrada" },
                    new Objetivo { id = "inspeccionar_alerta", texto = "Inspecciona la alerta en la terminal", nodo = "mon_terminal" },
                    new Objetivo { id = "hablar_operador", texto = "Pregunta al operador de turno qué vio", nodo = "mon_terminal" },
                    new Objetivo { id = "revisar_bitacora", texto = "Revisa la carpeta de evidencias", nodo = "mon_terminal" },
                    new Objetivo { id = "ordenar_respuesta", texto = "Ordena las tarjetas de respuesta en el panel de responsables", nodo = "mon_entrada" },
                    new Objetivo { id = "decidir_sabado", texto = "Decide quién atiende la alerta (consola de incidentes)", nodo = "mon_terminal" },
                    new Objetivo { id = "inspeccionar_servidor", texto = "Opcional: revisa el rack en la sala de servidores", nodo = "servidores", opcional = true },
                }
            },
            new Capitulo
            {
                indice = 3, titulo = "Capítulo 3", subtitulo = "Lunes 8 de febrero · Una solicitud urgente", fechaCaso = "Lunes 8 feb 2016",
                hechoDelCaso = "Se solicita congelar fondos, pero en Filipinas es feriado.",
                nodoInicio = "pasillo_norte",
                objetivos =
                {
                    new Objetivo { id = "ir_crisis", texto = "Entra a la sala de crisis (Comunicaciones)", nodo = "crisis_entrada" },
                    new Objetivo { id = "hablar_gerente", texto = "Escucha a la Jefatura de Operaciones", nodo = "crisis_entrada" },
                    new Objetivo { id = "revisar_solicitud", texto = "Revisa la solicitud de congelamiento", nodo = "crisis_mesa" },
                    new Objetivo { id = "revisar_calendario", texto = "Mira el calendario de la pared", nodo = "crisis_mesa" },
                    new Objetivo { id = "atender_telefono", texto = "Atiende el teléfono que suena", nodo = "crisis_mesa" },
                    new Objetivo { id = "asignar_responsables", texto = "Asigna tareas y orden en el panel de coordinación", nodo = "crisis_entrada" },
                    new Objetivo { id = "decidir_lunes", texto = "Elige el canal de escalamiento (panel de coordinación)", nodo = "crisis_mesa" },
                    new Objetivo { id = "hablar_legal", texto = "Opcional: consulta a Legal y Cumplimiento", nodo = "crisis_mesa", opcional = true },
                }
            },
            new Capitulo
            {
                indice = 4, titulo = "Capítulo 4", subtitulo = "Martes 9 de febrero · El desenlace", fechaCaso = "Martes 9 feb 2016",
                hechoDelCaso = "La orden se lee el martes a las 9:11 a. m.",
                nodoInicio = "mon_entrada",
                objetivos =
                {
                    new Objetivo { id = "revisar_reloj", texto = "Revisa el reloj de recepción de órdenes", nodo = "mon_terminal" },
                    new Objetivo { id = "revisar_orden", texto = "Inspecciona la orden de congelamiento", nodo = "mon_terminal" },
                    new Objetivo { id = "decidir_martes", texto = "Define el seguimiento de la orden (consola)", nodo = "mon_terminal" },
                    new Objetivo { id = "construir_plan", texto = "Construye el plan final en el muro de cronología", nodo = "mon_entrada" },
                }
            },
        };

        public static Capitulo Capitulo(int i) => i >= 0 && i < Capitulos.Count ? Capitulos[i] : null;

        // ------------------------------------------------------------------
        public static readonly Dictionary<string, List<LineaDialogo>> Dialogos = new Dictionary<string, List<LineaDialogo>>
        {
            ["carmen_intro"] = new List<LineaDialogo>
            {
                new LineaDialogo(Carmen, "Gracias por venir. Necesito que reconstruyas lo que pasó entre el viernes 5 y el martes 9 de febrero de 2016.", "saludar"),
                new LineaDialogo(Carmen, "Hubo señales claras y nadie las conectó. Cuando por fin se pidió congelar los fondos, ya era tarde."),
                new LineaDialogo(Carmen, "Vas a recorrer cada día. Busca evidencias, habla con el equipo y decide cómo debió responderse.", null,
                    new List<OpcionDialogo>
                    {
                        new OpcionDialogo("¿Qué es lo más importante?", "El tiempo. Cada hora sin escalar la alerta es una hora a favor de los atacantes."),
                        new OpcionDialogo("¿Y si me equivoco?", "Puedes reconsiderar o repetir un capítulo. Aquí aprendemos del error, no lo castigamos."),
                    }),
                new LineaDialogo(Carmen, "El expediente está en el mostrador. Después ve a Operaciones: ahí empezó todo, el viernes.", "senalar"),
            },
            ["carmen_recordatorio"] = new List<LineaDialogo>
            {
                new LineaDialogo(Carmen, "Recuerda: busca evidencias, conecta las señales y decide quién actúa y cuándo."),
            },
            ["hugo_viernes"] = new List<LineaDialogo>
            {
                new LineaDialogo(Hugo, "¿Tú eres de Seguridad? La impresora amaneció apagada otra vez.", "saludar"),
                new LineaDialogo(Hugo, "Seguro es la avería de siempre. Ya llamaré a soporte el lunes.", null,
                    new List<OpcionDialogo>
                    {
                        new OpcionDialogo("¿Qué imprime normalmente?", "Las confirmaciones de las transferencias. Las reviso cuando salen... cuando salen."),
                        new OpcionDialogo("¿Alguien comparó con el sistema?", "No. Si la impresora no imprime, no hay nada que comparar, ¿no?"),
                    }),
                new LineaDialogo(Hugo, "Revisa tú mismo la impresora si quieres. El formulario de reporte está en mi escritorio.", "senalar"),
            },
            ["hugo_despues"] = new List<LineaDialogo>
            {
                new LineaDialogo(Hugo, "Si hay que escalar, dime a quién. Nunca me dijeron quién era el responsable."),
            },
            ["operador_sabado"] = new List<LineaDialogo>
            {
                new LineaDialogo(Operador, "Hoy es sábado y estoy solo en el turno. Esta mañana apareció ese mensaje en la estación.", "senalar"),
                new LineaDialogo(Operador, "«A file is missing or changed». Pensé que era un error del programa...", null,
                    new List<OpcionDialogo>
                    {
                        new OpcionDialogo("¿A quién avisaste?", "A nadie todavía. No sé a quién se llama un sábado."),
                        new OpcionDialogo("¿Tocaste algo en la estación?", "No, menos mal. Iba a reiniciarla para que se fuera el aviso."),
                    }),
                new LineaDialogo(Operador, "En el panel de la pared están las tarjetas del protocolo. Nunca las hemos usado."),
            },
            ["gerente_lunes"] = new List<LineaDialogo>
            {
                new LineaDialogo(Gerente, "Ya lo confirmamos: hay transferencias que no autorizamos. Hay que congelar esos fondos hoy.", "saludar"),
                new LineaDialogo(Gerente, "El problema: en Filipinas hoy es feriado. Si enviamos la solicitud por el canal de siempre, nadie la va a leer.", null,
                    new List<OpcionDialogo>
                    {
                        new OpcionDialogo("¿Tenemos un canal alterno?", "Debería estar en el plan... si tuviéramos uno con contactos y responsables."),
                        new OpcionDialogo("¿Por qué no se pidió el viernes?", "Porque el viernes nadie pensó que la impresora fuera un incidente."),
                    }),
                new LineaDialogo(Gerente, "Revisa la solicitud, el calendario y el teléfono. Luego organiza el panel de coordinación."),
            },
            ["legal_lunes"] = new List<LineaDialogo>
            {
                new LineaDialogo(Legal, "La solicitud tiene que llegar por SWIFT y confirmarse por teléfono, con acuse de recibo.", "saludar"),
                new LineaDialogo(Legal, "Y hay que anticipar los feriados del país receptor. Un plan que no los considera llega tarde."),
            },
        };


        // ------------------------------------------------------------------
        public static readonly Dictionary<string, Minijuego> Minijuegos = new Dictionary<string, Minijuego>
        {
            ["orden_respuesta"] = new Minijuego
            {
                id = "orden_respuesta",
                titulo = "Panel de responsables · orden de respuesta",
                instruccion = "Toca las tarjetas en el orden en que deben ejecutarse.",
                ordenCorrecto =
                {
                    new TarjetaOrden("Detectar", "Reconocer que el mensaje es anómalo y no un fallo menor."),
                    new TarjetaOrden("Registrar", "Anotar hora, equipo y evidencia sin modificar la estación."),
                    new TarjetaOrden("Escalar", "Avisar de inmediato al responsable designado (CSIRT)."),
                    new TarjetaOrden("Coordinar", "Activar el plan con Operaciones y Legal para contener el daño."),
                },
                explicacion = "Sin detectar no hay incidente; sin registro se pierde evidencia; sin escalar nadie actúa; sin coordinar no se congela a tiempo.",
            },
            ["asignacion"] = new Minijuego
            {
                id = "asignacion",
                titulo = "Panel de coordinación · tareas y responsables",
                instruccion = "1) Asigna un responsable a cada tarea.  2) Después, ordénalas según el plan.",
                ordenCorrecto =
                {
                    new TarjetaOrden("Aislar la estación y preservar evidencia", "Contener sin borrar rastros."),
                    new TarjetaOrden("Activar el comité de crisis", "Informar y coordinar a las áreas involucradas."),
                    new TarjetaOrden("Enviar la solicitud de congelamiento por SWIFT y confirmar por teléfono", "Canal formal más confirmación directa."),
                    new TarjetaOrden("Prever el feriado y exigir acuse de recibo", "Seguimiento hasta confirmar la lectura."),
                },
                responsables = { "CSIRT / Seguridad de la Información", "Gerencia y Jefatura de Operaciones", "Jefatura de Operaciones", "Legal y Cumplimiento" },
                responsableCorrecto = { 0, 1, 2, 3 },
                explicacion = "Plan educativo: primero contener, luego coordinar, después solicitar por el canal formal con confirmación, y finalmente asegurar el acuse considerando el feriado.",
            },
        };
    }
}
