using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BancoAndino
{
    /// <summary>
    /// Menú principal sencillo y una sola experiencia continua:
    /// Jugar → cinemática → tutorial narrado → investigación → desenlace.
    /// Las tarjetas AR y la exploración libre están dentro de la historia
    /// (tableta de recepción, pausa y resultados), no como modos aparte.
    /// Botones: Jugar/Continuar, Capítulos, Instrucciones, Ajustes, Créditos y Reiniciar partida. El fondo es una
    /// maqueta 3D del banco con un giro lento de cámara.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        public EscenarioData escenario;
        public Transform pivoteFondo;
        public float velocidadGiro = 4f;

        RectTransform _raiz;
        GameObject _principal, _capitulos, _instrucciones, _ajustes, _creditos, _confirmar;
        Text _estado;
        readonly List<GameObject> _subpaneles = new List<GameObject>();

        void Awake()
        {
            GameManager.AsegurarCargado();
            _ = GameManager.Instancia;
            Narrador.Detener();
            _ = AudioManager.Instancia;
            if (SesionIncidente.Escenario == null) SesionIncidente.Inicializar(escenario);
            UIKit.AsegurarEventSystem();
            Construir();
        }

        void Update()
        {
            if (pivoteFondo != null) pivoteFondo.Rotate(0, velocidadGiro * Time.deltaTime, 0, Space.World);
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Mostrar(_principal);
#endif
        }

        void Construir()
        {
            var go = new GameObject("Lienzo_Menu", typeof(RectTransform));
            go.layer = 5;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.6f;
            go.AddComponent<GraphicRaycaster>();
            _raiz = UIKit.Rect("ZonaSegura", go.transform);
            UIKit2.Estirar(_raiz);
            _raiz.gameObject.AddComponent<ZonaSegura>();

            // Identidad
            var marca = UIKit2.Panel("Marca", _raiz, UIKit.PetroleoOscuro);
            UIKit.Anclar(marca.rectTransform, new Vector2(0, 0), new Vector2(0.42f, 1), new Vector2(30, 30), new Vector2(0, -30));
            var logo = UIKit.Label("Logo", marca.transform, "BANCO ANDINO", 64, UIKit.Blanco, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Anclar(logo.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -120), new Vector2(-30, -40));
            var sub = UIKit.Label("Contrarreloj", marca.transform, "CONTRARRELOJ", 40, UIKit.Cian, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Anclar(sub.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -175), new Vector2(-30, -118));
            var linea = UIKit.Panel("Linea", marca.transform, UIKit.Ambar);
            UIKit.Anclar(linea.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(42, -190), new Vector2(200, -184));
            var info = UIKit.Label("Info", marca.transform, TextosApp.Subtitulo + "\nUn incidente, cuatro días y una pregunta: ¿por qué nadie reaccionó a tiempo?", 24, UIKit.GrisClaro, TextAnchor.UpperLeft);
            UIKit.Anclar(info.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -320), new Vector2(-30, -205));

            _principal = UIKit.Rect("Botones", marca.transform).gameObject;
            var rb = (RectTransform)_principal.transform;
            UIKit.Anclar(rb, new Vector2(0, 0), new Vector2(1, 1), new Vector2(30, 80), new Vector2(-30, -340));
            UIKit2.Vertical(_principal, 10, 12);

            bool hay = GameManager.HayPartidaGuardada();
            int cap = GameManager.Progreso.capituloActual;
            Boton(_principal.transform, hay && cap < 5 ? $"Continuar · {NombreCapitulo(cap)}" : hay ? "Jugar de nuevo" : "Jugar", UIKit.Verde, () =>
            {
                if (cap >= 5) { GameManager.ReiniciarPartida(); }
                GameManager.ExploracionLibre = false;
                GameManager.CargarEscena(GameManager.EscenaExploracion);
            });
            Boton(_principal.transform, "Capítulos", UIKit.PetroleoClaro, () => { ConstruirCapitulos(); Mostrar(_capitulos); });
            var fila = UIKit.Rect("Fila", _principal.transform);
            UIKit2.Horizontal(fila.gameObject, 0, 12);
            UIKit2.Tam(fila, 70);
            Boton(fila, "Instrucciones", UIKit.GrisBoton, () => Mostrar(_instrucciones), 24);
            Boton(fila, "Ajustes", UIKit.GrisBoton, () => Mostrar(_ajustes), 24);
            Boton(fila, "Créditos", UIKit.GrisBoton, () => Mostrar(_creditos), 24);
            if (hay) Boton(_principal.transform, "Reiniciar partida", UIKit.GrisBoton, () => Mostrar(_confirmar), 24);

            _estado = UIKit.Label("Estado", marca.transform, "", 20, UIKit.GrisClaro, TextAnchor.LowerLeft, FontStyle.Italic);
            UIKit.Anclar(_estado.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(40, 20), new Vector2(-30, 70));
            _estado.text = hay ? $"Progreso: {NombreCapitulo(cap)} · evidencias {EvidenceManager.Cantidad}/{EvidenceManager.Total}" : "Partida nueva. El progreso se guarda en este dispositivo.";

            _capitulos = Subpanel("Capítulos");
            _instrucciones = Subpanel("Instrucciones");
            UIKit.Label("Texto", Contenido(_instrucciones), TextosApp.Instrucciones, 25, UIKit.Blanco, TextAnchor.UpperLeft).supportRichText = true;
            _ajustes = Subpanel("Ajustes");
            UIManager.ConstruirAjustes(Contenido(_ajustes));
            _creditos = Subpanel("Créditos");
            UIKit.Label("Texto", Contenido(_creditos), TextosApp.Creditos, 23, UIKit.Blanco, TextAnchor.UpperLeft).supportRichText = true;
            _confirmar = Subpanel("Reiniciar partida");
            UIKit.Label("Texto", Contenido(_confirmar), "Se borrarán las evidencias, decisiones y capítulos de este dispositivo. Los ajustes se conservan.", 26, UIKit.Blanco);
            Boton(Contenido(_confirmar), "Sí, reiniciar", UIKit.Rojo, () =>
            {
                GameManager.ReiniciarPartida();
                GameManager.CargarEscena(GameManager.EscenaMenu);
            });
            Boton(Contenido(_confirmar), "Cancelar", UIKit.GrisBoton, () => Mostrar(_principal));
            Mostrar(_principal);
        }

        static string NombreCapitulo(int c) => c >= 5 ? "investigación completada" : c == 0 ? "Prólogo" : $"Capítulo {c}";

        Button Boton(Transform parent, string texto, Color color, System.Action accion, int tam = 30)
        {
            var b = UIKit2.Boton("B_" + texto, parent, texto, color, tam);
            UIKit2.Tam(b, 78);
            b.onClick.AddListener(() => { AudioManager.Reproducir(SonidoId.Clic); accion(); });
            return b;
        }

        GameObject Subpanel(string titulo)
        {
            var p = UIKit2.Panel("Sub_" + titulo, _raiz, UIKit.Petroleo);
            UIKit.Anclar(p.rectTransform, new Vector2(0.45f, 0.06f), new Vector2(0.98f, 0.94f), Vector2.zero, Vector2.zero);
            var t = UIKit.Label("Titulo", p.transform, titulo, 38, UIKit.Blanco, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Anclar(t.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -88), new Vector2(-190, -16));
            var c = UIKit2.Boton("Cerrar", p.transform, "Cerrar", UIKit.PetroleoClaro, 26);
            UIKit.Anclar(c.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-176, -84), new Vector2(-20, -20));
            c.onClick.AddListener(() => Mostrar(_principal));
            var cuerpo = UIKit.Rect("Cuerpo", p.transform);
            UIKit2.Estirar(cuerpo, 14, 14, 14, 96);
            UIKit2.Scroll(cuerpo, out _);
            p.gameObject.SetActive(false);
            _subpaneles.Add(p.gameObject);
            return p.gameObject;
        }

        static RectTransform Contenido(GameObject sub) => (RectTransform)sub.transform.Find("Cuerpo/Scroll/Viewport/Contenido");

        void Mostrar(GameObject panel)
        {
            foreach (var s in _subpaneles) s.SetActive(s == panel);
        }

        void ConstruirCapitulos()
        {
            var c = Contenido(_capitulos);
            for (int i = c.childCount - 1; i >= 0; i--) Destroy(c.GetChild(i).gameObject);
            UIKit.Label("Info", c, "Elige un capítulo desbloqueado para repetirlo. Se borran solo sus objetivos y la decisión de su día.", 24, UIKit.GrisClaro);
            int max = GameManager.Progreso.capituloMaximo;
            foreach (var cap in Guion.Capitulos)
            {
                bool abierto = cap.indice <= max;
                int idx = cap.indice;
                var b = Boton(c, abierto ? $"{cap.titulo} · {cap.subtitulo}" : $"{cap.titulo} · bloqueado", abierto ? UIKit.PetroleoClaro : UIKit.GrisInactivo, () =>
                {
                    var p = GameManager.Progreso;
                    p.capituloActual = idx;
                    p.nodoActual = "";
                    p.juegoTerminado = false;
                    p.objetivos.RemoveAll(id => cap.objetivos.Exists(o => o.id == id));
                    if (idx >= 1) SesionIncidente.Decidir(idx - 1, -1, -1, -1);
                    GameManager.ExploracionLibre = false;
                    GameManager.CargarEscena(GameManager.EscenaExploracion);
                }, 24);
                b.interactable = abierto;
            }
        }
    }
}
