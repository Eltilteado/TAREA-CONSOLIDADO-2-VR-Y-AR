using System.Collections.Generic;
using System.Text;

namespace BancoAndino
{
    /// <summary>Fila del plan final: qué se decidió cada día y si fue eficaz.</summary>
    public class FilaPlan
    {
        public string dia;
        public string accion;
        public string responsable;
        public string plazo;
        public bool decidido;
        public bool correcto;
        public string porQue;
    }

    /// <summary>
    /// Comparación final entre la reconstrucción del caso (modo ataque) y el
    /// plan del jugador (modo defensa), con evaluación y explicación. Usa
    /// IncidentTimer y EscenarioData; no duplica la lógica del cronómetro.
    /// </summary>
    public static class ResultsManager
    {
        public static ResultadoIncidente Ataque => IncidentTimer.Calcular(ModoJuego.Ataque);
        public static ResultadoIncidente Defensa => IncidentTimer.Calcular(ModoJuego.Defensa);

        public static List<FilaPlan> Plan()
        {
            SesionIncidente.AsegurarInicializada();
            var esc = SesionIncidente.Escenario;
            var filas = new List<FilaPlan>();
            for (int i = 0; i < esc.dias.Count; i++)
            {
                var d = esc.dias[i];
                var dec = SesionIncidente.Decisiones[i];
                var f = new FilaPlan { dia = d.fecha, decidido = dec.Completa };
                if (dec.Completa)
                {
                    f.accion = d.acciones[dec.accion].texto;
                    f.responsable = d.responsables[dec.responsable].texto;
                    f.plazo = d.plazos[dec.plazo].texto;
                    f.correcto = dec.EsCorrecta(d);
                }
                f.porQue = f.correcto ? d.cambioDefensa : (dec.Completa ? "Insuficiente: " + d.loQueOcurrio : "Pendiente: " + d.loQueOcurrio);
                filas.Add(f);
            }
            return filas;
        }

        /// <summary>Resumen de una línea para el encabezado de resultados.</summary>
        public static string Titular()
        {
            var r = Defensa;
            if (r.fondosRetenidos) return "Con tu plan, los fondos se congelan el viernes y el dinero no sale.";
            if (r.primerDiaCorrecto >= 0) return "Tu plan adelanta el congelamiento, pero quedan acciones pendientes: el dinero no queda protegido del todo.";
            return "Sin un plan eficaz, la respuesta repite el caso: la orden llega el martes y el dinero sale.";
        }

        public static string Explicacion()
        {
            var sb = new StringBuilder();
            var p = GameManager.CalcularPuntuacion();
            var r = Defensa;
            if (r.fondosRetenidos)
                sb.Append("La señal del viernes se trató como incidente: se escaló de inmediato, cada tarea tuvo responsable y plazo, y el congelamiento no dependió de un feriado ni de una lectura tardía.");
            else
            {
                sb.Append("La respuesta fue insuficiente porque ");
                var pend = new List<string>();
                foreach (var f in Plan()) if (!f.correcto) pend.Add(f.dia.Split(' ')[0].ToLowerInvariant());
                sb.Append(pend.Count > 0 ? "faltó una decisión eficaz el " + string.Join(", ", pend) + ". " : "quedaron tareas sin seguimiento. ");
                sb.Append("Cada día sin escalar ni coordinar se suma al tiempo perdido.");
            }
            sb.Append($"\n\nEvidencias: {p.evidencias}/{p.evidenciasTotal} · Decisiones eficaces: {p.decisionesCorrectas}/4 (al primer intento: {p.aciertosPrimerIntento}) · Coordinación: {p.coordinacion}/{p.coordinacionMax}");
            sb.Append("\nLa puntuación no premia la rapidez: leer y explorar no penaliza.");
            return sb.ToString();
        }

        public static string Leccion =>
            "Lección: una señal ignorada, sin responsables ni escalamiento, cuesta días. Con un plan de respuesta con roles, plazos, conciliación de mensajes y escalamiento inmediato, el ataque se detiene a tiempo.";
    }
}
