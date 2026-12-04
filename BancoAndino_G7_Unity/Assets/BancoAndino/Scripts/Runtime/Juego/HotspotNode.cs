using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BancoAndino
{
    /// <summary>
    /// Punto de movimiento sobre el suelo (círculo, flecha y nombre del destino).
    /// Forma parte del grafo de HotspotNavigation: solo se puede ir a los
    /// vecinos conectados y desbloqueados por la historia.
    /// </summary>
    public class HotspotNode : MonoBehaviour
    {
        public string id;
        public string nombre;
        public string zona;
        public List<HotspotNode> vecinos = new List<HotspotNode>();
        public int capituloMinimo;
        [TextArea] public string motivoBloqueo = "Zona no disponible todavía.";
        [Tooltip("Orientación horizontal sugerida al llegar (grados).")]
        public float yawLlegada;

        [Header("Presentación")]
        public Renderer disco;
        public Renderer anillo;
        public Transform flecha;
        public Text etiqueta;
        public Collider zonaToque;

        float _pulso;
        Canvas _lienzo;

        Canvas Lienzo
        {
            get
            {
                if (_lienzo == null && etiqueta != null) _lienzo = etiqueta.GetComponentInParent<Canvas>(true);
                return _lienzo;
            }
        }
        float _hover;
        MaterialPropertyBlock _mpb;

        public bool Desbloqueado => GameManager.ExploracionLibre || GameManager.Progreso.capituloActual >= capituloMinimo;

        public Vector3 PosicionOjos(float altura) => new Vector3(transform.position.x, transform.position.y + altura, transform.position.z);

        public void Pulsar() => _pulso = 1f;

        public void SetHover(bool h) => _hover = h ? 1f : 0f;

        /// <summary>Muestra u oculta el indicador. bloqueado: gris con candado.</summary>
        public void Mostrar(bool visible, bool bloqueado, bool objetivo)
        {
            if (disco != null) disco.enabled = visible;
            if (anillo != null) anillo.enabled = visible;
            if (flecha != null) flecha.gameObject.SetActive(visible && !bloqueado);
            if (zonaToque != null) zonaToque.enabled = visible;
            if (etiqueta != null)
            {
                var canvas = Lienzo;
                if (canvas != null) canvas.enabled = visible;
                etiqueta.text = bloqueado ? nombre + "\n(bloqueado)" : nombre;
                etiqueta.color = bloqueado ? new Color(0.75f, 0.78f, 0.82f) : objetivo ? UIKit.Ambar : Color.white;
            }
            _mpb ??= new MaterialPropertyBlock();
            Color c = bloqueado ? new Color(0.45f, 0.48f, 0.52f) : objetivo ? UIKit.Ambar : UIKit.Cian;
            foreach (var r in new[] { disco, anillo })
            {
                if (r == null) continue;
                _mpb.SetColor("_Color", new Color(c.r, c.g, c.b, 0.85f));
                _mpb.SetColor("_EmissionColor", c * (bloqueado ? 0.2f : 0.9f));
                r.SetPropertyBlock(_mpb);
            }
        }

        void Update()
        {
            _pulso = Mathf.MoveTowards(_pulso, 0f, Time.deltaTime * 1.8f);
            float respira = 1f + Mathf.Sin(Time.time * 2.2f + transform.position.x) * 0.04f;
            float s = respira + _pulso * 0.35f + _hover * 0.08f;
            if (anillo != null)
            {
                var pivote = anillo.transform.parent != null && anillo.transform.parent != transform ? anillo.transform.parent : anillo.transform;
                pivote.localScale = new Vector3(s, 1f, s);
            }
            if (flecha != null)
            {
                flecha.localPosition = new Vector3(0, 0.35f + Mathf.Sin(Time.time * 2.5f) * 0.05f, 0);
                flecha.localRotation = Quaternion.Euler(0, Time.time * 50f, 0);
            }
            if (Lienzo != null && Lienzo.enabled && Camera.main != null)
            {
                // La etiqueta mira a la cámara solo en el eje vertical (sin inclinarse).
                var t = Lienzo.transform;
                var dir = t.position - Camera.main.transform.position;
                dir.y = 0;
                if (dir.sqrMagnitude > 0.001f) t.rotation = Quaternion.LookRotation(dir);
            }
        }
    }
}
