using System.Collections.Generic;

namespace BancoAndino
{
    /// <summary>Una fase de la Cyber Kill Chain, con el control que la corta y su función del NIST CSF 2.0.</summary>
    public class FaseAtaque
    {
        public string nombre;
        public string queHace;          // lo que hace el atacante (nivel conceptual, sin detalle operativo)
        public string[] controles;      // opciones: qué control habría cortado esta fase
        public int correcto;
        public string porQue;
        public string nist;
    }

    /// <summary>Relación de cada día del caso con la Kill Chain, el NIST CSF 2.0 y el control de defensa.</summary>
    public class MarcoDia
    {
        public string killChain;
        public string nist;
        public string control;
    }

    /// <summary>
    /// Contenido del modo ataque. Las siete fases son las de la Cyber Kill Chain
    /// (Lockheed Martin); las funciones y categorías, las del NIST CSF 2.0.
    /// Las fases 1 a 4 y 6 son una reconstrucción educativa: los hechos del caso
    /// (impresora, mensaje, feriado y lectura de la orden) aparecen en las fases 5 y 7.
    /// </summary>
    public static class CadenaAtaque
    {
        public static readonly List<FaseAtaque> Fases = new List<FaseAtaque>
        {
            new FaseAtaque
            {
                nombre = "Reconocimiento",
                queHace = "Los atacantes estudian el banco: quién trabaja en Operaciones, qué sistema de pagos usa y qué días hay feriado.",
                controles = new[] { "Cambiar la impresora de Operaciones", "Publicar menos datos internos y capacitar al personal", "Esperar a que haya una alerta" },
                correcto = 1,
                porQue = "Cuanta menos información expuesta y más personal entrenado, más difícil es preparar un engaño creíble.",
                nist = "Proteger (PR.AT, concientización y capacitación)",
            },
            new FaseAtaque
            {
                nombre = "Preparación",
                queHace = "Fuera del banco, preparan un programa malicioso pensado para su estación SWIFT.",
                controles = new[] { "Recibir inteligencia de amenazas y corregir vulnerabilidades", "Apagar las computadoras el viernes", "Pedir un técnico de impresoras" },
                correcto = 0,
                porQue = "Esta fase ocurre fuera del banco y no se puede bloquear, pero sí anticipar: conocer la amenaza permite corregir lo que aprovecharía.",
                nist = "Identificar (ID.RA, evaluación de riesgos)",
            },
            new FaseAtaque
            {
                nombre = "Entrega",
                queHace = "El programa llega a un empleado dentro de un correo que parece legítimo.",
                controles = new[] { "Responder el correo para preguntar", "Reenviarlo a los compañeros", "Filtrar el correo y reportar los mensajes sospechosos" },
                correcto = 2,
                porQue = "El filtro detiene muchos envíos, y un reporte rápido permite retirar el mensaje a los demás.",
                nist = "Proteger (PR.AT) y Detectar (DE.CM)",
            },
            new FaseAtaque
            {
                nombre = "Explotación",
                queHace = "El empleado abre el archivo y el programa se ejecuta en su equipo.",
                controles = new[] { "Reiniciar el equipo", "Equipos actualizados que solo ejecutan programas autorizados", "Cambiar el fondo de pantalla de aviso" },
                correcto = 1,
                porQue = "Un equipo al día, que no ejecuta programas desconocidos, corta el ataque aunque alguien abra el archivo.",
                nist = "Proteger (PR.PS, seguridad de las plataformas)",
            },
            new FaseAtaque
            {
                nombre = "Instalación",
                queHace = "El programa se queda en la estación SWIFT y modifica sus archivos. El sábado aparece el aviso «A file is missing or changed».",
                controles = new[] { "Control de integridad de archivos y atender su alerta", "Reinstalar el programa sin avisar", "Ignorar el mensaje hasta el lunes" },
                correcto = 0,
                porQue = "El aviso era la prueba de que alguien cambió los archivos. Atenderlo a tiempo habría descubierto la intrusión.",
                nist = "Detectar (DE.CM, monitoreo continuo)",
            },
            new FaseAtaque
            {
                nombre = "Comando y control",
                queHace = "Los atacantes manejan la estación a distancia, a través de la red del banco.",
                controles = new[] { "Compartir una sola contraseña", "Comprar más monitores", "Aislar la red SWIFT y vigilar las conexiones de salida" },
                correcto = 2,
                porQue = "Si la estación SWIFT está separada y solo habla con destinos autorizados, el atacante pierde el control remoto.",
                nist = "Proteger (PR.IR) y Detectar (DE.CM)",
            },
            new FaseAtaque
            {
                nombre = "Acciones sobre el objetivo",
                queHace = "Envían órdenes de pago falsas. La impresora que debía imprimir las confirmaciones amanece apagada el viernes y nadie las ve.",
                controles = new[] { "Reiniciar la impresora", "Conciliar los mensajes SWIFT y escalar de inmediato", "Esperar al martes para confirmar" },
                correcto = 1,
                porQue = "Comparar las órdenes con un registro independiente las descubre el mismo viernes, cuando aún se pueden congelar los fondos.",
                nist = "Detectar (DE.AE) y Responder (RS.MA)",
            },
        };

        /// <summary>Índices 0..3 = viernes, sábado, lunes y martes.</summary>
        public static readonly MarcoDia[] Dias =
        {
            new MarcoDia { killChain = "Fase 7, acciones sobre el objetivo: ocultan las órdenes falsas", nist = "Detectar (DE.AE) y Responder (RS.MA)", control = "Conciliación de mensajes SWIFT y escalamiento inmediato" },
            new MarcoDia { killChain = "Fase 5, instalación: archivos modificados en la estación SWIFT", nist = "Responder (RS.AN, análisis; RS.MI, mitigación)", control = "Aislar la estación y preservar la evidencia" },
            new MarcoDia { killChain = "Fase 7, acciones sobre el objetivo: el dinero ya está en camino", nist = "Responder (RS.CO, comunicación)", control = "Contactos de escalamiento que funcionan también en feriado" },
            new MarcoDia { killChain = "Fase 7, acciones sobre el objetivo: el ataque se completa", nist = "Responder (RS.MA) e Identificar (ID.IM, mejora)", control = "Confirmar la lectura de cada orden, con responsable y plazo" },
        };

        public static string TextoDia(int dia)
        {
            if (dia < 0 || dia >= Dias.Length) return "";
            var m = Dias[dia];
            return $"<b>Kill Chain:</b> {m.killChain}\n<b>NIST CSF 2.0:</b> {m.nist}\n<b>Control:</b> {m.control}";
        }
    }
}
