using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BancoAndino
{
    /// <summary>Progreso persistente compartido por el modo AR y la exploración 3D.</summary>
    [Serializable]
    public class ProgresoJuego
    {
        public int version = 1;
        public int capituloActual;              // 0 = prólogo, 1..4 = viernes..martes, 5 = final
        public int capituloMaximo;              // capítulo más avanzado alcanzado
        public bool tutorialVisto;
        public bool introVista;                 // cinemática inicial ya vista (se puede omitir)
        public bool ataqueVisto;                // modo ataque (Kill Chain) ya visto u omitido
        public bool juegoTerminado;
        public string nodoActual = "";
        public List<string> evidencias = new List<string>();
        public List<string> objetivos = new List<string>();
        public List<string> defensas = new List<string>();
        public int modo;                        // ModoJuego
        public int[] decAccion = { -1, -1, -1, -1 };
        public int[] decResponsable = { -1, -1, -1, -1 };
        public int[] decPlazo = { -1, -1, -1, -1 };
        public int[] intentosDecision = new int[4];
        public bool[] aciertoPrimerIntento = new bool[4];
        public int ordenTarjetasErrores = -1;   // minijuego capítulo 2 (-1 = sin jugar)
        public int asignacionErrores = -1;      // minijuego capítulo 3 (-1 = sin jugar)
    }

    /// <summary>
    /// Estado global del juego: modo ataque/defensa, progreso, guardado local
    /// y resultado. Expone la API común del curso: RegisterEvidence,
    /// ApplyDefense y EndScenario. La lógica de decisiones y del cronómetro
    /// sigue en SesionIncidente/IncidentTimer (compartida con la escena AR).
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class GameManager : MonoBehaviour
    {
        public const string EscenaMenu = "MainMenu";
        public const string EscenaAR = "Respuesta_AR";
        public const string EscenaExploracion = "Banco_Exploracion3D";
        const string Clave = "BancoAndino.Progreso.v1";

        static GameManager _instancia;
        public static ProgresoJuego Progreso { get; private set; } = new ProgresoJuego();

        /// <summary>Exploración libre: todas las zonas abiertas, sin orden de capítulos.</summary>
        public static bool ExploracionLibre { get; set; }

        /// <summary>Si es false (pruebas automáticas), no se lee ni escribe PlayerPrefs.</summary>
        public static bool PersistenciaActiva { get; set; } = true;

        public static event Action<string> EvidenciaRegistrada;
        public static event Action<string> DefensaAplicada;
        public static event Action EscenarioTerminado;
        public static event Action ProgresoCambiado;

        static bool _cargado;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarEstatico()
        {
            _instancia = null;
            _cargado = false;
            Progreso = new ProgresoJuego();
            ExploracionLibre = false;
            EvidenciaRegistrada = null;
            DefensaAplicada = null;
            EscenarioTerminado = null;
            ProgresoCambiado = null;
        }

        public static GameManager Instancia
        {
            get
            {
                if (_instancia == null)
                {
                    _instancia = FindAnyObjectByType<GameManager>();
                    if (_instancia == null && Application.isPlaying)
                        _instancia = new GameObject("GameManager").AddComponent<GameManager>();
                }
                return _instancia;
            }
        }

        void Awake()
        {
            if (_instancia != null && _instancia != this) { Destroy(gameObject); return; }
            _instancia = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
            if (Application.isMobilePlatform) Application.targetFrameRate = 60;   // Android limita a 30 por defecto
            AsegurarCargado();
        }

        void OnApplicationPause(bool pausa) { if (pausa) Guardar(); }
        void OnApplicationQuit() => Guardar();

        // ------------------------------------------------------------------
        // Guardado local
        public static void AsegurarCargado()
        {
            if (_cargado) return;
            _cargado = true;
            Progreso = new ProgresoJuego();
            if (!PersistenciaActiva) return;
            try
            {
                var json = PlayerPrefs.GetString(Clave, "");
                if (!string.IsNullOrEmpty(json))
                {
                    var p = JsonUtility.FromJson<ProgresoJuego>(json);
                    if (p != null && p.version == 1) Progreso = Normalizar(p);
                }
            }
            catch (Exception e)
            {
                // Recuperación de errores: un guardado dañado no bloquea el juego.
                Debug.LogWarning("[BancoAndino] Guardado ilegible, se empieza de nuevo: " + e.Message);
                Progreso = new ProgresoJuego();
            }
        }

        static ProgresoJuego Normalizar(ProgresoJuego p)
        {
            int[] Fix(int[] a) => a != null && a.Length == 4 ? a : new[] { -1, -1, -1, -1 };
            p.decAccion = Fix(p.decAccion);
            p.decResponsable = Fix(p.decResponsable);
            p.decPlazo = Fix(p.decPlazo);
            if (p.intentosDecision == null || p.intentosDecision.Length != 4) p.intentosDecision = new int[4];
            if (p.aciertoPrimerIntento == null || p.aciertoPrimerIntento.Length != 4) p.aciertoPrimerIntento = new bool[4];
            p.evidencias ??= new List<string>();
            p.objetivos ??= new List<string>();
            p.defensas ??= new List<string>();
            p.capituloActual = Mathf.Clamp(p.capituloActual, 0, 5);
            p.capituloMaximo = Mathf.Clamp(Mathf.Max(p.capituloMaximo, p.capituloActual), 0, 5);
            return p;
        }

        public static void Guardar()
        {
            SincronizarDesdeSesion();          // el progreso en memoria siempre se actualiza
            if (!PersistenciaActiva) return;    // en pruebas no se escribe en PlayerPrefs
            try
            {
                PlayerPrefs.SetString(Clave, JsonUtility.ToJson(Progreso));
                PlayerPrefs.Save();
            }
            catch (Exception e) { Debug.LogWarning("[BancoAndino] No se pudo guardar: " + e.Message); }
        }

        public static bool HayPartidaGuardada()
        {
            AsegurarCargado();
            return Progreso.capituloMaximo > 0 || Progreso.evidencias.Count > 0 || Progreso.objetivos.Count > 0;
        }

        /// <summary>Reinicia la partida (evidencias, decisiones y capítulos). Conserva los ajustes.</summary>
        public static void ReiniciarPartida()
        {
            bool tutorial = Progreso.tutorialVisto;
            Progreso = new ProgresoJuego { tutorialVisto = tutorial };
            _cargado = true;
            if (SesionIncidente.Escenario != null) SesionIncidente.Reiniciar();
            Guardar();
            ProgresoCambiado?.Invoke();
        }

        /// <summary>Pruebas: empieza con progreso vacío sin tocar el guardado del usuario.</summary>
        public static void ReiniciarEnMemoria()
        {
            PersistenciaActiva = false;
            Progreso = new ProgresoJuego();
            _cargado = true;
            ExploracionLibre = false;
            if (SesionIncidente.Escenario != null) SesionIncidente.Inicializar(SesionIncidente.Escenario);   // decisiones y modo en blanco
        }

        public static void BorrarProgresoGuardado()
        {
            PlayerPrefs.DeleteKey(Clave);
            Progreso = new ProgresoJuego();
            _cargado = true;
        }

        // ------------------------------------------------------------------
        // Puente con SesionIncidente (decisiones compartidas con el modo AR)
        public static void SincronizarDesdeSesion()
        {
            var dec = SesionIncidente.Decisiones;
            if (dec == null) return;
            for (int i = 0; i < dec.Length && i < 4; i++)
            {
                Progreso.decAccion[i] = dec[i].accion;
                Progreso.decResponsable[i] = dec[i].responsable;
                Progreso.decPlazo[i] = dec[i].plazo;
            }
            Progreso.modo = (int)SesionIncidente.Modo;
        }

        /// <summary>Llamado por SesionIncidente.Inicializar para recuperar el progreso.</summary>
        public static void RestaurarEnSesion(Decision[] decisiones)
        {
            AsegurarCargado();
            for (int i = 0; i < decisiones.Length && i < 4; i++)
            {
                decisiones[i].accion = Progreso.decAccion[i];
                decisiones[i].responsable = Progreso.decResponsable[i];
                decisiones[i].plazo = Progreso.decPlazo[i];
            }
        }

        // ------------------------------------------------------------------
        // API común de la arquitectura del curso
        /// <summary>Registra una evidencia descubierta. No duplica: devuelve false si ya existía.</summary>
        public void RegisterEvidence(string id) => RegistrarEvidencia(id);

        public static bool RegistrarEvidencia(string id)
        {
            AsegurarCargado();
            if (string.IsNullOrEmpty(id) || Progreso.evidencias.Contains(id)) return false;
            Progreso.evidencias.Add(id);
            Guardar();
            EvidenciaRegistrada?.Invoke(id);
            ProgresoCambiado?.Invoke();
            return true;
        }

        /// <summary>
        /// Aplica la defensa correcta de un día ("Viernes", "Sabado", "Lunes", "Martes"
        /// o el índice 0..3 como texto). Equivale a decidir la acción, el responsable
        /// y el plazo correctos de ese día en modo Defensa.
        /// </summary>
        public void ApplyDefense(string id) => AplicarDefensa(id);

        public static bool AplicarDefensa(string id)
        {
            SesionIncidente.AsegurarInicializada();
            int dia = IndiceDia(id);
            if (dia < 0) return false;
            var d = SesionIncidente.Escenario.dias[dia];
            int a = d.acciones.FindIndex(o => o.correcta), r = d.responsables.FindIndex(o => o.correcta), p = d.plazos.FindIndex(o => o.correcta);
            if (a < 0 || r < 0 || p < 0) return false;
            if (SesionIncidente.Modo != ModoJuego.Defensa) SesionIncidente.SetModo(ModoJuego.Defensa);
            SesionIncidente.Decidir(dia, a, r, p);
            RegistrarDefensa(d.id);
            return true;
        }

        /// <summary>Marca la defensa de un día como aplicada (sin duplicados) y notifica.</summary>
        public static void RegistrarDefensa(string idDia)
        {
            AsegurarCargado();
            if (!Progreso.defensas.Contains(idDia)) Progreso.defensas.Add(idDia);
            Guardar();
            DefensaAplicada?.Invoke(idDia);
            ProgresoCambiado?.Invoke();
        }

        public static int IndiceDia(string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            if (int.TryParse(id, out int n)) return n >= 0 && n < 4 ? n : -1;
            SesionIncidente.AsegurarInicializada();
            var dias = SesionIncidente.Escenario.dias;
            for (int i = 0; i < dias.Count; i++)
                if (string.Equals(dias[i].id, id, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        /// <summary>Cierra el escenario: marca el final, guarda y avisa a ResultsManager.</summary>
        public void EndScenario() => TerminarEscenario();

        public static void TerminarEscenario()
        {
            AsegurarCargado();
            Progreso.juegoTerminado = true;
            Progreso.capituloActual = 5;
            Progreso.capituloMaximo = 5;
            Guardar();
            EscenarioTerminado?.Invoke();
            ProgresoCambiado?.Invoke();
        }

        // ------------------------------------------------------------------
        public static void Notificar() => ProgresoCambiado?.Invoke();

        public static void CargarEscena(string nombre)
        {
            Narrador.Detener();   // ninguna línea del narrador se arrastra a la escena siguiente
            Guardar();
            Time.timeScale = 1f;
            SceneManager.LoadScene(nombre);
        }

        /// <summary>Puntuación: evidencias, calidad de decisiones y coordinación. No premia la rapidez.</summary>
        public static Puntuacion CalcularPuntuacion()
        {
            AsegurarCargado();
            var p = new Puntuacion { evidenciasTotal = EvidenceManager.Total, evidencias = Progreso.evidencias.Count };
            SesionIncidente.AsegurarInicializada();
            var esc = SesionIncidente.Escenario;
            for (int i = 0; i < 4 && i < esc.dias.Count; i++)
            {
                if (SesionIncidente.Decisiones[i].EsCorrecta(esc.dias[i])) p.decisionesCorrectas++;
                if (Progreso.aciertoPrimerIntento[i]) p.aciertosPrimerIntento++;
            }
            int coord = 0, maxCoord = 0;
            if (Progreso.ordenTarjetasErrores >= 0) { coord += Mathf.Max(0, 3 - Progreso.ordenTarjetasErrores); }
            maxCoord += 3;
            if (Progreso.asignacionErrores >= 0) { coord += Mathf.Max(0, 3 - Progreso.asignacionErrores); }
            maxCoord += 3;
            p.coordinacion = coord; p.coordinacionMax = maxCoord;
            float e = p.evidenciasTotal > 0 ? (float)p.evidencias / p.evidenciasTotal : 0f;
            float d = p.decisionesCorrectas / 4f * 0.6f + p.aciertosPrimerIntento / 4f * 0.4f;
            float c = maxCoord > 0 ? (float)coord / maxCoord : 0f;
            p.total = Mathf.RoundToInt(e * 30f + d * 50f + c * 20f);
            p.estrellas = p.total >= 85 ? 3 : p.total >= 60 ? 2 : 1;
            return p;
        }
    }

    public struct Puntuacion
    {
        public int evidencias, evidenciasTotal, decisionesCorrectas, aciertosPrimerIntento, coordinacion, coordinacionMax, total, estrellas;
    }
}
