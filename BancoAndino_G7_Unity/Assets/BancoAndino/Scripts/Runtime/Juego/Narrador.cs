using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BancoAndino
{
    /// <summary>
    /// Locutor del juego: una sola voz (NarracionGuion.Voz) para la cinemática, el
    /// tutorial y la guía de cada objetivo. Reproduce los audios incluidos en la app
    /// (Resources/Narracion, sin conexión), muestra subtítulos sincronizados, nunca
    /// superpone dos líneas (interrumpe o encola) y avisa a AudioManager para que la
    /// música y el ambiente bajen mientras habla.
    /// </summary>
    public class Narrador : MonoBehaviour
    {
        static Narrador _instancia;
        public static Narrador Instancia
        {
            get
            {
                if (_instancia == null && Application.isPlaying)
                {
                    _instancia = FindAnyObjectByType<Narrador>();
                    if (_instancia == null) _instancia = new GameObject("Narrador").AddComponent<Narrador>();
                }
                return _instancia;
            }
        }

        /// <summary>Se lanza al terminar (o interrumpirse) una línea, con su id.</summary>
        public static event Action<string> LineaTerminada;

        AudioSource _voz;
        Canvas _lienzo;
        Text _sub;
        Image _fondo;
        LineaNarracion _linea;
        float _inicio;
        readonly Queue<string> _cola = new Queue<string>();
        static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();

        /// <summary>Id de la línea que suena ahora (null si nadie habla).</summary>
        public static string Actual => _instancia != null && _instancia._linea != null ? _instancia._linea.id : null;
        public static bool Hablando => Actual != null;
        /// <summary>Última instrucción de guía (para «Repetir instrucción»).</summary>
        public static string UltimaGuia { get; private set; }
        /// <summary>Texto del subtítulo visible (pruebas y accesibilidad).</summary>
        public static string SubtituloVisible => _instancia != null && _instancia._sub != null ? _instancia._sub.text : "";
        /// <summary>Historial de líneas reproducidas en esta sesión (pruebas).</summary>
        public static readonly List<string> Historial = new List<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarEstatico()
        {
            _instancia = null;
            LineaTerminada = null;
            UltimaGuia = null;
            Historial.Clear();
        }

        void Awake()
        {
            if (_instancia != null && _instancia != this) { Destroy(gameObject); return; }
            _instancia = this;
            DontDestroyOnLoad(gameObject);
            _voz = gameObject.AddComponent<AudioSource>();
            _voz.playOnAwake = false; _voz.loop = false; _voz.spatialBlend = 0f; _voz.priority = 0;
            ConstruirSubtitulos();
            Ajustes.Cambio += AplicarVolumen;
            AplicarVolumen();
        }

        void OnDestroy()
        {
            Ajustes.Cambio -= AplicarVolumen;
            if (_instancia == this) _instancia = null;
        }

        void AplicarVolumen() { if (_voz != null) _voz.volume = Ajustes.VolumenVoz; }

        void ConstruirSubtitulos()
        {
            var go = new GameObject("Lienzo_Narrador", typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(transform, false);
            _lienzo = go.AddComponent<Canvas>();
            _lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            _lienzo.sortingOrder = 60;   // por encima del HUD, los paneles y la cinemática
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.6f;
            var zona = UIKit.Rect("ZonaSegura", go.transform);
            UIKit2.Estirar(zona);
            zona.gameObject.AddComponent<ZonaSegura>();
            _fondo = UIKit.Panel("Fondo_Subtitulo", zona, new Color(0f, 0f, 0f, 0.62f));
            _fondo.raycastTarget = false;
            UIKit.Anclar(_fondo.rectTransform, new Vector2(0.18f, 0f), new Vector2(0.82f, 0f), new Vector2(0, 24), new Vector2(0, 124));
            _sub = UIKit.Label("Subtitulo", _fondo.transform, "", 34, Color.white, TextAnchor.MiddleCenter);
            _sub.raycastTarget = false;
            _sub.resizeTextForBestFit = true; _sub.resizeTextMinSize = 20; _sub.resizeTextMaxSize = 34;
            UIKit2.Estirar(_sub.rectTransform, 24, 6, 24, 6);
            _fondo.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------
        public static LineaNarracion Buscar(string id) => id != null && NarracionGuion.Lineas.TryGetValue(id, out var l) ? l : null;

        public static AudioClip Clip(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (!Clips.TryGetValue(id, out var c) || c == null) { c = Resources.Load<AudioClip>("Narracion/" + id); Clips[id] = c; }
            return c;
        }

        /// <summary>Dice una línea. interrumpir=false la pone en cola si ya hay alguien hablando.</summary>
        public static void Decir(string id, bool interrumpir = true, bool esGuia = false)
        {
            var linea = Buscar(id);
            if (linea == null) { Debug.LogWarning("[BancoAndino] Narración inexistente: " + id); return; }
            if (esGuia) UltimaGuia = id;
            var n = Instancia;
            if (n == null) return;
            if (n._linea != null && n._linea.id == id) return;            // ya suena
            if (n._linea != null && !interrumpir) { if (!n._cola.Contains(id)) n._cola.Enqueue(id); return; }
            if (interrumpir) n._cola.Clear();
            n.Reproducir(linea);
        }

        public static void Encolar(string id) => Decir(id, false);

        public static void Detener()
        {
            if (_instancia == null) return;
            _instancia._cola.Clear();
            _instancia.Terminar();
        }

        public static void RepetirGuia()
        {
            if (!string.IsNullOrEmpty(UltimaGuia)) { var id = UltimaGuia; Detener(); Decir(id, true, true); }
        }

        void Reproducir(LineaNarracion linea)
        {
            if (_linea != null) Terminar(false);
            _linea = linea;
            _inicio = Time.unscaledTime;
            Historial.Add(linea.id);
            var clip = Clip(linea.id);
            _voz.Stop();
            if (clip != null) { _voz.clip = clip; _voz.Play(); }
            ActualizarSubtitulo(0f);
        }

        void Terminar(bool siguiente = true)
        {
            if (_linea == null) return;
            var id = _linea.id;
            _linea = null;
            _voz.Stop();
            _sub.text = "";
            _fondo.gameObject.SetActive(false);
            LineaTerminada?.Invoke(id);
            if (siguiente && _cola.Count > 0)
            {
                var sig = Buscar(_cola.Dequeue());
                if (sig != null) Reproducir(sig);
            }
        }

        void Update()
        {
            if (_linea == null) return;
            // Reloj real (no depende de Time.timeScale): sigue sonando con el juego en pausa.
            float t = Time.unscaledTime - _inicio;
            if (t >= _linea.duracion + 0.25f) { Terminar(); return; }
            ActualizarSubtitulo(t);
        }

        void ActualizarSubtitulo(float t)
        {
            string texto = "";
            if (Ajustes.SubtitulosNarracion && _linea != null)
                foreach (var c in _linea.cues)
                    if (t >= c.inicio - 0.05f && t <= c.fin + 0.35f) { texto = c.texto; break; }
            if (_sub.text != texto) _sub.text = texto;
            bool ver = !string.IsNullOrEmpty(texto);
            if (ver)
            {
                // En la escena AR la fila de días ocupa la parte inferior: el subtítulo sube por encima.
                bool ar = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == GameManager.EscenaAR;
                float y0 = ar ? 190f : 24f;
                var rt = _fondo.rectTransform;
                if (!Mathf.Approximately(rt.offsetMin.y, y0)) UIKit.Anclar(rt, new Vector2(0.18f, 0f), new Vector2(0.82f, 0f), new Vector2(0, y0), new Vector2(0, y0 + 100));
            }
            if (_fondo.gameObject.activeSelf != ver) _fondo.gameObject.SetActive(ver);
        }
    }
}
