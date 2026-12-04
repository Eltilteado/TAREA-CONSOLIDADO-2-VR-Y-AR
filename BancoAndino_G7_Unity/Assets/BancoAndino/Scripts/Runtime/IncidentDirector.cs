using UnityEngine;
using UnityEngine.UI;

namespace BancoAndino
{
    /// <summary>
    /// Punto de entrada de las dos escenas: inicializa la sesión con el
    /// escenario, crea el lienzo de interfaz (barra superior con modo,
    /// cronómetro, plan y reinicio) y asegura el EventSystem y el raycaster.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class IncidentDirector : MonoBehaviour
    {
        public EscenarioData escenario;
        [TextArea] public string ayuda = "Toca el objeto marcado con el anillo ámbar para ver la evidencia.";

        public static Canvas Lienzo { get; private set; }
        public static IncidentDirector Instancia { get; private set; }

        Text _dia;
        Text _cronometro;
        Text _ayuda;
        Button _modo;
        Image _modoFondo;

        void Awake()
        {
            Instancia = this;
            _ = GameManager.Instancia;   // guardado local compartido con la exploración 3D
            SesionIncidente.Inicializar(escenario);
            UIKit.AsegurarEventSystem();
            ConstruirLienzo();
        }

        void OnEnable() => SesionIncidente.Cambio += Refrescar;
        void OnDisable() => SesionIncidente.Cambio -= Refrescar;

        void Start()
        {
            Refrescar();
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == GameManager.EscenaAR) Narrador.Decir("ar_intro");
        }

        void Update()
        {
            UIKit.AsegurarRaycasterFisico(Camera.main);
            if (_avisoHasta > 0 && Time.unscaledTime > _avisoHasta && _ayuda != null) { _ayuda.text = _ayudaBase ?? ayuda; _ayuda.color = UIKit.Texto; _avisoHasta = 0; }
            if (_cronometro != null)
            {
                var r = IncidentTimer.Calcular();
                _cronometro.text = $"Tiempo perdido: {IncidentTimer.Formatear(r.minutosPerdidos)}  ·  {(r.fondosRetenidos ? "FONDOS RETENIDOS" : "congelamiento tardío")}";
                _cronometro.color = r.fondosRetenidos ? UIKit.Verde : UIKit.Ambar;
            }
        }

        void ConstruirLienzo()
        {
            var go = new GameObject("Lienzo_Incidente", typeof(RectTransform));
            go.layer = 5;
            Lienzo = go.AddComponent<Canvas>();
            Lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            Lienzo.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            var barra = UIKit.Panel("Barra_Superior", go.transform, UIKit.Gris);
            UIKit.Anclar(barra.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -132), Vector2.zero);

            var titulo = UIKit.Label("Titulo", barra.transform, "Banco Andino · Escenario 6 «Respuesta a incidentes» · Grupo 7 · NRC 30188", 28, UIKit.GrisClaro, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Anclar(titulo.rectTransform, new Vector2(0, 0), new Vector2(0.57f, 1), new Vector2(24, 0), new Vector2(0, -10));
            _dia = UIKit.Label("Dia", barra.transform, "", 34, UIKit.Texto, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Anclar(_dia.rectTransform, new Vector2(0, 0), new Vector2(0.57f, 1), new Vector2(24, 30), new Vector2(0, -40));
            _cronometro = UIKit.Label("Cronometro", barra.transform, "", 26, UIKit.Ambar, TextAnchor.LowerLeft, FontStyle.Bold);
            UIKit.Anclar(_cronometro.rectTransform, new Vector2(0, 0), new Vector2(0.57f, 1), new Vector2(24, 8), new Vector2(0, -90));

            _modo = UIKit.Boton("Boton_Modo", barra.transform, "Modo: ATAQUE", UIKit.Ambar, 28, UIKit.TextoOscuro);
            _modoFondo = _modo.GetComponent<Image>();
            UIKit.Anclar(_modo.GetComponent<RectTransform>(), new Vector2(0.58f, 0), new Vector2(0.73f, 1), new Vector2(8, 20), new Vector2(-8, -20));
            _modo.onClick.AddListener(() =>
                SesionIncidente.SetModo(SesionIncidente.Modo == ModoJuego.Ataque ? ModoJuego.Defensa : ModoJuego.Ataque));

            var plan = UIKit.Boton("Boton_Plan", barra.transform, "Ver plan", UIKit.Azul, 28);
            UIKit.Anclar(plan.GetComponent<RectTransform>(), new Vector2(0.73f, 0), new Vector2(0.84f, 1), new Vector2(8, 20), new Vector2(-8, -20));
            plan.onClick.AddListener(() =>
            {
                var pb = PlanBuilder.Instancia;
                if (pb == null) return;
                if (pb.Abierto) pb.Cerrar(); else pb.Abrir();
            });

            var reset = UIKit.Boton("Boton_Reiniciar", barra.transform, "Reiniciar", UIKit.GrisBoton, 22);
            UIKit.Anclar(reset.GetComponent<RectTransform>(), new Vector2(0.84f, 0), new Vector2(0.92f, 1), new Vector2(8, 20), new Vector2(-8, -20));
            reset.onClick.AddListener(() =>
            {
                SesionIncidente.Reiniciar();
                if (ActionPicker.Instancia != null) ActionPicker.Instancia.Cerrar();
            });

            // El modo AR es parte de la misma investigación: «Volver» regresa al banco, al mismo punto.
            var menu = UIKit.Boton("Boton_Menu", barra.transform, "◄ Volver", UIKit.Verde, 28);
            UIKit.Anclar(menu.GetComponent<RectTransform>(), new Vector2(0.92f, 0), new Vector2(1, 1), new Vector2(8, 20), new Vector2(-16, -20));
            menu.onClick.AddListener(() => { Narrador.Detener(); GameManager.ExploracionLibre = false; GameManager.CargarEscena(GameManager.EscenaExploracion); });

            _ayuda = UIKit.Label("Ayuda", go.transform, ayuda, 26, UIKit.Texto, TextAnchor.MiddleCenter);
            var sombra = _ayuda.gameObject.AddComponent<Outline>();
            sombra.effectColor = new Color(0, 0, 0, 0.8f);
            UIKit.Anclar(_ayuda.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 120), new Vector2(-20, 170));
        }

        float _avisoHasta;
        string _ayudaBase;

        /// <summary>Mensaje temporal en la línea de ayuda (por ejemplo, evidencia registrada).</summary>
        public void Avisar(string texto)
        {
            if (_ayuda == null) return;
            if (_avisoHasta <= Time.unscaledTime) _ayudaBase = _ayuda.text;
            _ayuda.text = texto;
            _ayuda.color = UIKit.Cian;
            _avisoHasta = Time.unscaledTime + 3f;
        }

        public void SetAyuda(string texto)
        {
            ayuda = texto;
            if (_ayuda != null) _ayuda.text = texto;
        }

        void Refrescar()
        {
            if (_modo == null) return;
            bool ataque = SesionIncidente.Modo == ModoJuego.Ataque;
            UIKit.SetBotonTexto(_modo, ataque ? "Modo: ATAQUE" : "Modo: DEFENSA");
            _modoFondo.color = ataque ? UIKit.Ambar : UIKit.AzulClaro;
            _modo.GetComponentInChildren<Text>().color = ataque ? UIKit.TextoOscuro : UIKit.Texto;
            var esc = SesionIncidente.Escenario;
            int d = SesionIncidente.DiaActivo;
            _dia.text = d >= 0 && esc != null && d < esc.dias.Count
                ? $"{esc.dias[d].fecha} · {esc.dias[d].modulo}"
                : "Sin tarjeta enfocada";
        }
    }
}
