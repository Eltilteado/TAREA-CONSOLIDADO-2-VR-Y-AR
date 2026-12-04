using System.Collections.Generic;
using System.Linq;

namespace BancoAndino
{
    public enum Relevancia { Clave, Apoyo, Contexto }

    public class Evidencia
    {
        public string id;
        public int dia;             // 0..3 = viernes..martes; -1 = prólogo
        public string titulo;
        public string descripcion;
        public Relevancia relevancia;
        public bool esHechoDelCaso; // true = hecho del caso; false = material simulado/dramatizado
    }

    /// <summary>
    /// Catálogo de evidencias y registro sin duplicados. El registro vive en
    /// GameManager.Progreso para que AR y exploración 3D compartan las pistas:
    /// volver a escanear una tarjeta o reinspeccionar un objeto no duplica nada.
    /// </summary>
    public static class EvidenceManager
    {
        public static readonly List<Evidencia> Catalogo = new List<Evidencia>
        {
            new Evidencia { id = "ev_expediente", dia = -1, relevancia = Relevancia.Contexto, esHechoDelCaso = true,
                titulo = "Expediente del encargo",
                descripcion = "Reconstruir la respuesta del 5 al 9 de febrero de 2016 en el Banco Andino (banco ficticio basado en el ataque real de 2016 vía SWIFT)." },

            new Evidencia { id = "ev_impresora", dia = 0, relevancia = Relevancia.Clave, esHechoDelCaso = true,
                titulo = "Impresora apagada",
                descripcion = "Viernes 5: Hugo Benavides encuentra la impresora apagada y supone que es una avería habitual." },
            new Evidencia { id = "ev_bandeja", dia = 0, relevancia = Relevancia.Apoyo, esHechoDelCaso = false,
                titulo = "Bandeja de confirmaciones vacía",
                descripcion = "Simulación: la bandeja donde deberían salir las confirmaciones impresas está vacía. Nadie lo contrasta con el sistema." },
            new Evidencia { id = "ev_registro", dia = 0, relevancia = Relevancia.Apoyo, esHechoDelCaso = false,
                titulo = "Registro de eventos (ficticio)",
                descripcion = "Simulación: el registro local muestra trabajos de impresión pendientes. Es una pista para conciliar mensajes, no un dato del caso." },

            new Evidencia { id = "ev_alerta", dia = 1, relevancia = Relevancia.Clave, esHechoDelCaso = true,
                titulo = "«A file is missing or changed»",
                descripcion = "Sábado 6: aparece el mensaje «A file is missing or changed» en la estación." },
            new Evidencia { id = "ev_bitacora", dia = 1, relevancia = Relevancia.Apoyo, esHechoDelCaso = false,
                titulo = "Bitácora sin responsable",
                descripcion = "Simulación: la plantilla de registro de incidentes del fin de semana no tiene responsable ni hora de escalamiento." },
            new Evidencia { id = "ev_servidor", dia = 1, relevancia = Relevancia.Contexto, esHechoDelCaso = false,
                titulo = "Indicador de integridad en ámbar",
                descripcion = "Simulación: el rack de la estación muestra un aviso de integridad. Aislar el equipo preserva la evidencia." },

            new Evidencia { id = "ev_solicitud", dia = 2, relevancia = Relevancia.Clave, esHechoDelCaso = true,
                titulo = "Solicitud de congelamiento",
                descripcion = "Lunes 8: se solicita congelar los fondos." },
            new Evidencia { id = "ev_feriado", dia = 2, relevancia = Relevancia.Clave, esHechoDelCaso = true,
                titulo = "Feriado en Filipinas",
                descripcion = "Lunes 8: en Filipinas es feriado y la solicitud no se atiende a tiempo." },
            new Evidencia { id = "ev_telefono", dia = 2, relevancia = Relevancia.Apoyo, esHechoDelCaso = false,
                titulo = "Llamada sin respuesta",
                descripcion = "Simulación: nadie contesta en el canal habitual. Sin un canal de escalamiento previsto, se pierde el día." },

            new Evidencia { id = "ev_reloj", dia = 3, relevancia = Relevancia.Clave, esHechoDelCaso = true,
                titulo = "Orden leída a las 9:11 a. m.",
                descripcion = "Martes 9: la orden de congelamiento se lee a las 9:11 a. m. El congelamiento llega tarde y el dinero sale." },
            new Evidencia { id = "ev_orden", dia = 3, relevancia = Relevancia.Apoyo, esHechoDelCaso = false,
                titulo = "Orden sin acuse de recibo",
                descripcion = "Simulación: la orden no tenía responsable de seguimiento ni plazo de confirmación." },
        };

        public static int Total => Catalogo.Count;

        public static Evidencia Buscar(string id) => Catalogo.FirstOrDefault(e => e.id == id);

        public static bool Tiene(string id)
        {
            GameManager.AsegurarCargado();
            return GameManager.Progreso.evidencias.Contains(id);
        }

        public static int Cantidad
        {
            get { GameManager.AsegurarCargado(); return GameManager.Progreso.evidencias.Count(id => Buscar(id) != null); }
        }

        /// <summary>Registra la evidencia; devuelve true solo si es nueva.</summary>
        public static bool Registrar(string id) => Buscar(id) != null && GameManager.RegistrarEvidencia(id);

        public static IEnumerable<Evidencia> Registradas()
        {
            GameManager.AsegurarCargado();
            return Catalogo.Where(e => GameManager.Progreso.evidencias.Contains(e.id));
        }

        /// <summary>Evidencia principal que se registra al reconocer la tarjeta AR de cada día.</summary>
        public static string EvidenciaDeTarjeta(int dia) => dia switch
        {
            0 => "ev_impresora",
            1 => "ev_alerta",
            2 => "ev_feriado",
            3 => "ev_reloj",
            _ => null,
        };
    }
}
