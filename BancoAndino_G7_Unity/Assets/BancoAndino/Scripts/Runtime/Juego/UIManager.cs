using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BancoAndino
{
    /// <summary>
    /// Interfaz de la exploración 3D: HUD discreto (objetivo, cronómetro del caso,
    /// evidencias, pausa), diálogos con subtítulos, vista de inspección,
    /// decisiones, minijuegos, registro de evidencias, ajustes y resultados.
    /// Construida por código con uGUI; escala con la pantalla y respeta la zona segura.
    /// </summary>
    [DefaultExecutionOrder(-80)]
    public partial class UIManager : MonoBehaviour
    {
        public static UIManager Instancia { get; private set; }

        Canvas _canvas;
        RectTransform _raiz;          // zona segura
        Image _fundido;

        // HUD
        Text _capitulo, _objetivo, _crono, _cronoDetalle, _evidencias;
        Button _volver, _repetir;
        GameObject _hud;

        /// <summary>Oculta el HUD (cinemática) o lo vuelve a mostrar.</summary>
        public void MostrarHUD(bool visible) { if (_hud != null) _hud.SetActive(visible); }
        public bool HUDVisible => _hud != null && _hud.activeSelf;

        // Superposiciones
        CanvasGroup _tituloGrupo; Text _tituloA, _tituloB, _tituloC;
        RectTransform _toasts;
        Text _aviso; CanvasGroup _avisoGrupo; float _avisoHasta;
        Text _subtitulo; float _subtituloHasta;

        // Diálogo
        GameObject _dialogo; Text _dlgHablante, _dlgTexto; RectTransform _dlgOpciones; Button _dlgContinuar;
        Action _dlgAvanzar; Action<int> _dlgElegir;

        // Modales
        readonly List<GameObject> _modales = new List<GameObject>();
        GameObject _inspeccion; Text _insTitulo, _insEtiqueta, _insTexto; Action _insCerrar;
        GameObject _panelEvidencias; RectTransform _evContenido;
        GameObject _panelDecision; RectTransform _decContenido; ScrollRect _decScroll;
        GameObject _panelMinijuego; RectTransform _mjContenido;
        GameObject _panelPausa, _panelAjustes, _panelResultados, _panelCreditos, _panelTutorial;
        RectTransform _resContenido; ScrollRect _resScroll;

        public bool HayModal => _modales.Any(m => m != null && m.activeSelf) || (_dialogo != null && _dialogo.activeSelf);
        public bool BloqueaMundo => HayModal;
        public bool PermiteMirar => !HayModal || (_inspeccion != null && _inspeccion.activeSelf && _modales.Count(m => m != null && m.activeSelf) == 1);
        public bool InspeccionAbierta => _inspeccion != null && _inspeccion.activeSelf;
        public bool DecisionAbierta => _panelDecision != null && _panelDecision.activeSelf;
        public bool MinijuegoAbierto => _panelMinijuego != null && _panelMinijuego.activeSelf;
        public bool ResultadosAbiertos => _panelResultados != null && _panelResultados.activeSelf;
        public bool DialogoAbierto => _dialogo != null && _dialogo.activeSelf;

        void Awake()
        {
            Instancia = this;
            UIKit.AsegurarEventSystem();
            Construir();
        }

        void OnEnable()
        {
            GameManager.ProgresoCambiado += Refrescar;
            SesionIncidente.Cambio += Refrescar;
        }

        void OnDisable()
        {
            GameManager.ProgresoCambiado -= Refrescar;
            SesionIncidente.Cambio -= Refrescar;
        }

        void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
            Time.timeScale = 1f;
        }

        // ------------------------------------------------------------------
        void Construir()
        {
            var go = new GameObject("Lienzo_Juego", typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 20;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.6f;
            go.AddComponent<GraphicRaycaster>();

            _raiz = UIKit.Rect("ZonaSegura", go.transform);
            UIKit2.Estirar(_raiz);
            _raiz.gameObject.AddComponent<ZonaSegura>();

            ConstruirHUD();
            ConstruirSuperposiciones();
            ConstruirDialogo();
            ConstruirInspeccion();
            _panelEvidencias = Modal("Panel_Evidencias", "Registro de evidencias", new Vector2(0.14f, 0.08f), new Vector2(0.86f, 0.92f), out var evCuerpo);
            _evContenido = UIKit2.Scroll(evCuerpo, out _);
            _panelDecision = Modal("Panel_Decision", "Decisión", new Vector2(0.2f, 0.05f), new Vector2(0.8f, 0.95f), out var decCuerpo);
            _decContenido = UIKit2.Scroll(decCuerpo, out _decScroll);
            _panelMinijuego = Modal("Panel_Minijuego", "Minijuego", new Vector2(0.12f, 0.06f), new Vector2(0.88f, 0.94f), out var mjCuerpo);
            _mjContenido = UIKit2.Scroll(mjCuerpo, out _);
            _panelResultados = Modal("Panel_Resultados", "Resultado de la investigación", new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.96f), out var resCuerpo, false);
            _resContenido = UIKit2.Scroll(resCuerpo, out _resScroll);
            ConstruirAtaque();
            ConstruirPausa();
            _panelAjustes = Modal("Panel_Ajustes", "Ajustes", new Vector2(0.25f, 0.08f), new Vector2(0.75f, 0.92f), out var ajCuerpo);
            ConstruirAjustes(UIKit2.Scroll(ajCuerpo, out _));
            _panelCreditos = Modal("Panel_Creditos", "Créditos", new Vector2(0.18f, 0.08f), new Vector2(0.82f, 0.92f), out var crCuerpo);
            var cr = UIKit.Label("Texto", UIKit2.Scroll(crCuerpo, out _), TextosApp.Creditos, 24, UIKit.Blanco, TextAnchor.UpperLeft);
            cr.supportRichText = true;
            ConstruirTutorial();

            _fundido = UIKit.Panel("Fundido", go.transform, Color.black);
            UIKit2.Estirar(_fundido.rectTransform);
            _fundido.raycastTarget = false;
            _fundido.color = new Color(0, 0, 0, 0);
        }

        // ------------------------------------------------------------------
        void ConstruirHUD()
        {
            _hud = UIKit.Rect("HUD", _raiz).gameObject;
            UIKit2.Estirar((RectTransform)_hud.transform);

            var obj = UIKit2.Panel("Objetivo", _hud.transform, UIKit.Petroleo);
            UIKit.Anclar(obj.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -150), new Vector2(760, -20));
            obj.raycastTarget = false;
            _capitulo = UIKit.Label("Capitulo", obj.transform, "", 24, UIKit.Cian, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Anclar(_capitulo.rectTransform, Vector2.zero, Vector2.one, new Vector2(22, 0), new Vector2(-18, -12));
            _objetivo = UIKit.Label("TextoObjetivo", obj.transform, "", 28, UIKit.Blanco, TextAnchor.LowerLeft);
            _objetivo.supportRichText = true;
            UIKit.Anclar(_objetivo.rectTransform, Vector2.zero, Vector2.one, new Vector2(22, 14), new Vector2(-18, -46));

            var crono = UIKit2.Panel("Cronometro_HUD", _hud.transform, UIKit.Petroleo);
            UIKit.Anclar(crono.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-700, -150), new Vector2(-300, -20));
            crono.raycastTarget = false;
            var tit = UIKit.Label("Titulo", crono.transform, "TIEMPO PERDIDO EN EL CASO", 18, UIKit.GrisClaro, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Anclar(tit.rectTransform, Vector2.zero, Vector2.one, new Vector2(18, 0), new Vector2(-12, -12));
            _crono = UIKit.Label("Valor", crono.transform, "", 34, UIKit.Ambar, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Anclar(_crono.rectTransform, Vector2.zero, Vector2.one, new Vector2(18, 26), new Vector2(-12, -34));
            _cronoDetalle = UIKit.Label("Detalle", crono.transform, "", 17, UIKit.GrisClaro, TextAnchor.LowerLeft);
            UIKit.Anclar(_cronoDetalle.rectTransform, Vector2.zero, Vector2.one, new Vector2(18, 10), new Vector2(-12, 0));

            var bEv = UIKit2.Boton("Boton_Evidencias", _hud.transform, "Evidencias", UIKit.PetroleoClaro, 22);
            UIKit.Anclar(bEv.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-288, -150), new Vector2(-120, -20));
            _evidencias = bEv.GetComponentInChildren<Text>();
            bEv.onClick.AddListener(AbrirEvidencias);

            var bPausa = UIKit2.Boton("Boton_Pausa", _hud.transform, "II", UIKit.PetroleoClaro, 34);
            UIKit.Anclar(bPausa.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-106, -150), new Vector2(-20, -20));
            bPausa.onClick.AddListener(AbrirPausa);

            var rep = UIKit2.Boton("Boton_RepetirGuia", _hud.transform, "► Repetir instrucción", UIKit.PetroleoClaro, 22);
            UIKit.Anclar(rep.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -222), new Vector2(330, -162));
            rep.onClick.AddListener(() => GuiaNarrada.Instancia?.Repetir());
            _repetir = rep;

            _volver = UIKit2.Boton("Boton_Volver", _hud.transform, "◄ Volver", UIKit.Petroleo, 26);
            UIKit.Anclar(_volver.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 0), new Vector2(20, 20), new Vector2(230, 100));
            _volver.onClick.AddListener(() => HotspotNavigation.Instancia?.Volver());
        }

        void ConstruirSuperposiciones()
        {
            var t = UIKit2.Panel("TituloCapitulo", _raiz, new Color(0.03f, 0.1f, 0.13f, 0.82f));
            UIKit.Anclar(t.rectTransform, new Vector2(0.18f, 0.36f), new Vector2(0.82f, 0.66f), Vector2.zero, Vector2.zero);
            t.raycastTarget = false;
            _tituloGrupo = t.gameObject.AddComponent<CanvasGroup>();
            _tituloGrupo.blocksRaycasts = false; _tituloGrupo.interactable = false; _tituloGrupo.alpha = 0;
            _tituloA = UIKit.Label("A", t.transform, "", 30, UIKit.Cian, TextAnchor.UpperCenter, FontStyle.Bold);
            UIKit.Anclar(_tituloA.rectTransform, new Vector2(0, 0.7f), Vector2.one, new Vector2(20, 0), new Vector2(-20, -18));
            _tituloB = UIKit.Label("B", t.transform, "", 52, UIKit.Blanco, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Anclar(_tituloB.rectTransform, new Vector2(0, 0.38f), new Vector2(1, 0.75f), new Vector2(20, 0), new Vector2(-20, 0));
            _tituloC = UIKit.Label("C", t.transform, "", 26, UIKit.GrisClaro, TextAnchor.MiddleCenter, FontStyle.Italic);
            UIKit.Anclar(_tituloC.rectTransform, new Vector2(0, 0), new Vector2(1, 0.4f), new Vector2(40, 10), new Vector2(-40, 0));

            _toasts = UIKit.Rect("Notificaciones", _raiz);
            UIKit.Anclar(_toasts, new Vector2(0.2f, 1), new Vector2(0.6f, 1), new Vector2(0, -400), new Vector2(0, -165));
            var v = UIKit2.Vertical(_toasts.gameObject, 0, 8);
            v.childAlignment = TextAnchor.UpperCenter;

            var av = UIKit2.Panel("Aviso", _raiz, new Color(0.1f, 0.08f, 0.02f, 0.88f));
            UIKit.Anclar(av.rectTransform, new Vector2(0.25f, 0), new Vector2(0.75f, 0), new Vector2(0, 120), new Vector2(0, 200));
            av.raycastTarget = false;
            _avisoGrupo = av.gameObject.AddComponent<CanvasGroup>();
            _avisoGrupo.blocksRaycasts = false; _avisoGrupo.alpha = 0;
            _aviso = UIKit.Label("Texto", av.transform, "", 26, UIKit.Ambar, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit2.Estirar(_aviso.rectTransform, 20, 4, 20, 4);

            _subtitulo = UIKit.Label("SubtituloSonido", _raiz, "", 24, UIKit.GrisClaro, TextAnchor.MiddleCenter, FontStyle.Italic);
            UIKit.Anclar(_subtitulo.rectTransform, new Vector2(0.3f, 0), new Vector2(0.7f, 0), new Vector2(0, 210), new Vector2(0, 250));
            _subtitulo.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.9f);
        }

        void ConstruirDialogo()
        {
            var p = UIKit2.Panel("Dialogo", _raiz, UIKit.PetroleoOscuro);
            UIKit.Anclar(p.rectTransform, new Vector2(0.14f, 0), new Vector2(0.86f, 0), new Vector2(0, 20), new Vector2(0, 330));
            _dialogo = p.gameObject;
            _dlgHablante = UIKit.Label("Hablante", p.transform, "", 26, UIKit.Cian, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Anclar(_dlgHablante.rectTransform, new Vector2(0, 1), new Vector2(0.7f, 1), new Vector2(28, -54), new Vector2(0, -14));
            var tag = UIKit.Label("Dramatizacion", p.transform, "Dramatización educativa", 18, UIKit.GrisClaro, TextAnchor.UpperRight, FontStyle.Italic);
            UIKit.Anclar(tag.rectTransform, new Vector2(0.6f, 1), new Vector2(1, 1), new Vector2(0, -46), new Vector2(-24, -16));
            _dlgTexto = UIKit.Label("Texto", p.transform, "", 30, UIKit.Blanco, TextAnchor.UpperLeft);
            UIKit.Anclar(_dlgTexto.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(28, 96), new Vector2(-28, -60));
            _dlgOpciones = UIKit.Rect("Opciones", p.transform);
            UIKit.Anclar(_dlgOpciones, new Vector2(0, 0), new Vector2(0.76f, 0), new Vector2(20, 14), new Vector2(0, 90));
            UIKit2.Horizontal(_dlgOpciones.gameObject, 4, 12);
            _dlgContinuar = UIKit2.Boton("Continuar", p.transform, "Continuar ►", UIKit.PetroleoClaro, 26);
            UIKit.Anclar(_dlgContinuar.GetComponent<RectTransform>(), new Vector2(0.77f, 0), new Vector2(1, 0), new Vector2(0, 14), new Vector2(-20, 90));
            _dlgContinuar.onClick.AddListener(() => _dlgAvanzar?.Invoke());
            _dialogo.SetActive(false);
        }

        void ConstruirInspeccion()
        {
            var p = UIKit2.Panel("Panel_Inspeccion", _raiz, UIKit.Petroleo);
            UIKit.Anclar(p.rectTransform, new Vector2(0.62f, 0.12f), new Vector2(0.985f, 0.84f), Vector2.zero, Vector2.zero);
            _inspeccion = p.gameObject;
            _modales.Add(_inspeccion);
            _insEtiqueta = UIKit.Label("Etiqueta", p.transform, "", 20, UIKit.Cian, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Anclar(_insEtiqueta.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(26, -50), new Vector2(-26, -18));
            _insTitulo = UIKit.Label("Titulo", p.transform, "", 36, UIKit.Blanco, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Anclar(_insTitulo.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(26, -150), new Vector2(-26, -52));
            _insTexto = UIKit.Label("Texto", p.transform, "", 27, UIKit.Blanco, TextAnchor.UpperLeft);
            _insTexto.supportRichText = true;
            _insTexto.resizeTextForBestFit = true; _insTexto.resizeTextMinSize = 16; _insTexto.resizeTextMaxSize = 27;
            _insTexto.verticalOverflow = VerticalWrapMode.Truncate;
            UIKit.Anclar(_insTexto.rectTransform, Vector2.zero, Vector2.one, new Vector2(26, 170), new Vector2(-26, -160));
            var ayuda = UIKit.Label("Ayuda", p.transform, "Arrastra para girar alrededor · Rueda o pinza para acercar · Esc para salir", 20, UIKit.GrisClaro, TextAnchor.LowerLeft, FontStyle.Italic);
            UIKit.Anclar(ayuda.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(26, 104), new Vector2(-26, 160));
            var cerrar = UIKit2.Boton("Cerrar", p.transform, "Cerrar", UIKit.PetroleoClaro, 28);
            UIKit.Anclar(cerrar.GetComponent<RectTransform>(), Vector2.zero, new Vector2(1, 0), new Vector2(26, 22), new Vector2(-26, 94));
            cerrar.onClick.AddListener(CerrarInspeccion);
            _inspeccion.SetActive(false);
        }

        GameObject Modal(string nombre, string titulo, Vector2 min, Vector2 max, out RectTransform cuerpo, bool conCerrar = true)
        {
            var velo = UIKit.Panel(nombre, _raiz, new Color(0, 0, 0, 0.45f));
            UIKit2.Estirar(velo.rectTransform);
            var p = UIKit2.Panel("Ventana", velo.transform, new Color(UIKit.Petroleo.r, UIKit.Petroleo.g, UIKit.Petroleo.b, 1f));   // opaca: texto legible
            // El 12 % inferior queda libre para los subtítulos del narrador (no tapan botones como «Continuar»).
            min.y = Mathf.Max(min.y, 0.12f);
            UIKit.Anclar(p.rectTransform, min, max, Vector2.zero, Vector2.zero);
            var t = UIKit.Label("Titulo", p.transform, titulo, 38, UIKit.Blanco, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Anclar(t.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -88), new Vector2(-190, -16));
            if (conCerrar)
            {
                var c = UIKit2.Boton("Cerrar", p.transform, "Cerrar", UIKit.PetroleoClaro, 26);
                UIKit.Anclar(c.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-176, -84), new Vector2(-20, -20));
                var g = velo.gameObject;
                c.onClick.AddListener(() => CerrarModal(g));
            }
            cuerpo = UIKit.Rect("Cuerpo", p.transform);
            UIKit2.Estirar(cuerpo, 14, 14, 14, 96);
            velo.gameObject.SetActive(false);
            _modales.Add(velo.gameObject);
            return velo.gameObject;
        }

        static Text Titulo(GameObject modal) => modal.transform.Find("Ventana/Titulo").GetComponent<Text>();

        void AbrirModal(GameObject m)
        {
            m.SetActive(true);
            m.transform.SetAsLastSibling();
            _fundido.transform.SetAsLastSibling();
            AudioManager.Reproducir(SonidoId.Clic);
        }

        void CerrarModal(GameObject m)
        {
            if (m == null || !m.activeSelf) return;
            // Cerrar con el botón un minijuego o una decisión ya terminados cuenta como terminarlos
            // (antes se perdía el objetivo y el jugador debía repetirlo sin saber por qué).
            if (m == _panelAtaque) { TerminarAtaque(); return; }
            if (m == _panelMinijuego) { if (_mjFase == 2 && _mjAlTerminar != null) { TerminarMinijuego(); return; } _mjAlTerminar = null; }
            if (m == _panelDecision)
            {
                if (_decConfirmada && _decAlTerminar != null) { TerminarDecision(); return; }
                var cb = _decAlCerrar; _decAlCerrar = null; m.SetActive(false); cb?.Invoke(); Refrescar(); return;
            }
            m.SetActive(false);
            if (m == _panelPausa) Time.timeScale = 1f;
            Refrescar();
        }

        // ------------------------------------------------------------------
        void Update()
        {
            float k = Time.unscaledDeltaTime;
            if (_avisoGrupo != null) _avisoGrupo.alpha = Mathf.MoveTowards(_avisoGrupo.alpha, Time.unscaledTime < _avisoHasta ? 1f : 0f, k * 3f);
            if (_subtitulo != null && Time.unscaledTime > _subtituloHasta) _subtitulo.text = "";
            ActualizarCrono();
            if (_volver != null) _volver.gameObject.SetActive(HotspotNavigation.Instancia != null && HotspotNavigation.Instancia.PuedeVolver && !HayModal);
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            bool cine = CinematicaIntro.Instancia != null && CinematicaIntro.Instancia.Reproduciendo;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && !cine) Escape();
            if (kb != null && DialogoAbierto && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) && _dlgContinuar.gameObject.activeSelf) _dlgAvanzar?.Invoke();
#endif
        }

        /// <summary>Escape / botón atrás de Android: cierra lo último abierto o abre la pausa.</summary>
        public void Escape()
        {
            if (InspeccionAbierta) { CerrarInspeccion(); return; }
            if (_panelTutorial.activeSelf) { CerrarTutorial(); return; }
            foreach (var m in new[] { _panelAtaque, _panelAjustes, _panelCreditos, _panelEvidencias, _panelMinijuego, _panelDecision, _panelPausa })
                if (m.activeSelf) { CerrarModal(m); return; }
            if (DialogoAbierto || ResultadosAbiertos) return;
            AbrirPausa();
        }

        void ActualizarCrono()
        {
            if (_crono == null) return;
            var r = IncidentTimer.Calcular();
            _crono.text = IncidentTimer.Formatear(r.minutosPerdidos);
            _crono.color = r.fondosRetenidos ? UIKit.Verde : r.primerDiaCorrecto >= 0 ? UIKit.Cian : UIKit.Ambar;
            string modo = SesionIncidente.Modo == ModoJuego.Ataque ? "Reconstrucción (ataque)" : "Tu plan (defensa)";
            string hora = r.horaEsSimulacion ? "hora de simulación" : "hora del caso: 9:11 a. m.";
            _cronoDetalle.text = $"{modo} · {hora}";
        }

        public void Refrescar()
        {
            if (_capitulo == null) return;
            var sm = StoryManager.Instancia;
            int c = GameManager.Progreso.capituloActual;
            var cap = Guion.Capitulo(Mathf.Min(c, 4));
            if (GameManager.ExploracionLibre)
            {
                _capitulo.text = "EXPLORACIÓN LIBRE";
                _objetivo.text = "Recorre el banco e inspecciona lo que quieras.";
            }
            else if (c >= 5)
            {
                _capitulo.text = "INVESTIGACIÓN COMPLETADA";
                _objetivo.text = "Revisa el resultado o repite un capítulo desde la pausa.";
            }
            else if (cap != null)
            {
                _capitulo.text = $"{cap.titulo.ToUpperInvariant()} · {cap.fechaCaso}";
                var o = sm != null ? sm.ObjetivoActual : null;
                int hechos = cap.objetivos.Count(x => !x.opcional && GameManager.Progreso.objetivos.Contains(x.id));
                int total = cap.objetivos.Count(x => !x.opcional);
                _objetivo.text = o != null ? $"► {o.texto}  <color=#{UIKit.Hex(UIKit.GrisClaro)}>({hechos}/{total})</color>" : "Capítulo completado.";
                var guia = GuiaNarrada.Instancia;
                if (guia != null && guia.TextoTutorial != null) _objetivo.text = $"► {guia.TextoTutorial}  <color=#{UIKit.Hex(UIKit.GrisClaro)}>(tutorial)</color>";
            }
            if (_evidencias != null) _evidencias.text = $"Evidencias\n{EvidenceManager.Cantidad}/{EvidenceManager.Total}";
            if (_panelEvidencias != null && _panelEvidencias.activeSelf) DibujarEvidencias();
            if (_repetir != null) _repetir.gameObject.SetActive(!GameManager.ExploracionLibre && c < 5 && Ajustes.GuiaNarrada);
        }

        // ------------------------------------------------------------------
        // Superposiciones públicas
        public IEnumerator Fundido(float objetivo, float duracion)
        {
            _fundido.transform.SetAsLastSibling();
            _fundido.raycastTarget = objetivo > 0.5f;
            float a0 = _fundido.color.a, t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / Mathf.Max(0.01f, duracion);
                _fundido.color = new Color(0, 0, 0, Mathf.Lerp(a0, objetivo, t));
                yield return null;
            }
            _fundido.color = new Color(0, 0, 0, objetivo);
            _fundido.raycastTarget = objetivo > 0.5f;
        }

        public void MostrarTituloCapitulo(Capitulo cap)
        {
            if (cap == null) return;
            _tituloA.text = cap.titulo.ToUpperInvariant();
            _tituloB.text = cap.subtitulo;
            _tituloC.text = (cap.indice == 0 ? "" : "Hecho del caso: ") + cap.hechoDelCaso;
            StopCoroutine(nameof(AnimarTitulo));
            StartCoroutine(nameof(AnimarTitulo));
            Refrescar();
        }

        IEnumerator AnimarTitulo()
        {
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.5f) { _tituloGrupo.alpha = t; yield return null; }
            _tituloGrupo.alpha = 1f;
            yield return new WaitForSecondsRealtime(3.6f);
            for (float t = 1; t > 0f; t -= Time.unscaledDeltaTime / 0.8f) { _tituloGrupo.alpha = t; yield return null; }
            _tituloGrupo.alpha = 0f;
        }

        public void Notificacion(string texto, Color color)
        {
            var p = UIKit2.Panel("Toast", _toasts, new Color(0.03f, 0.12f, 0.15f, 0.92f));
            p.raycastTarget = false;
            UIKit2.Tam(p, 64);
            var barra = UIKit.Panel("Barra", p.transform, color);
            barra.raycastTarget = false;
            UIKit.Anclar(barra.rectTransform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(10, 12), new Vector2(18, -12));
            var t = UIKit.Label("Texto", p.transform, texto, 24, UIKit.Blanco, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit2.Estirar(t.rectTransform, 32, 4, 16, 4);
            StartCoroutine(VidaToast(p.gameObject));
        }

        IEnumerator VidaToast(GameObject go)
        {
            var g = go.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.25f) { g.alpha = t; yield return null; }
            yield return new WaitForSecondsRealtime(3f);
            for (float t = 1; t > 0; t -= Time.unscaledDeltaTime / 0.5f) { g.alpha = t; yield return null; }
            Destroy(go);
        }

        public void Aviso(string texto)
        {
            _aviso.text = texto;
            _avisoHasta = Time.unscaledTime + 3.2f;
        }

        /// <summary>Subtítulo de un sonido (accesibilidad), si los subtítulos están activos.</summary>
        public void SubtituloSonido(string texto)
        {
            if (!Ajustes.Subtitulos) return;
            _subtitulo.text = texto;
            _subtituloHasta = Time.unscaledTime + 3f;
        }

        // ------------------------------------------------------------------
        // Diálogo
        public void MostrarDialogo(string hablante, string texto, List<OpcionDialogo> opciones, Action avanzar, Action<int> elegir)
        {
            _dialogo.SetActive(true);
            _dialogo.transform.SetAsLastSibling();
            _dlgHablante.text = hablante;
            _dlgTexto.text = texto;
            _dlgAvanzar = avanzar;
            _dlgElegir = elegir;
            for (int i = _dlgOpciones.childCount - 1; i >= 0; i--) Destroy(_dlgOpciones.GetChild(i).gameObject);
            bool hayOpciones = opciones != null && opciones.Count > 0;
            if (hayOpciones)
                for (int i = 0; i < opciones.Count; i++)
                {
                    int k = i;
                    var b = UIKit2.Boton("Opcion_" + i, _dlgOpciones, opciones[i].texto, UIKit.PetroleoClaro, 22);
                    b.onClick.AddListener(() => _dlgElegir?.Invoke(k));
                }
            UIKit.SetBotonTexto(_dlgContinuar, hayOpciones ? "Seguir ►" : "Continuar ►");
        }

        public void OcultarDialogo() => _dialogo.SetActive(false);

        // ------------------------------------------------------------------
        // Inspección
        public void AbrirInspeccion(InteractableObject obj, Action alCerrar)
        {
            _insCerrar = alCerrar;
            _insTitulo.text = obj.nombre;
            var ev = EvidenceManager.Buscar(obj.evidenciaId);
            if (ev != null)
            {
                _insEtiqueta.text = ev.esHechoDelCaso ? "EVIDENCIA · HECHO DEL CASO" : "EVIDENCIA · MATERIAL SIMULADO";
                _insEtiqueta.color = ev.esHechoDelCaso ? UIKit.Ambar : UIKit.Cian;
                _insTexto.text = $"<b>{ev.titulo}</b>\n{ev.descripcion}\n\n{obj.descripcion}";
            }
            else
            {
                _insEtiqueta.text = "OBJETO";
                _insEtiqueta.color = UIKit.Cian;
                _insTexto.text = obj.descripcion;
            }
            _inspeccion.SetActive(true);
            _inspeccion.transform.SetAsLastSibling();
        }

        public void CerrarInspeccion()
        {
            if (!InspeccionAbierta) return;
            _inspeccion.SetActive(false);
            var cb = _insCerrar;
            _insCerrar = null;
            cb?.Invoke();
            Refrescar();
        }

        // ------------------------------------------------------------------
        // Evidencias
        public void AbrirEvidencias()
        {
            DibujarEvidencias();
            AbrirModal(_panelEvidencias);
        }

        void DibujarEvidencias()
        {
            Limpiar(_evContenido);
            var cab = UIKit.Label("Resumen", _evContenido, $"Has registrado {EvidenceManager.Cantidad} de {EvidenceManager.Total} evidencias. Las tarjetas AR y la exploración comparten este registro.", 24, UIKit.GrisClaro);
            string[] dias = { "Prólogo", "Viernes 5", "Sábado 6", "Lunes 8", "Martes 9" };
            for (int d = -1; d < 4; d++)
            {
                var grupo = EvidenceManager.Catalogo.Where(e => e.dia == d).ToList();
                UIKit.Label("Dia_" + d, _evContenido, dias[d + 1].ToUpperInvariant(), 26, UIKit.Cian, TextAnchor.MiddleLeft, FontStyle.Bold);
                foreach (var e in grupo)
                {
                    bool tiene = EvidenceManager.Tiene(e.id);
                    var card = UIKit2.Panel("Ev_" + e.id, _evContenido, tiene ? UIKit.PetroleoClaro : new Color(1, 1, 1, 0.06f));
                    UIKit2.Vertical(card.gameObject, 16, 4);
                    string rel = e.relevancia == Relevancia.Clave ? "CLAVE" : e.relevancia == Relevancia.Apoyo ? "APOYO" : "CONTEXTO";
                    string fuente = e.esHechoDelCaso ? "hecho del caso" : "simulación";
                    var t = UIKit.Label("Texto", card.transform, tiene
                        ? $"<b>{e.titulo}</b>  <size=18><color=#{UIKit.Hex(UIKit.Ambar)}>{rel}</color> · {fuente}</size>\n<size=22>{e.descripcion}</size>"
                        : "<i>Pista sin descubrir</i>", 25, tiene ? UIKit.Blanco : UIKit.GrisClaro);
                    t.supportRichText = true;
                }
            }
        }

        // ------------------------------------------------------------------
        // Decisión (acción, responsable y plazo del día)
        int _decDia = -1;
        readonly int[] _decSel = { -1, -1, -1 };
        Action<bool> _decAlTerminar;
        Action _decAlCerrar;
        string _decMensaje;
        bool _decOk, _decConfirmada;
        int _decMinutosAntes;

        public void AbrirDecision(int dia, Action<bool> alTerminar)
        {
            SesionIncidente.AsegurarInicializada();
            if (dia < 0 || dia >= SesionIncidente.Escenario.dias.Count) return;
            if (SesionIncidente.Modo != ModoJuego.Defensa) SesionIncidente.SetModo(ModoJuego.Defensa);
            _decDia = dia;
            var dec = SesionIncidente.Decisiones[dia];
            _decSel[0] = dec.accion; _decSel[1] = dec.responsable; _decSel[2] = dec.plazo;
            _decAlTerminar = alTerminar;
            _decAlCerrar = null;
            _decMensaje = null;
            _decConfirmada = false;
            Titulo(_panelDecision).text = "Decisión · " + SesionIncidente.Escenario.dias[dia].fecha;
            DibujarDecision();
            AbrirModal(_panelDecision);
            _decScroll.verticalNormalizedPosition = 1f;
        }

        public void SeleccionarOpcion(int grupo, int opcion)
        {
            if (_decConfirmada) return;
            _decSel[grupo] = opcion;
            AudioManager.Reproducir(SonidoId.Clic);
            DibujarDecision();
        }

        public void ConfirmarDecision()
        {
            if (_decDia < 0 || _decSel.Any(s => s < 0)) return;
            var esc = SesionIncidente.Escenario;
            var d = esc.dias[_decDia];
            _decMinutosAntes = IncidentTimer.Calcular(ModoJuego.Defensa).minutosPerdidos;
            var fallos = new List<string>();
            if (!d.acciones[_decSel[0]].correcta) fallos.Add("la acción");
            if (!d.responsables[_decSel[1]].correcta) fallos.Add("el responsable");
            if (!d.plazos[_decSel[2]].correcta) fallos.Add("el plazo");
            _decOk = fallos.Count == 0;
            var p = GameManager.Progreso;
            if (p.intentosDecision[_decDia] == 0) p.aciertoPrimerIntento[_decDia] = _decOk;
            p.intentosDecision[_decDia]++;
            SesionIncidente.Decidir(_decDia, _decSel[0], _decSel[1], _decSel[2]);
            if (_decOk) GameManager.RegistrarDefensa(d.id);
            _decMensaje = _decOk
                ? "Decisión eficaz. " + d.cambioDefensa
                : "La secuencia no cambia: revisa " + string.Join(", ", fallos) + ". " + d.loQueOcurrio;
            _decConfirmada = true;
            AudioManager.Reproducir(_decOk ? SonidoId.Exito : SonidoId.Error);
            Narrador.Decir((_decOk ? "dec_ok_" : "dec_mal_") + _decDia);
            DibujarDecision();
            _decScroll.verticalNormalizedPosition = 0f;
        }

        void Reconsiderar()
        {
            _decConfirmada = false;
            _decMensaje = null;
            DibujarDecision();
            _decScroll.verticalNormalizedPosition = 1f;
        }

        public void TerminarDecision()
        {
            bool ok = _decOk;
            var cb = _decAlTerminar;
            _decAlTerminar = null;
            _panelDecision.SetActive(false);
            cb?.Invoke(ok);
            Refrescar();
        }

        void DibujarDecision()
        {
            Limpiar(_decContenido);
            var d = SesionIncidente.Escenario.dias[_decDia];
            Caja(_decContenido, $"<b>Hecho del caso · {d.fecha}</b>\n{d.evidenciaAtaque}", UIKit.Ambar, UIKit.TextoOscuro);
            var pistas = EvidenceManager.Catalogo.Where(e => e.dia == _decDia && EvidenceManager.Tiene(e.id)).Select(e => "• " + e.titulo).ToList();
            UIKit.Label("Pistas", _decContenido, pistas.Count > 0 ? "Tus pistas:\n" + string.Join("\n", pistas) : "Aún no tienes pistas de este día: explorar ayuda a decidir.", 23, UIKit.GrisClaro);
            Grupo(0, "¿Qué acción?", d.acciones);
            Grupo(1, "¿Quién la ejecuta?", d.responsables);
            Grupo(2, "¿En qué plazo?", d.plazos);

            if (!_decConfirmada)
            {
                bool listo = _decSel.All(s => s >= 0);
                var b = UIKit2.Boton("Confirmar", _decContenido, listo ? "Confirmar decisión" : "Elige acción, responsable y plazo", listo ? UIKit.Verde : UIKit.GrisInactivo, 28);
                b.interactable = listo;
                UIKit2.Tam(b, 76);
                b.onClick.AddListener(ConfirmarDecision);
            }
            else
            {
                Caja(_decContenido, (_decOk ? "[OK] " : "[!] ") + _decMensaje, _decOk ? UIKit.Verde : UIKit.Ambar, _decOk ? UIKit.Blanco : UIKit.TextoOscuro);
                Caja(_decContenido, CadenaAtaque.TextoDia(_decDia), new Color(0.05f, 0.2f, 0.25f, 1f), UIKit.Blanco);
                var r = IncidentTimer.Calcular(ModoJuego.Defensa);
                string cambio = r.minutosPerdidos < _decMinutosAntes
                    ? $"Consecuencia: el tiempo perdido baja de {IncidentTimer.Formatear(_decMinutosAntes)} a {IncidentTimer.Formatear(r.minutosPerdidos)}. Congelamiento: {r.momento}."
                    : $"Consecuencia: el tiempo perdido sigue en {IncidentTimer.Formatear(r.minutosPerdidos)}. Congelamiento: {r.momento}.";
                UIKit.Label("Consecuencia", _decContenido, cambio, 24, r.minutosPerdidos < _decMinutosAntes ? UIKit.Cian : UIKit.Ambar, TextAnchor.MiddleLeft, FontStyle.Bold);
                var fila = UIKit.Rect("Botones", _decContenido);
                UIKit2.Horizontal(fila.gameObject, 0, 14);
                UIKit2.Tam(fila, 80);
                if (!_decOk)
                {
                    var re = UIKit2.Boton("Reconsiderar", fila, "Reconsiderar", UIKit.PetroleoClaro, 26);
                    re.onClick.AddListener(Reconsiderar);
                }
                var cont = UIKit2.Boton("Continuar", fila, _decOk ? "Continuar" : "Seguir con esta decisión", _decOk ? UIKit.Verde : UIKit.GrisBoton, 26);
                cont.onClick.AddListener(TerminarDecision);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(_decContenido);
        }

        void Grupo(int grupo, string titulo, List<OpcionDecision> opciones)
        {
            UIKit.Label("Titulo_" + grupo, _decContenido, titulo, 27, UIKit.Cian, TextAnchor.MiddleLeft, FontStyle.Bold);
            for (int i = 0; i < opciones.Count; i++)
            {
                bool sel = _decSel[grupo] == i;
                var b = UIKit2.Boton($"Opcion_{grupo}_{i}", _decContenido, (sel ? "● " : "○ ") + opciones[i].texto, sel ? UIKit.PetroleoClaro : UIKit.GrisBoton, 24);
                var t = b.GetComponentInChildren<Text>();
                t.alignment = TextAnchor.MiddleLeft;
                t.fontStyle = sel ? FontStyle.Bold : FontStyle.Normal;
                UIKit2.Vertical(b.gameObject, 16, 0).childAlignment = TextAnchor.MiddleLeft;
                UIKit2.Tam(b, 66);
                b.interactable = !_decConfirmada || sel;
                int g = grupo, o = i;
                b.onClick.AddListener(() => SeleccionarOpcion(g, o));
            }
        }

        static void Caja(RectTransform parent, string texto, Color fondo, Color fg)
        {
            var img = UIKit2.Panel("Caja", parent, fondo);
            UIKit2.Vertical(img.gameObject, 18, 0);
            var t = UIKit.Label("Texto", img.transform, texto, 25, fg);
            t.supportRichText = true;
        }

        static void Limpiar(RectTransform rt)
        {
            for (int i = rt.childCount - 1; i >= 0; i--)
            {
                var c = rt.GetChild(i).gameObject;
                c.SetActive(false);
                Destroy(c);
            }
        }

        // ------------------------------------------------------------------
        // Minijuegos: ordenar tarjetas y asignar responsables (selección táctil accesible)
        Minijuego _mj;
        Action<int> _mjAlTerminar;
        int _mjErrores, _mjFase;
        readonly List<int> _mjColocadas = new List<int>();
        List<int> _mjBarajadas;
        int[] _mjAsignado;
        string _mjFeedback; bool _mjFeedbackOk;
        HashSet<int> _mjMalAsignadas = new HashSet<int>();

        public void AbrirMinijuego(string id, Action<int> alTerminar)
        {
            if (!Guion.Minijuegos.TryGetValue(id ?? "", out _mj)) return;
            _mjAlTerminar = alTerminar;
            _mjErrores = 0;
            _mjColocadas.Clear();
            _mjFase = _mj.responsables.Count > 0 ? 0 : 1;
            _mjAsignado = Enumerable.Repeat(-1, _mj.ordenCorrecto.Count).ToArray();
            _mjMalAsignadas.Clear();
            var rnd = new System.Random(id.GetHashCode());
            _mjBarajadas = Enumerable.Range(0, _mj.ordenCorrecto.Count).OrderBy(_ => rnd.Next()).ToList();
            // Evita que el orden barajado coincida con el correcto.
            if (_mjBarajadas.SequenceEqual(Enumerable.Range(0, _mjBarajadas.Count))) _mjBarajadas.Reverse();
            _mjFeedback = null;
            Titulo(_panelMinijuego).text = _mj.titulo;
            DibujarMinijuego();
            AbrirModal(_panelMinijuego);
        }

        /// <summary>Coloca la tarjeta en el siguiente hueco; si no es la correcta, cuenta un error y explica.</summary>
        public bool ColocarTarjeta(int indice)
        {
            if (_mj == null || _mjFase != 1 || _mjColocadas.Contains(indice)) return false;
            int esperado = _mjColocadas.Count;
            if (indice == esperado)
            {
                _mjColocadas.Add(indice);
                _mjFeedback = $"Bien: «{_mj.ordenCorrecto[indice].titulo}» va en el paso {esperado + 1}.";
                _mjFeedbackOk = true;
                AudioManager.Reproducir(SonidoId.Notificacion);
            }
            else
            {
                _mjErrores++;
                _mjFeedback = $"Todavía no: antes de «{_mj.ordenCorrecto[indice].titulo}» hay que «{_mj.ordenCorrecto[esperado].titulo.ToLowerInvariant()}».";
                _mjFeedbackOk = false;
                AudioManager.Reproducir(SonidoId.Error);
            }
            if (_mjColocadas.Count == _mj.ordenCorrecto.Count) { _mjFase = 2; AudioManager.Reproducir(SonidoId.Exito); }
            DibujarMinijuego();
            return indice == esperado;
        }

        public void AsignarResponsable(int tarea, int responsable)
        {
            if (_mj == null || _mjFase != 0) return;
            _mjAsignado[tarea] = responsable;
            _mjMalAsignadas.Remove(tarea);
            AudioManager.Reproducir(SonidoId.Clic);
            DibujarMinijuego();
        }

        public bool ComprobarAsignacion()
        {
            if (_mj == null || _mjFase != 0 || _mjAsignado.Any(a => a < 0)) return false;
            _mjMalAsignadas.Clear();
            for (int i = 0; i < _mjAsignado.Length; i++)
                if (_mjAsignado[i] != _mj.responsableCorrecto[i]) _mjMalAsignadas.Add(i);
            if (_mjMalAsignadas.Count == 0)
            {
                _mjFase = 1;
                _mjFeedback = "Responsables correctos. Ahora ordena las tareas.";
                _mjFeedbackOk = true;
                AudioManager.Reproducir(SonidoId.Exito);
            }
            else
            {
                _mjErrores += _mjMalAsignadas.Count;
                _mjFeedback = $"Hay {_mjMalAsignadas.Count} asignación(es) que no corresponden al rol. Cada tarea necesita a quien tiene la autoridad y el conocimiento para ejecutarla.";
                _mjFeedbackOk = false;
                AudioManager.Reproducir(SonidoId.Error);
            }
            DibujarMinijuego();
            return _mjMalAsignadas.Count == 0;
        }

        public void TerminarMinijuego()
        {
            var cb = _mjAlTerminar;
            _mjAlTerminar = null;
            _panelMinijuego.SetActive(false);
            cb?.Invoke(_mjErrores);
            Refrescar();
        }

        void DibujarMinijuego()
        {
            Limpiar(_mjContenido);
            UIKit.Label("Instruccion", _mjContenido, _mj.instruccion, 26, UIKit.GrisClaro);

            if (_mjFase == 0)
            {
                for (int i = 0; i < _mj.ordenCorrecto.Count; i++)
                {
                    var fila = UIKit2.Panel("Tarea_" + i, _mjContenido, _mjMalAsignadas.Contains(i) ? new Color(0.45f, 0.3f, 0.05f, 1f) : new Color(1, 1, 1, 0.07f));
                    UIKit2.Vertical(fila.gameObject, 14, 8);
                    UIKit.Label("Tarea", fila.transform, $"<b>{_mj.ordenCorrecto[i].titulo}</b>", 25, UIKit.Blanco).supportRichText = true;
                    var opciones = UIKit.Rect("Responsables", fila.transform);
                    var grid = opciones.gameObject.AddComponent<GridLayoutGroup>();
                    grid.cellSize = new Vector2(330, 58); grid.spacing = new Vector2(10, 8);
                    grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 4;
                    UIKit2.Tam(opciones, 60);
                    for (int r = 0; r < _mj.responsables.Count; r++)
                    {
                        bool sel = _mjAsignado[i] == r;
                        var b = UIKit2.Boton("Resp_" + r, opciones, _mj.responsables[r], sel ? UIKit.PetroleoClaro : UIKit.GrisBoton, 19);
                        b.GetComponentInChildren<Text>().fontStyle = sel ? FontStyle.Bold : FontStyle.Normal;
                        int t = i, rr = r;
                        b.onClick.AddListener(() => AsignarResponsable(t, rr));
                    }
                }
                bool listo = _mjAsignado.All(a => a >= 0);
                var c = UIKit2.Boton("Comprobar", _mjContenido, listo ? "Comprobar responsables" : "Asigna un responsable a cada tarea", listo ? UIKit.Verde : UIKit.GrisInactivo, 27);
                c.interactable = listo;
                UIKit2.Tam(c, 74);
                c.onClick.AddListener(() => ComprobarAsignacion());
            }
            else
            {
                // Huecos del orden
                var huecos = UIKit.Rect("Huecos", _mjContenido);
                UIKit2.Horizontal(huecos.gameObject, 0, 12);
                UIKit2.Tam(huecos, 130);
                for (int s = 0; s < _mj.ordenCorrecto.Count; s++)
                {
                    bool lleno = s < _mjColocadas.Count;
                    var h = UIKit2.Panel("Hueco_" + s, huecos, lleno ? UIKit.Verde : new Color(1, 1, 1, 0.08f));
                    var t = UIKit.Label("Texto", h.transform, lleno ? $"{s + 1}. {_mj.ordenCorrecto[_mjColocadas[s]].titulo}" : $"Paso {s + 1}", 22, lleno ? UIKit.Blanco : UIKit.GrisClaro, TextAnchor.MiddleCenter, FontStyle.Bold);
                    UIKit2.Estirar(t.rectTransform, 10, 6, 10, 6);
                }
                if (_mjFase == 1)
                {
                    UIKit.Label("Disponibles", _mjContenido, "Tarjetas disponibles (toca la que va en el siguiente paso):", 22, UIKit.Cian, TextAnchor.MiddleLeft, FontStyle.Bold);
                    foreach (int k in _mjBarajadas)
                    {
                        if (_mjColocadas.Contains(k)) continue;
                        var card = _mj.ordenCorrecto[k];
                        var b = UIKit2.Boton("Tarjeta_" + k, _mjContenido, $"<b>{card.titulo}</b>\n<size=20>{card.detalle}</size>", UIKit.PetroleoClaro, 25);
                        var tx = b.GetComponentInChildren<Text>();
                        tx.supportRichText = true; tx.alignment = TextAnchor.MiddleLeft; tx.fontStyle = FontStyle.Normal;
                        UIKit2.Vertical(b.gameObject, 18, 0);
                        UIKit2.Tam(b, 96);
                        int kk = k;
                        b.onClick.AddListener(() => ColocarTarjeta(kk));
                    }
                }
            }
            if (_mjFeedback != null)
                Caja(_mjContenido, _mjFeedback, _mjFeedbackOk ? new Color(0.12f, 0.45f, 0.25f, 1f) : UIKit.Ambar, _mjFeedbackOk ? UIKit.Blanco : UIKit.TextoOscuro);
            if (_mjFase == 2)
            {
                Caja(_mjContenido, $"<b>Secuencia completa.</b> {_mj.explicacion}\nErrores: {_mjErrores}. Puedes repetir el capítulo para mejorar.", UIKit.PetroleoClaro, UIKit.Blanco);
                var fin = UIKit2.Boton("Terminar", _mjContenido, "Continuar", UIKit.Verde, 28);
                UIKit2.Tam(fin, 76);
                fin.onClick.AddListener(TerminarMinijuego);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(_mjContenido);
        }

        // ------------------------------------------------------------------
        // Pausa, ajustes, créditos, tutorial
        void ConstruirPausa()
        {
            _panelPausa = Modal("Panel_Pausa", "Pausa", new Vector2(0.32f, 0.1f), new Vector2(0.68f, 0.9f), out var cuerpo);
            var c = UIKit2.Scroll(cuerpo, out _);
            void B(string t, Action a, Color col) { var b = UIKit2.Boton("B_" + t, c, t, col, 28); UIKit2.Tam(b, 74); b.onClick.AddListener(() => a()); }
            B("Reanudar", () => CerrarModal(_panelPausa), UIKit.Verde);
            B("Evidencias", () => { CerrarModal(_panelPausa); AbrirEvidencias(); }, UIKit.PetroleoClaro);
            B("Modo ataque · Kill Chain", () => { CerrarModal(_panelPausa); AbrirAtaque(); }, UIKit.PetroleoClaro);
            B("Cambiar vista: ataque / defensa", () =>
            {
                var m = SesionIncidente.Modo == ModoJuego.Ataque ? ModoJuego.Defensa : ModoJuego.Ataque;
                SesionIncidente.SetModo(m);
                Aviso(m == ModoJuego.Ataque ? "Modo ataque: ves la reconstrucción de lo que ocurrió." : "Modo defensa: ves el efecto de tus decisiones.");
            }, UIKit.PetroleoClaro);
            B("Repetir capítulo actual", () =>
            {
                CerrarModal(_panelPausa);
                int cap = Mathf.Clamp(GameManager.Progreso.capituloActual, 0, 4);
                StoryManager.Instancia?.RepetirCapitulo(cap);
            }, UIKit.PetroleoClaro);
            B("Ver resultado", () => { CerrarModal(_panelPausa); MostrarResultados(); }, UIKit.PetroleoClaro);
            B("Instrucciones", () => { CerrarModal(_panelPausa); MostrarTutorial(); }, UIKit.PetroleoClaro);
            B("Tarjetas AR del caso", () => { CerrarModal(_panelPausa); GameManager.CargarEscena(GameManager.EscenaAR); }, UIKit.PetroleoClaro);
            B("Ajustes", () => AbrirModal(_panelAjustes), UIKit.PetroleoClaro);
            B("Créditos", () => AbrirModal(_panelCreditos), UIKit.PetroleoClaro);
            B("Menú principal", () => GameManager.CargarEscena(GameManager.EscenaMenu), UIKit.GrisBoton);
        }

        public void AbrirPausa()
        {
            if (ResultadosAbiertos) return;
            AbrirModal(_panelPausa);
            Time.timeScale = 0f;
        }

        /// <summary>Contenido de ajustes reutilizable (también lo usa el menú principal).</summary>
        public static void ConstruirAjustes(RectTransform c)
        {
            UIKit.Label("Audio", c, "AUDIO", 24, UIKit.Cian, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit2.Deslizador(c, "General", Ajustes.VolumenGeneral, v => Ajustes.VolumenGeneral = v);
            UIKit2.Deslizador(c, "Narrador", Ajustes.VolumenVoz, v => Ajustes.VolumenVoz = v);
            UIKit2.Deslizador(c, "Música", Ajustes.VolumenMusica, v => Ajustes.VolumenMusica = v);
            UIKit2.Deslizador(c, "Ambiente", Ajustes.VolumenAmbiente, v => Ajustes.VolumenAmbiente = v);
            UIKit2.Deslizador(c, "Efectos", Ajustes.VolumenEfectos, v => Ajustes.VolumenEfectos = v);
            UIKit2.Interruptor(c, "Silenciar todo", () => Ajustes.Silencio, v => Ajustes.Silencio = v);
            UIKit.Label("Camara", c, "CÁMARA Y ACCESIBILIDAD", 24, UIKit.Cian, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit2.Deslizador(c, "Sensibilidad", Ajustes.Sensibilidad, v => Ajustes.Sensibilidad = v, 0.3f, 2f);
            UIKit2.Interruptor(c, "Invertir eje vertical", () => Ajustes.InvertirY, v => Ajustes.InvertirY = v);
            UIKit2.Interruptor(c, "Transición entre puntos", () => Ajustes.TransicionFundido, v => Ajustes.TransicionFundido = v, "fundido breve", "movimiento suave");
            UIKit2.Interruptor(c, "Subtítulos del narrador", () => Ajustes.SubtitulosNarracion, v => Ajustes.SubtitulosNarracion = v);
            UIKit2.Interruptor(c, "Guía narrada", () => Ajustes.GuiaNarrada, v => Ajustes.GuiaNarrada = v);
            UIKit2.Interruptor(c, "Subtítulos de sonidos", () => Ajustes.Subtitulos, v => Ajustes.Subtitulos = v);
        }

        void ConstruirTutorial()
        {
            _panelTutorial = Modal("Panel_Tutorial", "Cómo se juega", new Vector2(0.22f, 0.12f), new Vector2(0.78f, 0.88f), out var cuerpo, false);
            var c = UIKit2.Scroll(cuerpo, out _);
            var t = UIKit.Label("Texto", c, TextosApp.Instrucciones, 26, UIKit.Blanco, TextAnchor.UpperLeft);
            t.supportRichText = true;
            var b = UIKit2.Boton("Entendido", c, "Entendido", UIKit.Verde, 30);
            UIKit2.Tam(b, 80);
            b.onClick.AddListener(CerrarTutorial);
        }

        public void MostrarTutorial() => AbrirModal(_panelTutorial);

        void CerrarTutorial()
        {
            _panelTutorial.SetActive(false);
            GameManager.Progreso.tutorialVisto = true;
            GameManager.Guardar();
            Refrescar();
        }

        // ------------------------------------------------------------------
        // Resultados finales
        public void MostrarResultados()
        {
            Limpiar(_resContenido);
            var at = ResultsManager.Ataque;
            var de = ResultsManager.Defensa;
            var p = GameManager.CalcularPuntuacion();

            var tit = UIKit.Label("Titular", _resContenido, ResultsManager.Titular(), 34, de.fondosRetenidos ? UIKit.Verde : UIKit.Ambar, TextAnchor.MiddleLeft, FontStyle.Bold);
            var estrellas = UIKit.Label("Estrellas", _resContenido, $"Estrellas {new string('●', p.estrellas)}{new string('○', 3 - p.estrellas)} ({p.estrellas} de 3)  ·  Puntuación {p.total}/100", 30, UIKit.Ambar, TextAnchor.MiddleLeft, FontStyle.Bold);

            var cols = UIKit.Rect("Comparacion", _resContenido);
            UIKit2.Horizontal(cols.gameObject, 0, 16);
            UIKit2.Tam(cols, 250);
            Tarjeta(cols, "MODO ATAQUE · reconstrucción del caso",
                $"Congelamiento: {at.momento}\nTiempo perdido: {IncidentTimer.Formatear(at.minutosPerdidos)}\n<b>Resultado: la orden llega tarde y el dinero sale.</b>", new Color(0.42f, 0.12f, 0.1f, 1f));
            Tarjeta(cols, "MODO DEFENSA · tu plan",
                $"Congelamiento: {de.momento}\nTiempo perdido: {IncidentTimer.Formatear(de.minutosPerdidos)}{(de.horaEsSimulacion ? " (hora de simulación)" : "")}\n<b>Resultado: {(de.fondosRetenidos ? "fondos retenidos desde el viernes; el dinero no sale." : "acciones pendientes; el dinero no queda protegido.")}</b>",
                de.fondosRetenidos ? new Color(0.1f, 0.38f, 0.2f, 1f) : new Color(0.4f, 0.3f, 0.05f, 1f));

            UIKit.Label("PlanTitulo", _resContenido, "PLAN FINAL · ACCIONES, RESPONSABLES Y PLAZOS", 26, UIKit.Cian, TextAnchor.MiddleLeft, FontStyle.Bold);
            int primerFallo = -1, i = 0;
            foreach (var f in ResultsManager.Plan())
            {
                if (!f.correcto && primerFallo < 0) primerFallo = i;
                string marca = f.correcto ? $"<color=#{UIKit.Hex(UIKit.Verde)}>[EFICAZ]</color>" : f.decidido ? $"<color=#{UIKit.Hex(UIKit.Ambar)}>[INSUFICIENTE]</color>" : $"<color=#{UIKit.Hex(UIKit.Ambar)}>[PENDIENTE]</color>";
                string cuerpo = f.decidido
                    ? $"<b>{f.dia}</b>  {marca}\nAcción: {f.accion}\nResponsable: {f.responsable}\nPlazo: {f.plazo}\n<i>{f.porQue}</i>"
                    : $"<b>{f.dia}</b>  {marca}\n<i>{f.porQue}</i>";
                Caja(_resContenido, cuerpo, new Color(1, 1, 1, 0.07f), UIKit.Blanco);
                i++;
            }
            Caja(_resContenido, ResultsManager.Explicacion(), UIKit.PetroleoClaro, UIKit.Blanco);
            UIKit.Label("MarcoTitulo", _resContenido, "KILL CHAIN, NIST Y CONTROL DE CADA DÍA", 26, UIKit.Cian, TextAnchor.MiddleLeft, FontStyle.Bold);
            for (int d = 0; d < CadenaAtaque.Dias.Length; d++)
                Caja(_resContenido, $"<b>{SesionIncidente.Escenario.dias[d].fecha}</b>\n{CadenaAtaque.TextoDia(d)}", new Color(1, 1, 1, 0.07f), UIKit.Blanco);
            Caja(_resContenido, ResultsManager.Leccion + "\n<size=20>Los horarios que no aparecen en el caso se rotulan como datos de simulación; la única hora del caso es la lectura del martes a las 9:11 a. m.</size>", new Color(0.05f, 0.2f, 0.25f, 1f), UIKit.Blanco);

            var fila = UIKit.Rect("Botones", _resContenido);
            var grid = fila.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(380, 76); grid.spacing = new Vector2(14, 12);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 4;
            UIKit2.Tam(fila, 170);
            if (primerFallo >= 0)
            {
                int cap = primerFallo + 1;
                UIKit2.Boton("Repetir", fila, $"Repetir capítulo {cap}", UIKit.Verde, 25).onClick.AddListener(() => StoryManager.Instancia?.RepetirCapitulo(cap));
            }
            UIKit2.Boton("Ataque", fila, "Modo ataque", new Color(0.45f, 0.13f, 0.1f, 1f), 25).onClick.AddListener(() => AbrirAtaque());
            // Reinicio completo: pide un segundo toque para no borrar la partida por accidente.
            var reiniciar = UIKit2.Boton("Reiniciar", fila, "Reiniciar partida", UIKit.GrisBoton, 25);
            bool confirmado = false;
            reiniciar.onClick.AddListener(() =>
            {
                if (!confirmado) { confirmado = true; UIKit.SetBotonTexto(reiniciar, "¿Seguro? Toca otra vez"); return; }
                GameManager.ExploracionLibre = false;
                GameManager.ReiniciarPartida();
                GameManager.CargarEscena(GameManager.EscenaExploracion);
            });
            UIKit2.Boton("Evidencias", fila, "Ver evidencias", UIKit.PetroleoClaro, 25).onClick.AddListener(AbrirEvidencias);
            UIKit2.Boton("Libre", fila, "Exploración libre", UIKit.PetroleoClaro, 25).onClick.AddListener(() => { GameManager.ExploracionLibre = true; GameManager.CargarEscena(GameManager.EscenaExploracion); });
            UIKit2.Boton("AR", fila, "Tarjetas AR del caso", UIKit.PetroleoClaro, 25).onClick.AddListener(() => GameManager.CargarEscena(GameManager.EscenaAR));
            UIKit2.Boton("Menu", fila, "Menú principal", UIKit.GrisBoton, 25).onClick.AddListener(() => GameManager.CargarEscena(GameManager.EscenaMenu));
            UIKit2.Boton("CerrarRes", fila, "Seguir explorando", UIKit.GrisBoton, 25).onClick.AddListener(CerrarResultados);

            AbrirModal(_panelResultados);
            AudioManager.Reproducir(de.fondosRetenidos ? SonidoId.Exito : SonidoId.Alerta);
            Narrador.Decir(de.fondosRetenidos ? "final_ok" : "final_mal");
            LayoutRebuilder.ForceRebuildLayoutImmediate(_resContenido);
            _resScroll.verticalNormalizedPosition = 1f;
        }

        public void CerrarResultados() { if (_panelResultados != null) _panelResultados.SetActive(false); Refrescar(); }

        static void Tarjeta(RectTransform parent, string titulo, string texto, Color fondo)
        {
            var img = UIKit2.Panel("Tarjeta", parent, fondo);
            UIKit2.Vertical(img.gameObject, 20, 8);
            UIKit.Label("Titulo", img.transform, titulo, 24, UIKit.Blanco, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Label("Texto", img.transform, texto, 23, UIKit.Blanco, TextAnchor.UpperLeft).supportRichText = true;
        }

        /// <summary>Texto visible del panel de resultados (para pruebas).</summary>
        public string TextoResultados() => _resContenido == null ? "" : string.Join("\n", _resContenido.GetComponentsInChildren<Text>().Select(t => t.text));
    }

}
