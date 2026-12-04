using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BancoAndino
{
    /// <summary>
    /// Guía narrada e interactiva. El mismo locutor de la cinemática orienta al
    /// jugador durante todo el juego:
    /// - Prólogo (primera vez): «arrastra para mirar» → confirma el giro → «toca el
    ///   punto iluminado» → confirma el desplazamiento → «habla con Carmen» →
    ///   «inspecciona el expediente» (explica la vista de inspección) → Operaciones.
    /// - Capítulos 1 a 4: presenta el día y dice cada objetivo cuando pasa a ser el
    ///   actual. Solo avanza cuando el jugador completa la acción correspondiente.
    /// - «Repetir instrucción» vuelve a decir el objetivo actual.
    /// No superpone audios: Narrador interrumpe la línea anterior.
    /// </summary>
    public class GuiaNarrada : MonoBehaviour
    {
        public static GuiaNarrada Instancia { get; private set; }

        public enum Paso { Ninguno, Mirar }
        public Paso PasoTutorial { get; private set; }
        [Tooltip("Grados que hay que girar la vista para confirmar el paso «mirar».")]
        public float gradosParaConfirmar = 35f;
        public float esperaTrasTitulo = 1.3f;

        float _giroAcumulado, _yawPrevio;
        bool _inspeccionExplicada;
        Coroutine _pendiente;

        /// <summary>Objetivo → línea del narrador que lo explica (el resto usa «obj_&lt;id&gt;»).</summary>
        static readonly Dictionary<string, string> LineaDeObjetivo = new Dictionary<string, string>
        {
            ["ir_recepcion"] = "tut_mover",
            ["hablar_carmen"] = "tut_hablar",
            ["revisar_expediente"] = "tut_expediente",
            ["hablar_hugo"] = "cap_1",
            ["ir_monitoreo"] = "cap_2",
            ["ir_crisis"] = "cap_3",
            ["revisar_reloj"] = "cap_4",
        };

        public static string LineaPara(string objetivo)
        {
            if (string.IsNullOrEmpty(objetivo)) return null;
            if (LineaDeObjetivo.TryGetValue(objetivo, out var id)) return id;
            id = "obj_" + objetivo;
            return NarracionGuion.Lineas.ContainsKey(id) ? id : null;
        }

        /// <summary>Texto de ayuda del paso de tutorial en curso (lo muestra el HUD en lugar del objetivo).</summary>
        public string TextoTutorial => PasoTutorial == Paso.Mirar ? "Arrastra el mouse o un dedo para mirar a tu alrededor" : null;

        bool Activa => Ajustes.GuiaNarrada && !GameManager.ExploracionLibre;

        void Awake() => Instancia = this;

        void OnEnable()
        {
            var sm = GetComponent<StoryManager>();
            if (sm == null) sm = StoryManager.Instancia;
            if (sm != null) { sm.CapituloIniciado += AlIniciarCapitulo; sm.ObjetivoCompletado += AlCompletar; }
        }

        void OnDisable()
        {
            var sm = GetComponent<StoryManager>();
            if (sm == null) sm = StoryManager.Instancia;
            if (sm != null) { sm.CapituloIniciado -= AlIniciarCapitulo; sm.ObjetivoCompletado -= AlCompletar; }
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        // ------------------------------------------------------------------
        void AlIniciarCapitulo(int c)
        {
            if (!Activa || c >= 5) return;
            Reprogramar(InicioCapitulo(c));
        }

        IEnumerator InicioCapitulo(int c)
        {
            yield return new WaitForSecondsRealtime(esperaTrasTitulo);
            var sm = StoryManager.Instancia;
            if (sm == null) yield break;
            var o = sm.ObjetivoActual;
            if (c == 0 && !GameManager.Progreso.tutorialVisto && o != null && o.id == "ir_recepcion")
            {
                PasoTutorial = Paso.Mirar;
                _giroAcumulado = 0f;
                _yawPrevio = CameraController.Instancia != null ? CameraController.Instancia.Yaw : 0f;
                Narrador.Decir("tut_mirar", true, true);
                UIManager.Instancia?.Refrescar();
                yield break;
            }
            NarrarObjetivo();
        }

        void AlCompletar(string id)
        {
            if (!Activa) return;
            if (PasoTutorial == Paso.Mirar) PasoTutorial = Paso.Ninguno;   // avanzó sin girar: no se insiste
            if (id == "revisar_expediente" && !GameManager.Progreso.tutorialVisto)
            {
                GameManager.Progreso.tutorialVisto = true;
                GameManager.Guardar();
            }
            var sm = StoryManager.Instancia;
            if (sm == null) return;
            if (sm.ObjetivoActual == null)
            {
                // Capítulo terminado: la presentación del siguiente día llega con su tarjeta de título.
                if (sm.CapituloActual < 4) Narrador.Decir("cap_completo");
                return;
            }
            Reprogramar(NarrarCuandoLibre(0.5f));
        }

        IEnumerator NarrarCuandoLibre(float espera)
        {
            yield return new WaitForSecondsRealtime(espera);
            float limite = Time.unscaledTime + 30f;
            while (Time.unscaledTime < limite && UIManager.Instancia != null && UIManager.Instancia.HayModal) yield return null;
            NarrarObjetivo();
        }

        void Reprogramar(IEnumerator rutina)
        {
            if (_pendiente != null) StopCoroutine(_pendiente);
            _pendiente = StartCoroutine(rutina);
        }

        // ------------------------------------------------------------------
        void Update()
        {
            if (PasoTutorial != Paso.Mirar || CameraController.Instancia == null) return;
            float yaw = CameraController.Instancia.Yaw;
            _giroAcumulado += Mathf.Abs(Mathf.DeltaAngle(_yawPrevio, yaw));
            _yawPrevio = yaw;
            if (_giroAcumulado < gradosParaConfirmar) return;
            // Confirmación del giro y siguiente instrucción.
            PasoTutorial = Paso.Ninguno;
            AudioManager.Reproducir(SonidoId.Notificacion);
            UIManager.Instancia?.Notificacion("¡Bien! Así se mira alrededor.", UIKit.Verde);
            UIManager.Instancia?.Refrescar();
            NarrarObjetivo();
        }

        /// <summary>Dice la instrucción del objetivo actual.</summary>
        public void NarrarObjetivo()
        {
            if (!Activa) return;
            var o = StoryManager.Instancia != null ? StoryManager.Instancia.ObjetivoActual : null;
            var id = o != null ? LineaPara(o.id) : null;
            if (id != null) Narrador.Decir(id, true, true);
        }

        /// <summary>Botón «Repetir instrucción».</summary>
        public void Repetir()
        {
            if (PasoTutorial == Paso.Mirar) { Narrador.Decir("tut_mirar", true, true); return; }
            Narrador.Detener();
            NarrarObjetivo();
        }

        /// <summary>El jugador intentó algo antes de tiempo: recuerda el objetivo si el narrador está callado.</summary>
        public void RecordarObjetivo()
        {
            if (!Narrador.Hablando) NarrarObjetivo();
        }

        /// <summary>Primera inspección: explica cómo girar, acercar y salir.</summary>
        public void AlAbrirInspeccion()
        {
            if (!Activa || _inspeccionExplicada) return;
            _inspeccionExplicada = true;
            if (GameManager.Progreso.capituloActual == 0) Narrador.Decir("tut_inspeccion");
        }
    }
}
