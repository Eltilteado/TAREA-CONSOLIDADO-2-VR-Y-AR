using System.Collections.Generic;
using UnityEngine;

namespace BancoAndino
{
    public enum TipoInteraccion { Inspeccionar, Dialogo, Decision, Minijuego, Plan, AR }

    /// <summary>
    /// Contrato común de interacción de la exploración 3D. Un toque o clic
    /// corto sobre el collider (capa Interactivo) llama a Interactuar, que
    /// delega en StoryManager. Muestra un marcador flotante discreto: cian si
    /// está disponible y ámbar si es el objetivo actual.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class InteractableObject : MonoBehaviour
    {
        public string id;
        public string nombre;
        public TipoInteraccion tipo;
        [Tooltip("Día del caso (0..3) para decisiones y minijuegos; -1 si no aplica.")]
        public int dia = -1;
        public int capituloMinimo;
        public int capituloMaximo = 5;
        public string evidenciaId;
        public string objetivoId;
        [Tooltip("Objetivos que deben estar cumplidos antes (por ejemplo, inspeccionar antes de decidir).")]
        public List<string> requisitos = new List<string>();
        [TextArea(2, 6)] public string descripcion;
        [Tooltip("Id del diálogo (tipo Diálogo) o del minijuego (tipo Minijuego).")]
        public string contenidoId;
        public float distanciaMaxima = 7.5f;

        [Header("Vista de inspección")]
        public Transform pivoteInspeccion;
        public float distanciaInspeccion = 1.3f;
        public float distanciaMin = 0.6f;
        public float distanciaMax = 2.4f;

        [Header("Presentación")]
        public Transform marcador;
        public Renderer marcadorRenderer;
        public Behaviour[] animarAlInteractuar;

        static readonly List<InteractableObject> _todos = new List<InteractableObject>();
        public static IReadOnlyList<InteractableObject> Todos => _todos;

        MaterialPropertyBlock _mpb;
        Vector3 _marcadorBase;
        float _destello;

        void OnEnable()
        {
            if (!_todos.Contains(this)) _todos.Add(this);
            if (marcador != null) _marcadorBase = marcador.position;
        }

        void OnDisable() => _todos.Remove(this);

        public Vector3 Centro
        {
            get
            {
                if (pivoteInspeccion != null) return pivoteInspeccion.position;
                var c = GetComponent<Collider>();
                return c != null ? c.bounds.center : transform.position;
            }
        }

        public bool EnCapitulo
        {
            get
            {
                if (GameManager.ExploracionLibre) return true;
                int c = GameManager.Progreso.capituloActual;
                return c >= capituloMinimo && c <= capituloMaximo;
            }
        }

        public bool RequisitosCumplidos
        {
            get
            {
                foreach (var r in requisitos)
                    if (!GameManager.Progreso.objetivos.Contains(r)) return false;
                return true;
            }
        }

        public bool Disponible => isActiveAndEnabled && EnCapitulo;

        public bool EsObjetivoActual => StoryManager.Instancia != null && StoryManager.Instancia.EsObjetivoActual(this);

        public void Interactuar()
        {
            _destello = 1f;
            if (StoryManager.Instancia != null) StoryManager.Instancia.Interactuar(this);
        }

        void Update()
        {
            if (marcador == null) return;
            bool visible = Disponible && !(CameraController.Instancia != null && CameraController.Instancia.ObjetivoInspeccion == this);
            if (marcador.gameObject.activeSelf != visible) marcador.gameObject.SetActive(visible);
            if (!visible) return;
            bool objetivo = EsObjetivoActual;
            bool hecho = !string.IsNullOrEmpty(objetivoId) && GameManager.Progreso.objetivos.Contains(objetivoId) && tipo != TipoInteraccion.Dialogo;
            marcador.position = _marcadorBase + Vector3.up * (Mathf.Sin(Time.time * 2f + GetInstanceID()) * 0.04f);
            marcador.Rotate(0, 60f * Time.deltaTime, 0, Space.World);
            _destello = Mathf.MoveTowards(_destello, 0f, Time.deltaTime * 2f);
            float escala = (objetivo ? 0.8f : 0.65f) + _destello * 0.4f;
            float k = escala * 0.12f;
            var ls = marcador.parent != null ? marcador.parent.lossyScale : Vector3.one;
            marcador.localScale = new Vector3(k / Mathf.Max(1e-4f, Mathf.Abs(ls.x)), k / Mathf.Max(1e-4f, Mathf.Abs(ls.y)), k / Mathf.Max(1e-4f, Mathf.Abs(ls.z)));
            if (marcadorRenderer != null)
            {
                _mpb ??= new MaterialPropertyBlock();
                Color c = hecho ? new Color(0.55f, 0.6f, 0.66f) : objetivo ? UIKit.Ambar : UIKit.Cian;
                _mpb.SetColor("_Color", c);
                _mpb.SetColor("_EmissionColor", c * (objetivo ? 1.6f : 0.9f));
                marcadorRenderer.SetPropertyBlock(_mpb);
            }
        }
    }
}
