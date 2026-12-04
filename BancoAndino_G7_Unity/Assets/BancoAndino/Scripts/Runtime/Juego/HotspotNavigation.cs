using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BancoAndino
{
    /// <summary>
    /// Grafo de navegación por puntos. Solo permite moverse a nodos vecinos y
    /// desbloqueados; valida la ruta con raycasts contra obstáculos (si algo
    /// la cruza, usa un fundido en lugar de atravesarlo), bloquea toques
    /// repetidos durante la transición y guarda un historial para volver.
    /// </summary>
    public class HotspotNavigation : MonoBehaviour
    {
        public static HotspotNavigation Instancia { get; private set; }

        public List<HotspotNode> nodos = new List<HotspotNode>();
        public HotspotNode nodoInicial;
        public float alturaOjos = 1.6f;
        public float velocidad = 3.2f;
        public float duracionMin = 0.45f;
        public float duracionMax = 2.4f;

        public HotspotNode Actual { get; private set; }
        public bool EnTransicion { get; private set; }
        public event Action<HotspotNode> Llegada;
        public event Action<HotspotNode, string> Bloqueado;

        readonly Stack<HotspotNode> _historial = new Stack<HotspotNode>();
        public bool PuedeVolver => _historial.Count > 0 && !EnTransicion;

        void Awake()
        {
            Instancia = this;
            if (nodos.Count == 0) nodos.AddRange(FindObjectsByType<HotspotNode>(FindObjectsSortMode.None));
        }

        void Start()
        {
            var guardado = nodos.FirstOrDefault(n => n.id == GameManager.Progreso.nodoActual && n.Desbloqueado);
            if (guardado == null && !GameManager.ExploracionLibre && StoryManager.Instancia != null && StoryManager.Instancia.Capitulo != null)
                guardado = Buscar(StoryManager.Instancia.Capitulo.nodoInicio);
            ColocarEn(guardado != null ? guardado : nodoInicial != null ? nodoInicial : nodos.FirstOrDefault());
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        public HotspotNode Buscar(string id) => nodos.FirstOrDefault(n => n.id == id);

        /// <summary>Coloca la cámara en el nodo sin transición (inicio o capítulo).</summary>
        public void ColocarEn(HotspotNode n)
        {
            if (n == null) return;
            Actual = n;
            var cam = CameraController.Instancia;
            if (cam != null) cam.Teletransportar(n.PosicionOjos(alturaOjos), n.yawLlegada);
            GameManager.Progreso.nodoActual = n.id;
            Refrescar();
            Llegada?.Invoke(n);
        }

        public void ColocarEn(string id) => ColocarEn(Buscar(id));

        /// <summary>Indica si el nodo es alcanzable directamente desde el actual.</summary>
        public bool EsVecino(HotspotNode n) => Actual != null && n != null && Actual.vecinos.Contains(n);

        /// <summary>Intenta moverse al nodo. Devuelve false (y avisa) si no es posible.</summary>
        public bool MoverA(HotspotNode destino, bool registrarHistorial = true)
        {
            if (destino == null || EnTransicion || destino == Actual) return false;
            if (!EsVecino(destino))
            {
                Bloqueado?.Invoke(destino, "Ese punto no está conectado con tu posición. Avanza por los puntos cercanos.");
                return false;
            }
            if (!destino.Desbloqueado)
            {
                Bloqueado?.Invoke(destino, destino.motivoBloqueo);
                return false;
            }
            if (registrarHistorial) _historial.Push(Actual);
            StartCoroutine(Transicion(destino));
            return true;
        }

        public bool Volver()
        {
            if (!PuedeVolver) return false;
            var previo = _historial.Pop();
            if (!EsVecino(previo) || !previo.Desbloqueado) { _historial.Clear(); return false; }
            return MoverA(previo, false);
        }

        /// <summary>Comprueba que el tramo entre dos nodos no cruza paredes, puertas ni muebles.</summary>
        public static bool RutaLibre(Vector3 sueloA, Vector3 sueloB, out string obstaculo)
        {
            obstaculo = null;
            int mask = Capas.MascaraObstaculos;
            foreach (float h in new[] { 0.35f, 0.9f, 1.6f })
            {
                var a = sueloA + Vector3.up * h;
                var b = sueloB + Vector3.up * h;
                if (Physics.Linecast(a, b, out var hit, mask, QueryTriggerInteraction.Ignore)) { obstaculo = hit.collider.name; return false; }
                if (Physics.Linecast(b, a, out hit, mask, QueryTriggerInteraction.Ignore)) { obstaculo = hit.collider.name; return false; }
            }
            var dir = sueloB - sueloA;
            float dist = dir.magnitude;
            if (dist > 0.01f && Physics.SphereCast(sueloA + Vector3.up * 0.9f, 0.22f, dir / dist, out var h2, dist, mask, QueryTriggerInteraction.Ignore))
            { obstaculo = h2.collider.name; return false; }
            return true;
        }

        IEnumerator Transicion(HotspotNode destino)
        {
            EnTransicion = true;
            destino.Pulsar();
            AudioManager.Reproducir(SonidoId.Hotspot);
            var cam = CameraController.Instancia;
            Vector3 desde = cam.transform.position;
            Vector3 hasta = destino.PosicionOjos(alturaOjos);
            bool libre = RutaLibre(Actual.transform.position, destino.transform.position, out _);
            bool fundido = Ajustes.TransicionFundido || !libre;
            Refrescar(ocultarTodo: true);

            if (fundido)
            {
                if (UIManager.Instancia != null) yield return UIManager.Instancia.Fundido(1f, 0.22f);
                cam.Teletransportar(hasta, null);
                yield return null;
                if (UIManager.Instancia != null) yield return UIManager.Instancia.Fundido(0f, 0.22f);
            }
            else
            {
                float dur = Mathf.Clamp(Vector3.Distance(desde, hasta) / velocidad, duracionMin, duracionMax);
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime / dur;
                    float e = t * t * (3f - 2f * t);   // ease in-out suave, sin sacudidas
                    cam.Teletransportar(Vector3.Lerp(desde, hasta, Mathf.Clamp01(e)), null);
                    yield return null;
                }
            }

            Actual = destino;
            GameManager.Progreso.nodoActual = destino.id;
            GameManager.Guardar();
            EnTransicion = false;
            Refrescar();
            Llegada?.Invoke(destino);
        }

        /// <summary>Actualiza qué indicadores se ven: vecinos del nodo actual.</summary>
        public void Refrescar(bool ocultarTodo = false)
        {
            string objetivo = StoryManager.Instancia != null ? StoryManager.Instancia.NodoObjetivoSiguiente(Actual) : null;
            foreach (var n in nodos)
            {
                bool visible = !ocultarTodo && Actual != null && Actual.vecinos.Contains(n);
                n.Mostrar(visible, !n.Desbloqueado, n.id == objetivo);
            }
        }

        /// <summary>Ruta más corta (BFS) entre dos nodos usando solo nodos desbloqueados.</summary>
        public List<HotspotNode> Ruta(HotspotNode desde, HotspotNode hasta)
        {
            var prev = new Dictionary<HotspotNode, HotspotNode>();
            var cola = new Queue<HotspotNode>();
            if (desde == null || hasta == null) return null;
            cola.Enqueue(desde);
            prev[desde] = null;
            while (cola.Count > 0)
            {
                var n = cola.Dequeue();
                if (n == hasta) break;
                foreach (var v in n.vecinos)
                {
                    if (v == null || prev.ContainsKey(v) || !v.Desbloqueado) continue;
                    prev[v] = n;
                    cola.Enqueue(v);
                }
            }
            if (!prev.ContainsKey(hasta)) return null;
            var ruta = new List<HotspotNode>();
            for (var n = hasta; n != null; n = prev[n]) ruta.Insert(0, n);
            return ruta;
        }
    }
}
