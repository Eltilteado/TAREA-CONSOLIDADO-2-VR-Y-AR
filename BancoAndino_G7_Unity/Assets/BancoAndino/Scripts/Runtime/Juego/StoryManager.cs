using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace BancoAndino
{
    /// <summary>
    /// Capítulos, objetivos, desbloqueo de zonas y consecuencias. Recibe las
    /// interacciones (InteractableObject) y las llegadas a nodos, y decide qué
    /// panel abrir. Bucle: explorar → pista → inspeccionar → hablar → decidir
    /// → consecuencia → siguiente capítulo.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class StoryManager : MonoBehaviour
    {
        public static StoryManager Instancia { get; private set; }

        public EscenarioData escenario;
        public float pausaAntesDeAvanzar = 1.6f;

        public event Action<int> CapituloIniciado;
        public event Action<string> ObjetivoCompletado;

        public int CapituloActual => GameManager.Progreso.capituloActual;
        public Capitulo Capitulo => Guion.Capitulo(Mathf.Min(CapituloActual, 4));

        bool _avanzando;

        void Awake()
        {
            Instancia = this;
            GameManager.AsegurarCargado();
            _ = GameManager.Instancia;
            if (SesionIncidente.Escenario == null || (escenario != null && SesionIncidente.Escenario != escenario))
                SesionIncidente.Inicializar(escenario);
            // La historia es la simulación de defensa: las decisiones del jugador cuentan.
            if (SesionIncidente.Modo != ModoJuego.Defensa) SesionIncidente.SetModo(ModoJuego.Defensa);
            // Guía narrada y cinemática viven junto a la historia (se añaden si la escena no las trae).
            if (!TryGetComponent<GuiaNarrada>(out _)) gameObject.AddComponent<GuiaNarrada>();
            if (!TryGetComponent<CinematicaIntro>(out _)) gameObject.AddComponent<CinematicaIntro>();
            _ = Narrador.Instancia;
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        IEnumerator Start()
        {
            var nav = HotspotNavigation.Instancia;
            if (nav != null) nav.Llegada += AlLlegar;
            yield return null;
            if (GameManager.Progreso.capituloActual >= 5 && !GameManager.ExploracionLibre)
            {
                // Partida terminada: se puede revisar el resultado o repetir un capítulo.
                UIManager.Instancia?.MostrarResultados();
                yield break;
            }
            if (!GameManager.ExploracionLibre)
            {
                var cap = Capitulo;
                if (nav != null && string.IsNullOrEmpty(GameManager.Progreso.nodoActual)) nav.ColocarEn(cap.nodoInicio);
                // Partida nueva: cinemática (se puede omitir) → tarjeta de título → tutorial narrado.
                var cine = CinematicaIntro.Instancia;
                if (cine != null && !GameManager.Progreso.introVista && CapituloActual == 0 && GameManager.Progreso.objetivos.Count == 0)
                    yield return cine.Reproducir();
                UIManager.Instancia?.MostrarTituloCapitulo(cap);
            }
            else
            {
                UIManager.Instancia?.Aviso("Exploración libre: todas las zonas están abiertas. Tus hallazgos se guardan.");
            }
            CapituloIniciado?.Invoke(CapituloActual);
            UIManager.Instancia?.Refrescar();
        }

        // ------------------------------------------------------------------
        public bool Completado(string objetivo) => GameManager.Progreso.objetivos.Contains(objetivo);

        public Objetivo ObjetivoActual
        {
            get
            {
                var cap = Capitulo;
                if (cap == null || CapituloActual >= 5) return null;
                return cap.objetivos.FirstOrDefault(o => !o.opcional && !Completado(o.id));
            }
        }

        public bool EsObjetivoActual(InteractableObject obj)
        {
            var o = ObjetivoActual;
            return o != null && obj != null && obj.objetivoId == o.id && obj.EnCapitulo;
        }

        /// <summary>Siguiente nodo de la ruta hacia el objetivo actual (para resaltarlo en ámbar).</summary>
        public string NodoObjetivoSiguiente(HotspotNode desde)
        {
            var o = ObjetivoActual;
            var nav = HotspotNavigation.Instancia;
            if (o == null || nav == null || desde == null || string.IsNullOrEmpty(o.nodo)) return null;
            var destino = nav.Buscar(o.nodo);
            if (destino == null || destino == desde) return null;
            var ruta = nav.Ruta(desde, destino);
            return ruta != null && ruta.Count > 1 ? ruta[1].id : null;
        }

        public void CompletarObjetivo(string id)
        {
            if (string.IsNullOrEmpty(id) || Completado(id)) return;
            GameManager.Progreso.objetivos.Add(id);
            GameManager.Guardar();
            ObjetivoCompletado?.Invoke(id);
            var o = Capitulo?.objetivos.FirstOrDefault(x => x.id == id);
            if (o != null) UIManager.Instancia?.Notificacion((o.opcional ? "Extra: " : "Objetivo cumplido: ") + LimpiarTexto(o.texto), UIKit.Verde);
            GameManager.Notificar();
            HotspotNavigation.Instancia?.Refrescar();
            UIManager.Instancia?.Refrescar();
            ComprobarCapitulo();
        }

        static string LimpiarTexto(string t) => t.StartsWith("Opcional: ") ? t.Substring(10) : t;

        void AlLlegar(HotspotNode n)
        {
            if (n == null) return;
            var cap = Capitulo;
            if (cap != null && !GameManager.ExploracionLibre)
                foreach (var o in cap.objetivos)
                    if (o.id.StartsWith("ir_") && o.nodo == n.id) CompletarObjetivo(o.id);
            AudioManager.Instancia?.ZonaActual(n.zona);
            UIManager.Instancia?.Refrescar();
        }

        void ComprobarCapitulo()
        {
            if (_avanzando || GameManager.ExploracionLibre) return;
            var cap = Capitulo;
            if (cap == null || CapituloActual >= 5) return;
            if (cap.objetivos.Any(o => !o.opcional && !Completado(o.id))) return;
            if (CapituloActual == 4) return; // el capítulo 4 termina al construir el plan (ResultsManager)
            StartCoroutine(Avanzar());
        }

        IEnumerator Avanzar()
        {
            _avanzando = true;
            while (UIManager.Instancia != null && UIManager.Instancia.HayModal) yield return null;
            yield return new WaitForSecondsRealtime(pausaAntesDeAvanzar);
            int siguiente = SiguienteCapituloPendiente(CapituloActual + 1);
            IrACapitulo(siguiente, true);
            _avanzando = false;
        }

        int SiguienteCapituloPendiente(int desde)
        {
            for (int c = desde; c <= 4; c++)
            {
                var cap = Guion.Capitulo(c);
                if (cap.objetivos.Any(o => !o.opcional && !Completado(o.id))) return c;
            }
            return 4;
        }

        /// <summary>Cambia de capítulo con fundido y tarjeta de título. Coloca al jugador en el inicio del capítulo.</summary>
        public void IrACapitulo(int c, bool conTransicion)
        {
            c = Mathf.Clamp(c, 0, 4);
            GameManager.Progreso.capituloActual = c;
            GameManager.Progreso.capituloMaximo = Mathf.Max(GameManager.Progreso.capituloMaximo, c);
            GameManager.Guardar();
            StartCoroutine(TransicionCapitulo(c, conTransicion));
        }

        IEnumerator TransicionCapitulo(int c, bool conTransicion)
        {
            var ui = UIManager.Instancia;
            if (conTransicion && ui != null) yield return ui.Fundido(1f, 0.35f);
            var cap = Guion.Capitulo(c);
            HotspotNavigation.Instancia?.ColocarEn(cap.nodoInicio);
            GameManager.Notificar();
            SesionIncidente.Notificar();
            AudioManager.Reproducir(SonidoId.Capitulo);
            ui?.MostrarTituloCapitulo(cap);
            if (conTransicion && ui != null) yield return ui.Fundido(0f, 0.45f);
            CapituloIniciado?.Invoke(c);
            ui?.Refrescar();
        }

        /// <summary>Repite un capítulo: borra sus objetivos y la decisión de su día para volver a jugarlo.</summary>
        public void RepetirCapitulo(int c)
        {
            c = Mathf.Clamp(c, 0, 4);
            var cap = Guion.Capitulo(c);
            GameManager.Progreso.objetivos.RemoveAll(id => cap.objetivos.Any(o => o.id == id));
            if (c >= 1)
            {
                int dia = c - 1;
                SesionIncidente.Decidir(dia, -1, -1, -1);
                GameManager.Progreso.intentosDecision[dia] = 0;
                GameManager.Progreso.aciertoPrimerIntento[dia] = false;
                GameManager.Progreso.defensas.Remove(SesionIncidente.Escenario.dias[dia].id);
            }
            if (c == 2) GameManager.Progreso.ordenTarjetasErrores = -1;
            if (c == 3) GameManager.Progreso.asignacionErrores = -1;
            GameManager.Progreso.juegoTerminado = false;
            UIManager.Instancia?.CerrarResultados();
            IrACapitulo(c, true);
        }

        // ------------------------------------------------------------------
        public void Interactuar(InteractableObject obj)
        {
            if (obj == null || !obj.Disponible) return;
            var ui = UIManager.Instancia;
            if (ui != null && ui.HayModal) return;
            if (!GameManager.ExploracionLibre && !obj.RequisitosCumplidos)
            {
                var falta = obj.requisitos.FirstOrDefault(r => !Completado(r));
                var o = Guion.Capitulos.SelectMany(c => c.objetivos).FirstOrDefault(x => x.id == falta);
                ui?.Aviso("Antes: " + (o != null ? LimpiarTexto(o.texto).ToLowerInvariant() : "completa el objetivo anterior") + ".");
                AudioManager.Reproducir(SonidoId.Error);
                GuiaNarrada.Instancia?.RecordarObjetivo();
                return;
            }
            AudioManager.Reproducir(SonidoId.Clic);
            switch (obj.tipo)
            {
                case TipoInteraccion.Inspeccionar:
                    GuiaNarrada.Instancia?.AlAbrirInspeccion();
                    CameraController.Instancia?.EntrarInspeccion(obj);
                    ui?.AbrirInspeccion(obj, () =>
                    {
                        CameraController.Instancia?.SalirInspeccion();
                        // El expediente abre el modo ataque: primero se ve cómo entraron y después se defiende.
                        if (obj.objetivoId == "revisar_expediente" && !GameManager.Progreso.ataqueVisto && !GameManager.ExploracionLibre && UIManager.Instancia != null)
                            UIManager.Instancia.AbrirAtaque(() => CompletarObjetivo(obj.objetivoId));
                        else CompletarObjetivo(obj.objetivoId);
                    });
                    if (!string.IsNullOrEmpty(obj.evidenciaId) && EvidenceManager.Registrar(obj.evidenciaId))
                    {
                        AudioManager.Reproducir(SonidoId.Evidencia);
                        ui?.Notificacion("Evidencia registrada: " + EvidenceManager.Buscar(obj.evidenciaId).titulo, UIKit.Cian);
                    }
                    break;

                case TipoInteraccion.Dialogo:
                    string dialogo = ElegirDialogo(obj);
                    Narrador.Detener();   // el diálogo con un personaje no se mezcla con la voz del narrador
                    var npc = obj.GetComponentInParent<NPCController>();
                    if (npc == null) npc = null;   // fuerza null real (evita el «null falso» de Unity con ?.)
                    npc?.EmpezarConversacion(CameraController.Instancia != null ? CameraController.Instancia.transform.position : obj.transform.position);
                    DialogueManager.Instancia?.Iniciar(dialogo, gesto => npc?.Gesto(gesto), () =>
                    {
                        npc?.TerminarConversacion();
                        CompletarObjetivo(obj.objetivoId);
                    });
                    break;

                case TipoInteraccion.Decision:
                    ui?.AbrirDecision(obj.dia, correcta => CompletarObjetivo(obj.objetivoId));
                    break;

                case TipoInteraccion.Minijuego:
                    ui?.AbrirMinijuego(obj.contenidoId, errores =>
                    {
                        if (obj.contenidoId == "orden_respuesta") GameManager.Progreso.ordenTarjetasErrores = errores;
                        if (obj.contenidoId == "asignacion") GameManager.Progreso.asignacionErrores = errores;
                        GameManager.Guardar();
                        CompletarObjetivo(obj.objetivoId);
                    });
                    break;

                case TipoInteraccion.Plan:
                    CompletarObjetivo(obj.objetivoId);
                    GameManager.TerminarEscenario();
                    ui?.MostrarResultados();
                    break;

                case TipoInteraccion.AR:
                    // Las tarjetas AR forman parte de la misma investigación: se vuelve al mismo punto.
                    GameManager.Guardar();
                    StartCoroutine(AbrirAR());
                    break;
            }
        }

        IEnumerator AbrirAR()
        {
            var ui = UIManager.Instancia;
            if (ui != null) ui.Aviso("Abriendo las tarjetas AR del caso…");
            yield return new WaitForSecondsRealtime(0.4f);
            if (ui != null) yield return ui.Fundido(1f, 0.35f);
            GameManager.CargarEscena(GameManager.EscenaAR);
        }

        /// <summary>Si el objetivo de un diálogo ya se cumplió, usa la variante breve (sufijo _despues o recordatorio).</summary>
        string ElegirDialogo(InteractableObject obj)
        {
            string id = obj.contenidoId;
            if (!string.IsNullOrEmpty(obj.objetivoId) && Completado(obj.objetivoId))
            {
                if (id == "carmen_intro") return "carmen_recordatorio";
                if (id == "hugo_viernes") return "hugo_despues";
            }
            return id;
        }
    }
}
