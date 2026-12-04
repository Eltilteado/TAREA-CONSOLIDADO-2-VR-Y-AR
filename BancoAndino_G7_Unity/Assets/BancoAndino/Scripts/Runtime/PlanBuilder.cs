using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace BancoAndino
{
    /// <summary>
    /// Presenta el plan final: acción, responsable y plazo de cada día, y el
    /// resultado (fondos retenidos o congelamiento tardío). Escribe en el panel
    /// de la interfaz y en los anclajes Panel_Plan de cada módulo.
    /// </summary>
    public class PlanBuilder : MonoBehaviour
    {
        public static PlanBuilder Instancia { get; private set; }

        GameObject _panel;
        Text _cuerpo;
        Text _resultado;
        Image _resultadoFondo;

        void Awake() => Instancia = this;

        void OnEnable()
        {
            SesionIncidente.Cambio += Refrescar;
        }

        void OnDisable()
        {
            SesionIncidente.Cambio -= Refrescar;
        }

        void Start()
        {
            Construir();
            Refrescar();
        }

        void Construir()
        {
            var canvas = IncidentDirector.Lienzo;
            if (canvas == null) return;
            var bg = UIKit.Panel("Panel_PlanFinal", canvas.transform, UIKit.Gris);
            UIKit.Anclar(bg.rectTransform, new Vector2(0.18f, 0.1f), new Vector2(0.82f, 0.88f), Vector2.zero, Vector2.zero);
            _panel = bg.gameObject;

            var titulo = UIKit.Label("Titulo", bg.transform, "Plan de respuesta", 40, UIKit.Texto, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Anclar(titulo.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -80), new Vector2(-150, -16));

            var cerrar = UIKit.Boton("Cerrar", bg.transform, "Cerrar", UIKit.Azul, 28);
            UIKit.Anclar(cerrar.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-150, -76), new Vector2(-18, -18));
            cerrar.onClick.AddListener(Cerrar);

            _cuerpo = UIKit.Label("Cuerpo", bg.transform, "", 27, UIKit.Texto, TextAnchor.UpperLeft);
            _cuerpo.supportRichText = true;
            _cuerpo.resizeTextForBestFit = true;
            _cuerpo.resizeTextMinSize = 14;
            _cuerpo.resizeTextMaxSize = 27;
            _cuerpo.verticalOverflow = VerticalWrapMode.Truncate;
            UIKit.Anclar(_cuerpo.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(30, 130), new Vector2(-30, -90));

            _resultadoFondo = UIKit.Panel("Resultado", bg.transform, UIKit.Ambar);
            UIKit.Anclar(_resultadoFondo.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 18), new Vector2(-20, 118));
            _resultado = UIKit.Label("Texto", _resultadoFondo.transform, "", 30, UIKit.TextoOscuro, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Anclar(_resultado.rectTransform, Vector2.zero, Vector2.one, new Vector2(16, 4), new Vector2(-16, -4));
            _resultado.resizeTextForBestFit = true;
            _resultado.resizeTextMinSize = 14;
            _resultado.resizeTextMaxSize = 30;

            _panel.SetActive(false);
        }

        public bool Abierto => _panel != null && _panel.activeSelf;

        public void Abrir()
        {
            if (_panel == null) return;
            if (ActionPicker.Instancia != null) ActionPicker.Instancia.Cerrar();
            Refrescar();
            _panel.SetActive(true);
            _panel.transform.SetAsLastSibling();
        }

        public void Cerrar()
        {
            if (_panel != null) _panel.SetActive(false);
        }

        public static string TextoResultado(ResultadoIncidente r)
        {
            if (SesionIncidente.Modo == ModoJuego.Ataque)
                return "[!] Secuencia del caso: congelamiento tardío · tiempo perdido " + IncidentTimer.Formatear(r.minutosPerdidos);
            if (r.fondosRetenidos)
                return "[OK] FONDOS RETENIDOS desde el viernes · tiempo perdido " + IncidentTimer.Formatear(r.minutosPerdidos);
            return $"[!] Congelamiento: {r.momento} · tiempo perdido {IncidentTimer.Formatear(r.minutosPerdidos)} · decisiones correctas {r.correctas}/4";
        }

        public static string TextoPlan(bool corto)
        {
            var esc = SesionIncidente.Escenario;
            var sb = new StringBuilder();
            if (esc == null) return "";
            bool ataque = SesionIncidente.Modo == ModoJuego.Ataque;
            for (int i = 0; i < esc.dias.Count; i++)
            {
                var d = esc.dias[i];
                var dec = SesionIncidente.Decisiones[i];
                string dia = corto ? d.fecha.Split(' ')[0].Substring(0, 3).ToUpperInvariant() : d.fecha;
                if (ataque)
                {
                    if (corto) sb.AppendLine($"{dia}: {Recortar(d.loQueOcurrio, 44)}");
                    else sb.AppendLine($"<b>{dia} · {d.modulo}</b>\n  Lo que ocurrió: {d.loQueOcurrio}\n");
                    continue;
                }
                if (!dec.Completa)
                {
                    sb.AppendLine(corto ? $"{dia}: pendiente" : $"<b>{dia} · {d.modulo}</b>  <color=#{UIKit.Hex(UIKit.Ambar)}>[PENDIENTE]</color>\n");
                    continue;
                }
                bool ok = dec.EsCorrecta(d);
                string marca = ok ? $"<color=#{UIKit.Hex(UIKit.Verde)}>[OK]</color>" : $"<color=#{UIKit.Hex(UIKit.Ambar)}>[REVISAR]</color>";
                if (corto)
                {
                    sb.AppendLine($"{dia} {(ok ? "[OK]" : "[!]")} {Recortar(d.responsables[dec.responsable].texto, 40)}");
                }
                else
                {
                    sb.AppendLine($"<b>{dia} · {d.modulo}</b>  {marca}");
                    sb.AppendLine($"  Acción: {d.acciones[dec.accion].texto}");
                    sb.AppendLine($"  Responsable: {d.responsables[dec.responsable].texto}");
                    sb.AppendLine($"  Plazo: {d.plazos[dec.plazo].texto}\n");
                }
            }
            return sb.ToString().TrimEnd();
        }

        static string Recortar(string s, int n) => s.Length <= n ? s : s.Substring(0, n - 1) + "…";

        public void Refrescar()
        {
            var r = IncidentTimer.Calcular();
            if (_cuerpo != null)
            {
                _cuerpo.text = TextoPlan(false);
                _resultado.text = TextoResultado(r);
                _resultadoFondo.color = r.fondosRetenidos ? UIKit.Verde : UIKit.Ambar;
                _resultado.color = r.fondosRetenidos ? UIKit.Texto : UIKit.TextoOscuro;
            }
            string titulo = SesionIncidente.Modo == ModoJuego.Ataque ? "SECUENCIA DEL CASO" : "PLAN · ACCIONES Y RESPONSABLES";
            string pie = SesionIncidente.Modo == ModoJuego.Defensa && r.fondosRetenidos ? "FONDOS RETENIDOS" : "";
            foreach (var p in PanelPlanDisplay.Todos) p.Mostrar(titulo, TextoPlan(true), pie);
        }
    }
}
